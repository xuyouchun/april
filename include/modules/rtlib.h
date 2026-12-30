#ifndef __RTLIB_H__
#define __RTLIB_H__

#include <common.h>
#include <algorithm.h>
#include <jc.h>
#include <rt.h>
#include <thread_manager.h>

namespace X_ROOT_NS::modules::rtlib {

    using namespace rt;

    struct rtlib_context_t;

    typedef void (*libfunc_t)(rtlib_context_t & ctx);

    // Gets libfunc of specified name.
    libfunc_t get_libfunc(const string_t & name);

    namespace
    {
        typedef rt_stack_unit_t __unit_t;
    }

    ////////// ////////// ////////// ////////// //////////

    // Runtime argument.
    template<typename t> struct rt_arg_t
    {
        // Constructor.
        rt_arg_t() = default;
        rt_arg_t(t value) : __value(value) { }

        static const int unit_size = _alignf(sizeof(t), sizeof(__unit_t)) / sizeof(__unit_t);

        union
        {
            __unit_t __units[unit_size];
            t        __value;
        };

        // Returns the raw value.
        operator t() { return (t)__value; }
        t operator *() { return (t)__value; }
    };

    //-------- ---------- ---------- ---------- ----------

    // A string: the stack unit holds the object (the pointer to its type), the functions of the library work with the pointer
    // to the first character: it is converted when the argument is read, and when the result is written.
    template<> struct rt_arg_t<const rt_char_t *>
    {
        // Constructor.
        rt_arg_t() = default;
        rt_arg_t(const rt_char_t * chars) : __object(rt_string_object_of(chars)) { }

        static const int unit_size = _alignf(sizeof(void *), sizeof(__unit_t)) / sizeof(__unit_t);

        union
        {
            __unit_t __units[unit_size];
            void   * __object;
        };

        // Returns the pointer to the first character.
        operator const rt_char_t * () { return rt_string_chars_of(__object); }
        const rt_char_t * operator *() { return rt_string_chars_of(__object); }
    };

    //-------- ---------- ---------- ---------- ----------

    // Runtime times.

    typedef rt_arg_t<const rt_char_t *> rstring_t;

    // Creates a string of the runtime from a text.
    const rt_char_t * new_rt_string(const std::wstring & text);

    // Returns the object that is the System.Reflection.Assembly of an assembly (it is made the first time).
    void * reflection_assembly_object(analyzer_env_t & env, rt_assembly_t * assembly);

    // Assemblies that a program loads while it runs (Assembly.Load). The interpreter does it itself. A native program that is run by the JIT of april asks
    // its host: `load` loads the file (UTF-8 path) and gives the handle of the assembly, or says why not; `type_count` and `type_at` list its types.
    struct native_assembly_hooks_t
    {
        bool    (*load)(const char * path, void ** handle, char * error, size_t error_size) = nullptr;
        int     (*type_count)(void * handle) = nullptr;
        void *  (*type_at)(void * handle, int index) = nullptr;
    };

    // Sets the hooks (null: a native program cannot load assemblies).
    void set_native_assembly_hooks(const native_assembly_hooks_t * hooks);

    // A native program tells the runtime the table of each of its assemblies (see april_native_add_assembly of native_abi.h): { the assembly, the count, the types }.
    void native_add_assembly(void * table);

    ////////// ////////// ////////// ////////// //////////
    // The functions of the dynamic libraries of C: System.Runtime.InteropServices.DllImportAttribute (native_call.cpp).

    struct native_call_target_t;

    const int native_call_dll_not_found   = 1;      // The library cannot be loaded.
    const int native_call_entry_not_found = 2;      // The function is not in the library.
    const int native_call_unsupported     = 3;      // A type of the declaration cannot be passed to C.

    // What the generators of the native programs need of a [DllImport]: the library, the function, the encoding, and the types as letters
    // ("isd>d": an Int32, a String and a Double, and a Double as the result; v void, b B Int8 UInt8, h H Int16 UInt16, i I Int32 UInt32,
    // l L Int64 UInt64, f Single, d Double, z Boolean, c Char, p Ptr, s String, ? a type that cannot be passed).
    struct native_call_description_t
    {
        std::string library, entry, signature;
        bool        utf16 = false;
    };

    bool describe_native_call(analyzer_env_t & env, rt_method_t * method, native_call_description_t * out);

    // Makes the target of a function by its description (the native programs have it as text).
    native_call_target_t * make_native_call_from(const std::string & library, const std::string & entry, bool utf16, const std::string & signature);

    // Registers a resource of a native program (it has no assemblies): the native part of a library can be one (see the resources named <Assembly>.native.<platform>.<file>).
    void register_program_resource(const std::string & name, const void * data, size_t size);

    // Makes the target of a method that is `extern` and has [DllImport] (null when it has not); the target lives as long as the program.
    native_call_target_t * make_native_call(analyzer_env_t & env, rt_method_t * method);

    // `release_lock`: the lock of the runtime is given back while the function runs (the interpreter; the others do not hold it).
    // Calls the function. The arguments are the stack units (one each), the result is written in the first unit. Returns 0, or an error.
    int native_call(native_call_target_t * target, rt_stack_unit_t * units, bool release_lock = false);


    // Callbacks: a C function pointer that calls a method of the program. The program registers a delegate (System.Runtime.
    // InteropServices.Callbacks) under an id; the thunk packs the arguments of C into 8 byte slots (slots[0] is the result,
    // slots[1..] the arguments), and asks the dispatcher of the engine to run Callbacks.__Dispatch(id, slots).
    typedef void (*callback_dispatcher_t)(int32_t id, void * slots);

    // The context is given back by callback_context() while a callback that was made after this call runs (an engine tells with it which of its instances made the callback:
    // a process can have more than one, for example the interpreter of the compiler of an editor in a program that is native).
    void set_callback_dispatcher(callback_dispatcher_t dispatcher, void * context = nullptr);
    void * callback_context();

    // Makes the thunk, `signature` is like the one of a call ("ip>i"); returns the code address (null on error).
    void * callback_create(int32_t id, const std::string & signature);
    void callback_free(void * code);

    // The layout of the arrays that native_call reads (the strings of an array): the one of the native programs, or of the interpreter.
    void set_native_array_layout(bool native);

    // The text of an error of native_call.
    std::string native_call_message(native_call_target_t * target, int error);

    // The count of the units of the arguments, and whether there is a result.
    int native_call_arg_count(native_call_target_t * target);
    bool native_call_has_result(native_call_target_t * target);

    // The names and the values of the items of an enum (enum.cpp), by the table of reflection of its type (the
    // interpreter and the native programs have the same tables).
    const rt_char_t * enum_text_of(const rt_reflect_type_t * table, int64_t number);
    bool enum_parse_text(const rt_reflect_type_t * table, const rt_char_t * text, bool ignore_case, int64_t * out);
    typedef rt_arg_t<rt_char_t>         rchar_t;

    typedef rt_arg_t<int8_t>            rint8_t;
    typedef rt_arg_t<uint8_t>           ruint8_t;

    typedef rt_arg_t<int16_t>           rint16_t;
    typedef rt_arg_t<uint16_t>          ruint16_t;

    typedef rt_arg_t<int32_t>           rint32_t;
    typedef rt_arg_t<uint32_t>          ruint32_t;

    typedef rt_arg_t<int64_t>           rint64_t;
    typedef rt_arg_t<uint64_t>          ruint64_t;

    typedef rt_arg_t<float>             rfloat_t;
    typedef rt_arg_t<double>            rdouble_t;

    typedef rt_arg_t<bool>              rbool_t;
    typedef rt_arg_t<void *>            rptr_t;

    typedef rt_arg_t<rt_ref_t>          robject_t;

    ////////// ////////// ////////// ////////// //////////

    // Return codes of runtime lib functions.
    const int rtlib_ret_null_reference = 1;     // A null reference was used.
    const int rtlib_ret_invalid_cast = 2;       // An object is not of the type that is needed.

    // Runtime lib context.
    struct rtlib_context_t
    {
        // Constructor.
        rtlib_context_t(assembly_analyzer_t & analyzer, rt_stack_unit_t * argument) _NE
                : analyzer(analyzer), argument(argument) { }

        assembly_analyzer_t & analyzer;
        rt_stack_unit_t     * argument;
        // The this of the method that calls the function (the struct that a constructor makes).
        void                * caller_this     = nullptr;

        // The heap that the objects are allocated in.
        rt_heap_t           * heap            = nullptr;

        // The environment of the execution (the analyzer is that of the calling assembly).
        analyzer_env_t      * exec_env        = nullptr;
        int                   ret_code        = 0;
        string_t              ret_message;

        // Arguments.
        template<typename t> t * args() _NE
        {
            return (t *)argument;
        }

        // Returns specified value.
        template<typename t> void return_(t value) _NE
        {
            typedef rt_arg_t<t> rt;
            *(rt *)argument = rt(value);
        }
    };

    ////////// ////////// ////////// ////////// //////////

    #define __DefineFunc(name) void name(rtlib_context_t & ctx)

    // System functions.
    __DefineFunc(console_write_string);
    __DefineFunc(console_write_char);
    __DefineFunc(console_write_int8);
    __DefineFunc(console_write_uint8);
    __DefineFunc(console_write_int16);
    __DefineFunc(console_write_uint16);
    __DefineFunc(console_write_int32);
    __DefineFunc(console_write_uint32);
    __DefineFunc(console_write_int64);
    __DefineFunc(console_write_uint64);
    __DefineFunc(console_write_float);
    __DefineFunc(console_write_double);

    __DefineFunc(console_write_string_line);
    __DefineFunc(console_write_char_line);
    __DefineFunc(console_write_int8_line);
    __DefineFunc(console_write_uint8_line);
    __DefineFunc(console_write_int16_line);
    __DefineFunc(console_write_uint16_line);
    __DefineFunc(console_write_int32_line);
    __DefineFunc(console_write_uint32_line);
    __DefineFunc(console_write_int64_line);
    __DefineFunc(console_write_uint64_line);
    __DefineFunc(console_write_float_line);
    __DefineFunc(console_write_double_line);

    // String functions.
    __DefineFunc(string_concat);
    __DefineFunc(string_concat3);
    __DefineFunc(string_concat4);
    __DefineFunc(string_concat5);
    __DefineFunc(string_concat6);
    __DefineFunc(string_concat7);
    __DefineFunc(string_concat8);
    __DefineFunc(string_equals);
    __DefineFunc(string_compare);
    __DefineFunc(string_get_length);
    __DefineFunc(string_substring);
    __DefineFunc(string_get_hash_code);
    __DefineFunc(int64_to_string);
    __DefineFunc(uint64_to_string);
    __DefineFunc(double_to_string);
    __DefineFunc(float_to_string);
    __DefineFunc(char_to_string);
    __DefineFunc(string_get_char);
    __DefineFunc(string_from_chars);
    __DefineFunc(string_copy_to);
    __DefineFunc(string_index_of);
    __DefineFunc(string_last_index_of);
    __DefineFunc(string_index_of_char);
    __DefineFunc(string_last_index_of_char);
    __DefineFunc(string_trim);
    __DefineFunc(string_is_blank);
    __DefineFunc(utf8_get_byte_count);
    __DefineFunc(utf8_get_bytes);
    __DefineFunc(utf8_get_string);
    __DefineFunc(double_to_fixed);
    __DefineFunc(double_to_scientific);
    __DefineFunc(resource_get_size);
    __DefineFunc(resource_read);
    __DefineFunc(resource_get_ptr);
    __DefineFunc(string_to_upper);
    __DefineFunc(string_to_lower);
    __DefineFunc(char_is_letter);
    __DefineFunc(char_is_digit);
    __DefineFunc(char_is_white_space);
    __DefineFunc(char_to_upper);
    __DefineFunc(char_to_lower);
    __DefineFunc(ptr_from_int64);
    __DefineFunc(ptr_to_int64);
    __DefineFunc(memory_alloc);
    __DefineFunc(callback_create);
    __DefineFunc(callback_free);
    __DefineFunc(memory_free);
    __DefineFunc(time_utc_now_ticks);
    __DefineFunc(time_monotonic_ticks);
    __DefineFunc(memory_copy);
    __DefineFunc(memory_fill);
    __DefineFunc(system_random_bytes);
    __DefineFunc(process_start);
    __DefineFunc(process_read);
    __DefineFunc(process_write);
    __DefineFunc(process_close_input);
    __DefineFunc(process_wait);
    __DefineFunc(process_exit_code);
    __DefineFunc(process_kill);
    __DefineFunc(process_id);
    __DefineFunc(process_close);
    __DefineFunc(environment_time_zone);
    __DefineFunc(system_root_certificate);
    __DefineFunc(string_address_of);

    // What the runtime library asks of the garbage collector of the back end (the interpreter, a native program). The
    // functions are called with the lock of the threads.
    struct gc_services_t
    {
        size_t      (* collect)() = nullptr;                    // Returns the bytes that were freed.
        size_t      (* total_memory)() = nullptr;
        size_t      (* collection_count)() = nullptr;
        uint64_t    (* weak_new)(void * object) = nullptr;
        void *      (* weak_get)(uint64_t handle) = nullptr;
        void        (* weak_free)(uint64_t handle) = nullptr;
        void        (* suppress_finalize)(void * object, bool suppress) = nullptr;
    };

    // Sets the services (nullptr: none, the functions do nothing).
    void set_gc_services(const gc_services_t * services);

    // The allocator of the memory of the strings that programs make (e.g. concatenation).
    // Without one, the memory is never freed.
    typedef void * (* string_allocator_t)(uint64_t bytes);
    void set_string_allocator(string_allocator_t allocator);
    bool has_string_allocator();
    void set_thread_string_allocator(string_allocator_t allocator);

    // The resources of a program that has no assemblies (the native ones: the resources are in the program): the
    // function finds the bytes of the resource of a name. Without one, the assemblies that are loaded are searched.
    typedef bool (* resource_finder_t)(const string_t & name, const byte_t ** bytes, uint64_t * length);
    void set_resource_finder(resource_finder_t finder);
    void * allocate_string_memory(size_t bytes);

    // The command line of the program: its name, and its arguments (Environment.GetCommandLineArgs, the arguments of Main).
    void set_program_arguments(const std::vector<std::string> & arguments);

    // The exit code that the program set (Environment.ExitCode, the result of Main); 0 if it did not.
    int program_exit_code();

    // Formats a floating point number like .NET: the shortest text that reads back exactly.
    std::wstring format_floating(double value);
    std::wstring format_floating(float value);

    // Array functions.
    __DefineFunc(array_get_rank);
    __DefineFunc(array_get_length);
    __DefineFunc(array_get_length_of_dimension);

    // Tuple functions.
    __DefineFunc(tuple_set_range);
    __DefineFunc(tuple_create);
    __DefineFunc(tuple_get);
    __DefineFunc(tuple_get_count);

    // Reflection functions.
    __DefineFunc(reflection_get_type);
    __DefineFunc(reflection_get_type_name);
    __DefineFunc(reflection_get_type_full_name);
    __DefineFunc(reflection_type_base);
    __DefineFunc(reflection_type_flags);
    __DefineFunc(reflection_type_assembly);
    __DefineFunc(reflection_member_count);
    __DefineFunc(reflection_nested_type_count);
    __DefineFunc(reflection_nested_type);
    __DefineFunc(reflection_field);
    __DefineFunc(reflection_method);
    __DefineFunc(reflection_property);
    __DefineFunc(reflection_event);
    __DefineFunc(reflection_type_generic_parameter);
    __DefineFunc(reflection_info_name);
    __DefineFunc(reflection_info_declaring_type);
    __DefineFunc(reflection_info_type);
    __DefineFunc(reflection_info_flags);
    __DefineFunc(reflection_property_getter);
    __DefineFunc(reflection_property_setter);
    __DefineFunc(reflection_event_adder);
    __DefineFunc(reflection_event_remover);
    __DefineFunc(reflection_event_raiser);
    __DefineFunc(reflection_get_field_value);
    __DefineFunc(reflection_check_invoke);
    __DefineFunc(reflection_check_method);
    __DefineFunc(reflection_find_member_count);
    __DefineFunc(reflection_assembly_load);
    __DefineFunc(reflection_assembly_load_error);
    __DefineFunc(reflection_assembly_type_count);
    __DefineFunc(reflection_assembly_type_at);
    __DefineFunc(reflection_assembly_count);
    __DefineFunc(reflection_assembly_at);
    __DefineFunc(reflection_find_member);
    __DefineFunc(reflection_find_default_constructor);
    __DefineFunc(reflection_is_member);
    __DefineFunc(reflection_attribute_named_count);
    __DefineFunc(reflection_type_attribute_named_count);
    __DefineFunc(reflection_attribute_named_name);
    __DefineFunc(reflection_type_attribute_named_name);
    __DefineFunc(reflection_attribute_named_value);
    __DefineFunc(reflection_type_attribute_named_value);
    __DefineFunc(reflection_attribute_count);
    __DefineFunc(reflection_type_attribute_count);
    __DefineFunc(reflection_attribute_constructor);
    __DefineFunc(reflection_type_attribute_constructor);
    __DefineFunc(reflection_attribute_argument_count);
    __DefineFunc(reflection_type_attribute_argument_count);
    __DefineFunc(reflection_attribute_argument);
    __DefineFunc(reflection_type_attribute_argument);
    __DefineFunc(reflection_new_object);
    __DefineFunc(reflection_element_type);
    __DefineFunc(reflection_new_array);
    __DefineFunc(reflection_array_length);
    __DefineFunc(reflection_array_get);
    __DefineFunc(reflection_array_set);
    __DefineFunc(reflection_check_field_access);
    __DefineFunc(reflection_set_field_value);
    __DefineFunc(reflection_parameter_count);
    __DefineFunc(reflection_parameter);
    __DefineFunc(reflection_generic_parameter_count);
    __DefineFunc(reflection_generic_parameter);
    __DefineFunc(object_get_hash_code);
    __DefineFunc(enum_get_number);
    __DefineFunc(enum_to_string);
    __DefineFunc(enum_parse);

    // Thread functions: the threads and the locks of the objects.
    __DefineFunc(thread_start);
    __DefineFunc(thread_join);
    __DefineFunc(thread_sleep);

    // The garbage collector (System.GC, WeakReference): see gc.cpp.
    __DefineFunc(gc_collect);
    __DefineFunc(gc_collection_count);
    __DefineFunc(gc_total_memory);
    __DefineFunc(gc_weak_new);
    __DefineFunc(gc_weak_get);
    __DefineFunc(gc_weak_free);
    __DefineFunc(gc_suppress_finalize);
    __DefineFunc(thread_yield);
    __DefineFunc(thread_current_id);
    __DefineFunc(thread_get_current);
    __DefineFunc(thread_is_alive);
    __DefineFunc(thread_set_background);
    __DefineFunc(thread_is_background);
    __DefineFunc(monitor_enter);
    __DefineFunc(monitor_try_enter);
    __DefineFunc(monitor_exit);
    __DefineFunc(monitor_wait);
    __DefineFunc(monitor_pulse);
    __DefineFunc(monitor_is_entered);
    __DefineFunc(environment_processor_count);
    __DefineFunc(thread_is_parallel);
    __DefineFunc(file_open);
    __DefineFunc(file_read);
    __DefineFunc(file_write);
    __DefineFunc(file_seek);
    __DefineFunc(file_length);
    __DefineFunc(file_set_length);
    __DefineFunc(file_flush);
    __DefineFunc(file_close);
    __DefineFunc(file_exists);
    __DefineFunc(environment_process_id);
    __DefineFunc(environment_get_variable);
    __DefineFunc(environment_set_variable);
    __DefineFunc(environment_exit);
    __DefineFunc(environment_argument_count);
    __DefineFunc(environment_get_argument);
    __DefineFunc(environment_set_exit_code);
    __DefineFunc(environment_get_exit_code);
    __DefineFunc(environment_machine_name);
    __DefineFunc(environment_user_name);
    __DefineFunc(process_execute);
    __DefineFunc(file_size);
    __DefineFunc(file_modified_ticks);
    __DefineFunc(path_full);
    __DefineFunc(console_write_error);
    __DefineFunc(console_write_error_line);
    __DefineFunc(directory_exists);
    __DefineFunc(file_delete);
    __DefineFunc(file_move);
    __DefineFunc(file_copy);
    __DefineFunc(directory_create);
    __DefineFunc(directory_delete);
    __DefineFunc(directory_list);
    __DefineFunc(directory_current);
    __DefineFunc(console_read_line);
    __DefineFunc(double_parse);
    __DefineFunc(single_parse);
    __DefineFunc(socket_create);
    __DefineFunc(socket_bind);
    __DefineFunc(socket_listen);
    __DefineFunc(socket_accept);
    __DefineFunc(socket_connect);
    __DefineFunc(socket_finish_connect);
    __DefineFunc(socket_send);
    __DefineFunc(socket_receive);
    __DefineFunc(socket_shutdown);
    __DefineFunc(socket_close);
    __DefineFunc(socket_local_port);
    __DefineFunc(socket_remote_port);
    __DefineFunc(socket_remote_address);
    __DefineFunc(socket_set_option);
    __DefineFunc(socket_poll);
    __DefineFunc(socket_wake_handle);
    __DefineFunc(socket_wake);
    __DefineFunc(net_resolve);
    __DefineFunc(interlocked_add32);
    __DefineFunc(interlocked_add64);
    __DefineFunc(interlocked_exchange32);
    __DefineFunc(interlocked_exchange64);
    __DefineFunc(interlocked_compare_exchange32);
    __DefineFunc(interlocked_compare_exchange64);
    __DefineFunc(object_reference_equals);

    // Math functions.
    __DefineFunc(math_sqrt);
    __DefineFunc(math_pow);

    __DefineFunc(math_sin);
    __DefineFunc(math_cos);
    __DefineFunc(math_tan);

    __DefineFunc(math_sinh);
    __DefineFunc(math_cosh);
    __DefineFunc(math_tanh);

    __DefineFunc(math_asin);
    __DefineFunc(math_acos);
    __DefineFunc(math_atan);

    __DefineFunc(math_asinh);
    __DefineFunc(math_acosh);
    __DefineFunc(math_atanh);

    __DefineFunc(math_log);
    __DefineFunc(math_log2);
    __DefineFunc(math_exp);
    __DefineFunc(math_exp2);
    __DefineFunc(math_cbrt);
    __DefineFunc(math_floor);
    __DefineFunc(math_ceil);
    __DefineFunc(math_trunc);
    __DefineFunc(math_nearbyint);
    __DefineFunc(math_atan2);
    __DefineFunc(math_hypot);
    __DefineFunc(math_fmod);
    __DefineFunc(math_remainder);
    __DefineFunc(math_nextafter);
    __DefineFunc(math_copysign);
    __DefineFunc(math_fma);
    __DefineFunc(math_double_to_bits);
    __DefineFunc(math_double_from_bits);
    __DefineFunc(math_single_to_bits);
    __DefineFunc(math_single_from_bits);
    __DefineFunc(math_log10);

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::rtlib

#endif  // __RTLIB_H__
