#include <rtlib.h>

namespace X_ROOT_NS::modules::rtlib {

    al::xheap_t __global_heap(_T("rtlib_heap"));

    ////////// ////////// ////////// ////////// //////////

    // Runtime lib manager.
    class rtlib_manager_t : public object_t
    {
    public:

        // Constructor.
        rtlib_manager_t()
        {
            __append_libfuncs();
        }

        // Gets function of specified name.
        libfunc_t get_func(const string_t & name)
        {
            auto it = __func_map.find(name);
            if (it != __func_map.end())
                return it->second;

            return nullptr;
        }

        X_TO_STRING_IMPL(_T("rtlib_manager_t"))
    
    private:
        std::map<string_t, libfunc_t> __func_map;

        // Appends lib function.
        void __append_libfunc(const string_t & name, libfunc_t libfunc)
        {
            __func_map[name] = libfunc;
        }

        // Appends lib functions.
        void __append_libfuncs()
        {
            // System functions
            __append_libfunc(_T("Console_WriteString"),     console_write_string);
            __append_libfunc(_T("Console_WriteChar"),       console_write_char);
            __append_libfunc(_T("Console_WriteInt8"),       console_write_int8);
            __append_libfunc(_T("Console_WriteUInt8"),      console_write_uint8);
            __append_libfunc(_T("Console_WriteInt16"),      console_write_int16);
            __append_libfunc(_T("Console_WriteUInt16"),     console_write_uint16);
            __append_libfunc(_T("Console_WriteInt32"),      console_write_int32);
            __append_libfunc(_T("Console_WriteUInt32"),     console_write_uint32);
            __append_libfunc(_T("Console_WriteInt64"),      console_write_int64);
            __append_libfunc(_T("Console_WriteUInt64"),     console_write_uint64);
            __append_libfunc(_T("Console_WriteSingle"),     console_write_float);
            __append_libfunc(_T("Console_WriteDouble"),     console_write_double);

            __append_libfunc(_T("Console_WriteStringLine"),     console_write_string_line);
            __append_libfunc(_T("Console_WriteCharLine"),       console_write_char_line);
            __append_libfunc(_T("Console_WriteInt8Line"),       console_write_int8_line);
            __append_libfunc(_T("Console_WriteUInt8Line"),      console_write_uint8_line);
            __append_libfunc(_T("Console_WriteInt16Line"),      console_write_int16_line);
            __append_libfunc(_T("Console_WriteUInt16Line"),     console_write_uint16_line);
            __append_libfunc(_T("Console_WriteInt32Line"),      console_write_int32_line);
            __append_libfunc(_T("Console_WriteUInt32Line"),     console_write_uint32_line);
            __append_libfunc(_T("Console_WriteInt64Line"),      console_write_int64_line);
            __append_libfunc(_T("Console_WriteUInt64Line"),     console_write_uint64_line);
            __append_libfunc(_T("Console_WriteSingleLine"),     console_write_float_line);
            __append_libfunc(_T("Console_WriteDoubleLine"),     console_write_double_line);

            // String functions.
            __append_libfunc(_T("String_Concat"),           string_concat);
            __append_libfunc(_T("String_Concat3"), string_concat3);
            __append_libfunc(_T("String_Concat4"), string_concat4);
            __append_libfunc(_T("String_Concat5"), string_concat5);
            __append_libfunc(_T("String_Concat6"), string_concat6);
            __append_libfunc(_T("String_Concat7"), string_concat7);
            __append_libfunc(_T("String_Concat8"), string_concat8);
            __append_libfunc(_T("String_Equals"),           string_equals);
            __append_libfunc(_T("String_Compare"),          string_compare);
            __append_libfunc(_T("String_GetLength"),        string_get_length);
            __append_libfunc(_T("String_Substring"),        string_substring);
            __append_libfunc(_T("String_GetHashCode"),      string_get_hash_code);
            __append_libfunc(_T("Int64_ToString"),          int64_to_string);
            __append_libfunc(_T("UInt64_ToString"),         uint64_to_string);
            __append_libfunc(_T("Double_ToString"),         double_to_string);
            __append_libfunc(_T("Single_ToString"),         float_to_string);
            __append_libfunc(_T("Char_ToString"),           char_to_string);
            __append_libfunc(_T("String_GetChar"), string_get_char);
            __append_libfunc(_T("String_FromChars"), string_from_chars);
            __append_libfunc(_T("String_CopyTo"), string_copy_to);
            __append_libfunc(_T("String_IndexOf"), string_index_of);
            __append_libfunc(_T("String_LastIndexOf"), string_last_index_of);
            __append_libfunc(_T("String_IndexOfChar"), string_index_of_char);
            __append_libfunc(_T("String_LastIndexOfChar"), string_last_index_of_char);
            __append_libfunc(_T("String_Trim"), string_trim);
            __append_libfunc(_T("String_IsBlank"), string_is_blank);
            __append_libfunc(_T("Utf8_GetByteCount"), utf8_get_byte_count);
            __append_libfunc(_T("Utf8_GetBytes"), utf8_get_bytes);
            __append_libfunc(_T("Utf8_GetString"), utf8_get_string);
            __append_libfunc(_T("Double_ToFixed"), double_to_fixed);
            __append_libfunc(_T("Double_ToScientific"), double_to_scientific);
            __append_libfunc(_T("Resource_GetSize"), resource_get_size);
            __append_libfunc(_T("Resource_Read"), resource_read);
            __append_libfunc(_T("Resource_GetPtr"), resource_get_ptr);
            __append_libfunc(_T("String_ToUpper"), string_to_upper);
            __append_libfunc(_T("String_ToLower"), string_to_lower);
            __append_libfunc(_T("Char_IsLetter"), char_is_letter);
            __append_libfunc(_T("Char_IsDigit"), char_is_digit);
            __append_libfunc(_T("Char_IsWhiteSpace"), char_is_white_space);
            __append_libfunc(_T("Char_ToUpper"), char_to_upper);
            __append_libfunc(_T("Char_ToLower"), char_to_lower);
            __append_libfunc(_T("Ptr_FromInt64"), ptr_from_int64);
            __append_libfunc(_T("Ptr_ToInt64"), ptr_to_int64);
            __append_libfunc(_T("Memory_Alloc"), memory_alloc);
            __append_libfunc(_T("Callback_Create"), callback_create);
            __append_libfunc(_T("Callback_Free"), callback_free);
            __append_libfunc(_T("Memory_Free"), memory_free);
            __append_libfunc(_T("Time_UtcNowTicks"), time_utc_now_ticks);
            __append_libfunc(_T("Time_MonotonicTicks"), time_monotonic_ticks);
            __append_libfunc(_T("Memory_Copy"), memory_copy);
            __append_libfunc(_T("Memory_Fill"), memory_fill);
            __append_libfunc(_T("System_RandomBytes"), system_random_bytes);
            __append_libfunc(_T("Process_Start"), process_start);
            __append_libfunc(_T("Process_Read"), process_read);
            __append_libfunc(_T("Process_Write"), process_write);
            __append_libfunc(_T("Process_CloseInput"), process_close_input);
            __append_libfunc(_T("Process_Wait"), process_wait);
            __append_libfunc(_T("Process_ExitCode"), process_exit_code);
            __append_libfunc(_T("Process_Kill"), process_kill);
            __append_libfunc(_T("Process_Id"), process_id);
            __append_libfunc(_T("Process_Close"), process_close);
            __append_libfunc(_T("Environment_TimeZone"), environment_time_zone);
            __append_libfunc(_T("System_RootCertificate"), system_root_certificate);
            __append_libfunc(_T("String_AddressOf"), string_address_of);

            // Array functions.
            __append_libfunc(_T("Array_GetRank"),           array_get_rank);
            __append_libfunc(_T("Array_GetLength"),         array_get_length);
            __append_libfunc(_T("Array_GetLengthOfDimension"), array_get_length_of_dimension);

            // Tuple functions.
            __append_libfunc(_T("Tuple_SetRange"),          tuple_set_range);
            __append_libfunc(_T("Tuple_Create"),            tuple_create);
            __append_libfunc(_T("Tuple_Get"),               tuple_get);
            __append_libfunc(_T("Tuple_GetCount"),          tuple_get_count);

            // Reflection functions.
            __append_libfunc(_T("Reflection_GetType"),      reflection_get_type);
            __append_libfunc(_T("Reflection_GetTypeName"),  reflection_get_type_name);
            __append_libfunc(_T("Reflection_GetTypeFullName"), reflection_get_type_full_name);
            __append_libfunc(_T("Reflection_GetTypeBase"), reflection_type_base);
            __append_libfunc(_T("Reflection_GetTypeFlags"), reflection_type_flags);
            __append_libfunc(_T("Reflection_GetTypeAssembly"), reflection_type_assembly);
            __append_libfunc(_T("Reflection_GetMemberCount"), reflection_member_count);
            __append_libfunc(_T("Reflection_GetField"), reflection_field);
            __append_libfunc(_T("Reflection_GetNestedTypeCount"), reflection_nested_type_count);
            __append_libfunc(_T("Reflection_GetNestedType"), reflection_nested_type);
            __append_libfunc(_T("Reflection_GetMethod"), reflection_method);
            __append_libfunc(_T("Reflection_GetProperty"), reflection_property);
            __append_libfunc(_T("Reflection_GetEvent"), reflection_event);
            __append_libfunc(_T("Reflection_GetTypeGenericParameter"), reflection_type_generic_parameter);
            __append_libfunc(_T("Reflection_GetInfoName"), reflection_info_name);
            __append_libfunc(_T("Reflection_GetInfoDeclaringType"), reflection_info_declaring_type);
            __append_libfunc(_T("Reflection_GetInfoType"), reflection_info_type);
            __append_libfunc(_T("Reflection_GetInfoFlags"), reflection_info_flags);
            __append_libfunc(_T("Reflection_GetPropertyGetter"), reflection_property_getter);
            __append_libfunc(_T("Reflection_GetPropertySetter"), reflection_property_setter);
            __append_libfunc(_T("Reflection_GetEventAdder"), reflection_event_adder);
            __append_libfunc(_T("Reflection_GetEventRemover"), reflection_event_remover);
            __append_libfunc(_T("Reflection_GetEventRaiser"), reflection_event_raiser);
            __append_libfunc(_T("Reflection_GetFieldValue"), reflection_get_field_value);
            __append_libfunc(_T("Reflection_CheckInvoke"), reflection_check_invoke);
            __append_libfunc(_T("Reflection_CheckMethod"), reflection_check_method);
            __append_libfunc(_T("Reflection_FindMemberCount"), reflection_find_member_count);
            __append_libfunc(_T("Reflection_AssemblyLoad"), reflection_assembly_load);
            __append_libfunc(_T("Reflection_AssemblyLoadError"), reflection_assembly_load_error);
            __append_libfunc(_T("Reflection_AssemblyTypeCount"), reflection_assembly_type_count);
            __append_libfunc(_T("Reflection_AssemblyTypeAt"), reflection_assembly_type_at);
            __append_libfunc(_T("Reflection_AssemblyCount"), reflection_assembly_count);
            __append_libfunc(_T("Reflection_AssemblyAt"), reflection_assembly_at);
            __append_libfunc(_T("Reflection_FindMember"), reflection_find_member);
            __append_libfunc(_T("Reflection_FindDefaultConstructor"), reflection_find_default_constructor);
            __append_libfunc(_T("Reflection_IsMember"), reflection_is_member);
            __append_libfunc(_T("Reflection_GetAttributeNamedCount"), reflection_attribute_named_count);
            __append_libfunc(_T("Reflection_GetTypeAttributeNamedCount"), reflection_type_attribute_named_count);
            __append_libfunc(_T("Reflection_GetAttributeNamedName"), reflection_attribute_named_name);
            __append_libfunc(_T("Reflection_GetTypeAttributeNamedName"), reflection_type_attribute_named_name);
            __append_libfunc(_T("Reflection_GetAttributeNamedValue"), reflection_attribute_named_value);
            __append_libfunc(_T("Reflection_GetTypeAttributeNamedValue"), reflection_type_attribute_named_value);
            __append_libfunc(_T("Reflection_GetAttributeCount"), reflection_attribute_count);
            __append_libfunc(_T("Reflection_GetTypeAttributeCount"), reflection_type_attribute_count);
            __append_libfunc(_T("Reflection_GetAttributeConstructor"), reflection_attribute_constructor);
            __append_libfunc(_T("Reflection_GetTypeAttributeConstructor"), reflection_type_attribute_constructor);
            __append_libfunc(_T("Reflection_GetAttributeArgumentCount"), reflection_attribute_argument_count);
            __append_libfunc(_T("Reflection_GetTypeAttributeArgumentCount"), reflection_type_attribute_argument_count);
            __append_libfunc(_T("Reflection_GetAttributeArgument"), reflection_attribute_argument);
            __append_libfunc(_T("Reflection_GetTypeAttributeArgument"), reflection_type_attribute_argument);
            __append_libfunc(_T("Reflection_NewObject"), reflection_new_object);
            __append_libfunc(_T("Reflection_GetElementType"), reflection_element_type);
            __append_libfunc(_T("Reflection_NewArray"), reflection_new_array);
            __append_libfunc(_T("Reflection_GetArrayLength"), reflection_array_length);
            __append_libfunc(_T("Reflection_GetArrayItem"), reflection_array_get);
            __append_libfunc(_T("Reflection_SetArrayItem"), reflection_array_set);
            __append_libfunc(_T("Reflection_CheckFieldAccess"), reflection_check_field_access);
            __append_libfunc(_T("Reflection_SetFieldValue"), reflection_set_field_value);
            __append_libfunc(_T("Reflection_GetParameterCount"), reflection_parameter_count);
            __append_libfunc(_T("Reflection_GetParameter"), reflection_parameter);
            __append_libfunc(_T("Reflection_GetGenericParameterCount"), reflection_generic_parameter_count);
            __append_libfunc(_T("Reflection_GetGenericParameter"), reflection_generic_parameter);
            __append_libfunc(_T("Object_GetHashCode"),      object_get_hash_code);
            __append_libfunc(_T("Enum_GetNumber"),          enum_get_number);
            __append_libfunc(_T("Enum_ToString"),           enum_to_string);
            __append_libfunc(_T("Enum_Parse"),              enum_parse);

            // Threads.
            __append_libfunc(_T("Thread_Start"),            thread_start);
            __append_libfunc(_T("Thread_Join"),             thread_join);
            __append_libfunc(_T("Thread_Sleep"),            thread_sleep);
            __append_libfunc(_T("GC_Collect"),              gc_collect);
            __append_libfunc(_T("GC_CollectionCount"),      gc_collection_count);
            __append_libfunc(_T("GC_TotalMemory"),          gc_total_memory);
            __append_libfunc(_T("GC_WeakNew"),              gc_weak_new);
            __append_libfunc(_T("GC_WeakGet"),              gc_weak_get);
            __append_libfunc(_T("GC_WeakFree"),             gc_weak_free);
            __append_libfunc(_T("GC_SuppressFinalize"),     gc_suppress_finalize);
            __append_libfunc(_T("Thread_Yield"),            thread_yield);
            __append_libfunc(_T("Thread_CurrentId"),        thread_current_id);
            __append_libfunc(_T("Thread_GetCurrent"),       thread_get_current);
            __append_libfunc(_T("Thread_IsAlive"),          thread_is_alive);
            __append_libfunc(_T("Thread_SetBackground"),    thread_set_background);
            __append_libfunc(_T("Thread_IsBackground"),     thread_is_background);
            __append_libfunc(_T("Monitor_Enter"),           monitor_enter);
            __append_libfunc(_T("Monitor_TryEnter"),        monitor_try_enter);
            __append_libfunc(_T("Monitor_Exit"),            monitor_exit);
            __append_libfunc(_T("Monitor_Wait"),            monitor_wait);
            __append_libfunc(_T("Monitor_Pulse"),           monitor_pulse);
            __append_libfunc(_T("Monitor_IsEntered"),       monitor_is_entered);
            __append_libfunc(_T("Environment_ProcessorCount"), environment_processor_count);
            __append_libfunc(_T("Thread_IsParallel"),       thread_is_parallel);
            __append_libfunc(_T("File_Open"), file_open);
            __append_libfunc(_T("File_Read"), file_read);
            __append_libfunc(_T("File_Write"), file_write);
            __append_libfunc(_T("File_Seek"), file_seek);
            __append_libfunc(_T("File_Length"), file_length);
            __append_libfunc(_T("File_SetLength"), file_set_length);
            __append_libfunc(_T("File_Flush"), file_flush);
            __append_libfunc(_T("File_Close"), file_close);
            __append_libfunc(_T("File_Exists"), file_exists);
            __append_libfunc(_T("Environment_ProcessId"), environment_process_id);
            __append_libfunc(_T("Environment_GetVariable"), environment_get_variable);
            __append_libfunc(_T("Environment_SetVariable"), environment_set_variable);
            __append_libfunc(_T("Environment_Exit"), environment_exit);
            __append_libfunc(_T("Environment_ArgumentCount"), environment_argument_count);
            __append_libfunc(_T("Environment_GetArgument"), environment_get_argument);
            __append_libfunc(_T("Environment_SetExitCode"), environment_set_exit_code);
            __append_libfunc(_T("Environment_GetExitCode"), environment_get_exit_code);
            __append_libfunc(_T("Environment_MachineName"), environment_machine_name);
            __append_libfunc(_T("Environment_UserName"), environment_user_name);
            __append_libfunc(_T("Process_Execute"), process_execute);
            __append_libfunc(_T("File_Size"), file_size);
            __append_libfunc(_T("File_ModifiedTicks"), file_modified_ticks);
            __append_libfunc(_T("Path_Full"), path_full);
            __append_libfunc(_T("Console_WriteError"), console_write_error);
            __append_libfunc(_T("Console_WriteErrorLine"), console_write_error_line);
            __append_libfunc(_T("Directory_Exists"), directory_exists);
            __append_libfunc(_T("File_Delete"), file_delete);
            __append_libfunc(_T("File_Move"), file_move);
            __append_libfunc(_T("File_Copy"), file_copy);
            __append_libfunc(_T("Directory_Create"), directory_create);
            __append_libfunc(_T("Directory_Delete"), directory_delete);
            __append_libfunc(_T("Directory_List"), directory_list);
            __append_libfunc(_T("Directory_Current"), directory_current);
            __append_libfunc(_T("Console_ReadLine"), console_read_line);
            __append_libfunc(_T("Double_Parse"), double_parse);
            __append_libfunc(_T("Single_Parse"), single_parse);
            __append_libfunc(_T("Socket_Create"), socket_create);
            __append_libfunc(_T("Socket_Bind"), socket_bind);
            __append_libfunc(_T("Socket_Listen"), socket_listen);
            __append_libfunc(_T("Socket_Accept"), socket_accept);
            __append_libfunc(_T("Socket_Connect"), socket_connect);
            __append_libfunc(_T("Socket_FinishConnect"), socket_finish_connect);
            __append_libfunc(_T("Socket_Send"), socket_send);
            __append_libfunc(_T("Socket_Receive"), socket_receive);
            __append_libfunc(_T("Socket_Shutdown"), socket_shutdown);
            __append_libfunc(_T("Socket_Close"), socket_close);
            __append_libfunc(_T("Socket_LocalPort"), socket_local_port);
            __append_libfunc(_T("Socket_RemotePort"), socket_remote_port);
            __append_libfunc(_T("Socket_RemoteAddress"), socket_remote_address);
            __append_libfunc(_T("Socket_SetOption"), socket_set_option);
            __append_libfunc(_T("Socket_Poll"), socket_poll);
            __append_libfunc(_T("Socket_WakeHandle"), socket_wake_handle);
            __append_libfunc(_T("Socket_Wake"), socket_wake);
            __append_libfunc(_T("Net_Resolve"), net_resolve);
            __append_libfunc(_T("Interlocked_Add32"),       interlocked_add32);
            __append_libfunc(_T("Interlocked_Add64"),       interlocked_add64);
            __append_libfunc(_T("Interlocked_Exchange32"),  interlocked_exchange32);
            __append_libfunc(_T("Interlocked_Exchange64"),  interlocked_exchange64);
            __append_libfunc(_T("Interlocked_CompareExchange32"), interlocked_compare_exchange32);
            __append_libfunc(_T("Interlocked_CompareExchange64"), interlocked_compare_exchange64);
            __append_libfunc(_T("Object_ReferenceEquals"),  object_reference_equals);

            // Math functions.
            __append_libfunc(_T("Math_Sqrt"),               math_sqrt);
            __append_libfunc(_T("Math_Pow"),                math_pow);

            __append_libfunc(_T("Math_Sin"),                math_sin);
            __append_libfunc(_T("Math_Cos"),                math_cos);
            __append_libfunc(_T("Math_Tan"),                math_tan);

            __append_libfunc(_T("Math_Sinh"),               math_sinh);
            __append_libfunc(_T("Math_Cosh"),               math_cosh);
            __append_libfunc(_T("Math_Tanh"),               math_tanh);

            __append_libfunc(_T("Math_Asin"),               math_asin);
            __append_libfunc(_T("Math_Acos"),               math_acos);
            __append_libfunc(_T("Math_Atan"),               math_atan);

            __append_libfunc(_T("Math_Asinh"),              math_asinh);
            __append_libfunc(_T("Math_Acosh"),              math_acosh);
            __append_libfunc(_T("Math_Atanh"),              math_atanh);

            __append_libfunc(_T("Math_Log"),                math_log);
            __append_libfunc(_T("Math_Log10"),              math_log10);
            __append_libfunc(_T("Math_Log2"),               math_log2);

            __append_libfunc(_T("Math_Exp"),                math_exp);
            __append_libfunc(_T("Math_Exp2"),               math_exp2);
            __append_libfunc(_T("Math_Cbrt"),               math_cbrt);

            __append_libfunc(_T("Math_Floor"),              math_floor);
            __append_libfunc(_T("Math_Ceiling"),            math_ceil);
            __append_libfunc(_T("Math_Truncate"),           math_trunc);
            __append_libfunc(_T("Math_Round"),              math_nearbyint);

            __append_libfunc(_T("Math_Atan2"),              math_atan2);
            __append_libfunc(_T("Math_Hypot"),              math_hypot);
            __append_libfunc(_T("Math_Fmod"),               math_fmod);
            __append_libfunc(_T("Math_Remainder"),          math_remainder);
            __append_libfunc(_T("Math_NextAfter"),          math_nextafter);
            __append_libfunc(_T("Math_CopySign"),           math_copysign);

            __append_libfunc(_T("Math_Fma"),                math_fma);
            __append_libfunc(_T("Math_DoubleToBits"),       math_double_to_bits);
            __append_libfunc(_T("Math_DoubleFromBits"),     math_double_from_bits);
            __append_libfunc(_T("Math_SingleToBits"),       math_single_to_bits);
            __append_libfunc(_T("Math_SingleFromBits"),     math_single_from_bits);
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Gets lib function.
    libfunc_t get_libfunc(const string_t & name)
    {
        static rtlib_manager_t rtlib_manager;
        return rtlib_manager.get_func(name);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::rtlib


