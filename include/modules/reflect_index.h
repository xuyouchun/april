#ifndef __REFLECT_INDEX_H__
#define __REFLECT_INDEX_H__

// The indexes of the tables of reflection: they make the search of a member by its name (and of the
// constructor without parameters) of a type that has many members fast. The interpreter (the libfuncs of
// reflection) and the native programs (native_rt.cpp) share it: it reads only the tables (rt_reflect_type_t),
// which have the same layout in both.
//
// An index is not needed by a type that has few members, and it takes memory, so:
//
//      * a type that has less than `min_members` members of a kind is searched linearly (no index, no slot);
//      * the index of a kind of a type is built when it was searched `build_after` times (the index of the
//        constructors, which is small, when it is searched the first time);
//      * the number of the indexes and their memory are limited: when a new one would pass a limit, the one that
//        was used the longest ago is dropped (its count of searches starts again, so a set of hot types that
//        does not fit does not build an index at each search);
//      * an index that was not used for `idle_ms` is dropped: a sweep runs inside the searches (each
//        `sweep_every` searches, and at most once in `sweep_ms`), there is no thread.
//
// The members that the functions return are the tables of the types, they do not depend on the indexes: dropping
// an index never invalidates a result. The functions are made safe for the threads by a lock.
//
// The code is in modules/rt/reflect_index.cpp (the native programs link the library of rt).
//
// The settings come from the environment (to test the dropping with small values):
// APRIL_REFLECT_INDEX_MIN_MEMBERS, _BUILD_AFTER, _MAX, _BYTES, _IDLE_MS, _SWEEP_MS, _SWEEP_EVERY.
// APRIL_REFLECT_INDEX_STATS=1 prints the counters when the cache ends.

#include <rt.h>

#include <cstring>
#include <memory>
#include <mutex>
#include <unordered_map>
#include <vector>

namespace X_ROOT_NS::modules::rt {

    ////////// ////////// ////////// ////////// //////////

    // The settings of the cache of indexes.
    struct reflect_index_config_t
    {
        size_t      min_members = 10;                   // A kind that has less members is searched linearly.
        uint32_t    build_after = 3;                    // The searches of a kind before its index is built.
        size_t      max_indexes = 256;                  // The most indexes that live.
        size_t      max_bytes   = 8 * 1024 * 1024;      // The most memory of the indexes.
        uint64_t    idle_ms     = 30 * 1000;            // An index that was not used for this time is dropped.
        uint64_t    sweep_ms    = 1000;                 // The sweep runs at most once in this time.
        uint32_t    sweep_every = 256;                  // ... and it is looked for each this many searches.

        // The settings with the values of the environment.
        static reflect_index_config_t from_environment();
    };

    // The counters of the cache.
    struct reflect_index_stats_t
    {
        uint64_t    linear      = 0;        // The searches that read the list of members.
        uint64_t    indexed     = 0;        // The searches that used an index.
        uint64_t    built       = 0;        // The indexes that were built.
        uint64_t    evicted_full = 0;       // The indexes dropped for the limits.
        uint64_t    evicted_idle = 0;       // The indexes dropped for not being used.
        uint64_t    sweeps      = 0;        // The sweeps that ran.
        size_t      bytes       = 0;        // The memory of the indexes that live.
        size_t      count       = 0;        // The indexes that live.
        size_t      max_count   = 0;        // The most indexes that lived together.
    };

    ////////// ////////// ////////// ////////// //////////

    // An index of the members of a list (of a kind of a type).
    class reflect_index_t
    {
    public:
        virtual ~reflect_index_t() = default;

        // The memory of the index.
        virtual size_t bytes() const = 0;
    };

    // The members by their names; the members of a name are in the order of the list (the overloads).
    class reflect_name_index_t : public reflect_index_t
    {
    public:
        reflect_name_index_t(const rt_reflect_list_t & list);

        // The count of the members that have the name.
        size_t count_of(const rt_char_t * name) const;

        // The member of a name at a position of the members of it, null if there is none.
        rt_reflect_member_t * get(const rt_char_t * name, size_t position) const;

        virtual size_t bytes() const override { return __bytes; }

    private:
        struct __key_t
        {
            const rt_char_t *   chars;
            size_t              length;

            bool operator == (const __key_t & other) const
            {
                return length == other.length
                    && std::memcmp(chars, other.chars, length * sizeof(rt_char_t)) == 0;
            }
        };

        struct __hash_t
        {
            size_t operator () (const __key_t & key) const
            {
                size_t h = 1469598103934665603ull;
                for (size_t k = 0; k < key.length; k++)
                    h = (h ^ (size_t)key.chars[k]) * 1099511628211ull;

                return h;
            }
        };

        static __key_t __key_of(const rt_char_t * name);

        std::unordered_map<__key_t, std::vector<rt_reflect_member_t *>, __hash_t> __items;
        size_t      __bytes = 0;
    };

    // The constructors of a type (the methods that have the trait constructor).
    class reflect_ctor_index_t : public reflect_index_t
    {
    public:
        reflect_ctor_index_t(const rt_reflect_list_t & list);

        // Whether the member is a constructor: the trait of the method says it, not its name.
        static bool is_constructor(const rt_reflect_member_t * member)
        {
            return ((member->flags >> reflect_flag_trait_shift) & 255) == (int64_t)method_trait_t::constructor;
        }

        // The constructor without parameters, null if there is none.
        rt_reflect_member_t * default_constructor() const { return __default; }

        virtual size_t bytes() const override { return sizeof(*this) + __ctors.capacity() * sizeof(void *); }

    private:
        std::vector<rt_reflect_member_t *>  __ctors;
        rt_reflect_member_t *               __default = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////

    // The cache of the indexes of the types.
    class reflect_index_cache_t
    {
    public:
        typedef uint64_t (* now_fn_t)();

        // The clock (milliseconds) is a parameter, to be tested.
        reflect_index_cache_t(const reflect_index_config_t & config = reflect_index_config_t::from_environment(),
                              now_fn_t clock = nullptr);

        // Prints the counters if APRIL_REFLECT_INDEX_STATS is set.
        ~reflect_index_cache_t();

        // The count of the members of a kind (field, method, property, event) that have the name.
        int32_t count_of(rt_reflect_type_t * type, int kind, const rt_char_t * name);

        // The member of a kind that has the name, at a position of those of the name; null if there is none.
        rt_reflect_member_t * member_at(rt_reflect_type_t * type, int kind, const rt_char_t * name, int32_t position);

        // The constructor without parameters of a type, null if there is none.
        rt_reflect_member_t * default_constructor(rt_reflect_type_t * type);

        // The counters.
        reflect_index_stats_t stats();

    private:
        static const int __ctor_kind = 4;       // The kinds of the names are 0..3.

        struct __key_t
        {
            const void *    type;
            int             kind;

            bool operator == (const __key_t & other) const { return type == other.type && kind == other.kind; }
        };

        struct __key_hash_t
        {
            size_t operator () (const __key_t & key) const
            {
                return std::hash<const void *>()(key.type) * 31 + (size_t)key.kind;
            }
        };

        struct __slot_t
        {
            uint32_t                            lookups = 0;        // The searches while it has no index.
            uint64_t                            last_tick = 0;      // The order of use (the least is the oldest).
            uint64_t                            last_ms = 0;        // The time of the last use.
            std::unique_ptr<reflect_index_t>    index;
        };

        static uint64_t __steady_ms();
        static bool __same(const rt_char_t * a, const rt_char_t * b);

        // The slot of a kind of a type, marked as used now; the sweep is looked for.
        __slot_t * __touch(rt_reflect_type_t * type, int kind);

        // The index of the names of a kind, null when the list is searched linearly.
        reflect_name_index_t * __name_index_of(rt_reflect_type_t * type, int kind, rt_reflect_list_t & list);

        // Puts the index in the slot; the indexes that are the oldest are dropped before, for the limits.
        void __build(__slot_t * slot, std::unique_ptr<reflect_index_t> index);

        // Drops the index that was used the longest ago (not the one of the slot that is asked), false if
        // there is none.
        bool __drop_oldest(__slot_t * except);

        void __drop(__slot_t * slot);

        // Drops the indexes that were not used for a long time, and the slots that count searches of the
        // same age.
        void __sweep(uint64_t now);

        reflect_index_config_t      __config;
        now_fn_t                    __clock;
        bool                        __print_stats = false;

        std::mutex                  __mutex;
        std::unordered_map<__key_t, __slot_t, __key_hash_t> __slots;
        uint64_t                    __tick = 0;
        uint64_t                    __last_sweep_ms = 0;
        reflect_index_stats_t       __stats;
    };

}   // namespace X_ROOT_NS::modules::rt

#endif  // __REFLECT_INDEX_H__
