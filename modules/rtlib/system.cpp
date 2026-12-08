#include <rtlib.h>
#include <thread_manager.h>
#include <charconv>
#include <chrono>
#include <filesystem>
#include <iostream>
#include <map>
#include <memory>
#include <mutex>
#include <vector>
#include <os_process.h>
#include <os_system.h>

namespace X_ROOT_NS::modules::rtlib {

    ////////// ////////// ////////// ////////// //////////

    // Formats a floating point number like .NET: the shortest text that reads back to the
    // same number, in scientific notation when the exponent is 15 or more or below -4 (0.0001 is 0.0001, 0.00001 is 1E-05).
    template<typename _float_t> static std::wstring __format_floating(_float_t value)
    {
        if (value != value)
            return L"NaN";

        if (value == std::numeric_limits<_float_t>::infinity())
            return L"Infinity";

        if (value == -std::numeric_limits<_float_t>::infinity())
            return L"-Infinity";

        bool negative = std::signbit(value);
        if (negative)
            value = -value;

        if (value == 0)
            return negative? L"-0" : L"0";

        // The shortest scientific form: d.ddde+XX
        char buffer[64];
        auto r = std::to_chars(buffer, buffer + sizeof(buffer), value,
                                                    std::chars_format::scientific);
        std::string text(buffer, r.ptr);

        auto e_pos = text.find('e');
        std::string mantissa = text.substr(0, e_pos);
        int exponent = std::atoi(text.c_str() + e_pos + 1);

        std::string digits;
        for (char c : mantissa)
        {
            if (c != '.')
                digits += c;
        }

        std::string result;
        if (exponent >= 15 || exponent < -4)
        {
            result = digits.substr(0, 1);
            if (digits.size() > 1)
                result += "." + digits.substr(1);

            char exp_text[16];
            std::snprintf(exp_text, sizeof(exp_text), "E%c%02d",
                                        exponent < 0? '-' : '+', std::abs(exponent));
            result += exp_text;
        }
        else if (exponent >= 0)
        {
            size_t int_count = (size_t)exponent + 1;
            if (digits.size() <= int_count)
            {
                result = digits + std::string(int_count - digits.size(), '0');
            }
            else
            {
                result = digits.substr(0, int_count) + "." + digits.substr(int_count);
            }
        }
        else
        {
            result = "0." + std::string((size_t)(-exponent - 1), '0') + digits;
        }

        return std::wstring(negative? L"-" : L"") + std::wstring(result.begin(), result.end());
    }

    std::wstring format_floating(double value) { return __format_floating(value); }
    std::wstring format_floating(float value)  { return __format_floating(value); }

    // Write.
    template<typename _t> struct __write_args_t
    {
        _t  value;
    };

    // Writes a value: floating point numbers are formatted like .NET.
    template<typename _t, typename _v_t> static void __write_value(_v_t v)
    {
        if constexpr (std::is_floating_point<_v_t>::value)
            std::wcout << __format_floating(v);
        else if constexpr (std::is_same<_v_t, rt_char_t>::value)
            std::wcout << to_host_string(&v, 1);
        else
            std::wcout << v;
    }

    template<typename _t> void __console_write(rtlib_context_t & ctx)
    {
        typedef __write_args_t<_t> args_t;

        args_t * arg = ctx.args<args_t>();
        __write_value<_t>(*arg->value);
    }

    template<typename _t> void __console_write_line(rtlib_context_t & ctx)
    {
        typedef __write_args_t<_t> args_t;

        args_t * arg = ctx.args<args_t>();
        __write_value<_t>(*arg->value);
        std::wcout << std::endl;
    }


    ////////// ////////// ////////// ////////// //////////

    void console_write_string(rtlib_context_t & ctx)
    {
        typedef __write_args_t<rstring_t> args_t;

        args_t * arg = ctx.args<args_t>();
        const rt_char_t * s = *arg->value;

        if (s != nullptr)
            std::wcout << to_host_string(s, rt_string_length(s));
    }

    void console_write_string_line(rtlib_context_t & ctx)
    {
        typedef __write_args_t<rstring_t> args_t;

        args_t * arg = ctx.args<args_t>();
        const rt_char_t * s = *arg->value;

        if (s != nullptr)
            std::wcout << to_host_string(s, rt_string_length(s)) << std::endl;
    }

    // Console_WriteError(text), Console_WriteErrorLine(text): the standard error.
    void console_write_error(rtlib_context_t & ctx)
    {
        typedef __write_args_t<rstring_t> args_t;

        const rt_char_t * s = *ctx.args<args_t>()->value;

        if (s != nullptr)
            std::wcerr << to_host_string(s, rt_string_length(s));
    }

    void console_write_error_line(rtlib_context_t & ctx)
    {
        typedef __write_args_t<rstring_t> args_t;

        const rt_char_t * s = *ctx.args<args_t>()->value;

        if (s != nullptr)
            std::wcerr << to_host_string(s, rt_string_length(s));

        std::wcerr << std::endl;
    }

    void console_write_char(rtlib_context_t & ctx)
    {
        __console_write<rchar_t>(ctx);
    }

    void console_write_char_line(rtlib_context_t & ctx)
    {
        __console_write_line<rchar_t>(ctx);
    }

    void console_write_int8(rtlib_context_t & ctx)
    {
        __console_write<rint8_t>(ctx);
    }

    void console_write_int8_line(rtlib_context_t & ctx)
    {
        __console_write_line<rint8_t>(ctx);
    }

    void console_write_uint8(rtlib_context_t & ctx)
    {
        __console_write<ruint8_t>(ctx);
    }

    void console_write_uint8_line(rtlib_context_t & ctx)
    {
        __console_write_line<ruint8_t>(ctx);
    }

    void console_write_int16(rtlib_context_t & ctx)
    {
        __console_write<rint16_t>(ctx);
    }

    void console_write_int16_line(rtlib_context_t & ctx)
    {
        __console_write_line<rint16_t>(ctx);
    }

    void console_write_uint16(rtlib_context_t & ctx)
    {
        __console_write<ruint16_t>(ctx);
    }

    void console_write_uint16_line(rtlib_context_t & ctx)
    {
        __console_write_line<ruint16_t>(ctx);
    }

    void console_write_int32(rtlib_context_t & ctx)
    {
        __console_write<rint32_t>(ctx);
    }

    void console_write_int32_line(rtlib_context_t & ctx)
    {
        __console_write_line<rint32_t>(ctx);
    }

    void console_write_uint32(rtlib_context_t & ctx)
    {
        __console_write<ruint32_t>(ctx);
    }

    void console_write_uint32_line(rtlib_context_t & ctx)
    {
        __console_write_line<ruint32_t>(ctx);
    }

    void console_write_int64(rtlib_context_t & ctx)
    {
        __console_write<rint64_t>(ctx);
    }

    void console_write_int64_line(rtlib_context_t & ctx)
    {
        __console_write_line<rint64_t>(ctx);
    }

    void console_write_uint64(rtlib_context_t & ctx)
    {
        __console_write<ruint64_t>(ctx);
    }

    void console_write_uint64_line(rtlib_context_t & ctx)
    {
        __console_write_line<ruint64_t>(ctx);
    }

    void console_write_float(rtlib_context_t & ctx)
    {
        __console_write<rfloat_t>(ctx);
    }

    void console_write_float_line(rtlib_context_t & ctx)
    {
        __console_write_line<rfloat_t>(ctx);
    }

    void console_write_double(rtlib_context_t & ctx)
    {
        __console_write<rdouble_t>(ctx);
    }

    void console_write_double_line(rtlib_context_t & ctx)
    {
        __console_write_line<rdouble_t>(ctx);
    }

    ////////// ////////// ////////// ////////// //////////
    // Resources (System.Runtime.Resource): the bytes that are embedded in the assemblies.

    static resource_finder_t __resource_finder = nullptr;

    // Sets the function that finds the resources of a program that has no assemblies.
    void set_resource_finder(resource_finder_t finder)
    {
        __resource_finder = finder;
    }

    // Finds the resource of the name in the assemblies that are loaded.
    static bool __find_resource(rtlib_context_t & ctx, const rt_char_t * name, const byte_t ** bytes, size_t * length)
    {
        string_t host_name = name == nullptr? string_t() : to_host_string(name, rt_string_length(name));

        if (__resource_finder != nullptr)
        {
            uint64_t length64 = 0;
            bool found = __resource_finder(host_name, bytes, &length64);

            *length = (size_t)length64;
            return found;
        }

        analyzer_env_t & env = ctx.exec_env != nullptr? *ctx.exec_env : ctx.analyzer.env;
        return env.assemblies.find_resource(host_name, bytes, length);
    }

    // Resource_GetSize: the number of bytes of the resource, -1 when there is none of the name.
    void resource_get_size(rtlib_context_t & ctx)
    {
        struct args_t { rstring_t name; };
        args_t * args = ctx.args<args_t>();

        const byte_t * bytes;
        size_t length;

        ctx.return_<int32_t>(__find_resource(ctx, *args->name, &bytes, &length)? (int32_t)length : -1);
    }

    // Resource_GetPtr: the address of the bytes of the resource, null when there is none of the name.
    void resource_get_ptr(rtlib_context_t & ctx)
    {
        struct args_t { rstring_t name; };
        args_t * args = ctx.args<args_t>();

        const byte_t * bytes = nullptr;
        size_t length = 0;

        ctx.return_<void *>(__find_resource(ctx, *args->name, &bytes, &length)? (void *)bytes : nullptr);
    }

    // Resource_Read: copies the bytes of the resource to the array (that has the size of them, the caller made it).
    void resource_read(rtlib_context_t & ctx)
    {
        struct args_t { rstring_t name; robject_t destination; };
        args_t * args = ctx.args<args_t>();

        const byte_t * bytes;
        size_t length;

        uint8_t * destination = (uint8_t *)(void *)(rt_ref_t)args->destination;
        if (destination != nullptr && __find_resource(ctx, *args->name, &bytes, &length) && length > 0)
            std::memcpy(destination, bytes, length);
    }

    ////////// ////////// ////////// ////////// //////////

    // Ptr_FromInt64, PtrT_FromInt64: the pointer of an address.
    void ptr_from_int64(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t value; };

        ctx.return_<void *>((void *)(intptr_t)*ctx.args<args_t>()->value);
    }

    // Memory_Alloc: bytes of the memory of the program (not collected), null when there is not enough memory.
    void memory_alloc(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t bytes; };

        int64_t bytes = *ctx.args<args_t>()->bytes;
        ctx.return_<void *>(bytes < 0? nullptr : std::malloc(bytes == 0? 1 : (size_t)bytes));
    }

    // Memory_Free: gives the memory back.
    void memory_free(rtlib_context_t & ctx)
    {
        struct args_t { rptr_t ptr; };

        std::free(*ctx.args<args_t>()->ptr);
    }

    // Memory_Copy: the bytes of the source are copied to the destination (the ranges may overlap).
    void memory_copy(rtlib_context_t & ctx)
    {
        struct args_t { rptr_t destination; rptr_t source; rint64_t bytes; };
        args_t * args = ctx.args<args_t>();

        int64_t bytes = *args->bytes;
        if (bytes > 0)
            std::memmove(*args->destination, *args->source, (size_t)bytes);
    }

    // Memory_Fill: the bytes are set to the value.
    void memory_fill(rtlib_context_t & ctx)
    {
        struct args_t { rptr_t destination; ruint8_t value; rint64_t bytes; };
        args_t * args = ctx.args<args_t>();

        int64_t bytes = *args->bytes;
        if (bytes > 0)
            std::memset(*args->destination, (int)*args->value, (size_t)bytes);
    }

    // System_RandomBytes: the bytes are random ones of the system (for the keys: the generator of the operating system).
    void system_random_bytes(rtlib_context_t & ctx)
    {
        struct args_t { rptr_t destination; rint32_t count; };
        args_t * args = ctx.args<args_t>();

        uint8_t * bytes = (uint8_t *)*args->destination;
        int32_t count = *args->count;

        if (count > 0)
            os::random_bytes(bytes, (size_t)count);
    }

    // System_RootCertificate(index, buffer, capacity): the certificate of the store of the trusted roots of the system, as DER. The result is its size
    // (it is not copied if it does not fit in the capacity), -1 when there is no one with the index (an index of -1 gives the count).
    void system_root_certificate(rtlib_context_t & ctx)
    {
        struct args_t { rint32_t index; rptr_t buffer; rint32_t capacity; };
        args_t * args = ctx.args<args_t>();

        int32_t index = *args->index;
        int32_t result = -1;

        const std::vector<std::vector<uint8_t>> & certificates = os::root_certificates();

        if (index == -1)
        {
            result = (int32_t)certificates.size();
        }
        else if (index >= 0 && (size_t)index < certificates.size())
        {
            const std::vector<uint8_t> & certificate = certificates[(size_t)index];
            result = (int32_t)certificate.size();

            if ((int32_t)certificate.size() <= *args->capacity)
                std::memcpy(*args->buffer, certificate.data(), certificate.size());
        }

        ctx.return_<int32_t>(result);
    }

    // String_AddressOf: the address of the character of the index; the index is checked by the caller.
    void string_address_of(rtlib_context_t & ctx)
    {
        struct args_t { rstring_t s; rint32_t index; };
        args_t * args = ctx.args<args_t>();

        const rt_char_t * s = *args->s;
        ctx.return_<void *>(s == nullptr? nullptr : (void *)(s + *args->index));
    }

    // Time_UtcNowTicks: the time of the clock of the system, UTC, in ticks: 100 nanoseconds since 0001-01-01 (the ticks of
    // DateTime). The clock can be set, so two calls can go back.
    void time_utc_now_ticks(rtlib_context_t & ctx)
    {
        using namespace std::chrono;

        // The clock of the system counts from 1970-01-01 (C++20); 621355968000000000 ticks are before it.
        int64_t nanoseconds = duration_cast<std::chrono::nanoseconds>(system_clock::now().time_since_epoch()).count();
        ctx.return_<int64_t>(nanoseconds / 100 + (int64_t)621355968000000000LL);
    }

    // Time_MonotonicTicks: a clock that only goes on, in ticks of 100 nanoseconds. Its zero is not defined: it is for the
    // differences (Stopwatch, the timeouts, Environment.TickCount64).
    void time_monotonic_ticks(rtlib_context_t & ctx)
    {
        using namespace std::chrono;

        int64_t nanoseconds = duration_cast<std::chrono::nanoseconds>(steady_clock::now().time_since_epoch()).count();
        ctx.return_<int64_t>(nanoseconds / 100);
    }

    // Ptr_ToInt64, PtrT_ToInt64: the address of a pointer.
    void ptr_to_int64(rtlib_context_t & ctx)
    {
        struct args_t { rptr_t value; };

        ctx.return_<int64_t>((int64_t)(intptr_t)*ctx.args<args_t>()->value);
    }

    ////////// ////////// ////////// ////////// //////////

    // The processes that run along the program (System.Diagnostics.Process): Process_Start gives a handle (a number), the other functions take it.
    // The command is run by the shell (cmd /c, sh -c). The standard input, output and error are pipes when the flags ask (1 input, 2 output,
    // 4 error), else the process has those of the program. A function that waits (Read, Wait) gives the lock of the runtime back, so the other
    // threads go on. A handle that is closed while a function uses it is still good until that function returns.

    namespace
    {
        typedef os::child_process_t                         __child_t;

        std::mutex                                          __children_mutex;
        std::map<int64_t, std::shared_ptr<__child_t>>       __children;
        int64_t                                             __last_child = 0;

        std::shared_ptr<__child_t> __child_of(int64_t handle)
        {
            std::lock_guard<std::mutex> guard(__children_mutex);

            auto it = __children.find(handle);
            return it == __children.end()? nullptr : it->second;
        }

        template<typename f_t> void __process_blocking(f_t f)
        {
            thread_manager_t::instance().blocking(f);
        }
    }

    // Process_Start(command, directory, flags): the handle, or -1 when the process could not be started. The directory can be null.
    void process_start(rtlib_context_t & ctx)
    {
        struct args_t { rstring_t command; rstring_t directory; rint32_t flags; };
        args_t * args = ctx.args<args_t>();

        const rt_char_t * command_text = *args->command, * directory_text = *args->directory;
        std::wstring command = command_text == nullptr? std::wstring() : to_host_string(command_text, rt_string_length(command_text));
        std::wstring directory = directory_text == nullptr? std::wstring() : to_host_string(directory_text, rt_string_length(directory_text));
        int flags = *args->flags;

        std::cout.flush();
        std::wcout.flush();

        std::shared_ptr<__child_t> child = __child_t::start(command, directory, flags);
        if (child == nullptr)
        {
            ctx.return_<int64_t>(-1);
            return;
        }

        std::lock_guard<std::mutex> guard(__children_mutex);

        int64_t handle = ++__last_child;
        __children[handle] = child;

        ctx.return_<int64_t>(handle);
    }

    // Process_Read(handle, which, buffer, count): the bytes of the output (which 1) or of the error (2) that were read; 0 at the end (the process
    // closed it); -1 when there is no pipe or it failed. It waits for the first bytes.
    void process_read(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t handle; rint32_t which; rptr_t buffer; rint32_t count; };
        args_t * args = ctx.args<args_t>();

        std::shared_ptr<__child_t> child = __child_of(*args->handle);
        if (child == nullptr)
        {
            ctx.return_<int32_t>(-1);
            return;
        }

        void * buffer = *args->buffer;
        int which = *args->which, count = *args->count;
        int result = -1;

        __process_blocking([&] {
            result = child->read(which, buffer, count);
        });

        ctx.return_<int32_t>(result);
    }

    // Process_Write(handle, buffer, count): the bytes that were written to the standard input, or -1.
    void process_write(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t handle; rptr_t buffer; rint32_t count; };
        args_t * args = ctx.args<args_t>();

        std::shared_ptr<__child_t> child = __child_of(*args->handle);
        if (child == nullptr)
        {
            ctx.return_<int32_t>(-1);
            return;
        }

        const void * buffer = *args->buffer;
        int count = *args->count;
        int result = -1;

        __process_blocking([&] {
            result = child->write(buffer, count);
        });

        ctx.return_<int32_t>(result);
    }

    // Process_CloseInput(handle): the standard input is closed (the process reads its end).
    void process_close_input(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t handle; };

        std::shared_ptr<__child_t> child = __child_of(*ctx.args<args_t>()->handle);
        if (child != nullptr)
            child->close_input();
    }

    // Process_Wait(handle, timeout): 1 when the process has ended, 0 when the time (milliseconds, -1 for ever) is over first.
    void process_wait(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t handle; rint32_t timeout; };
        args_t * args = ctx.args<args_t>();

        std::shared_ptr<__child_t> child = __child_of(*args->handle);
        if (child == nullptr)
        {
            ctx.return_<int32_t>(1);
            return;
        }

        int timeout = *args->timeout;
        int ended = 0;

        __process_blocking([&] {
            ended = child->wait(timeout)? 1 : 0;
        });

        ctx.return_<int32_t>(ended);
    }

    // Process_ExitCode(handle): the code of a process that has ended.
    void process_exit_code(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t handle; };

        std::shared_ptr<__child_t> child = __child_of(*ctx.args<args_t>()->handle);
        ctx.return_<int32_t>(child == nullptr? -1 : child->exit_code());
    }

    // Process_Kill(handle): the process and what it started are ended.
    void process_kill(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t handle; };

        std::shared_ptr<__child_t> child = __child_of(*ctx.args<args_t>()->handle);
        if (child != nullptr)
            child->kill();
    }

    // Process_Id(handle): the number of the process.
    void process_id(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t handle; };

        std::shared_ptr<__child_t> child = __child_of(*ctx.args<args_t>()->handle);
        ctx.return_<int32_t>(child == nullptr? 0 : child->id());
    }

    // Process_Close(handle): the handle is given back (the process goes on).
    void process_close(rtlib_context_t & ctx)
    {
        struct args_t { rint64_t handle; };

        std::lock_guard<std::mutex> guard(__children_mutex);
        __children.erase(*ctx.args<args_t>()->handle);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::rtlib


