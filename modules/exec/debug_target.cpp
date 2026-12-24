#include "exec_debug.h"
#include <rtlib.h>
#include <mm.h>

#include <mutex>
#include <unordered_map>
#include <sstream>

// The part of the debugger that is in the interpreter: it tells april_debug (include/modules/debug.h) which methods were made and when a statement is reached, and
// answers what it asks of the threads that are stopped (the stack, the variables). The protocol, the breakpoints and the steps are the library's.
namespace X_ROOT_NS::modules::exec {

    using namespace core;
    using namespace rt;

    namespace {

        // What the interpreter knows of a method that has debug information: its commands, and where its variables are.
        struct __method_data_t
        {
            command_t **                                    commands = nullptr;
            std::vector<std::pair<msize_t, rt_type_t *>>    locals;         // By the index of the variable (the offset in bytes from the base of the frame).
            std::vector<std::pair<msize_t, rt_type_t *>>    arguments;      // By the index of the argument (the offset in units under the base of the frame).
            std::vector<param_type_t>                       argument_kinds;
        };

        // A value that has children: where it is and what its type is.
        struct __child_ref_t
        {
            void *      address;
            rt_type_t * type;
            bool        is_reference;       // The address holds a reference to the object (not the object).
        };

        class __target_t : public debug::target_t
        {
        public:
            std::mutex                                                  mutex;
            std::unordered_map<exec_method_t *, __method_data_t>        methods;
            std::vector<__child_ref_t>                                  refs;
            executor_env_t *                                            env = nullptr;


            // The frames, as pairs of the stub and the place that it is at.
            struct __frame_t { __calling_stub_t * stub; command_t ** at; };

            std::vector<__frame_t> walk(command_execute_context_t & ctx)
            {
                std::vector<__frame_t> frames;
                rt_stack_unit_t * lp = ctx.stack.lp();
                command_t ** cur = ctx.current;

                for (;;)
                {
                    __calling_stub_t * stub = (__calling_stub_t *)lp - 1;
                    if (stub->method != nullptr)
                        frames.push_back({ stub, cur });

                    if (stub->current == nullptr)
                        break;

                    cur = stub->current;
                    lp = stub->lp;
                }

                return frames;
            }

            virtual int depth(void * thread) override
            {
                return (int)walk(*(command_execute_context_t *)thread).size();
            }

            virtual std::vector<debug::raw_frame_t> frames(void * thread) override
            {
                std::vector<debug::raw_frame_t> result;
                for (const __frame_t & frame : walk(*(command_execute_context_t *)thread))
                {
                    debug::raw_frame_t item;
                    item.method = frame.stub->method;
                    item.name = frame.stub->method->get_name();

                    auto it = methods.find(frame.stub->method);
                    if (it != methods.end() && it->second.commands != nullptr)
                        item.xil = (uint32_t)((frame.at - 1) - it->second.commands);

                    result.push_back(item);
                }

                return result;
            }

            int new_ref(const __child_ref_t & ref)
            {
                std::lock_guard<std::mutex> lock(mutex);

                // The references live while a thread is stopped: a program that stops many times does not keep them.
                if (refs.size() > 50000)
                    refs.clear();

                refs.push_back(ref);
                return (int)refs.size();
            }

            // The text of a value that is at an address.
            void format(rt_type_t * type, void * address, debug::variable_t & out)
            {
                out.type = (string_t)type->get_name(*env);
                out.reference = 0;

                try
                {
                    vtype_t vtype = type->get_vtype(*env);
                    std::wostringstream ss;

                    switch (vtype)
                    {
                        case vtype_t::int8_:    ss << (int)*(int8_t *)address; break;
                        case vtype_t::uint8_:   ss << (unsigned)*(uint8_t *)address; break;
                        case vtype_t::int16_:   ss << *(int16_t *)address; break;
                        case vtype_t::uint16_:  ss << *(uint16_t *)address; break;
                        case vtype_t::int32_:   ss << *(int32_t *)address; break;
                        case vtype_t::uint32_:  ss << *(uint32_t *)address; break;
                        case vtype_t::int64_:   ss << *(int64_t *)address; break;
                        case vtype_t::uint64_:  ss << *(uint64_t *)address; break;
                        case vtype_t::arch_int_:  ss << *(intptr_t *)address; break;
                        case vtype_t::arch_uint_: ss << *(uintptr_t *)address; break;
                        case vtype_t::float_:   ss << *(float *)address; break;
                        case vtype_t::double_:  ss << *(double *)address; break;
                        case vtype_t::bool_:    ss << (*(uint8_t *)address != 0? L"true" : L"false"); break;
                        case vtype_t::char_: {
                            rt_char_t c = *(rt_char_t *)address;
                            ss << L"'" << (wchar_t)c << L"' (" << (unsigned)c << L")";
                        }   break;
                        case vtype_t::ptr_:     ss << L"0x" << std::hex << *(uintptr_t *)address; break;
                        case vtype_t::string_: {
                            const rt_char_t * chars = rt_string_chars_of(*(void **)address);
                            if (chars == nullptr)
                                ss << L"null";
                            else
                            {
                                int32_t length = rt_string_length(chars);
                                string_t text;
                                for (int32_t k = 0; k < length && k < 200; k++)
                                    text.push_back((char_t)chars[k]);

                                ss << L"\"" << text << (length > 200? L"\"..." : L"\"");
                            }
                        }   break;
                        default: {
                            ttype_t ttype = type->get_ttype(*env);
                            if (ttype == ttype_t::enum_)
                            {
                                ss << *(int32_t *)address;
                            }
                            else if (ttype == ttype_t::struct_)
                            {
                                ss << L"{" << (string_t)type->get_name(*env) << L"}";
                                out.reference = new_ref({ address, type, false });
                            }
                            else
                            {
                                void * object = *(void **)address;
                                if (object == nullptr)
                                    ss << L"null";
                                else
                                {
                                    // The type of the object is the one that it has (a variable of a base type holds a derived object).
                                    rt_type_t * actual = mm::get_object_type(object);
                                    out.type = (string_t)actual->get_name(*env);
                                    if (actual->get_kind() == rt_type_kind_t::array)
                                        ss << L"{length=" << (int64_t)mm::get_array_length(object) << L"}";
                                    else
                                        ss << L"{" << out.type << L"}";

                                    out.reference = new_ref({ address, actual, true });
                                }
                            }
                        }   break;
                    }

                    out.value = ss.str();
                }
                catch (...)
                {
                    out.value = _T("<cannot be read>");
                }
            }

            virtual bool local(void * thread, int frame, int slot, debug::variable_t & out) override
            {
                std::vector<__frame_t> frames = walk(*(command_execute_context_t *)thread);
                if (frame < 0 || frame >= (int)frames.size())
                    return false;

                auto it = methods.find(frames[frame].stub->method);
                if (it == methods.end() || slot < 0 || slot >= (int)it->second.locals.size() || it->second.locals[slot].second == nullptr)
                    return false;

                // The variables are at the base of the frame, that is after the stub.
                void * address = (byte_t *)(frames[frame].stub + 1) + it->second.locals[slot].first;
                format(it->second.locals[slot].second, address, out);
                return true;
            }

            virtual bool argument(void * thread, int frame, int index, debug::variable_t & out) override
            {
                std::vector<__frame_t> frames = walk(*(command_execute_context_t *)thread);
                if (frame < 0 || frame >= (int)frames.size())
                    return false;

                auto it = methods.find(frames[frame].stub->method);
                if (it == methods.end() || index < 0 || index >= (int)it->second.arguments.size() || it->second.arguments[index].second == nullptr)
                    return false;

                // The arguments are under the stub of the frame (the stub is between them and the variables).
                rt_stack_unit_t * base = (rt_stack_unit_t *)frames[frame].stub;
                void * address = base - it->second.arguments[index].first;

                // A param that is passed by reference (ref, out) holds the address of the value.
                if (is_addr_param(it->second.argument_kinds[index]))
                    address = *(void **)address;

                format(it->second.arguments[index].second, address, out);
                return true;
            }

            virtual std::vector<debug::variable_t> children(void * thread, int reference) override
            {
                std::vector<debug::variable_t> result;

                __child_ref_t ref;
                {
                    std::lock_guard<std::mutex> lock(mutex);
                    if (reference < 1 || reference > (int)refs.size())
                        return result;

                    ref = refs[reference - 1];
                }

                try
                {
                    // The object that the reference points to: its fields are after the head (the reference points at them).
                    byte_t * object = (byte_t *)(ref.is_reference? *(void **)ref.address : ref.address);
                    if (object == nullptr)
                        return result;

                    if (ref.type->get_kind() == rt_type_kind_t::array)
                    {
                        // The items of an array (a multi-dimensional one is shown flat), one after another.
                        rt_type_t * item_type = ((rt_array_type_t *)ref.type)->element_type;
                        msize_t size = item_type->get_variable_size(*env);
                        int64_t length = mm::get_array_length((void *)object);

                        for (int64_t k = 0; k < length && k < 1000; k++)
                        {
                            debug::variable_t v;
                            v.name = _T("[") + string_t(std::to_wstring(k).c_str()) + _T("]");
                            format(item_type, object + k * size, v);
                            result.push_back(v);
                        }

                        return result;
                    }

                    rt_assembly_t * assembly = ref.type->get_assembly();

                    ref.type->each_field(*env, [&](ref_t, rt_field_base_t * field) {
                        debug::variable_t v;

                        rt_field_t * named = dynamic_cast<rt_field_t *>(field);
                        v.name = named != nullptr && assembly != nullptr? (string_t)assembly->get_name(named) : string_t(_T("<field>"));

                        assembly_analyzer_t analyzer(*env, assembly);
                        rt_type_t * type = field->get_field_type(analyzer,
                                    ref.type->get_kind() == rt_type_kind_t::generic? (rt_generic_type_t *)ref.type : nullptr);
                        if (type != nullptr)
                        {
                            format(type, object + field->offset, v);
                            result.push_back(v);
                        }

                        return true;
                    });
                }
                catch (...)
                {
                }

                return result;
            }
        };

        struct __host_t
        {
            int                 port = 0;
            debug::engine_t *   engine = nullptr;
            __target_t          target;
        };

        __host_t & __host()
        {
            static __host_t * host = [] {
                __host_t * h = new __host_t();
                const char * text = std::getenv("APRIL_DEBUG_PORT");
                h->port = text == nullptr? 0 : std::atoi(text);
                if (h->port > 0)
                    h->engine = debug::create_engine(&h->target, h->port);

                exec_zero_frames = h->engine != nullptr;

                return h;
            }();

            return *host;
        }

    }   // namespace

    ////////// ////////// ////////// ////////// //////////

    bool debug_active()
    {
        static const bool active = __host().engine != nullptr;
        return active;
    }

    void debug_instrument(command_creating_context_t & ctx, exec_method_t * method, command_t ** arr, size_t count)
    {
        __host_t & host = __host();
        host.target.env = &ctx.env;

        string_t assembly_name = ctx.current->get_name();
        const byte_t * bytes = nullptr;
        size_t length = 0;

        // (The same resource for the methods of an assembly: the engine reads it once.)
        static std::mutex resource_mutex;
        static std::map<string_t, std::pair<const byte_t *, size_t>> resources;
        {
            std::lock_guard<std::mutex> lock(resource_mutex);
            auto it = resources.find(assembly_name);
            if (it == resources.end())
            {
                if (!ctx.env.assemblies.find_resource(assembly_name + _T(".apdb"), &bytes, &length))
                    bytes = nullptr, length = 0;

                resources[assembly_name] = { bytes, length };
            }
            else
                bytes = it->second.first, length = it->second.second;
        }

        string_t key = string_t(method->method->get_host_type()->get_name(ctx.env)) + _T(".") + (string_t)method->method->get_name()
                     + _T("#") + std::to_wstring(count);

        // The tool of the tests and of the ones who make the debugger: APRIL_DEBUG_TRACE=1 tells what was made.
        static const bool trace = std::getenv("APRIL_DEBUG_TRACE") != nullptr;

        std::vector<debug::point_t *> points = host.engine->instrument(assembly_name, bytes, length, key, method, (uint32_t)count);
        if (trace)
            std::wcerr << L"debugger: " << key << L" " << points.size() << L" points" << std::endl;

        if (points.empty())
            return;

        // Where the variables are.
        __method_data_t data;
        data.commands = arr;

        for (int k = 0, n = ctx.locals_layout.count(); k < n; k++)
            data.locals.push_back({ ctx.locals_layout.offset_of(k), ctx.locals_layout.type_at(k) });

        for (int k = 0, n = ctx.params_layout.count(); k < n; k++)
        {
            msize_t offset = 0;
            param_type_t kind = param_type_t::default_;
            rt_type_t * type = ctx.params_layout.type_at(k, &offset, &kind);
            data.arguments.push_back({ ctx.params_layout.offset_of(k), type });
            data.argument_kinds.push_back(kind);
        }

        {
            std::lock_guard<std::mutex> lock(host.target.mutex);
            host.target.methods[method] = std::move(data);
        }

        for (debug::point_t * point : points)
            arr[point->xil] = new_debug_command(arr[point->xil], point);
    }

    void debug_hit(command_execute_context_t & ctx, debug::point_t * point)
    {

        __host().engine->hit(&ctx, point);
    }

    bool debug_locate(exec_method_t * method, command_t ** at, string_t & source, int & line)
    {
        __host_t & host = __host();
        if (host.engine == nullptr)
            return false;

        command_t ** commands = nullptr;
        {
            std::lock_guard<std::mutex> lock(host.target.mutex);
            auto it = host.target.methods.find(method);
            if (it == host.target.methods.end())
                return false;

            commands = it->second.commands;
        }

        return host.engine->locate(method, (uint32_t)((at - 1) - commands), source, line);
    }

    void debug_exception(command_execute_context_t & ctx, rt_ref_t exception)
    {
        if (!debug_active())
            return;

        // The message is the first field of the exception.
        string_t message;
        const rt_char_t * chars = rt_string_chars_of(*(void **)(void *)exception);
        if (chars != nullptr)
        {
            for (int32_t k = 0, n = rt_string_length(chars); k < n && k < 500; k++)
                message.push_back((char_t)chars[k]);
        }

        __host().engine->exception(&ctx, (string_t)mm::get_object_type(exception)->get_name(ctx.env), message);
    }

    void debug_start()
    {
        if (debug_active())
            __host().engine->start();
    }

    void debug_finish(int exit_code, bool unhandled)
    {
        if (debug_active())
            __host().engine->finish(exit_code, unhandled);
    }

}   // namespace X_ROOT_NS::modules::exec
