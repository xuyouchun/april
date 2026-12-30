#include <rtlib.h>
#include <ffi.h>
#include <mm.h>
#include <map>
#include <mutex>
#include <memory>
#include <sstream>
#include <deque>
#include <cstring>
#include <filesystem>
#include <fstream>

#include <thread_manager.h>
#include <os_library.h>
#include <os_system.h>

// Calls of the functions of the dynamic libraries of C (System.Runtime.InteropServices.DllImportAttribute): the arguments of the call are in the
// stack units, as they are for the functions of the library of the runtime; the marshaling of the types is made here, for the interpreter, the JIT
// and the native programs (they give the units).

namespace X_ROOT_NS::modules::rt {

    // The alignment that the fields of a struct that has [StructLayout] give it, 0 when it has none (rt/struct_layout.cpp).
    msize_t rt_struct_layout_align(analyzer_env_t & env, rt_general_type_t * type);
}

namespace X_ROOT_NS::modules::rtlib {

    enum class kind_t
    {
        void_, int8, uint8, int16, uint16, int32, uint32, int64, uint64, float_, double_, boolean, character, pointer, string, string_array,
        unsupported,
    };

    namespace
    {
        ////////// ////////// ////////// ////////// //////////
        // Libraries.

        std::mutex                          __libraries_mutex;
        std::map<std::string, void *>       __libraries;

        // The directories where the libraries are searched, before the ones of the system: APRIL_LIB_PATH.
        std::vector<std::string> __search_dirs()
        {
            std::vector<std::string> dirs;

            if (const char * env = std::getenv("APRIL_LIB_PATH"))
            {
                const char separator = os::path_list_separator();

                std::istringstream stream{ std::string(env) };
                std::string part;

                while (std::getline(stream, part, separator))
                {
                    if (!part.empty())
                        dirs.push_back(part);
                }
            }

            return dirs;
        }

        ////////// ////////// ////////// ////////// //////////
        // The native parts that an assembly carries: resources named <Assembly>.native.<platform>.<file of the library>.

        std::mutex                                                          __program_resources_mutex;
        std::map<std::string, std::pair<const void *, size_t>>              __program_resources;

        // A resource of a program that has no assemblies (a native executable).
        bool __ends_with(const std::string & text, const std::string & suffix)
        {
            return text.size() >= suffix.size() && text.compare(text.size() - suffix.size(), suffix.size(), suffix) == 0;
        }

        // Finds the resource that is the native part `file` for this platform: in the assembly (the assembly that declares the method), or
        // in the resources of the program. The name is the suffix, so the name of the assembly need not be known.
        bool __find_native_part(rt_assembly_t * assembly, const std::string & file, std::string * out_name, const byte_t ** bytes, size_t * length,
                                bool * has_other_platforms)
        {
            std::string suffix = ".native." + os::runtime_id() + "." + file;
            *has_other_platforms = false;

            if (assembly != nullptr)
            {
                for (int index = 0, count = assembly->get_resource_count(); index < count; index++)
                {
                    std::string name = string_convert<char_t, char>((string_t)assembly->get_resource_name(index));

                    if (__ends_with(name, suffix))
                    {
                        rt_bytes_t data = assembly->get_resource_bytes(index);
                        *out_name = name;
                        *bytes = data.bytes;
                        *length = data.length;
                        return true;
                    }

                    if (name.find(".native.") != std::string::npos && __ends_with(name, "." + file))
                        *has_other_platforms = true;
                }

                return false;
            }

            std::lock_guard<std::mutex> lock(__program_resources_mutex);
            for (auto & item : __program_resources)
            {
                if (__ends_with(item.first, suffix))
                {
                    *out_name = item.first;
                    *bytes = (const byte_t *)item.second.first;
                    *length = item.second.second;
                    return true;
                }

                if (item.first.find(".native.") != std::string::npos && __ends_with(item.first, "." + file))
                    *has_other_platforms = true;
            }

            return false;
        }

        // The directory that has the native parts that were written from the resources: <cache>/native.
        std::filesystem::path __native_cache_directory()
        {
            namespace fs = std::filesystem;

            if (const char * env = std::getenv("APRIL_CACHE"))
            {
                if (*env != 0)
                    return fs::path(env) / "native";
            }

            fs::path user = os::user_cache_directory();
            if (!user.empty())
                return user / "native";

            std::error_code ec;
            return fs::temp_directory_path(ec) / "april-cache" / "native";
        }

        // A hash of the bytes (two 64 bit FNV-1a, with the size): the name of the directory, so another content is another path.
        std::string __hash_of(const byte_t * bytes, size_t length)
        {
            uint64_t h1 = 1469598103934665603ull, h2 = 0x9E3779B97F4A7C15ull;
            for (size_t k = 0; k < length; k++)
            {
                h1 = (h1 ^ bytes[k]) * 1099511628211ull;
                h2 = (h2 ^ (uint64_t)(bytes[k] + 31 * (k & 0xFF))) * 0x100000001B3ull;
                h2 ^= h2 >> 29;
            }

            char text[64];
            std::snprintf(text, sizeof(text), "%016llx%016llx%llx", (unsigned long long)h1, (unsigned long long)h2, (unsigned long long)length);
            return text;
        }

        // Loads the library that the assembly carries (null when it has none for this platform); `note` says why not.
        void * __load_embedded(rt_assembly_t * assembly, const std::string & name, std::string * note)
        {
            namespace fs = std::filesystem;

            if (name.empty() || name.find('/') != std::string::npos || name.find('\\') != std::string::npos)
                return nullptr;

            std::string file = os::shared_library_file_name(name);
            std::string resource;
            const byte_t * bytes = nullptr;
            size_t length = 0;
            bool others = false;

            if (!__find_native_part(assembly, file, &resource, &bytes, &length, &others))
            {
                if (others)
                    *note = "the assembly has no native part for " + os::runtime_id();
                return nullptr;
            }

            std::string key = "res:" + resource + "|" + __hash_of(bytes, length);

            std::lock_guard<std::mutex> lock(__libraries_mutex);

            auto it = __libraries.find(key);
            if (it != __libraries.end())
                return it->second;

            std::error_code ec;
            fs::path directory = __native_cache_directory() / __hash_of(bytes, length);
            fs::path path = directory / file;

            if (!fs::exists(path, ec) || fs::file_size(path, ec) != length)
            {
                fs::create_directories(directory, ec);

                // A temporary file first, then the rename: two programs that start at the same time do not see a part of the file.
                fs::path temporary = directory / (file + ".tmp" + std::to_string((unsigned long long)(uintptr_t)&ec) + std::to_string(std::rand()));
                {
                    std::ofstream out(temporary, std::ios::binary);
                    if (!out)
                    {
                        *note = "cannot write '" + temporary.string() + "'";
                        return nullptr;
                    }

                    out.write((const char *)bytes, (std::streamsize)length);
                }

                fs::rename(temporary, path, ec);
                if (ec)
                {
                    // Another program wrote it first, and it is loaded (Windows cannot replace it): the file that is there is the same.
                    fs::remove(temporary, ec);
                    if (!fs::exists(path, ec) || fs::file_size(path, ec) != length)
                    {
                        *note = "cannot write '" + path.string() + "'";
                        return nullptr;
                    }
                }
            }

            std::string error;
            void * handle = os::library_open(path.string(), &error);
            if (handle == nullptr)
            {
                *note = "cannot load '" + path.string() + "': " + error;
                return nullptr;
            }

            __libraries[key] = handle;
            return handle;
        }

        // Loads a library of the names that are written, separated by | (the first that can be loaded is the one); null when none can.
        void * __load_library_of(rt_assembly_t * assembly, const std::string & name, std::string * note);

        // Loads a library (the handle is kept: it is never unloaded); null when it cannot be found.
        void * __load_library(const std::string & name)
        {
            std::lock_guard<std::mutex> lock(__libraries_mutex);

            auto it = __libraries.find(name);
            if (it != __libraries.end())
                return it->second;

            void * handle = nullptr;
            // The directories of the user first, then the search of the system (os::library_find).
            handle = os::library_find(name, __search_dirs());

            // A library that was not found is searched again next time (it can be put in the path later).
            if (handle != nullptr)
                __libraries[name] = handle;

            return handle;
        }

        void * __load_library_of(rt_assembly_t * assembly, const std::string & names, std::string * note)
        {
            std::istringstream stream{ names };
            std::string part;

            // The native part of the assembly first: a library of the same name that is in the path is not the one that the assembly was made with.
            while (std::getline(stream, part, '|'))
            {
                if (!part.empty())
                {
                    if (void * handle = __load_embedded(assembly, part, note))
                        return handle;
                }
            }

            std::istringstream again{ names };
            while (std::getline(again, part, '|'))
            {
                if (!part.empty())
                {
                    if (void * handle = __load_library(part))
                        return handle;
                }
            }

            return nullptr;
        }

        ////////// ////////// ////////// ////////// //////////
        // The types.

        ffi_type * __ffi_type_of(kind_t kind)
        {
            switch (kind)
            {
                case kind_t::void_:         return &ffi_type_void;
                case kind_t::int8:          return &ffi_type_sint8;
                case kind_t::uint8:         return &ffi_type_uint8;
                case kind_t::boolean:       return &ffi_type_uint8;
                case kind_t::int16:         return &ffi_type_sint16;
                case kind_t::uint16:        return &ffi_type_uint16;
                case kind_t::character:     return &ffi_type_uint16;
                case kind_t::int32:         return &ffi_type_sint32;
                case kind_t::uint32:        return &ffi_type_uint32;
                case kind_t::int64:         return &ffi_type_sint64;
                case kind_t::uint64:        return &ffi_type_uint64;
                case kind_t::float_:        return &ffi_type_float;
                case kind_t::double_:       return &ffi_type_double;
                default:                    return &ffi_type_pointer;
            }
        }

        kind_t __kind_of(analyzer_env_t & env, rt_type_t * type)
        {
            if (type == nullptr)
                return kind_t::unsupported;

            // An array of strings: char ** (the strings are copied, the array has a null pointer after the last one).
            if (type->get_kind() == rt_type_kind_t::array)
            {
                rt_array_type_t * array = static_cast<rt_array_type_t *>(type);
                return array->dimension == 1 && array->element_type != nullptr && array->element_type->get_vtype(env) == vtype_t::string_?
                            kind_t::string_array : kind_t::unsupported;
            }

            switch (type->get_vtype(env))
            {
                case vtype_t::void_:    return kind_t::void_;
                case vtype_t::int8_:    return kind_t::int8;
                case vtype_t::uint8_:   return kind_t::uint8;
                case vtype_t::int16_:   return kind_t::int16;
                case vtype_t::uint16_:  return kind_t::uint16;
                case vtype_t::int32_:   return kind_t::int32;
                case vtype_t::uint32_:  return kind_t::uint32;
                case vtype_t::int64_:   return kind_t::int64;
                case vtype_t::uint64_:  return kind_t::uint64;
                case vtype_t::float_:   return kind_t::float_;
                case vtype_t::double_:  return kind_t::double_;
                case vtype_t::bool_:    return kind_t::boolean;
                case vtype_t::char_:    return kind_t::character;
                case vtype_t::ptr_:     return kind_t::pointer;

                // The integers of the width of the machine (NInt, NUInt): the integer of the pointer of the machine that runs the program.
                case vtype_t::arch_int_:    return sizeof(void *) == 8? kind_t::int64 : kind_t::int32;
                case vtype_t::arch_uint_:   return sizeof(void *) == 8? kind_t::uint64 : kind_t::uint32;
                case vtype_t::string_:  return kind_t::string;
                default:                return kind_t::unsupported;
            }
        }

        ////////// ////////// ////////// ////////// //////////
        // Strings.

        // The text of a string of the runtime, as UTF-8 with the 0 at the end.
        std::string __to_utf8(const rt_char_t * chars)
        {
            std::string text;
            int32_t length = rt_string_length(chars);

            for (int32_t k = 0; k < length; k++)
            {
                uint32_t c = chars[k];

                // A pair of surrogates is one character; one that is alone is the replacement character.
                if (c >= 0xD800 && c <= 0xDBFF && k + 1 < length && chars[k + 1] >= 0xDC00 && chars[k + 1] <= 0xDFFF)
                {
                    c = 0x10000 + ((c - 0xD800) << 10) + (chars[k + 1] - 0xDC00);
                    k++;
                }
                else if (c >= 0xD800 && c <= 0xDFFF)
                {
                    c = 0xFFFD;
                }

                if (c < 0x80)
                {
                    text += (char)c;
                }
                else if (c < 0x800)
                {
                    text += (char)(0xC0 | (c >> 6));
                    text += (char)(0x80 | (c & 0x3F));
                }
                else if (c < 0x10000)
                {
                    text += (char)(0xE0 | (c >> 12));
                    text += (char)(0x80 | ((c >> 6) & 0x3F));
                    text += (char)(0x80 | (c & 0x3F));
                }
                else
                {
                    text += (char)(0xF0 | (c >> 18));
                    text += (char)(0x80 | ((c >> 12) & 0x3F));
                    text += (char)(0x80 | ((c >> 6) & 0x3F));
                    text += (char)(0x80 | (c & 0x3F));
                }
            }

            return text;
        }

        // The characters of UTF-8 (to the 0), as the characters of the runtime.
        std::wstring __from_utf8(const char * text)
        {
            std::basic_string<rt_char_t> result;

            for (const unsigned char * p = (const unsigned char *)text; *p != 0; )
            {
                uint32_t c = *p;
                int extra = c < 0x80? 0 : (c >> 5) == 0x6? 1 : (c >> 4) == 0xE? 2 : (c >> 3) == 0x1E? 3 : -1;

                if (extra < 0)
                {
                    result += (rt_char_t)0xFFFD;
                    p++;
                    continue;
                }

                if (extra > 0)
                    c &= (0x3F >> extra);

                int k = 1;
                for (; k <= extra && (p[k] & 0xC0) == 0x80; k++)
                    c = (c << 6) | (p[k] & 0x3F);

                if (k <= extra)         // A sequence that is not complete.
                {
                    result += (rt_char_t)0xFFFD;
                    p += k;
                    continue;
                }

                p += extra + 1;

                if (c >= 0x10000)
                {
                    c -= 0x10000;
                    result += (rt_char_t)(0xD800 + (c >> 10));
                    result += (rt_char_t)(0xDC00 + (c & 0x3FF));
                }
                else
                {
                    result += (rt_char_t)c;
                }
            }

            return std::wstring(result.begin(), result.end());
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // The target of a call.

    struct native_call_target_t
    {
        std::string             library;
        std::string             entry;
        bool                    utf16 = false;

        std::vector<kind_t>     args;
        kind_t                  ret = kind_t::void_;

        // The error of the declaration (the call raises it): 0 none, native_call_unsupported.
        int                     error = 0;
        std::string             message;
        rt_assembly_t *         assembly = nullptr;     // The assembly that declares the method: its resources have the native part of the library.
        std::string             note;                   // Why the native part could not be loaded.

        std::vector<ffi_type *> ffi_args;
        ffi_cif                 cif;
        bool                    prepared = false;

        void *                  function = nullptr;
        std::mutex              mutex;
    };

    // Reads the attribute of the method: the library, the entry point and the encoding; false when the method has not [DllImport].
    static bool __read_dllimport(assembly_analyzer_t & analyzer, rt_method_t * method, native_call_target_t * target, bool * has_entry)
    {
        rt_assembly_t * assembly = method->get_assembly();
        *has_entry = false;
        for (ref_t ref : (*method)->attributes)
        {
            rt_attribute_t * attribute = assembly->get_attribute(ref);
            rt_method_base_t * constructor = analyzer.get_method((*attribute)->constructor);
            if (constructor == nullptr)
                continue;

            rt_type_t * host = constructor->get_host_type();
            if (host == nullptr || string_t(host->get_name(analyzer.env)) != _T("DllImportAttribute"))
                continue;

            int position = 0;
            for (ref_t arg_ref : (*attribute)->arguments)
            {
                rt_attribute_argument_t * argument = assembly->get_attribute_argument(arg_ref);
                cvalue_t value = assembly->get_constant((*argument)->value);

                if ((*argument)->name_type == argument_name_type_t::field)
                {
                    std::string field_name = __to_utf8(analyzer.to_cstr((*argument)->name));

                    if (field_name == "EntryPoint" && value.value_type == cvalue_type_t::string)
                    {
                        target->entry = __to_utf8(value.rt_string());
                        *has_entry = true;
                    }
                    else if (field_name == "CharSet" && value.value_type == cvalue_type_t::number)
                    {
                        target->utf16 = value.change_type(vtype_t::int32_).number.get_value<int32_t>() == 1;
                    }
                }
                else if (position++ == 0 && value.value_type == cvalue_type_t::string)
                {
                    target->library = __to_utf8(value.rt_string());
                }
            }

            return true;
        }

        return false;
    }

    static bool __native_arrays = false;

    // The arrays of the native programs have another layout than the ones of the interpreter (native_abi.h).
    void set_native_array_layout(bool native)
    {
        __native_arrays = native;
    }

    // The letters of the types in a signature: "isd>d" is a function that takes an Int32, a String and a Double, and returns a Double.
    static char __letter_of(kind_t kind)
    {
        switch (kind)
        {
            case kind_t::void_:     return 'v';
            case kind_t::int8:      return 'b';
            case kind_t::uint8:     return 'B';
            case kind_t::int16:     return 'h';
            case kind_t::uint16:    return 'H';
            case kind_t::int32:     return 'i';
            case kind_t::uint32:    return 'I';
            case kind_t::int64:     return 'l';
            case kind_t::uint64:    return 'L';
            case kind_t::float_:    return 'f';
            case kind_t::double_:   return 'd';
            case kind_t::boolean:   return 'z';
            case kind_t::character: return 'c';
            case kind_t::pointer:   return 'p';
            case kind_t::string:    return 's';
            case kind_t::string_array: return 'S';
            default:                return '?';
        }
    }

    static kind_t __kind_of_letter(char letter)
    {
        static const char letters[] = "vbBhHiIlLfdzcpsS";
        const char * found = std::strchr(letters, letter);

        return letter == 0 || found == nullptr? kind_t::unsupported : (kind_t)(found - letters);
    }

    // Whether the type is a struct that has [StructLayout] (Sequential or Explicit): it can be given to C by its address.
    static bool __is_layout_struct(analyzer_env_t & env, rt_type_t * type)
    {
        if (type == nullptr || type->get_kind() != rt_type_kind_t::general)
            return false;

        rt_general_type_t * general = static_cast<rt_general_type_t *>(type);
        if (general->get_ttype(env) != ttype_t::struct_ || general->get_vtype(env) != vtype_t::mobject_)
            return false;

        return rt::rt_struct_layout_align(env, general) != 0;
    }

    // Describes a method that has [DllImport] (the generators of the native programs write it in the program); false when it has not.
    bool describe_native_call(analyzer_env_t & env, rt_method_t * method, native_call_description_t * out)
    {
        assembly_analyzer_t analyzer(env, method->get_assembly());
        native_call_target_t attributes;

        bool has_entry;
        if (!__read_dllimport(analyzer, method, &attributes, &has_entry))
            return false;

        out->library = attributes.library;
        out->entry = has_entry? attributes.entry : string_convert<char_t, char>((string_t)method->get_name());
        out->utf16 = attributes.utf16;
        out->signature.clear();

        method->get_assembly()->each_params((*method)->params, [&](int, auto & param) {
            rt_type_t * type = analyzer.get_type(param.type);
            kind_t kind = __kind_of(env, type);

            // A ref or out param is the address of a variable: it is passed as a pointer (a number, a Boolean, a Char, a Ptr, or a struct that
            // has [StructLayout]: its memory is the one of a struct of C).
            if (param.param_type == param_type_t::ref || param.param_type == param_type_t::out)
            {
                bool value = kind != kind_t::unsupported && kind != kind_t::void_ && kind != kind_t::string && kind != kind_t::string_array;
                if (!value && __is_layout_struct(env, type))
                    value = true;

                kind = value? kind_t::pointer : kind_t::unsupported;
            }
            else if (kind == kind_t::void_ || param.param_type != param_type_t::__default__)
            {
                kind = kind_t::unsupported;
            }

            out->signature += __letter_of(kind);
            return true;
        });

        out->signature += '>';
        out->signature += __letter_of(__kind_of(env, method->get_return_type(env)));

        return true;
    }

    // Makes the target of a function.
    native_call_target_t * make_native_call_from(const std::string & library, const std::string & entry, bool utf16, const std::string & signature)
    {
        std::unique_ptr<native_call_target_t> target(new native_call_target_t());
        target->library = library;
        target->entry = entry;
        target->utf16 = utf16;

        auto arrow = signature.find('>');
        for (size_t k = 0; k < arrow && k < signature.size(); k++)
        {
            kind_t kind = __kind_of_letter(signature[k]);
            if (kind == kind_t::unsupported || kind == kind_t::void_)
            {
                target->error = native_call_unsupported;
                target->message = "the type of a parameter of '" + entry + "' cannot be passed to a function of C";
                kind = kind_t::pointer;
            }

            target->args.push_back(kind);
        }

        target->ret = arrow == std::string::npos || arrow + 1 >= signature.size()? kind_t::void_ : __kind_of_letter(signature[arrow + 1]);
        if (target->ret == kind_t::unsupported)
        {
            target->error = native_call_unsupported;
            target->message = "the result of '" + entry + "' cannot be returned by a function of C";
            target->ret = kind_t::pointer;
        }

        for (kind_t kind : target->args)
            target->ffi_args.push_back(__ffi_type_of(kind));

        return target.release();
    }

    // Makes the target of a method that has [DllImport]; null when it has not.
    native_call_target_t * make_native_call(analyzer_env_t & env, rt_method_t * method)
    {
        native_call_description_t description;
        if (!describe_native_call(env, method, &description))
            return nullptr;

        native_call_target_t * target = make_native_call_from(description.library, description.entry, description.utf16, description.signature);
        target->assembly = method->get_assembly();
        return target;
    }

    // Registers a resource of a native program (it has no assemblies): the native part of a library can be one.
    void register_program_resource(const std::string & name, const void * data, size_t size)
    {
        std::lock_guard<std::mutex> lock(__program_resources_mutex);
        __program_resources[name] = std::make_pair(data, size);
    }

    // Calls the function: the arguments are the units (one for each), the result is written in the first unit.
    int native_call(native_call_target_t * target, rt_stack_unit_t * units, bool release_lock)
    {
        if (target->error != 0)
            return target->error;

        {
            std::lock_guard<std::mutex> lock(target->mutex);

            if (target->function == nullptr)
            {
                void * library = __load_library_of(target->assembly, target->library, &target->note);
                if (library == nullptr)
                    return native_call_dll_not_found;

                target->function = os::library_symbol(library, target->entry);
                if (target->function == nullptr)
                    return native_call_entry_not_found;
            }

            if (!target->prepared)
            {
                if (ffi_prep_cif(&target->cif, FFI_DEFAULT_ABI, (unsigned)target->args.size(), __ffi_type_of(target->ret),
                                 target->ffi_args.data()) != FFI_OK)
                    return native_call_unsupported;

                target->prepared = true;
            }
        }

        size_t count = target->args.size();
        std::vector<void *> values(count);
        std::vector<std::string> utf8_texts;
        std::vector<std::vector<rt_char_t>> utf16_texts;
        std::vector<void *> pointers(count, nullptr);

        // The strings of the arrays (an array: the texts, and the addresses that are given to the function).
        std::deque<std::pair<std::vector<std::string>, std::vector<std::vector<rt_char_t>>>> array_texts;
        std::deque<std::vector<void *>> array_addresses;

        // The texts live while the call lasts: they are copies (the string of the heap is not given to the function).
        utf8_texts.reserve(count);
        utf16_texts.reserve(count);

        for (size_t k = 0; k < count; k++)
        {
            if (target->args[k] == kind_t::string)
            {
                void * object = *(void **)&units[k];
                const rt_char_t * chars = rt_string_chars_of(object);

                if (chars == nullptr)
                {
                    pointers[k] = nullptr;
                }
                else if (target->utf16)
                {
                    int32_t length = rt_string_length(chars);
                    utf16_texts.emplace_back(chars, chars + length);
                    utf16_texts.back().push_back(0);
                    pointers[k] = utf16_texts.back().data();
                }
                else
                {
                    utf8_texts.push_back(__to_utf8(chars));
                    pointers[k] = (void *)utf8_texts.back().c_str();
                }

                values[k] = &pointers[k];
            }
            else if (target->args[k] == kind_t::string_array)
            {
                void * array = *(void **)&units[k];

                if (array == nullptr)
                {
                    pointers[k] = nullptr;
                }
                else
                {
                    // The length is before the elements: the layout of the arrays of the interpreter, or the one of the native programs.
                    int32_t length = __native_arrays? *(int32_t *)((char *)array - 16) : (int32_t)mm::get_array_length(array);
                    void ** items = (void **)array;

                    array_texts.emplace_back();
                    std::vector<std::string> & texts = array_texts.back().first;
                    std::vector<std::vector<rt_char_t>> & wide_texts = array_texts.back().second;
                    std::vector<void *> & addresses = array_addresses.emplace_back();

                    texts.reserve((size_t)length);
                    wide_texts.reserve((size_t)length);

                    for (int32_t i = 0; i < length; i++)
                    {
                        const rt_char_t * chars = rt_string_chars_of(items[i]);

                        if (chars == nullptr)
                        {
                            addresses.push_back(nullptr);
                        }
                        else if (target->utf16)
                        {
                            wide_texts.emplace_back(chars, chars + rt_string_length(chars));
                            wide_texts.back().push_back(0);
                            addresses.push_back(wide_texts.back().data());
                        }
                        else
                        {
                            texts.push_back(__to_utf8(chars));
                            addresses.push_back((void *)texts.back().c_str());
                        }
                    }

                    addresses.push_back(nullptr);
                    pointers[k] = addresses.data();
                }

                values[k] = &pointers[k];
            }
            else
            {
                values[k] = &units[k];
            }
        }

        ffi_arg result = 0;
        double wide = 0;
        void * result_pointer = target->ret == kind_t::double_? (void *)&wide : (void *)&result;

        // The function can wait (a window that waits for an event, a file, a socket): the interpreter gives the lock of the runtime back while it runs, so
        // the other threads of the program go on. The JIT and the native programs call without the lock.
        if (release_lock)
            thread_manager_t::instance().blocking([&] { ffi_call(&target->cif, FFI_FN(target->function), result_pointer, values.data()); });
        else
            ffi_call(&target->cif, FFI_FN(target->function), result_pointer, values.data());

        switch (target->ret)
        {
            case kind_t::void_:
                break;

            case kind_t::double_:
                *(double *)&units[0] = wide;
                break;

            case kind_t::float_:
                *(float *)&units[0] = *(float *)&result;
                break;

            case kind_t::string: {
                const char * text = (const char *)(uintptr_t)result;
                if (text == nullptr)
                {
                    *(void **)&units[0] = nullptr;
                }
                else if (target->utf16)
                {
                    // CharSet.Utf16: the function gives a string of 16 bit characters (to the 0), as the W functions of Windows do.
                    std::wstring wide;
                    for (const uint16_t * p = (const uint16_t *)text; *p != 0; p++)
                        wide += (wchar_t)*p;

                    *(void **)&units[0] = rt_string_object_of(new_rt_string(wide));
                }
                else
                {
                    *(void **)&units[0] = rt_string_object_of(new_rt_string(__from_utf8(text)));
                }
            }   break;

            case kind_t::pointer:
            case kind_t::int64:
            case kind_t::uint64:
                *(uint64_t *)&units[0] = (uint64_t)result;
                break;

            default:
                // The number is in the low bytes of the unit, as the commands of the interpreter read it.
                *(uint64_t *)&units[0] = (uint64_t)result;
                break;
        }

        return 0;
    }

    ////////// ////////// ////////// ////////// //////////
    // Callbacks.

    namespace
    {
        callback_dispatcher_t __dispatcher = nullptr;
        void *                __dispatcher_context = nullptr;
        thread_local void *   __current_context = nullptr;

        struct __callback_t
        {
            ffi_cif                 cif;
            ffi_closure *           closure = nullptr;
            void *                  code = nullptr;
            int32_t                 id = 0;
            void *                  context = nullptr;
            callback_dispatcher_t   dispatcher = nullptr;   // the engine that made it: its id is only known by it (the ids of two engines in a process are the same numbers)
            kind_t                  ret = kind_t::void_;
            std::vector<kind_t>     kinds;
            std::vector<ffi_type *> types;
        };

        std::mutex                  __callback_mutex;
        std::map<void *, __callback_t *> __callbacks;

        void __callback_entry(ffi_cif *, void * result, void ** args, void * user)
        {
            __callback_t * callback = (__callback_t *)user;

            std::vector<uint64_t> slots(callback->kinds.size() + 1, 0);
            for (size_t k = 0; k < callback->kinds.size(); k++)
                std::memcpy(&slots[k + 1], args[k], __ffi_type_of(callback->kinds[k])->size);

            // (the engine that made the callback runs it: a program that is native has the interpreter of a language in its process, for the compiler of an editor,
            // and its dispatcher is the current one then)
            callback_dispatcher_t dispatcher = callback->dispatcher != nullptr? callback->dispatcher : __dispatcher;
            if (dispatcher != nullptr)
            {
                thread_manager_t & threads = thread_manager_t::instance();
                bool entered = threads.callback_enter();

                void * saved = __current_context;
                __current_context = callback->dispatcher != nullptr? callback->context : nullptr;
                dispatcher(callback->id, slots.data());
                __current_context = saved;

                threads.callback_leave(entered);
            }

            uint64_t value = slots[0];
            switch (callback->ret)
            {
                case kind_t::void_:
                    break;

                case kind_t::int8:      *(ffi_sarg *)result = (int8_t)value;    break;
                case kind_t::int16:     *(ffi_sarg *)result = (int16_t)value;   break;
                case kind_t::int32:     *(ffi_sarg *)result = (int32_t)value;   break;
                case kind_t::uint8:
                case kind_t::boolean:   *(ffi_arg *)result = (uint8_t)value;    break;
                case kind_t::uint16:
                case kind_t::character: *(ffi_arg *)result = (uint16_t)value;   break;
                case kind_t::uint32:    *(ffi_arg *)result = (uint32_t)value;   break;
                case kind_t::float_:    std::memcpy(result, &value, 4);         break;
                default:                std::memcpy(result, &value, 8);         break;
            }
        }
    }

    void set_callback_dispatcher(callback_dispatcher_t dispatcher, void * context)
    {
        __dispatcher = dispatcher;
        __dispatcher_context = context;
    }

    void * callback_context()
    {
        return __current_context;
    }

    void * callback_create(int32_t id, const std::string & signature)
    {
        size_t arrow = signature.find('>');
        if (arrow == std::string::npos || arrow + 2 != signature.size())
            return nullptr;

        std::unique_ptr<__callback_t> callback(new __callback_t());
        callback->id = id;
        callback->dispatcher = __dispatcher;
        callback->context = __dispatcher_context;
        callback->ret = __kind_of_letter(signature[arrow + 1]);
        if (callback->ret == kind_t::unsupported || callback->ret == kind_t::string || callback->ret == kind_t::string_array)
            return nullptr;

        for (size_t k = 0; k < arrow; k++)
        {
            kind_t kind = __kind_of_letter(signature[k]);
            if (kind == kind_t::unsupported || kind == kind_t::void_ || kind == kind_t::string || kind == kind_t::string_array)
                return nullptr;

            callback->kinds.push_back(kind);
            callback->types.push_back(__ffi_type_of(kind));
        }

        callback->closure = (ffi_closure *)ffi_closure_alloc(sizeof(ffi_closure), &callback->code);
        if (callback->closure == nullptr)
            return nullptr;

        if (ffi_prep_cif(&callback->cif, FFI_DEFAULT_ABI, (unsigned)callback->types.size(), __ffi_type_of(callback->ret),
                         callback->types.data()) != FFI_OK
            || ffi_prep_closure_loc(callback->closure, &callback->cif, __callback_entry, callback.get(), callback->code) != FFI_OK)
        {
            ffi_closure_free(callback->closure);
            return nullptr;
        }

        void * code = callback->code;
        std::lock_guard<std::mutex> lock(__callback_mutex);
        __callbacks[code] = callback.release();

        return code;
    }

    void callback_free(void * code)
    {
        __callback_t * callback = nullptr;

        {
            std::lock_guard<std::mutex> lock(__callback_mutex);
            auto it = __callbacks.find(code);
            if (it == __callbacks.end())
                return;

            callback = it->second;
            __callbacks.erase(it);
        }

        ffi_closure_free(callback->closure);
        delete callback;
    }

    // Callback_Create(id, signature): the function pointer of a callback.
    void callback_create(rtlib_context_t & ctx)
    {
        struct args_t { rint32_t id; rstring_t signature; };
        args_t * args = ctx.args<args_t>();

        const rt_char_t * text = *args->signature;
        std::string signature;
        for (size_t k = 0; text != nullptr && k < rt_string_length(text); k++)
            signature += (char)text[k];

        ctx.return_<void *>(callback_create(*args->id, signature));
    }

    // Callback_Free(ptr): the function pointer is not valid any more.
    void callback_free(rtlib_context_t & ctx)
    {
        struct args_t { rptr_t ptr; };

        callback_free(*ctx.args<args_t>()->ptr);
    }

    // The message of an error of the target.
    std::string native_call_message(native_call_target_t * target, int error)
    {
        switch (error)
        {
            case native_call_dll_not_found:     return "cannot load the library '" + target->library + "'" + (target->note.empty()? std::string() : " (" + target->note + ")");
            case native_call_entry_not_found:   return "the function '" + target->entry + "' is not in the library '" + target->library + "'";
            default:                            return target->message;
        }
    }

    // The count of the units of the arguments.
    int native_call_arg_count(native_call_target_t * target)
    {
        return (int)target->args.size();
    }

    // Whether the function returns a value (it takes a unit).
    bool native_call_has_result(native_call_target_t * target)
    {
        return target->ret != kind_t::void_;
    }

}   // namespace X_ROOT_NS::modules::rtlib
