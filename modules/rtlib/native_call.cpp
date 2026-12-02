#include <rtlib.h>
#include <ffi.h>
#include <mm.h>
#include <map>
#include <mutex>
#include <memory>
#include <sstream>
#include <deque>
#include <cstring>

#ifdef _WIN32
    #include <windows.h>
#else
    #include <dlfcn.h>
#endif

// Calls of the functions of the dynamic libraries of C (System.Runtime.InteropServices.DllImportAttribute): the arguments of the call are in the
// stack units, as they are for the functions of the library of the runtime; the marshaling of the types is made here, for the interpreter, the JIT
// and the native programs (they give the units).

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

        void * __open_library(const std::string & path)
        {
            #ifdef _WIN32
                // The default directories (the one of the program, the system, the ones that were added) and the full paths: not the current directory
                // and the PATH (a library of the current directory is not loaded by mistake).
                bool full_path = path.find_first_of("/\\") != std::string::npos || path.find(':') != std::string::npos;
                return (void *)LoadLibraryExA(path.c_str(), nullptr,
                                              full_path? (LOAD_LIBRARY_SEARCH_DEFAULT_DIRS | LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR) : LOAD_LIBRARY_SEARCH_DEFAULT_DIRS);
            #else
                return dlopen(path.c_str(), RTLD_NOW | RTLD_LOCAL);
            #endif
        }

        void * __find_symbol(void * library, const std::string & name)
        {
            #ifdef _WIN32
                return (void *)GetProcAddress((HMODULE)library, name.c_str());
            #else
                return dlsym(library, name.c_str());
            #endif
        }

        // The directories where the libraries are searched, before the ones of the system: APRIL_LIB_PATH.
        std::vector<std::string> __search_dirs()
        {
            std::vector<std::string> dirs;

            if (const char * env = std::getenv("APRIL_LIB_PATH"))
            {
                #ifdef _WIN32
                    const char separator = ';';
                #else
                    const char separator = ':';
                #endif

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

        // The names that a library can have: the one that is written, with the extension of the system, with the prefix "lib".
        std::vector<std::string> __library_names(const std::string & name)
        {
            #if defined(_WIN32)
                const char * extension = ".dll";
            #elif defined(__APPLE__)
                const char * extension = ".dylib";
            #else
                const char * extension = ".so";
            #endif

            std::vector<std::string> names { name };

            size_t slash = name.find_last_of("/\\");
            std::string file = slash == std::string::npos? name : name.substr(slash + 1);
            bool has_extension = file.find('.') != std::string::npos;

            if (!has_extension)
            {
                names.push_back(name + extension);

                #ifndef _WIN32
                    if (file.compare(0, 3, "lib") != 0)
                    {
                        std::string prefixed = (slash == std::string::npos? std::string() : name.substr(0, slash + 1)) + "lib" + file;
                        names.push_back(prefixed + extension);
                    }
                #endif
            }

            return names;
        }

        // Loads a library of the names that are written, separated by | (the first that can be loaded is the one); null when none can.
        void * __load_library_of(const std::string & name);

        // Loads a library (the handle is kept: it is never unloaded); null when it cannot be found.
        void * __load_library(const std::string & name)
        {
            std::lock_guard<std::mutex> lock(__libraries_mutex);

            auto it = __libraries.find(name);
            if (it != __libraries.end())
                return it->second;

            void * handle = nullptr;
            std::vector<std::string> names = __library_names(name);

            #ifdef _WIN32
                // The file is looked for here, and only a file that is there is loaded (the loader of the system does not search the
                // current directory, and does not stop on a name that is not there): APRIL_LIB_PATH, the directory of the program, the
                // one of the system, the PATH.
                std::vector<std::string> dirs = __search_dirs();

                char buffer[MAX_PATH * 2];
                DWORD length = GetModuleFileNameA(nullptr, buffer, (DWORD)sizeof(buffer));
                if (length > 0 && length < sizeof(buffer))
                {
                    std::string program(buffer, length);
                    size_t slash = program.find_last_of("\\/");
                    if (slash != std::string::npos)
                        dirs.push_back(program.substr(0, slash));
                }

                length = GetSystemDirectoryA(buffer, (UINT)sizeof(buffer));
                if (length > 0 && length < sizeof(buffer))
                    dirs.push_back(std::string(buffer, length));

                if (const char * path_env = std::getenv("PATH"))
                {
                    std::istringstream stream{ std::string(path_env) };
                    std::string part;

                    while (std::getline(stream, part, ';'))
                    {
                        if (!part.empty())
                            dirs.push_back(part);
                    }
                }

                auto exists = [](const std::string & file) {
                    DWORD attributes = GetFileAttributesA(file.c_str());
                    return attributes != INVALID_FILE_ATTRIBUTES && (attributes & FILE_ATTRIBUTE_DIRECTORY) == 0;
                };

                for (const std::string & n : names)
                {
                    bool has_directory = n.find_first_of("/\\") != std::string::npos || n.find(':') != std::string::npos;

                    if (has_directory)
                    {
                        if (exists(n))
                            handle = (void *)LoadLibraryExA(n.c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH);
                    }
                    else
                    {
                        for (const std::string & dir : dirs)
                        {
                            std::string file = dir + "\\" + n;
                            if (exists(file) && (handle = (void *)LoadLibraryExA(file.c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH)) != nullptr)
                                break;
                        }
                    }

                    if (handle != nullptr)
                        break;
                }
            #else
                for (const std::string & dir : __search_dirs())
                {
                    for (const std::string & n : names)
                    {
                        if ((handle = __open_library(dir + "/" + n)) != nullptr)
                            break;
                    }

                    if (handle != nullptr)
                        break;
                }

                for (size_t k = 0; handle == nullptr && k < names.size(); k++)
                    handle = __open_library(names[k]);
            #endif

            // A library that was not found is searched again next time (it can be put in the path later).
            if (handle != nullptr)
                __libraries[name] = handle;

            return handle;
        }

        void * __load_library_of(const std::string & names)
        {
            std::istringstream stream{ names };
            std::string part;

            while (std::getline(stream, part, '|'))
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

            // A ref or out param is the address of a variable: it is passed as a pointer (a number, a Boolean, a Char, a Ptr).
            if (param.param_type == param_type_t::ref || param.param_type == param_type_t::out)
            {
                bool value = kind != kind_t::unsupported && kind != kind_t::void_ && kind != kind_t::string && kind != kind_t::string_array;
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

        size_t arrow = signature.find('>');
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

        return make_native_call_from(description.library, description.entry, description.utf16, description.signature);
    }

    // Calls the function: the arguments are the units (one for each), the result is written in the first unit.
    int native_call(native_call_target_t * target, rt_stack_unit_t * units)
    {
        if (target->error != 0)
            return target->error;

        {
            std::lock_guard<std::mutex> lock(target->mutex);

            if (target->function == nullptr)
            {
                void * library = __load_library_of(target->library);
                if (library == nullptr)
                    return native_call_dll_not_found;

                target->function = __find_symbol(library, target->entry);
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
                *(void **)&units[0] = text == nullptr? nullptr : rt_string_object_of(new_rt_string(__from_utf8(text)));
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

    // The message of an error of the target.
    std::string native_call_message(native_call_target_t * target, int error)
    {
        switch (error)
        {
            case native_call_dll_not_found:     return "cannot load the library '" + target->library + "'";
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
