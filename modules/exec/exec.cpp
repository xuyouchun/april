#include <exec.h>
#include "parser.h"
#include "commands.h"
#include "utils.h"
#include "fusion.h"
#include "exec_debug.h"
#include <rtlib.h>

namespace X_ROOT_NS::modules::exec {

    using namespace core;
    using namespace rt;

    #define __Debug     0

    ////////// ////////// ////////// ////////// //////////

    // Execute error codes.
    X_ENUM_INFO(exec_error_code_t)

        // Assembly not found.
        X_D(assembly_not_found, _T("assembly '%1% not found"))

        // Assembly no entry point.
        X_D(assembly_no_entry_point, _T("assembly '%1%' has no entry point"))

        // Method no body.
        X_D(method_no_body, _T("method '%1% has no body"))

        // Internal function not found.
        X_D(internal_function_not_found, _T("internal funciton '%1%' not found"))

        // Method parse error: unexpected index.
        X_D(method_parse_error__unexpected_index, _T("method parse error: unexpected index"))

        // Switch table index overflow.
        X_D(switch_table_index_overflow, _T("switch table index overflow"))

        // Type not found.
        X_D(type_not_found, _T("type '%1%' not found"))

        // Xil block index out of range.
        X_D(xil_block_index_out_of_range, _T("xil block index out of range"))

        // The body of a method did not pass the verification.
        X_D(verify_failed, _T("the method '%1%' is not valid: %2%"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Execute environment codes.
    X_ENUM_INFO(exec_env_code_t)

        // At the end of commands.
        X_C(end,        _T("end"))

        // Raised by uncaughted exception.
        X_C(terminal,   _T("terminal"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // The action after finally block executed.
    X_ENUM_INFO(block_node_finally_action_t)
    
        // No action.
        X_C(default_,   _T("default_"))

        // Jump to next command.
        X_C(jmp_to_next_command,    _T("jmp_to_next_command"))

        // Executes following command.
        X_C(execute_following_command,  _T("execute_following_command"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////
    // exec_method_t

    // Constructor.
    template<typename _rt_method_t>
    exec_method_t::exec_method_t(executor_env_t & env, _rt_method_t * method)
    {
        _A(method != nullptr);

        this->method = method;
        __commands = nullptr;

        // _P(_T("--------------- METHOD:"), method->get_name());

        __method_parser = new method_parser_t(this, env, method);
        __commands_uninitialized = true;

        // The parser that reads the body, for the callers that inline this method.
        if constexpr (!std::is_same<_rt_method_t, rt_dynamic_method_t>::value)
        {
            __inline_parser_factory = [this, &env, method]() -> object_t * {
                method_parser_t * parser = new method_parser_t(this, env, method, true);
                parser->initialize();
                return parser;
            };
        }

        // The parser is made again when the method gets its superinstructions (it is deleted when the commands are made).
        if (fusion_mode() == fusion_mode_t::automatic)
        {
            __parser_factory = [this, &env, method]() -> object_t * {
                method_parser_t * parser = new method_parser_t(this, env, method, true);
                parser->initialize();
                return parser;
            };
        }
    }

    // Gets the superinstructions of a method.
    command_t ** exec_method_t::tier_up()
    {
        if (!__parser_factory || __tiered.exchange(true))
            return nullptr;

        try
        {
            method_parser_t * parser = (method_parser_t *)__parser_factory();
            command_t ** commands = parser->parse_commands(true);
            delete parser;

            if (commands != nullptr)
                __commands = commands;

            return commands;
        }
        catch (...)
        {
            return nullptr;
        }
    }

    // Makes the second version of the commands.
    bool exec_method_t::osr_upgrade()
    {
        if (osr == nullptr || !__inline_parser_factory)
            return false;

        int expected = 0;
        if (!osr->state.compare_exchange_strong(expected, 1))
            return osr->state.load() == 2;

        static const bool trace = std::getenv("APRIL_OSR_TRACE") != nullptr;

        try
        {
            method_parser_t * parser = (method_parser_t *)__inline_parser_factory();
            command_t ** commands = parser->parse_osr(osr);
            delete parser;

            if (commands != nullptr)
            {
                osr->commands = commands;
                __commands = commands;          // The next calls begin in the new commands.
                osr->state = 2;

                if (trace)
                    std::wcerr << L"osr: " << get_name() << L": the second version is made" << std::endl;

                return true;
            }

            if (trace)
                std::wcerr << L"osr: " << get_name() << L": nothing to replace" << std::endl;
        }
        catch (...)
        {
            if (trace)
                std::wcerr << L"osr: " << get_name() << L": the parse failed" << std::endl;
        }

        // The calls go to many methods: they do not count any more.
        osr->state = 3;

        for (exec_call_profile_t * profile : osr->profiles)
        {
            if (profile != nullptr)
                exec_osr_detach(profile);
        }

        return false;
    }

    // Makes a parser that only reads.
    object_t * exec_method_t::new_inline_parser()
    {
        return __inline_parser_factory? __inline_parser_factory() : nullptr;
    }

    // Initialize this executable method.
    void exec_method_t::initialize()
    {
        method_parser_t * parser = (method_parser_t *)__get_method_parser();
        parser->initialize();
    }

    // Returns method name.
    string_t exec_method_t::get_name() const
    {
        _A(method != nullptr);
        return method->get_name();
    }

    // Returns commands.
    command_t ** exec_method_t::get_commands()
    {
        if (__commands_uninitialized)
        {
            method_parser_t * parser = (method_parser_t *)__get_method_parser();
            __commands = parser->parse_commands();

            delete parser;
        }

        return __commands;
    }

    // Returns method parser.
    object_t * exec_method_t::__get_method_parser()
    {
        return (object_t *)((arch_uint_t)__method_parser & ~0x01);
    }

    // Converts to string.
    X_DEFINE_TO_STRING(exec_method_t)
    {
        return get_name();
    }

    // Deconstructor.
    exec_method_t::~exec_method_t()
    {
        if (__commands_uninitialized)
            delete __get_method_parser();
    }

    ////////// ////////// ////////// ////////// //////////
    // executor_env_t

    // Returns execute method of runtime method / generic method.
    template<typename _rt_method_t>
    exec_method_t * executor_env_t::__exec_method_of(_rt_method_t * method)
    {
        exec_method_t * exec_method = __from_cache(method);
        if (exec_method != nullptr)
            return exec_method;

        exec_method = memory_t::new_obj<exec_method_t>(memory, *this, method);
        __method_map[(void *)method] = exec_method;
        exec_method->initialize();

        return exec_method;
    }

    // Returns execute method of runtime method.
    exec_method_t * executor_env_t::exec_method_of(rt_method_t * method)
    {
        _A(method != nullptr);

        //_P(_T("exec_method_of: "), method->get_name());

        return __exec_method_of(method);
    }

    // Returns execute method of runtime generic method.
    exec_method_t * executor_env_t::exec_method_of(rt_generic_method_t * generic_method)
    {
        _A(generic_method != nullptr);

        /*
        _PF(_T("exec_method_of: %1%.%2%"),
            generic_method->host_type->get_name(*this), generic_method->get_name()
        );
        */

        return __exec_method_of(generic_method);
    }

    // Returns execute method of runtime dynamic method.
    exec_method_t * executor_env_t::exec_method_of(rt_dynamic_method_t * dynamic_method)
    {
        _A(dynamic_method != nullptr);

        /*
        _PF(_T("exec_method_of: %1%.%2%"),
            dynamic_method->get_host_type()->get_name(*this), dynamic_method->get_name()
        );
        */

        return __exec_method_of(dynamic_method);
    }

    // Returns execute method of runtime method or generic method.
    exec_method_t * executor_env_t::exec_method_of(rt_method_base_t * rt_method_base)
    {
        _A(rt_method_base != nullptr);

        switch (rt_method_base->this_type())
        {
            case rt_member_type_t::general:
                return exec_method_of((rt_method_t *)rt_method_base);

            case rt_member_type_t::generic:
                return exec_method_of((rt_generic_method_t *)rt_method_base);

            case rt_member_type_t::dynamic:
                return exec_method_of((rt_dynamic_method_t *)rt_method_base);

            default:
                X_UNEXPECTED(_T("unexpected member type when generate exec_method_t"));
        }
    }

    // Creates an array of command_t *.
    command_t ** executor_env_t::new_commands(size_t count)
    {
        return __command_heap.acquire(count);
    }

    // Creates an array of exec_method_block_t.
    exec_method_block_t * executor_env_t::new_blocks(size_t count)
    {
        return __method_block_heap.acquire(count);
    }

    #undef __CheckCache

    // Returns the object that holds the static fields of the type.
    rt_ref_t executor_env_t::static_data_of(rt_type_t * type)
    {
        auto it = __static_data_map.find(type);
        if (it != __static_data_map.end())
            return it->second;

        _A(static_heap != nullptr);

        type->pre_new(*this);
        rt_ref_t obj = static_heap->new_obj(type);
        __static_data_map[type] = obj;

        return obj;
    }

    // Returns the object that holds the thread static fields of the type for the running thread.
    rt_ref_t executor_env_t::thread_static_data_of(rt_type_t * type)
    {
        rtlib::thread_t * thread = rtlib::thread_manager_t::instance().current();
        int64_t id = thread != nullptr? thread->id() : 1;

        auto key = std::make_pair(id, type);

        auto it = __thread_static_map.find(key);
        if (it != __thread_static_map.end())
            return it->second;

        _A(static_heap != nullptr);

        type->pre_new(*this);
        rt_ref_t obj = static_heap->new_obj(type);
        __thread_static_map[key] = obj;

        return obj;
    }

    // Gets exec_method_t from cache, returns nullptr if not found.
    exec_method_t * executor_env_t::__from_cache(void * method)
    {
        auto it = __method_map.find((void *)method);
        if (it != __method_map.end())
            return it->second;

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////
    // executor_t

    // Ends the process with a stack overflow.
    void __stack_overflow()
    {
        std::wcerr << _T("Stack overflow.") << std::endl;
        std::exit(1);
    }

    namespace
    {
        // What the runtime library asks of the garbage collector while the program runs:
        //  * the strings that programs make (concatenation, Substring ...) are allocated in the heap as atomic spaces: the
        //    collector frees them when nothing points to them (a pointer to the characters, that are in the middle of the
        //    space, keeps it). Without this they were never freed;
        //  * System.GC and WeakReference;
        //  * the destructors: an object that has one is not freed when nothing reaches it, the collector queues it and asks
        //    (the flag of the yield) the thread that runs to run the destructor at its next safepoint (a call, a jump back).
        class __gc_services_scope_t
        {
        public:
            // `hosted`: the interpreter runs inside a native program (the compile of an editor): the program has its own collector and its own strings, the threads of the
            // program do not know this heap, so only the strings of the thread of the interpreter are made here, and nothing else of the program is replaced.
            __gc_services_scope_t(rt_heap_t * heap, executor_env_t & env, bool hosted = false)
            {
                __heap = heap;
                __env = &env;
                __hosted = hosted;

                if (hosted)
                {
                    rtlib::set_thread_string_allocator([](uint64_t bytes) -> void * {
                        return __heap->new_atomic((size_t)bytes);
                    });

                    return;
                }

                rtlib::set_string_allocator([](uint64_t bytes) -> void * {
                    return __heap->new_atomic((size_t)bytes);
                });

                rtlib::gc_services_t services;
                services.collect            = []() -> size_t { return __heap->collect(); };
                services.total_memory       = []() -> size_t { return __heap->total_memory(); };
                services.collection_count   = []() -> size_t { return __heap->collection_count(); };
                services.weak_new           = [](void * object) -> uint64_t { return __heap->weak_new(object); };
                services.weak_get           = [](uint64_t handle) -> void * { return __heap->weak_get(handle); };
                services.weak_free          = [](uint64_t handle) { __heap->weak_free(handle); };
                services.suppress_finalize  = [](void * object, bool suppress) { __heap->suppress_finalize(object, suppress); };
                rtlib::set_gc_services(&services);

                heap->set_finalizer_notify([]() {
                    rtlib::thread_yield_requested.store(true, std::memory_order_relaxed);
                });

                rtlib::set_safepoint_hook([]() { __run_finalizers(); });
            }

            ~__gc_services_scope_t()
            {
                if (__hosted)
                {
                    rtlib::set_thread_string_allocator(nullptr);
                    __heap = nullptr;
                    __env = nullptr;
                    return;
                }

                rtlib::set_safepoint_hook(nullptr);
                __heap->set_finalizer_notify(nullptr);
                rtlib::set_gc_services(nullptr);
                rtlib::set_string_allocator(nullptr);

                __heap = nullptr;
                __env = nullptr;
            }

        private:
            static inline rt_heap_t *       __heap = nullptr;
            static inline executor_env_t *  __env = nullptr;
            bool                            __hosted = false;

            // Runs the destructors of the objects that the collector queued: the destructor of the class, then the ones of its
            // base classes. A destructor runs in a context of its own (a thread host does the same); what it throws is lost.
            static void __run_finalizers()
            {
                static thread_local bool running = false;
                if (running || __heap == nullptr)
                    return;

                running = true;
                struct __reset_t { ~__reset_t() { running = false; } } reset;

                while (void * obj = __heap->take_finalizable())
                {
                    try
                    {
                        for (rt_type_t * t = *((rt_type_t **)obj - 1); t != nullptr; t = t->get_base_type(*__env))
                        {
                            ref_t method_ref = ref_t::null;
                            rt_method_base_t * destructor = nullptr;

                            t->each_method(*__env, [&](ref_t ref, rt_method_base_t * method_base) {
                                rt_method_t * method = dynamic_cast<rt_method_t *>(method_base);
                                if (method != nullptr && (*method)->trait == method_trait_t::destructor)
                                {
                                    method_ref = ref;
                                    destructor = method_base;
                                    return false;
                                }

                                return true;
                            });

                            if (destructor == nullptr)
                                continue;

                            command_creating_context_t creating_ctx(*__env, t->get_assembly(), t, destructor);

                            command_t * commands[] = {
                                new_push_ref_command(obj),
                                new_static_call_command(creating_ctx, method_ref),
                                new_end_command(),
                            };

                            command_execute_context_t exec_ctx(__heap, *__env);
                            execute_commands(exec_ctx, commands);
                        }
                    }
                    catch (...)
                    {
                        // A finalizer that fails does not stop the program.
                    }
                }
            }
        };

        // Runs the threads of the program: the method System.Threading.Thread.__Entry(thread) in a new context.
        class __thread_host_t : public rtlib::thread_host_t
        {
        public:
            __thread_host_t(executor_env_t & env, rt_heap_t * heap) : __env(env), __heap(heap)
            {
                __callback_owner = this;
                __live_hosts().push_back(this);
                rtlib::set_callback_dispatcher(&__dispatch_callback, this);
            }

            ~__thread_host_t()
            {
                auto & hosts = __live_hosts();
                hosts.erase(std::remove(hosts.begin(), hosts.end(), this), hosts.end());

                if (__callback_owner == this)
                {
                    rtlib::set_callback_dispatcher(nullptr);
                    __callback_owner = nullptr;
                }
            }

            // A function of C calls a callback of the program: System.Runtime.InteropServices.Callbacks.Dispatch(id, slots)
            // runs in a nested execution on the stack of the thread.
            void callback(int32_t id, void * slots)
            {
                rt_assembly_t * core_assembly = __env.get_core_assembly();
                rt_general_type_t * type = __env.get_core_type(_T("Runtime.InteropServices"), _T("Callbacks"), 0);

                ref_t dispatch_ref = ref_t::null;
                rt_method_base_t * dispatch_method = nullptr;

                type->each_method(__env, [&](ref_t ref, rt_method_base_t * method) {
                    if (string_t(method->get_name()) == _T("Dispatch"))
                    {
                        dispatch_ref = ref;
                        dispatch_method = method;
                        return false;
                    }

                    return true;
                });

                if (dispatch_method == nullptr)
                    throw _ED(exec_error_code_t::method_no_body, _T("System.Runtime.InteropServices.Callbacks.Dispatch"));

                command_creating_context_t creating_ctx(__env, core_assembly, type, dispatch_method);

                command_t * commands[] = {
                    new_push_int32_command(id),
                    new_push_ref_command(slots),
                    new_static_call_command(creating_ctx, dispatch_ref),
                    new_end_command(),
                };

                command_execute_context_t exec_ctx(__heap, __env);
                execute_commands(exec_ctx, commands);
            }

            virtual bool run(rtlib::thread_t * thread) override
            {
                rt_assembly_t * core_assembly = __env.get_core_assembly();
                rt_general_type_t * type = __env.get_core_type(_T("Threading"), _T("Thread"), 0);

                ref_t entry_ref = ref_t::null;
                rt_method_base_t * entry_method = nullptr;

                type->each_method(__env, [&](ref_t ref, rt_method_base_t * method) {
                    if (string_t(method->get_name()) == _T("__Entry"))
                    {
                        entry_ref = ref;
                        entry_method = method;
                        return false;
                    }

                    return true;
                });

                if (entry_method == nullptr)
                    throw _ED(exec_error_code_t::method_no_body, _T("System.Threading.Thread.__Entry"));

                command_creating_context_t creating_ctx(__env, core_assembly, type, entry_method);

                command_t * commands[] = {
                    new_push_ref_command(thread->entry()),
                    new_static_call_command(creating_ctx, entry_ref),
                    new_end_command(),
                };

                command_execute_context_t exec_ctx(__heap, __env);
                execute_commands(exec_ctx, commands);

                return !exec_ctx.unhandled;
            }

        private:
            executor_env_t &    __env;
            rt_heap_t *         __heap;

            static __thread_host_t * __callback_owner;

            // The instances that are alive (a callback of one that ended is ignored).
            static std::vector<__thread_host_t *> & __live_hosts()
            {
                static std::vector<__thread_host_t *> hosts;
                return hosts;
            }

            static void __dispatch_callback(int32_t id, void * slots)
            {
                // the instance that made the callback runs it (the one that was made last is the owner of the callbacks that have no context)
                __thread_host_t * host = (__thread_host_t *)rtlib::callback_context();
                if (host == nullptr)
                    host = __callback_owner;

                auto & hosts = __live_hosts();
                if (host != nullptr && std::find(hosts.begin(), hosts.end(), host) != hosts.end())
                    host->callback(id, slots);
            }
        };

        __thread_host_t * __thread_host_t::__callback_owner = nullptr;
    }

    // Executes commands.
    bool executor_t::execute()
    {
        rt_assembly_t * main_assembly = env.assemblies.load_main_assembly();
        rt_method_t * entry_point = main_assembly->get_entry_point();

        if (entry_point == nullptr)
            throw _ED(exec_error_code_t::assembly_no_entry_point, main_assembly);

        rt_type_t * host_type = entry_point->get_host_type();
        _A(host_type != nullptr);

        command_creating_context_t creating_ctx(env, main_assembly, host_type, entry_point);

        // The static constructors of the libraries (the assemblies that are not the main one) run first: the main assembly
        // calls its own at the beginning of its entry point.
        std::vector<command_t *> commands;

        auto add_static_constructors = [&](rt_assembly_t * assembly) {
            if (assembly == main_assembly)
                return;

            assembly->each_static_constructor([&](ref_t ref) {
                rt_general_type_t * host = assembly->get_host_by_method_ref(ref);
                rt_method_t * method = assembly->get_method(ref);

                command_creating_context_t ctor_ctx(env, assembly, host, method);
                commands.push_back(new_static_call_command(ctor_ctx, ref));
            });
        };

        // The libraries that the program refers to are loaded now: their static constructors run before the entry point.
        load_referenced_assemblies(env);

        // The core library first: the others use it.
        add_static_constructors(env.get_core_assembly());

        for (int k = 0; k < env.assemblies.count(); k++)
        {
            if (env.assemblies.at(k) != env.get_core_assembly())
                add_static_constructors(env.assemblies.at(k));
        }

        commands.push_back(new_static_call_command(creating_ctx, (*main_assembly)->entry_point));
        commands.push_back(new_end_command());

        // Lets the gc tell which parts of objects hold references.
        gc_type_resolver_scope_t gc_resolver_scope(__ctx.heap, env);

        // The strings are objects of System.String: the head of each one holds its type (the strings of the pool were made before).
        rt_general_type_t * string_type = env.get_core_type(_T(""), _T("String"), 0);
        string_type->pre_new(env);
        rt_set_string_type(string_type);
        __ctx.spool.set_string_type(string_type);

        // The runtime library asks the collector: strings, System.GC, WeakReference, destructors.
        __gc_services_scope_t gc_services_scope(__ctx.heap, env);

        env.static_heap = __ctx.heap;
        env.static_data_getter = [this](rt_type_t * type) { return env.static_data_of(type); };
        __ctx.heap->add_root_source(&env);

        // The program runs in the main thread; the other threads run when it gives them the lock.
        rtlib::thread_manager_t & threads = rtlib::thread_manager_t::instance();
        threads.attach_main();

        __thread_host_t thread_host(env, __ctx.heap);
        threads.set_host(&thread_host);

        command_execute_context_t exec_ctx(__ctx.heap, env);

        // The debugger (APRIL_DEBUG_PORT) waits for its client before the program runs.
        debug_start();
        execute_commands(exec_ctx, commands.data());

        // The program ends when the threads that are not in the background end.
        if (!exec_ctx.unhandled)
            threads.wait_for_foreground();

        debug_finish(rtlib::program_exit_code(), exec_ctx.unhandled);

        threads.set_host(nullptr);
        __ctx.heap->remove_root_source(&env);
        env.static_heap = nullptr;

        _A(exec_ctx.stack.bottom() == exec_ctx.stack.top() || exec_ctx.unhandled);
        return !exec_ctx.unhandled;
    }

    ////////// ////////// ////////// ////////// //////////

    // Appends a assembly.
    void exec_assemblies_t::append(rt_assembly_t * assembly, 
                                const string_t & package, const string_t & name)
    {
        _A(assembly != nullptr);

        string_t assembly_name = name;
        if (assembly_name.empty())
            assembly_name = assembly->get_name();

        __map[__key_t(package, assembly_name)] = assembly;
        __last = assembly;
    }

    // Gets a assembly by package and name.
    rt_assembly_t * exec_assemblies_t::get(const string_t & package, const string_t & name)
    {
        auto it = __map.find(__key_t(package, name));
        if (it == __map.end())
            return nullptr;

        return it->second;
    }

    ////////// ////////// ////////// ////////// //////////
    // The host of the languages that are written in April: the compiler (C++) calls the methods of System.Compiler.Languages.LanguageHost
    // (core_lib/System/Compiler/Languages/LanguageHost.cs) while it runs. The host prepares the interpreter as execute() does (the static
    // constructors of the libraries run, the collector and the threads are ready), and then runs a call at a time in the same context, so
    // what the languages keep (the objects of the languages, the static fields) lives as long as the host.

    namespace
    {
        class __language_host_t : public apl_language_host_t
        {
        public:
            __language_host_t(rt_context_t & ctx) : __ctx(ctx), __executor(ctx), __env(__executor.env)
            {
                __start();
            }

            ~__language_host_t() override
            {
                __stop();
            }

            // Finds the languages of the assemblies that were not looked at.
            virtual bool discover(std::vector<apl_language_t> & languages, apl_error_t & error) override
            {
                for (; __seen < __env.assemblies.count(); __seen++)
                {
                    rt_assembly_t * assembly = __env.assemblies.at(__seen);

                    int32_t found = 0;
                    if (!__call(_T("Discover"), { new_push_ref_command(rtlib::reflection_assembly_object(__env, assembly)) }, &found))
                        return __fail(error, _T("the languages cannot be found: an exception ended the call"));

                    if (found < 0)
                        return __take_error(error);

                    // The languages that were found now are the ones of this assembly.
                    if (found > 0)
                    {
                        int32_t total = 0;
                        if (!__call(_T("Count"), { }, &total))
                            return __fail(error, _T("the languages cannot be counted: an exception ended the call"));

                        while ((int32_t)__owners.size() < total)
                            __owners.push_back((string_t)assembly->get_name());
                    }
                }

                int32_t count = 0;
                if (!__call(_T("Count"), { }, &count))
                    return __fail(error, _T("the languages cannot be counted: an exception ended the call"));

                for (; __known < count; __known++)
                {
                    apl_language_t language;
                    language.index = __known;

                    if (!__call_string(_T("ClassNameOf"), __known, language.class_name) || !__call_string(_T("NameOf"), __known, language.name)
                            || !__call_string(_T("AliasesOf"), __known, language.aliases) || !__call_string(_T("InfoOf"), __known, language.info)
                            || !__call_string(_T("DocOf"), __known, language.doc))
                    {
                        return __fail(error, _T("the language cannot be read: an exception ended the call"));
                    }

                    // A library that was made before this has no SupportOf in its System: its languages have none.
                    try
                    {
                        __method(_T("SupportOf"));
                        if (!__call_string(_T("SupportOf"), __known, language.support))
                            return __fail(error, _T("the language cannot be read: an exception ended the call"));
                    }
                    catch (...)
                    {
                        language.support.clear();
                    }

                    language.assembly = __known < (int)__owners.size()? __owners[__known] : string_t();
                    languages.push_back(language);
                }

                return true;
            }

            virtual bool get_document(int index, int entry, string_t & text, apl_error_t & error) override
            {
                void * result = nullptr;
                if (!__call(_T("DocumentOf"), { new_push_int32_command(index), new_push_int32_command(entry) }, &result))
                    return __fail(error, _T("the document cannot be read: an exception ended the call"));

                if (result == nullptr)
                    return __fail(error, _T("the document is not found: the assembly has no such resource"));

                text = __to_string(result);
                return true;
            }

            virtual bool get_pattern(int index, string_t & text, apl_error_t & error) override
            {
                return __get_text(_T("PatternOf"), index, text, error);
            }

            virtual bool get_lexicon(int index, string_t & text, apl_error_t & error) override
            {
                return __get_text(_T("LexiconOf"), index, text, error);
            }

            virtual bool get_params(int index, string_t & text, apl_error_t & error) override
            {
                // A library that was made before the parameters has no ParamsOf in its System: its languages have none.
                try
                {
                    __method(_T("ParamsOf"));
                }
                catch (...)
                {
                    text.clear();
                    return true;
                }

                return __get_text(_T("ParamsOf"), index, text, error);
            }

            virtual bool get_pattern_variant(int index, int ordinal, string_t & text, apl_error_t & error) override
            {
                void * result = nullptr;
                if (!__call(_T("PatternVariantOf"), { new_push_int32_command(index), new_push_int32_command(ordinal) }, &result))
                    return __fail(error, _T("the pattern cannot be read: an exception ended the call"));

                if (result == nullptr)
                    return __take_error(error);

                text = __to_string(result);
                return true;
            }

            virtual bool adjust_completion(int index, const string_t & items, string_t & result, apl_error_t & error) override
            {
                // A library that was made before the completion has no CompleteWith in its System: its languages keep the items.
                try
                {
                    __method(_T("CompleteWith"));
                }
                catch (...)
                {
                    result = items;
                    return true;
                }

                void * text = nullptr;
                if (!__call(_T("CompleteWith"), { new_push_int32_command(index), new_push_ref_command((void *)items.c_str()),
                                                  new_push_int32_command((int32_t)items.length()) }, &text))
                {
                    return __fail(error, _T("the completion cannot run: an exception ended the call"));
                }

                if (text == nullptr)
                    return __take_error(error);

                result = __to_string(text);
                return true;
            }

            virtual bool translate(int index, const uint8_t * tree, size_t size, const apl_translate_info_t & info,
                                                                            string_t & text, apl_error_t & error) override
            {
                static_assert(sizeof(char_t) == 2, "the context is read by April as UTF-16");

                // The context: the fields, separated by the character 1 (LanguageContext.Parse), the code of the block is the last one.
                const char_t separator = (char_t)1;
                string_t context = info.file_path + separator + info.file_name + separator + info.assembly + separator
                    + string_convert<char, char_t>(std::to_string(info.form)) + separator + info.name + separator
                    + string_convert<char, char_t>(std::to_string(info.begin_line)) + separator
                    + string_convert<char, char_t>(std::to_string(info.begin_column)) + separator
                    + string_convert<char, char_t>(std::to_string(info.end_line)) + separator
                    + string_convert<char, char_t>(std::to_string(info.end_column)) + separator + info.text;

                // The memory of the tree and of the context: the code of April reads it while the call runs.
                void * result = nullptr;
                if (!__call(_T("TranslateWith"), { new_push_int32_command(index), new_push_ref_command((void *)tree),
                                                   new_push_int32_command((int32_t)size),
                                                   new_push_ref_command((void *)context.c_str()),
                                                   new_push_int32_command((int32_t)context.length()) }, &result))
                {
                    return __fail(error, _T("the translation cannot run: an exception ended the call"));
                }

                bool done = result != nullptr;
                if (done)
                    text = __to_string(result);
                else
                    __take_error(error);

                // The messages that come with it.
                void * messages = nullptr;
                if (__call(_T("TakeMessages"), { }, &messages) && messages != nullptr)
                    __read_messages(__to_string(messages), error.others);

                return done;
            }

        private:
            rt_context_t &      __ctx;
            executor_t          __executor;
            executor_env_t &    __env;
            int                 __seen = 0;
            int                 __known = 0;
            rtlib::thread_host_t * __previous_host = nullptr;
            bool                __attached = false;     // The thread was made for the host (a thread of the editor), not the one that runs the program.
            bool                __hosted = false;       // It runs inside a native program: the strings of this thread are its own.
            std::vector<string_t> __owners;     // The name of the assembly of each language that was found.

            std::unique_ptr<gc_type_resolver_scope_t>   __gc_resolver_scope;
            std::unique_ptr<__gc_services_scope_t>      __gc_services_scope;
            std::unique_ptr<__thread_host_t>            __thread_host;
            std::unique_ptr<command_execute_context_t>  __exec_ctx;

            rt_general_type_t *                         __type = nullptr;
            std::map<string_t, std::pair<ref_t, rt_method_base_t *>> __methods;

            // Prepares the interpreter: what executor_t::execute does before the entry point of the program.
            void __start()
            {
                __env.assemblies.load_main_assembly();
                load_referenced_assemblies(__env);

                // The static constructors of the libraries, the core library first.
                std::vector<command_t *> commands;

                auto add_static_constructors = [&](rt_assembly_t * assembly) {
                    assembly->each_static_constructor([&](ref_t ref) {
                        rt_general_type_t * host = assembly->get_host_by_method_ref(ref);
                        rt_method_t * method = assembly->get_method(ref);

                        command_creating_context_t ctor_ctx(__env, assembly, host, method);
                        commands.push_back(new_static_call_command(ctor_ctx, ref));
                    });
                };

                add_static_constructors(__env.get_core_assembly());

                for (int k = 0; k < __env.assemblies.count(); k++)
                {
                    if (__env.assemblies.at(k) != __env.get_core_assembly())
                        add_static_constructors(__env.assemblies.at(k));
                }

                commands.push_back(new_end_command());

                __gc_resolver_scope.reset(new gc_type_resolver_scope_t(__ctx.heap, __env));

                rt_general_type_t * string_type = __env.get_core_type(_T(""), _T("String"), 0);
                string_type->pre_new(__env);
                // Inside a native program (it has its own allocator of strings) the strings of the interpreter are the ones of this thread only.
                __hosted = rtlib::has_string_allocator();
                if (__hosted)
                    rt_use_local_strings(true);

                rt_set_string_type(string_type);
                __ctx.spool.set_string_type(string_type);

                __gc_services_scope.reset(new __gc_services_scope_t(__ctx.heap, __env, __hosted));

                __env.static_heap = __ctx.heap;
                __env.static_data_getter = [this](rt_type_t * type) { return __env.static_data_of(type); };
                __ctx.heap->add_root_source(&__env);

                __attached = rtlib::thread_manager_t::instance().current() == nullptr;
                rtlib::thread_manager_t::instance().attach_main();

                // The threads that this thread starts are run by the interpreter; the host of the manager (a native program in this process starts its threads with it) is not touched.
                __thread_host.reset(new __thread_host_t(__env, __ctx.heap));
                __previous_host = rtlib::thread_manager_t::instance().set_local_host(__thread_host.get());

                __exec_ctx.reset(new command_execute_context_t(__ctx.heap, __env));
                execute_commands(*__exec_ctx, commands.data());
            }

            void __stop()
            {
                rtlib::thread_manager_t::instance().set_local_host(__previous_host);
                __ctx.heap->remove_root_source(&__env);
                __env.static_heap = nullptr;

                __exec_ctx.reset();
                __thread_host.reset();
                __gc_services_scope.reset();
                __gc_resolver_scope.reset();

                if (__hosted)
                    rt_use_local_strings(false);

                // The thread that runs the analysis holds the global lock of the threads until here: the threads of a program that runs in this process wait for it.
                if (__attached)
                    rtlib::thread_manager_t::instance().detach_current();
            }

            // Finds a method of LanguageHost.
            std::pair<ref_t, rt_method_base_t *> __method(const string_t & name)
            {
                auto it = __methods.find(name);
                if (it != __methods.end())
                    return it->second;

                if (__type == nullptr)
                    __type = __env.get_core_type(_T("Compiler.Languages"), _T("LanguageHost"), 0);

                std::pair<ref_t, rt_method_base_t *> found(ref_t::null, nullptr);

                __type->each_method(__env, [&](ref_t ref, rt_method_base_t * method) {
                    if (string_t(method->get_name()) == name)
                    {
                        found = std::make_pair(ref, method);
                        return false;
                    }

                    return true;
                });

                if (found.second == nullptr)
                    throw _ED(exec_error_code_t::method_no_body, string_t(_T("System.Compiler.Languages.LanguageHost.")) + name);

                return __methods[name] = found;
            }

            // Calls a static method of LanguageHost: the commands push the arguments, the result (an Int32 or a reference) is kept.
            // False when an exception that nothing caught ended the call.
            bool __run(const string_t & name, std::vector<command_t *> commands, command_t * pop)
            {
                std::pair<ref_t, rt_method_base_t *> method = __method(name);
                command_creating_context_t creating_ctx(__env, __env.get_core_assembly(), __type, method.second);

                commands.push_back(new_static_call_command(creating_ctx, method.first));
                if (pop != nullptr)
                    commands.push_back(pop);

                commands.push_back(new_end_command());

                execute_commands(*__exec_ctx, commands.data());
                return !__exec_ctx->unhandled;
            }

            bool __call(const string_t & name, std::vector<command_t *> args, int32_t * result)
            {
                return __run(name, args, new_pop_int32_command(result));
            }

            bool __call(const string_t & name, std::vector<command_t *> args, void ** result)
            {
                return __run(name, args, new_pop_ref_command(result));
            }

            // Calls a method that has the number of a language, and returns a string.
            bool __call_string(const string_t & name, int index, string_t & text)
            {
                void * result = nullptr;
                if (!__call(name, { new_push_int32_command(index) }, &result))
                    return false;

                text = __to_string(result);
                return true;
            }

            bool __get_text(const string_t & name, int index, string_t & text, apl_error_t & error)
            {
                void * result = nullptr;
                if (!__call(name, { new_push_int32_command(index) }, &result))
                    return __fail(error, string_t(_T("the call of ")) + name + _T(" cannot run: an exception ended the call"));

                if (result == nullptr)
                    return __take_error(error);

                text = __to_string(result);
                return true;
            }

            // The text of a String of April.
            static string_t __to_string(void * object)
            {
                const rt_char_t * chars = rt_string_chars_of(object);
                int32_t length = rt_string_length(chars);

                string_t text;
                text.reserve(length);

                for (int32_t k = 0; k < length; k++)
                    text.push_back((char_t)chars[k]);

                return text;
            }

            // The messages that LanguageHost.TakeMessages wrote: level, line, column and text separated by the character 2; the messages by the character 1.
            static void __read_messages(const string_t & text, std::vector<apl_message_t> & messages)
            {
                size_t start = 0;
                while (start <= text.length() && !text.empty())
                {
                    size_t end = text.find((char_t)1, start);
                    if (end == string_t::npos || end > text.length())
                        end = text.length();

                    string_t item = text.substr(start, end - start);
                    start = end + 1;

                    // level, line, column, text: the text may have the character 2 (it is the rest).
                    std::vector<string_t> fields;
                    size_t from = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        size_t at = item.find((char_t)2, from);
                        if (at == string_t::npos || at > item.length())
                            break;

                        fields.push_back(item.substr(from, at - from));
                        from = at + 1;
                    }

                    if (fields.size() < 3)
                        continue;

                    apl_message_t message;
                    message.level = fields[0] == _T("E")? 0 : fields[0] == _T("W")? 1 : 2;
                    message.line = std::atoi(string_convert<char_t, char>(fields[1]).c_str());
                    message.column = std::atoi(string_convert<char_t, char>(fields[2]).c_str());
                    message.message = item.substr(from);
                    messages.push_back(message);
                }
            }

            // The error of the last call that failed (it is asked before it is taken: it is forgotten then).
            bool __take_error(apl_error_t & error)
            {
                int32_t line = 0, column = 0;
                void * message = nullptr;

                if (!__call(_T("ErrorLine"), { }, &line) || !__call(_T("ErrorColumn"), { }, &column)
                        || !__call(_T("TakeError"), { }, &message))
                {
                    return __fail(error, _T("the error of a language cannot be read: an exception ended the call"));
                }

                error.message = __to_string(message);
                error.line = line;
                error.column = column;

                return false;
            }

            static bool __fail(apl_error_t & error, const string_t & message)
            {
                error.message = message;
                error.line = error.column = 0;
                return false;
            }
        };
    }

    // Makes the host of the languages that are written in April.
    apl_language_host_t * create_language_host(rt_context_t & ctx)
    {
        return new __language_host_t(ctx);
    }

    ////////// ////////// ////////// ////////// //////////

    // Executes with specified context.
    bool execute(rt_context_t & ctx)
    {
        return executor_t(ctx).execute();
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::exec

