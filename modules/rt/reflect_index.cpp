#include <reflect_index.h>

#include <chrono>
#include <cstdio>
#include <cstdlib>

namespace X_ROOT_NS::modules::rt {

    ////////// ////////// ////////// ////////// //////////

    // The settings.

    reflect_index_config_t reflect_index_config_t::from_environment()
    {
        reflect_index_config_t config;

        auto read = [](const char * name, auto & value) {
            const char * text = std::getenv(name);
            if (text != nullptr && *text != '\0')
                value = (std::remove_reference_t<decltype(value)>)std::strtoull(text, nullptr, 10);
        };

        read("APRIL_REFLECT_INDEX_MIN_MEMBERS", config.min_members);
        read("APRIL_REFLECT_INDEX_BUILD_AFTER", config.build_after);
        read("APRIL_REFLECT_INDEX_MAX",         config.max_indexes);
        read("APRIL_REFLECT_INDEX_BYTES",       config.max_bytes);
        read("APRIL_REFLECT_INDEX_IDLE_MS",     config.idle_ms);
        read("APRIL_REFLECT_INDEX_SWEEP_MS",    config.sweep_ms);
        read("APRIL_REFLECT_INDEX_SWEEP_EVERY", config.sweep_every);

        if (config.build_after < 1)     config.build_after = 1;
        if (config.sweep_every < 1)     config.sweep_every = 1;

        return config;
    }

    ////////// ////////// ////////// ////////// //////////

    // The index of the names.

    reflect_name_index_t::__key_t reflect_name_index_t::__key_of(const rt_char_t * name)
    {
        size_t length = 0;
        while (name[length] != 0)
            length++;

        return __key_t { name, length };
    }

    reflect_name_index_t::reflect_name_index_t(const rt_reflect_list_t & list)
    {
        __items.reserve((size_t)list.count);

        for (int64_t k = 0; k < list.count; k++)
            __items[__key_of(list.items[k]->name)].push_back(list.items[k]);

        __bytes = sizeof(*this) + __items.bucket_count() * sizeof(void *)
                + (size_t)list.count * sizeof(void *)
                + __items.size() * (sizeof(__key_t) + sizeof(std::vector<void *>) + 16);
    }

    size_t reflect_name_index_t::count_of(const rt_char_t * name) const
    {
        auto it = __items.find(__key_of(name));
        return it == __items.end()? 0 : it->second.size();
    }

    rt_reflect_member_t * reflect_name_index_t::get(const rt_char_t * name, size_t position) const
    {
        auto it = __items.find(__key_of(name));
        if (it == __items.end() || position >= it->second.size())
            return nullptr;

        return it->second[position];
    }

    ////////// ////////// ////////// ////////// //////////

    // The index of the constructors.

    reflect_ctor_index_t::reflect_ctor_index_t(const rt_reflect_list_t & list)
    {
        for (int64_t k = 0; k < list.count; k++)
        {
            rt_reflect_member_t * member = list.items[k];
            if (!is_constructor(member))
                continue;

            __ctors.push_back(member);

            if (__default == nullptr && member->param_count == 0)
                __default = member;
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // The cache.

    reflect_index_cache_t::reflect_index_cache_t(const reflect_index_config_t & config, now_fn_t clock)
        : __config(config), __clock(clock != nullptr? clock : __steady_ms)
    {
        __print_stats = std::getenv("APRIL_REFLECT_INDEX_STATS") != nullptr;
    }

    reflect_index_cache_t::~reflect_index_cache_t()
    {
        if (!__print_stats)
            return;

        // %llu: the C library of Windows does not know %zu.
        std::fprintf(stderr, "reflect index: linear %llu, indexed %llu, built %llu, dropped %llu (full) %llu (idle), "
                             "sweeps %llu, living %llu (at most %llu), %llu bytes\n",
            (unsigned long long)__stats.linear, (unsigned long long)__stats.indexed,
            (unsigned long long)__stats.built, (unsigned long long)__stats.evicted_full,
            (unsigned long long)__stats.evicted_idle, (unsigned long long)__stats.sweeps,
            (unsigned long long)__stats.count, (unsigned long long)__stats.max_count,
            (unsigned long long)__stats.bytes);
    }

    uint64_t reflect_index_cache_t::__steady_ms()
    {
        return (uint64_t)std::chrono::duration_cast<std::chrono::milliseconds>(
            std::chrono::steady_clock::now().time_since_epoch()).count();
    }

    bool reflect_index_cache_t::__same(const rt_char_t * a, const rt_char_t * b)
    {
        while (*a == *b)
        {
            if (*a == 0)
                return true;

            a++, b++;
        }

        return false;
    }

    int32_t reflect_index_cache_t::count_of(rt_reflect_type_t * type, int kind, const rt_char_t * name)
    {
        std::lock_guard<std::mutex> lock(__mutex);
        rt_reflect_list_t & list = type->lists[kind];

        if (reflect_name_index_t * index = __name_index_of(type, kind, list))
        {
            __stats.indexed++;
            return (int32_t)index->count_of(name);
        }

        __stats.linear++;
        int32_t count = 0;
        for (int64_t k = 0; k < list.count; k++)
        {
            if (__same(list.items[k]->name, name))
                count++;
        }

        return count;
    }

    rt_reflect_member_t * reflect_index_cache_t::member_at(rt_reflect_type_t * type, int kind, const rt_char_t * name,
                                                           int32_t position)
    {
        if (position < 0)
            return nullptr;

        std::lock_guard<std::mutex> lock(__mutex);
        rt_reflect_list_t & list = type->lists[kind];

        if (reflect_name_index_t * index = __name_index_of(type, kind, list))
        {
            __stats.indexed++;
            return index->get(name, (size_t)position);
        }

        __stats.linear++;
        int32_t found = 0;
        for (int64_t k = 0; k < list.count; k++)
        {
            if (__same(list.items[k]->name, name) && found++ == position)
                return list.items[k];
        }

        return nullptr;
    }

    rt_reflect_member_t * reflect_index_cache_t::default_constructor(rt_reflect_type_t * type)
    {
        std::lock_guard<std::mutex> lock(__mutex);
        rt_reflect_list_t & list = type->lists[(int)rt_reflect_kind_t::method];

        if (list.count >= (int64_t)__config.min_members)
        {
            __slot_t * slot = __touch(type, __ctor_kind);
            if (slot->index == nullptr)
                __build(slot, std::make_unique<reflect_ctor_index_t>(list));

            if (slot->index != nullptr)
            {
                __stats.indexed++;
                return static_cast<reflect_ctor_index_t *>(slot->index.get())->default_constructor();
            }
        }

        __stats.linear++;
        for (int64_t k = 0; k < list.count; k++)
        {
            rt_reflect_member_t * member = list.items[k];
            if (reflect_ctor_index_t::is_constructor(member) && member->param_count == 0)
                return member;
        }

        return nullptr;
    }

    reflect_index_stats_t reflect_index_cache_t::stats()
    {
        std::lock_guard<std::mutex> lock(__mutex);
        return __stats;
    }

    reflect_index_cache_t::__slot_t * reflect_index_cache_t::__touch(rt_reflect_type_t * type, int kind)
    {
        uint64_t now = __clock();
        __tick++;

        if (__tick % __config.sweep_every == 0 && now - __last_sweep_ms >= __config.sweep_ms)
            __sweep(now);

        __slot_t * slot = &__slots[__key_t { type, kind }];
        slot->last_tick = __tick;
        slot->last_ms   = now;

        return slot;
    }

    reflect_name_index_t * reflect_index_cache_t::__name_index_of(rt_reflect_type_t * type, int kind,
                                                                  rt_reflect_list_t & list)
    {
        if (list.count < (int64_t)__config.min_members)
            return nullptr;

        __slot_t * slot = __touch(type, kind);

        if (slot->index == nullptr && ++slot->lookups >= __config.build_after)
            __build(slot, std::make_unique<reflect_name_index_t>(list));

        return static_cast<reflect_name_index_t *>(slot->index.get());
    }

    void reflect_index_cache_t::__build(__slot_t * slot, std::unique_ptr<reflect_index_t> index)
    {
        size_t bytes = index->bytes();

        // It does not fit by itself: not built (searched linearly).
        if (bytes > __config.max_bytes || __config.max_indexes == 0)
        {
            slot->lookups = 0;
            return;
        }

        while (__stats.count >= __config.max_indexes || __stats.bytes + bytes > __config.max_bytes)
        {
            if (!__drop_oldest(slot))
                break;
        }

        slot->index = std::move(index);
        __stats.count++;
        __stats.bytes += bytes;
        __stats.built++;

        if (__stats.count > __stats.max_count)
            __stats.max_count = __stats.count;
    }

    bool reflect_index_cache_t::__drop_oldest(__slot_t * except)
    {
        __slot_t * oldest = nullptr;

        for (auto & pair : __slots)
        {
            __slot_t * slot = &pair.second;
            if (slot != except && slot->index != nullptr && (oldest == nullptr || slot->last_tick < oldest->last_tick))
                oldest = slot;
        }

        if (oldest == nullptr)
            return false;

        __drop(oldest);
        __stats.evicted_full++;
        return true;
    }

    void reflect_index_cache_t::__drop(__slot_t * slot)
    {
        __stats.bytes -= slot->index->bytes();
        __stats.count--;

        slot->index.reset();
        slot->lookups = 0;
    }

    void reflect_index_cache_t::__sweep(uint64_t now)
    {
        __last_sweep_ms = now;
        __stats.sweeps++;

        for (auto it = __slots.begin(); it != __slots.end(); )
        {
            __slot_t & slot = it->second;

            if (now - slot.last_ms < __config.idle_ms)
            {
                ++it;
                continue;
            }

            if (slot.index != nullptr)
            {
                __drop(&slot);
                __stats.evicted_idle++;
            }

            it = __slots.erase(it);
        }
    }

}   // namespace X_ROOT_NS::modules::rt
