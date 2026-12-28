
#include <rtlib.h>
#include "native_abi.h"
#include "native_gc.h"
#include <os_crash.h>
#include <reflect_index.h>

#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <mutex>

// Native runtime support: linked into every program compiled by the native back end.

namespace X_ROOT_NS::modules::native {

    using namespace rtlib;

    namespace
    {
        // The rtlib context carries an assembly analyzer, which only a few functions
        // use (Tuple_SetRange, Tuple_GetCount, Reflection_GetTypeName). The native
        // back end rejects calls to them at compile time, until metadata is
        // available to native programs. For all other functions the reference below
        // is never dereferenced, so it is fine that no analyzer lives in this storage.
        alignas(assembly_analyzer_t) unsigned char __no_analyzer[sizeof(assembly_analyzer_t)];
    }

    namespace
    {
        // The variable of the pending exception of each thread, for the programs that start threads (the code of such a program
        // asks it by april_native_exception_slot); the others have one variable, in the program.
        thread_local void * __tls_exception = nullptr;

        // The function that a thread runs: System.Threading.Thread.__Entry of the program.
        void (* __thread_entry)(void *) = nullptr;
        void (* __callback_dispatch)(int32_t, void *) = nullptr;

        void __run_callback(int32_t id, void * slots)
        {
            if (__callback_dispatch != nullptr)
                __callback_dispatch(id, slots);
        }

        april_native_gc::thread_record_t * __record_of(thread_t * thread)
        {
            return (april_native_gc::thread_record_t *)thread->host_data;
        }

        // A thread that stops keeps its stack, its registers (its exception is read from its variable), for the collector.
        void __thread_attached(thread_t * thread, void * stack_base)
        {
            thread->host_data = april_native_gc::attach_thread(stack_base, &__tls_exception);
        }

        void __thread_stopping(thread_t * thread)
        {
            if (__record_of(thread) != nullptr)
                april_native_gc::thread_stopping(__record_of(thread));
        }

        void __thread_resumed(thread_t * thread)
        {
            if (__record_of(thread) != nullptr)
                april_native_gc::thread_resumed(__record_of(thread));
        }

        void __thread_detached(thread_t * thread)
        {
            if (__record_of(thread) != nullptr)
                april_native_gc::detach_thread(__record_of(thread));

            thread->host_data = nullptr;
        }

        thread_switch_hooks_t __hooks = {
            __thread_attached, __thread_stopping, __thread_resumed, __thread_detached
        };

        // Runs a thread of the program.
        class __thread_host_t : public thread_host_t
        {
        public:
            virtual bool run(thread_t * thread) override
            {
                if (__thread_entry == nullptr)
                    return false;

                __thread_entry(thread->entry());

                // An exception that nothing catches ends the program.
                if (__tls_exception != nullptr)
                {
                    std::fputs("native: unhandled exception\n", stderr);
                    return false;
                }

                return true;
            }

            // The code of the threads runs in parallel.
            virtual bool parallel() override { return true; }
        };

        __thread_host_t __host;

        // The objects that hold the thread static fields: (thread id, descriptor of the class) to the object.
        std::map<std::pair<int64_t, void *>, void *> & __thread_statics()
        {
            static std::map<std::pair<int64_t, void *>, void *> table;
            return table;
        }
    }

    // System.GC and WeakReference: the services that the runtime library asks of the collector. The destructors run after a
    // collection, on the thread that allocates (april_native_new_*) or that calls GC.Collect; ReRegisterForFinalize does nothing
    // in a native program (the function of the object is not kept after it is suppressed).
    void __install_gc_services()
    {
        static rtlib::gc_services_t services;
        services.collect            = []() -> size_t { return april_native_gc::collect(); };
        services.total_memory       = []() -> size_t { return april_native_gc::total_memory(); };
        services.collection_count   = []() -> size_t { return april_native_gc::collection_count(); };
        services.weak_new           = [](void * object) -> uint64_t { return april_native_gc::weak_new(object); };
        services.weak_get           = [](uint64_t handle) -> void * { return april_native_gc::weak_get(handle); };
        services.weak_free          = [](uint64_t handle) { april_native_gc::weak_free(handle); };
        services.suppress_finalize  = [](void * object, bool suppress) {
            if (suppress)
                april_native_gc::suppress_finalizer(object);
        };

        rtlib::set_gc_services(&services);
    }

    // Whether the threads allocate from their own runs of cells (no lock for most of the objects): when the program has threads, or always
    // when the environment says so (APRIL_GC_SPANS=1, to test the runs with the programs that have no thread).
    static bool __spans_always = false;

    static inline bool __spans_on()
    {
        return __spans_always || rtlib::thread_parallel.load(std::memory_order_relaxed);
    }

}   // namespace X_ROOT_NS::modules::native

extern "C" {

    void april_native_init(void * stack_base)
    {
        april_native_gc::init(stack_base);

        {
            const char * spans = std::getenv("APRIL_GC_SPANS");
            X_ROOT_NS::modules::native::__spans_always = spans != nullptr && *spans == '1';
        }

        // The arrays that the calls of C read are the ones of the native programs.
        X_ROOT_NS::modules::rtlib::set_native_array_layout(true);

        // The program is the main thread.
        using namespace X_ROOT_NS::modules;
        rtlib::set_thread_switch_hooks(&native::__hooks);

        rtlib::thread_manager_t & threads = rtlib::thread_manager_t::instance();
        threads.set_host(&native::__host);

        // A collection stops the threads that run in parallel.
        april_native_gc::set_world_hooks(
            []() { rtlib::thread_manager_t::instance().stop_world(); },
            []() { rtlib::thread_manager_t::instance().resume_world(); }
        );

        // The objects of the threads that have not ended (System.Threading.Thread) are roots.
        april_native_gc::set_root_provider([](void (* mark)(void *)) {
            rtlib::thread_manager_t::instance().each_gc_root([mark](void * obj) { mark(obj); });

            for (auto & it : native::__thread_statics())
                mark(it.second);
        });
        threads.attach_main(stack_base);

        // The wide streams write UTF-8: a character that is not ASCII would stop them, else.
        std::locale utf8 = X_ROOT_NS::utf8_locale();
        std::wcout.imbue(utf8);
        std::wcerr.imbue(utf8);

        // The strings that programs make (e.g. concatenation) are collected like objects:
        // they hold no references, and the references to them point to their start.
        // The functions that make them do not take the lock of the runtime (rtlib::is_lock_free_libfunc): the allocation does.
        X_ROOT_NS::modules::rtlib::set_string_allocator([](uint64_t bytes) -> void * {
            bool spans = X_ROOT_NS::modules::native::__spans_on();
            if (spans)
            {
                if (void * p = april_native_gc::alloc_fast(bytes, false))
                    return p;
            }

            X_ROOT_NS::modules::rtlib::runtime_guard_t guard;
            return april_native_gc::alloc(bytes, false, spans);
        });

        // System.GC and WeakReference.
        X_ROOT_NS::modules::native::__install_gc_services();
    }

    void * april_native_exception_slot()
    {
        return &X_ROOT_NS::modules::native::__tls_exception;
    }

    void april_native_set_args(int32_t argc, void * argv)
    {
        std::vector<std::string> arguments;
        for (int32_t k = 0; k < argc; k++)
            arguments.push_back(((char **)argv)[k]);

        X_ROOT_NS::modules::rtlib::set_program_arguments(arguments);
    }

    int32_t april_native_exit_code()
    {
        return (int32_t)X_ROOT_NS::modules::rtlib::program_exit_code();
    }

    void april_native_shutdown()
    {
        X_ROOT_NS::modules::rtlib::runtime_guard_t guard;

        // The program ends when the threads that are not in the background end.
        X_ROOT_NS::modules::rtlib::thread_manager_t::instance().wait_for_foreground();

        april_native_gc::shutdown();
    }

    void * april_native_thread_static(int64_t size, void * descriptor)
    {
        using namespace X_ROOT_NS::modules;

        rtlib::runtime_guard_t guard;

        // A table of the objects of the threads, in the order of the keys: the collector reads the values.
        rtlib::thread_t * thread = rtlib::thread_manager_t::instance().current();
        int64_t id = thread != nullptr? thread->id() : 1;

        auto key = std::make_pair(id, descriptor);

        auto & table = native::__thread_statics();
        auto it = table.find(key);
        if (it != table.end())
            return it->second;

        void * object = april_native_new_object((uint64_t)size, descriptor);
        table[key] = object;

        return object;
    }

    int64_t april_native_thread_start(void * entry, void * thread, int8_t background)
    {
        using namespace X_ROOT_NS::modules;

        // The first thread of the program makes the threads parallel: the guard (that did nothing) ends it.
        rtlib::runtime_guard_t guard;

        native::__thread_entry = (void (*)(void *))entry;
        return rtlib::thread_manager_t::instance().start(thread, background != 0)->id();
    }

    void april_native_set_callback(void * dispatch)
    {
        X_ROOT_NS::modules::native::__callback_dispatch = (void (*)(int32_t, void *))dispatch;
        X_ROOT_NS::modules::rtlib::set_callback_dispatcher(&X_ROOT_NS::modules::native::__run_callback);
    }

    volatile uint8_t * april_native_yield_flag()
    {
        return (volatile uint8_t *)&X_ROOT_NS::modules::rtlib::thread_yield_requested;
    }

    void april_native_safepoint()
    {
        X_ROOT_NS::modules::rtlib::thread_safepoint();
    }

    void april_native_add_root(void ** slot)
    {
        april_native_gc::add_root(slot);
    }

    void april_native_add_assembly(void * table)
    {
        X_ROOT_NS::modules::rtlib::native_add_assembly(table);
    }

    namespace
    {
        // The resources of the program: name, bytes.
        std::map<std::wstring, std::pair<const unsigned char *, size_t>> & __resources()
        {
            static std::map<std::wstring, std::pair<const unsigned char *, size_t>> resources;
            return resources;
        }

        bool __find_native_resource(const X_ROOT_NS::string_t & name, const X_ROOT_NS::byte_t ** bytes, uint64_t * length)
        {
            auto & resources = __resources();
            auto it = resources.find(std::wstring(name.begin(), name.end()));
            if (it == resources.end())
                return false;

            *bytes  = it->second.first;
            *length = it->second.second;

            return true;
        }
    }

    static thread_local std::string __dllimport_message;

    void april_native_set_exception_message(void * exception)
    {
        using namespace X_ROOT_NS::modules;

        // The message is the first field of an exception (Exception.__message): a string of the runtime.
        if (exception != nullptr)
            *(void **)exception = rt::rt_string_object_of(rtlib::new_rt_string(X_ROOT_NS::string_convert<char, X_ROOT_NS::char_t>(__dllimport_message)));
    }

    int32_t april_native_dllimport(april_native_dllimport_t * descriptor, void * units)
    {
        using namespace X_ROOT_NS::modules;

        static std::mutex __mutex;
        {
            std::lock_guard<std::mutex> lock(__mutex);

            if (descriptor->target == nullptr)
            {
                descriptor->target = rtlib::make_native_call_from(descriptor->library, descriptor->entry,
                                                                  descriptor->utf16 != 0, descriptor->signature);
            }
        }

        rtlib::native_call_target_t * target = (rtlib::native_call_target_t *)descriptor->target;
        int error = rtlib::native_call(target, (X_ROOT_NS::modules::rt_stack_unit_t *)units);

        if (error != 0)
            __dllimport_message = rtlib::native_call_message(target, error);

        if (error != 0 && std::getenv("APRIL_FFI_VERBOSE"))
            std::fprintf(stderr, "%s\n", rtlib::native_call_message(target, error).c_str());

        return error;
    }

    static void * __native_string_type = nullptr;

    void april_native_set_string_type(void * type)
    {
        __native_string_type = type;
        X_ROOT_NS::modules::rt::rt_set_string_type(type);
    }

    void april_native_add_resource(const char * name, const void * data, int64_t size)
    {
        X_ROOT_NS::string_t host = X_ROOT_NS::string_convert<char, X_ROOT_NS::char_t>(std::string(name));

        __resources()[std::wstring(host.begin(), host.end())] =
            std::make_pair((const unsigned char *)data, (size_t)size);

        X_ROOT_NS::modules::rtlib::register_program_resource(name, data, (size_t)size);
        X_ROOT_NS::modules::rtlib::set_resource_finder(__find_native_resource);
    }

    void * april_native_find_libfunc(const char * name)
    {
        using namespace X_ROOT_NS;

        if (name == nullptr)
            return nullptr;

        return (void *)modules::rtlib::get_libfunc(
            string_convert<char, char_t>(name).c_str()
        );
    }

    void * april_native_new_object(uint64_t size, void * type)
    {
        // A header of 16 bytes keeps the objects aligned; the type is its last word.
        // An object without fields still owns a byte: a reference points to its payload, which
        // must not be the end of the block, or the collector takes it for the next block.
        size_t bytes = (size_t)(size > 0? size : 1) + 16;
        bool spans = X_ROOT_NS::modules::native::__spans_on();

        // The next cell of the run of the thread: no lock.
        if (spans)
        {
            if (char * q = (char *)april_native_gc::alloc_fast(bytes, true))
            {
                *(void **)(q + 8) = type;
                return q + 16;
            }
        }

        X_ROOT_NS::modules::rtlib::runtime_guard_t guard;

        char * p = (char *)april_native_gc::alloc(bytes, true, spans);

        *(void **)(p + 8) = type;

        // The destructors of the objects that the collection (this allocation made it, maybe) found.
        april_native_gc::run_finalizers();

        return p + 16;
    }

    void * april_native_new_finalizable(uint64_t size, void * type, void * finalizer)
    {
        X_ROOT_NS::modules::rtlib::runtime_guard_t guard;

        char * p = (char *)april_native_gc::alloc((size_t)(size > 0? size : 1) + 16, true,
                                                  X_ROOT_NS::modules::native::__spans_on());

        *(void **)(p + 8) = type;
        april_native_gc::register_finalizer(p + 16, (void (*)(void *))finalizer);

        april_native_gc::run_finalizers();

        return p + 16;
    }

    void * april_native_new_array(int64_t element_size, int32_t dimension,
                                  const int32_t * lengths, void * type, int32_t has_refs)
    {
        int64_t total = 1;
        for (int32_t k = 0; k < dimension; k++)
        {
            // A negative or too large length: the program raises OutOfRangeException.
            if (lengths[k] < 0)
                return nullptr;

            total *= lengths[k];
            if (total * element_size > 0x7fffffffLL)
                return nullptr;
        }

        size_t header = (16 + 4 * (size_t)dimension + 15) / 16 * 16;
        size_t bytes = header + (size_t)(total * element_size) + 1;
        bool spans = X_ROOT_NS::modules::native::__spans_on();

        // The block that holds the type, the lengths and the elements.
        auto finish = [&](char * p) -> void * {
            char * array = p + header;
            *(void **)(array - 8) = type;
            *(int32_t *)(array - 12) = dimension;
            *(int32_t *)(array - 16) = (int32_t)total;

            int32_t * dims = (int32_t *)(array - 16 - 4 * (size_t)dimension);
            for (int32_t k = 0; k < dimension; k++)
                dims[k] = lengths[k];

            return array;
        };

        // The next cell of the run of the thread: no lock.
        if (spans)
        {
            if (char * q = (char *)april_native_gc::alloc_fast(bytes, has_refs != 0))
                return finish(q);
        }

        X_ROOT_NS::modules::rtlib::runtime_guard_t guard;

        void * array = finish((char *)april_native_gc::alloc(bytes, has_refs != 0, spans));
        april_native_gc::run_finalizers();

        return array;
    }

    // The descriptor of the String of this program, as it was given at the start. When an interpreter runs in the same process (the program loads an assembly, the language
    // plugins run), it sets its own type as the head of the strings that the library functions of C++ make (rt_string_type_slot): such a string holds a type that is not a
    // descriptor of the program, and the checks of the runtime (casts, reflection, the table of the interfaces) would read nonsense from it.

    // The descriptor of an object: what its head holds, except for the strings that the runtime made, that are the String of the program.
    static inline void * __type_of(const void * object)
    {
        void * type = *(void **)((const char *)object - 8);
        if (type != nullptr && __native_string_type != nullptr && type == X_ROOT_NS::modules::rt::rt_string_type_slot())
            return __native_string_type;

        return type;
    }

    // Ends the program for an error of the runtime; the reason goes to the error output and to the report of the failures (os_crash.h).
    static void __native_fail(const std::string & reason, int code)
    {
        std::fputs(("native: " + reason + "\n").c_str(), stderr);
        std::fflush(stderr);
        X_ROOT_NS::os::fail_process("native: " + reason, code);
    }

    // The text of a string object (null: empty).
    static std::string __string_text(const void * object)
    {
        if (object == nullptr)
            return std::string();

        const auto * chars = X_ROOT_NS::modules::rt::rt_string_chars_of(object);
        int32_t length = X_ROOT_NS::modules::rt::rt_string_length(chars);
        std::string text;
        for (int32_t i = 0; i < length && i < 600; i++)
        {
            uint32_t c = chars[i];
            if (c >= 0xd800 && c < 0xdc00 && i + 1 < length)
                c = 0x10000 + ((c - 0xd800) << 10) + (chars[++i] - 0xdc00);

            if (c < 0x80)
                text += (char)c;
            else if (c < 0x800)
                { text += (char)(0xc0 | (c >> 6)); text += (char)(0x80 | (c & 0x3f)); }
            else if (c < 0x10000)
                { text += (char)(0xe0 | (c >> 12)); text += (char)(0x80 | ((c >> 6) & 0x3f)); text += (char)(0x80 | (c & 0x3f)); }
            else
                { text += (char)(0xf0 | (c >> 18)); text += (char)(0x80 | ((c >> 12) & 0x3f)); text += (char)(0x80 | ((c >> 6) & 0x3f)); text += (char)(0x80 | (c & 0x3f)); }
        }

        return text;
    }

    void * april_native_array_element(void * array, const int32_t * indices,
                                      int32_t dimension, int64_t element_size)
    {
        if (array == nullptr)
        {
            __native_fail("null reference", 1);
        }

        // A one dimensional access is by the index among all the elements, also to an
        // array of more dimensions (like the interpreter does, e.g. Array<T>.this[]).
        if (dimension == 1)
            return april_native_array_linear_element(array, indices[0], element_size);

        const int32_t * dims = (const int32_t *)((char *)array - 16 - 4 * (size_t)dimension);

        int64_t index = 0;
        for (int32_t k = 0; k < dimension; k++)
            index = index * dims[k] + indices[k];

        // Only the position is checked, not the index of each dimension (like the interpreter).
        if (index < 0 || index >= *(int32_t *)((char *)array - 16))
        {
            __native_fail("index out of range", 1);
        }

        return (char *)array + index * element_size;
    }

    void * april_native_array_try_element(void * array, const int32_t * indices,
                                          int32_t dimension, int64_t element_size)
    {
        if (array == nullptr)
            return nullptr;

        // One dimension: the index among all the elements, like april_native_array_element.
        if (dimension == 1)
        {
            if (indices[0] < 0 || indices[0] >= *(int32_t *)((char *)array - 16))
                return nullptr;

            return (char *)array + (int64_t)indices[0] * element_size;
        }

        const int32_t * dims = (const int32_t *)((char *)array - 16 - 4 * (size_t)dimension);

        int64_t index = 0;
        for (int32_t k = 0; k < dimension; k++)
            index = index * dims[k] + indices[k];

        // Only the position is checked, not the index of each dimension (like the interpreter).
        if (index < 0 || index >= *(int32_t *)((char *)array - 16))
            return nullptr;

        return (char *)array + index * element_size;
    }

    void * april_native_array_linear_element(void * array, int32_t index, int64_t element_size)
    {
        if (array == nullptr)
        {
            __native_fail("null reference", 1);
        }

        if (index < 0 || index >= *(int32_t *)((char *)array - 16))
        {
            __native_fail("index out of range", 1);
        }

        return (char *)array + (int64_t)index * element_size;
    }

    int32_t april_native_array_length(void * array)
    {
        return *(int32_t *)((char *)array - 16);
    }

    int32_t april_native_array_rank(void * array)
    {
        return *(int32_t *)((char *)array - 12);
    }

    int32_t april_native_array_length_of_dimension(void * array, int32_t dimension)
    {
        int32_t rank = april_native_array_rank(array);
        if (dimension < 0 || dimension >= rank)
        {
            __native_fail("dimension out of range", 1);
        }

        return ((int32_t *)((char *)array - 16 - 4 * (size_t)rank))[dimension];
    }

    int8_t april_native_is_instance(void * object, void * key)
    {
        if (object == nullptr)
            return 0;

        void * type = __type_of(object);
        if (type == nullptr)
            return 0;
        void ** keys = *(void ***)((char *)type + 16);
        int64_t count = *(int64_t *)((char *)type + 24);

        // A descriptor has a few hundred keys at most: the object is not an object of the program (a pointer to something else), so the failure is told, not an access violation far away.
        if (count < 0 || count > 100000)
        {
            char text[200];
            std::snprintf(text, sizeof(text), "not an object: 0x%p has the descriptor 0x%p with %lld cast keys", object, type, (long long)count);
            __native_fail(text, 1);
        }

        for (int64_t k = 0; k < count; k++)
        {
            if (keys[k] == key)
                return 1;
        }

        return 0;
    }

    void april_native_unhandled_exception(void * exception)
    {
        // The type and the message of the exception go into the report (the message is the first field of an exception, the name of the type is in its descriptor).
        std::string reason = "unhandled exception";
        if (exception != nullptr)
        {
            void * type = *(void **)((char *)exception - 8);
            reason += ": " + __string_text(type == nullptr ? nullptr : *(void **)((char *)type + 32));
            std::string message = __string_text(*(void **)exception);
            if (!message.empty())
                reason += ": " + message;
        }

        __native_fail(reason, 70);
    }

    void * april_native_cast(void * object, void * key)
    {
        if (object != nullptr && !april_native_is_instance(object, key))
        {
            __native_fail("invalid cast", 1);
        }

        return object;
    }

    // Reflection of fields.
    static uint8_t * __reflect_address(const april_native_member_t * member, void * object)
    {
        if ((member->flags & 16) != 0)
            return (uint8_t *)*(void **)member->key_or_static + member->offset;

        return (uint8_t *)object + member->offset;
    }

    int32_t april_native_reflect_check(const april_native_member_t * member, void * object,
                                       void * value, int32_t mode)
    {
        // A constant has its value in the table, it is read, not written.
        if ((member->flags & (1 << 10)) != 0)
            return member->value_kind == 2 && mode == 0? 0 : 2;

        if (member->value_kind == 0 || member->offset < 0)
            return 2;

        if ((member->flags & 16) == 0)
        {
            if (object == nullptr)
                return 1;

            if (!april_native_is_instance(object, member->key_or_static))
                return 2;
        }

        if (mode == 1)
        {
            // The descriptor of an object is before it.
            void * value_type = value == nullptr? nullptr : __type_of(value);

            switch (member->value_kind)
            {
                case 1:
                    // The keys 1 (Object) and 2 (the objects of reflection) are not checked.
                    if (value != nullptr && value_type != nullptr && member->type_key != nullptr
                            && member->type_key != (void *)1 && member->type_key != (void *)2
                            && !april_native_is_instance(value, member->type_key))
                        return 2;
                    break;

                case 3:
                    if (value != nullptr && value_type != member->type)
                        return 2;
                    break;

                default:
                    if (value == nullptr || value_type != member->type)
                        return 2;
                    break;
            }
        }

        return 0;
    }

    void * april_native_reflect_get(const april_native_member_t * member, void * object)
    {
        X_ROOT_NS::modules::rtlib::runtime_guard_t guard;
        // A constant: the number is the offset.
        if ((member->flags & (1 << 10)) != 0)
        {
            void * boxed = april_native_new_object((uint64_t)member->size, member->type);
            memcpy(boxed, &member->offset, (size_t)member->size);

            return boxed;
        }

        uint8_t * address = __reflect_address(member, object);

        if (member->value_kind == 1)
            return *(void **)address;

        if (member->value_kind == 3 && *(void **)address == nullptr)
            return nullptr;

        void * boxed = april_native_new_object((uint64_t)member->size, member->type);
        memcpy(boxed, address, (size_t)member->size);

        return boxed;
    }

    // The number of a box of an enum, of its underlying type: `table` is the table of reflection of its type, whose flags
    // have the vtype of the number (see reflect_flag_underlying_shift of rt.h).
    int64_t april_native_enum_number(const void * table, void * object)
    {
        if (table == nullptr || object == nullptr)
            return 0;

        int64_t flags = *(const int64_t *)((const uint8_t *)table + 8);
        int vtype = (int)((flags >> 36) & 0xff);

        using X_ROOT_NS::modules::core::vtype_t;

        switch ((vtype_t)vtype)
        {
            case vtype_t::int8_:    return *(int8_t *)object;
            case vtype_t::uint8_:   return *(uint8_t *)object;
            case vtype_t::int16_:   return *(int16_t *)object;
            case vtype_t::uint16_:  return *(uint16_t *)object;
            case vtype_t::int32_:   return *(int32_t *)object;
            case vtype_t::uint32_:  return *(uint32_t *)object;
            case vtype_t::int64_:   return *(int64_t *)object;
            case vtype_t::uint64_:  return (int64_t)*(uint64_t *)object;
            default:                return 0;
        }
    }

    const void * april_native_enum_to_string(const void * table, void * object)
    {
        using namespace X_ROOT_NS::modules;

        rtlib::runtime_guard_t guard;

        if (object == nullptr)
            return X_ROOT_NS::modules::rt::rt_string_object_of(X_ROOT_NS::modules::rt::rt_empty_string());

        return X_ROOT_NS::modules::rt::rt_string_object_of(
            rtlib::enum_text_of((const rt::rt_reflect_type_t *)table, april_native_enum_number(table, object)));
    }

    void * april_native_enum_parse(void * type, const void * table, const void * text, int8_t ignore_case)
    {
        using namespace X_ROOT_NS::modules;

        rtlib::runtime_guard_t guard;

        if (table == nullptr)
            return nullptr;

        int64_t number;
        if (!rtlib::enum_parse_text((const rt::rt_reflect_type_t *)table, X_ROOT_NS::modules::rt::rt_string_chars_of(text),
                                    ignore_case != 0, &number))
            return nullptr;

        // The size of the objects is in the table.
        int64_t size = *(const int64_t *)((const uint8_t *)table + 104);

        void * boxed = april_native_new_object((uint64_t)size, type);
        memcpy(boxed, &number, (size_t)size);

        return boxed;
    }

    void april_native_reflect_set(const april_native_member_t * member, void * object, void * value)
    {
        uint8_t * address = __reflect_address(member, object);

        if (member->value_kind == 1)
        {
            *(void **)address = value;
        }
        else if (value == nullptr)
        {
            memset(address, 0, (size_t)member->size);
        }
        else
        {
            memcpy(address, value, (size_t)member->size);
        }
    }

    namespace
    {
        // The indexes of the tables of the program (reflect_index.h); the functions lock it by themselves.
        X_ROOT_NS::modules::rt::reflect_index_cache_t & __index_cache()
        {
            static X_ROOT_NS::modules::rt::reflect_index_cache_t cache;
            return cache;
        }
    }

    int32_t april_native_reflect_find_count(const void * table, int32_t kind, const void * name)
    {
        if (table == nullptr || name == nullptr || kind < 0 || kind > 3)
            return 0;

        return __index_cache().count_of((X_ROOT_NS::modules::rt::rt_reflect_type_t *)table, kind,
                                        X_ROOT_NS::modules::rt::rt_string_chars_of(name));
    }

    void * april_native_reflect_find(const void * table, int32_t kind, const void * name, int32_t position)
    {
        if (table == nullptr || name == nullptr || kind < 0 || kind > 3)
            return nullptr;

        return __index_cache().member_at((X_ROOT_NS::modules::rt::rt_reflect_type_t *)table, kind,
                                         X_ROOT_NS::modules::rt::rt_string_chars_of(name), position);
    }

    void * april_native_reflect_find_default_constructor(const void * table)
    {
        if (table == nullptr)
            return nullptr;

        return __index_cache().default_constructor((X_ROOT_NS::modules::rt::rt_reflect_type_t *)table);
    }

    int32_t april_native_reflect_check_method(const april_native_member_t * member, int32_t count)
    {
        // The trait of a method is in the bits 16..23 of its flags: 3 is a static constructor.
        if (((member->flags >> 16) & 255) == 3 || member->gparam_count > 0)
            return 1;

        if (member->param_count != (int64_t)count)
            return 2;

        april_native_member_t ** params = (april_native_member_t **)member->params;
        for (int64_t k = 0; k < member->param_count; k++)
        {
            // ref, out, params: 1, 2, 3.
            int64_t kind = (params[k]->flags >> 16) & 255;
            if (kind >= 1 && kind <= 3)
                return 3;
        }

        return 0;
    }

    int32_t april_native_reflect_check_invoke(const april_native_member_t * member, void * object,
                                              void ** args)
    {
        // A method of an interface has no function of its own: the key is the one of the interface.
        bool is_interface = member->key_or_static == nullptr && member->offset >= 0
                                && member->type_key != nullptr;

        if (member->invoker == nullptr || (member->key_or_static == nullptr && !is_interface))
            return 2;

        bool is_static = (member->flags & 16) != 0;
        if (!is_static)
        {
            if (object == nullptr)
                return 1;

            // The methods of a number are called on the box of the number: its descriptor is the
            // class of the number (member->declaring).
            if ((member->flags & (1 << 15)) != 0)
            {
                if (__type_of(object) != member->declaring)
                    return 2;
            }
            else if (member->type_key == nullptr || !april_native_is_instance(object, member->type_key))
            {
                return 2;
            }
        }

        april_native_member_t ** params = (april_native_member_t **)member->params;
        for (int64_t k = 0; k < member->param_count; k++)
        {
            const april_native_member_t * p = params[k];
            void * item = args[k];

            // The descriptor of an object is before it.
            void * item_type = item == nullptr? nullptr : __type_of(item);

            switch (p->value_kind)
            {
                case 1:
                    // The key 1 is Object: every object is one. A handle of reflection (a Type)
                    // has no descriptor before it.
                    if (item != nullptr && item_type != nullptr
                            && p->type_key != (void *)1 && p->type_key != (void *)2
                            && (p->type_key == nullptr
                                || !april_native_is_instance(item, p->type_key)))
                        return 2;
                    break;

                case 3:
                    if (item != nullptr && item_type != p->type)
                        return 2;
                    break;

                case 2:
                    if (item == nullptr || item_type != p->type)
                        return 2;
                    break;

                default:
                    return 2;
            }
        }

        return 0;
    }

    void * april_native_reflect_invoke(const april_native_member_t * member, void * object,
                                       void ** args)
    {
        X_ROOT_NS::modules::rtlib::runtime_guard_t guard;
        bool is_static = (member->flags & 16) != 0;
        april_native_member_t ** params = (april_native_member_t **)member->params;

        // The units of the values: the object, the arguments (a struct takes the units that its size
        // needs).
        size_t total = 1;
        for (int64_t k = 0; k < member->param_count; k++)
            total += std::max<int64_t>(1, (params[k]->size + 7) / 8);

        // The values are on the stack of the thread (the collector scans it): the objects that they
        // are would be lost if they were in a block of the heap of the C++ runtime.
        uint64_t small_values[32] = { 0 };
        std::vector<uint64_t> large_values;
        uint64_t * values = small_values;

        if (total > 32)
        {
            large_values.assign(total, 0);
            values = large_values.data();
        }

        size_t count = 0;

        void * function = member->key_or_static;

        // The method of an interface: the function of the object.
        bool through_interface = function == nullptr && member->offset >= 0 && object != nullptr;
        if (through_interface)
        {
            function = april_native_find_interface_function(__type_of(object),
                                                            member->type_key, member->offset);
            if (function == nullptr)
                return nullptr;
        }

        if (!is_static)
        {
            // The value of a number is the this of its methods; the box has it.
            if ((member->flags & (1 << 15)) != 0)
            {
                uint64_t value = 0;
                memcpy(&value, object, (size_t)((member->flags >> 24) & 0xFF));
                values[count++] = value;
            }
            else
            {
                values[count++] = (uint64_t)(uintptr_t)object;
            }

            // A virtual method is the function of the class of the object (the one of a value, a number or an enum, is
            // the function of the member: the table has a function that takes the box).
            if (member->offset >= 0 && !through_interface && (member->flags & (1 << 15)) == 0)
            {
                void * descriptor = __type_of(object);
                void * found = *(void **)((uint8_t *)descriptor + APRIL_NATIVE_VTABLE_OFFSET + 8 * member->offset);
                if (found != nullptr)
                    function = found;
            }
        }

        for (int64_t k = 0; k < member->param_count; k++)
        {
            const april_native_member_t * p = params[k];
            void * item = args[k];

            if (p->value_kind == 1)
            {
                values[count++] = (uint64_t)(uintptr_t)item;
                continue;
            }

            if (item != nullptr)
                memcpy(&values[count], item, (size_t)p->size);

            count += (size_t)std::max<int64_t>(1, (p->size + 7) / 8);
        }

        // The result of a number or of a struct is written to its box (it is made before the call: it
        // is on the stack, the collector knows it); a reference or a string is in a unit.
        uint64_t unit[2] = { 0, 0 };
        uint64_t * result = unit;
        void * boxed = nullptr;

        if (member->value_kind == 2)
        {
            boxed = april_native_new_object((uint64_t)member->size, member->type);
            result = (uint64_t *)boxed;
        }

        // The method is code of the program: it runs without the lock.
        X_ROOT_NS::modules::rtlib::thread_manager_t & threads = X_ROOT_NS::modules::rtlib::thread_manager_t::instance();
        int32_t depth = X_ROOT_NS::modules::rtlib::thread_parallel.load()? threads.runtime_suspend() : 0;

        ((void (*)(void *, uint64_t *, uint64_t *))member->invoker)(function, values, result);

        if (depth > 0)
            threads.runtime_resume(depth);

        switch (member->value_kind)
        {
            case 1:
                return (void *)(uintptr_t)unit[0];

            case 2:
                return boxed;

            case 3: {
                if (unit[0] == 0)
                    return nullptr;

                void * text = (void *)(uintptr_t)unit[0];
                boxed = april_native_new_object((uint64_t)member->size, member->type);
                memcpy(boxed, &text, sizeof(text));

                return boxed;
            }

            default:
                return nullptr;
        }
    }

    int32_t april_native_reflect_attribute_count(const april_native_attributes_t * attributes)
    {
        return attributes == nullptr? 0 : (int32_t)attributes->count;
    }

    void * april_native_reflect_attribute_constructor(const april_native_attributes_t * attributes,
                                                      int32_t index)
    {
        if (attributes == nullptr || index < 0 || index >= attributes->count)
            return nullptr;

        return attributes->items[index].constructor;
    }

    int32_t april_native_reflect_attribute_argument_count(
                                    const april_native_attributes_t * attributes, int32_t index)
    {
        void * constructor = april_native_reflect_attribute_constructor(attributes, index);
        return constructor == nullptr? 0 : (int32_t)((april_native_member_t *)constructor)->param_count;
    }

    void * april_native_reflect_attribute_argument(const april_native_attributes_t * attributes,
                                                   int32_t index, int32_t position)
    {
        X_ROOT_NS::modules::rtlib::runtime_guard_t guard;
        april_native_member_t * constructor =
                (april_native_member_t *)april_native_reflect_attribute_constructor(attributes, index);

        if (constructor == nullptr || position < 0 || position >= constructor->param_count)
            return nullptr;

        const april_native_member_t * p = ((april_native_member_t **)constructor->params)[position];
        const april_native_attribute_argument_t & a = attributes->items[index].arguments[position];

        // What was written, when it is not by the parameter (Object, Type).
        switch (a.kind)
        {
            case 2: {
                void * boxed = april_native_new_object((uint64_t)a.size, a.type);
                memcpy(boxed, &a.bits, (size_t)std::min<int64_t>(a.size, 8));

                return boxed;
            }

            case 3: {
                if (a.string == nullptr)
                    return nullptr;

                // A String is a reference: the string is the value.
                return (void *)a.string;
            }

            case 5: {
                // An array of numbers or of strings: the units are the rank, the length of each
                // dimension, and the elements, they are copied to a new array.
                const uint64_t * units = (const uint64_t *)a.string;
                int32_t rank = (int32_t)units[0];

                int32_t lengths[32];
                int64_t total = 1;
                for (int32_t d = 0; d < rank && d < 32; d++)
                {
                    lengths[d] = (int32_t)units[1 + d];
                    total *= lengths[d];
                }

                void * array = april_native_new_array(a.size, rank, lengths, nullptr, 0);

                const uint64_t * elements = units + 1 + rank;
                for (int64_t k = 0; array != nullptr && k < total; k++)
                    memcpy((char *)array + (size_t)k * (size_t)a.size, &elements[k], (size_t)a.size);

                return array;
            }

            case 4:
                return a.type;

            default:
                break;
        }

        switch (p->value_kind)
        {
            case 1:    // A String is a reference, a string that is written is the value.
            case 3: {
                if (a.string == nullptr)
                    return nullptr;

                // A String is a reference: the string is the value.
                return (void *)a.string;
            }

            case 2: {
                void * boxed = april_native_new_object((uint64_t)p->size, p->type);
                memcpy(boxed, &a.bits, (size_t)std::min<int64_t>(p->size, 8));

                return boxed;
            }

            default:
                return nullptr;
        }
    }

    int32_t april_native_reflect_attribute_named_count(
                                    const april_native_attributes_t * attributes, int32_t index)
    {
        if (attributes == nullptr || index < 0 || index >= attributes->count)
            return 0;

        return (int32_t)attributes->items[index].named_count;
    }

    const void * april_native_reflect_attribute_named_name(
                                    const april_native_attributes_t * attributes, int32_t index,
                                    int32_t position)
    {
        if (april_native_reflect_attribute_named_count(attributes, index) <= position || position < 0)
            return nullptr;

        return attributes->items[index].named[position].name;
    }

    void * april_native_reflect_attribute_named_value(const april_native_attributes_t * attributes,
                                                      int32_t index, int32_t position)
    {
        if (april_native_reflect_attribute_named_count(attributes, index) <= position || position < 0)
            return nullptr;

        const april_native_attribute_named_t & a = attributes->items[index].named[position];
        const april_native_member_t * member = (const april_native_member_t *)a.member;

        switch (a.kind)
        {
            case 2: {
                void * boxed = april_native_new_object((uint64_t)a.size, a.type);
                memcpy(boxed, &a.bits, (size_t)std::min<int64_t>(a.size, 8));

                return boxed;
            }

            case 3: {
                if (a.string == nullptr)
                    return nullptr;

                // A String is a reference: the string is the value.
                return (void *)a.string;
            }

            case 5: {
                // An array of numbers or of strings: the units are the rank, the length of each
                // dimension, and the elements, they are copied to a new array.
                const uint64_t * units = (const uint64_t *)a.string;
                int32_t rank = (int32_t)units[0];

                int32_t lengths[32];
                int64_t total = 1;
                for (int32_t d = 0; d < rank && d < 32; d++)
                {
                    lengths[d] = (int32_t)units[1 + d];
                    total *= lengths[d];
                }

                void * array = april_native_new_array(a.size, rank, lengths, nullptr, 0);

                const uint64_t * elements = units + 1 + rank;
                for (int64_t k = 0; array != nullptr && k < total; k++)
                    memcpy((char *)array + (size_t)k * (size_t)a.size, &elements[k], (size_t)a.size);

                return array;
            }

            case 4:
                return a.type;

            default:
                break;
        }

        switch (member->value_kind)
        {
            case 1:    // A String is a reference, a string that is written is the value.
            case 3: {
                if (a.string == nullptr)
                    return nullptr;

                // A String is a reference: the string is the value.
                return (void *)a.string;
            }

            case 2: {
                void * boxed = april_native_new_object((uint64_t)member->size, member->type);
                memcpy(boxed, &a.bits, (size_t)std::min<int64_t>(member->size, 8));

                return boxed;
            }

            default:
                return nullptr;
        }
    }

    void * april_native_find_interface_function(void * type, void * key, int64_t offset)
    {
        auto * entries = *(april_native_interface_entry_t **)type;
        int64_t count = *(int64_t *)((char *)type + 8);

        for (int64_t k = 0; k < count; k++)
        {
            if (entries[k].key == key && entries[k].offset == offset)
                return entries[k].function;
        }

        return nullptr;
    }

    #define __APRIL_MATH_DEFINE_1(name)     double april_native_math_##name(double x) { return std::name(x); }
    #define __APRIL_MATH_DEFINE_2(name)     double april_native_math_##name(double x, double y) { return std::name(x, y); }

    APRIL_NATIVE_MATH_1(__APRIL_MATH_DEFINE_1)
    APRIL_NATIVE_MATH_2(__APRIL_MATH_DEFINE_2)

    void april_native_invoke(void * libfunc, uint64_t * args)
    {
        using namespace X_ROOT_NS::modules;

        // The functions of the library use the data of the runtime: one thread at a time (the ones that wait give the lock).
        rtlib::runtime_guard_t guard;

        rtlib::rtlib_context_t context(
            *reinterpret_cast<rt::assembly_analyzer_t *>(native::__no_analyzer),
            (rt_stack_unit_t *)args
        );

        ((rtlib::libfunc_t)libfunc)(context);
    }

    void april_native_invoke_free(void * libfunc, uint64_t * args)
    {
        using namespace X_ROOT_NS::modules;

        rtlib::rtlib_context_t context(
            *reinterpret_cast<rt::assembly_analyzer_t *>(native::__no_analyzer),
            (rt_stack_unit_t *)args
        );

        ((rtlib::libfunc_t)libfunc)(context);
    }

}
