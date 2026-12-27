
#include <compile.h>
#include <algorithm.h>
#include "utils.h"
#include <boost/lexical_cast.hpp>

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    typedef analyze_tree_error_t __e_t;

    #define __F(s)                      _E(__e_t::format_error, s)
    #define __FF(format, args...)       __F(_F(format, ##args))

    #define __Helper(lang) lang_service_helper_t(lang)

    #define __EnableEmptyNode   0
    #define __EnableTrace       0

    #if __EnableTrace
    #   define __Trace(arg, args...)  _P(arg, ##args)
    #   define __Tracef(arg, args...) _PF(arg, ##args)
    #else
    #   define __Trace(arg, args...)
    #   define __Tracef(arg, args...)
    #endif

    #define __AlwaysInline  X_ALWAYS_INLINE

    ////////// ////////// ////////// ////////// //////////

    // Analyze node repeat types.
    X_ENUM_INFO(analyze_node_repeat_type_t)

        // Repeat once.
        X_C(once,       _T("once"))

        // Repeats any times.
        X_C(star,       _T("*"))

        // Repeats more than one times.
        X_C(plus,       _T("+"))

        // No repeat or Repeats one time.
        X_C(question,   _T("?"))

    X_ENUM_INFO_END

    //-------- ---------- ---------- ---------- ----------

    // Analyze tree error codes.
    X_ENUM_INFO(analyze_tree_error_t)

        // Format error.
        X_C(format_error,           _T("format error"))

        // Unknown branch.
        X_C(unknown_branch,         _T("unknown branch"))

        // Unknown token.
        X_C(unknown_token,          _T("unknown token %1%"))

        // Parse error.
        X_C(parse_error,            _T("parse error"))

        // Stack closed.
        X_C(stack_closed,           _T("stack closed"))

        // Unknown element type.
        X_C(unknown_element_type,   _T("unknown element type"))

        // Overflow.
        X_C(overflow,               _T("overflow"))

    X_ENUM_INFO_END


    ////////// ////////// ////////// ////////// //////////

    // Returns whether it is an unknown value.
    __AlwaysInline bool __is_unknown(__node_value_t value)
    {
        return value == __unknown_node_value;
    }

    // Returns whether it is an unknow value.
    __AlwaysInline bool __is_unknown(const __node_key_t & key)
    {
        return __is_unknown(key.value);
    }

    // Returns whether it is a normal node.
    __AlwaysInline analyze_normal_node_t * __to_normal(analyze_node_t * node)
    {
        return as<analyze_normal_node_t *>(node);
    }

    // Convert to normal node, returns nullptr when convert failed.
    __AlwaysInline const analyze_normal_node_t * __to_normal(const analyze_node_t * node)
    {
        return as<const analyze_normal_node_t *>(node);
    }

    // Returns whether it is a branch node.
    __AlwaysInline bool __is_branch(const analyze_node_t * node)
    {
        return node->this_type() == __node_type_t::branch;
    }

    // Returns whether it is a branch ref node.
    __AlwaysInline bool __is_branch_ref(const analyze_node_t * node)
    {
        return node->this_type() == __node_type_t::branch_ref;
    }

    // Returns whether it is a root node.
    __AlwaysInline bool __is_root(__node_value_t value)
    {
        return value == (__node_value_t)special_node_value_t::root;
    }

    // Returns whether it is a root node.
    __AlwaysInline bool __is_root(const analyze_node_t * node)
    {
        return __is_root(node->key.value);
    }

    // Returns whether it is an end node.
    __AlwaysInline bool __is_end(const __node_key_t & key)
    {
        return key.type == __node_type_t::end;
    }

    // Returns whether it is an end node.
    __AlwaysInline bool __is_end(const analyze_node_t * node)
    {
        return __is_end(node->key);
    }

    // Returns it's owner branch.
    __AlwaysInline analyze_branch_node_t * __owner_branch(__node_unit_t & unit)
    {
        analyze_node_t * node = *unit;
        _A(__is_end(node));

        return ((analyze_end_node_t *)node)->owner_branch;
    }

    // Returns it's owner branch.
    __AlwaysInline __node_value_t __owner_branch_value(__node_unit_t & unit)
    {
        return __owner_branch(unit)->key.value;
    }

    // Sets merge identity: a number that two stack nodes have when they are the same state (the same path node, node and parent). It
    // was a hash of the addresses: it was not the same in every run, and the stacks that were deeper than ten were all the same.
    void analyze_context_t::__set_merge_identity(__stack_node_t * s)
    {
        __stack_node_t * p = s->parent;
        uint64_t parent_identity = p != nullptr? (uint64_t)(*p)->merge_identity : 0;

        (*s)->merge_identity = (__merge_identity_t)__identities.number_of(
            (const void *)(*s)->current, (const void *)(*s)->node, parent_identity
        );
    }

    ////////// ////////// ////////// ////////// //////////

    const arch_uint_t __StackBufferMaxStep = 256;

    // The stacks of the places that a hide mark names ([hide: ...]) while a path node makes its subnodes (see analyze_path_node_stack_unit_t::tolerated).
    static thread_local std::set<void **> __tolerated_stacks;

    // Stack normal buffer.
    struct __stack_normal_buffer_t
    {
        analyze_node_t * from, * to;
    };

    // Stack branch switched buffer.
    struct __stack_branch_switched_buffer_t
    {
        analyze_node_t * from;
        arch_uint_t      step;
        analyze_node_t * to;

        analyze_node_t ** path;
        analyze_node_t *  entrance;
    };

    // Returns whether it is branch switched.
    __AlwaysInline bool __branch_switched(void ** stack)
    {
        return (arch_uint_t)stack[1] < __StackBufferMaxStep;
    }

    // Returns next stack ndoe.
    __AlwaysInline const analyze_node_t * __next_stack_node(void ** stack)
    {
        return __branch_switched(stack)?
            ((__stack_branch_switched_buffer_t *)stack)->to :
            ((__stack_normal_buffer_t *)stack)->to;
    }

    // Returns stack step.
    __AlwaysInline int16_t __stack_step(void ** stack)
    {
        return __branch_switched(stack)?
            ((__stack_branch_switched_buffer_t *)stack)->step : 0;
    }

    // Returns tack path.
    __AlwaysInline void * __stack_path(void ** stack)
    {
        return __branch_switched(stack)?
            (void *)((__stack_branch_switched_buffer_t *)stack)->path :
            (void *)((__stack_normal_buffer_t *)stack)->to;
    }

    // Returns stack entrance.
    __AlwaysInline const analyze_node_t * __stack_entrance(void ** stack)
    {
        return __branch_switched(stack)?
            ((__stack_branch_switched_buffer_t *)stack)->entrance : nullptr;
    }

    // Returns whether two stack are equals.
    __AlwaysInline bool __stack_equals(void ** stack1, void ** stack2)
    {
        if (stack1[0] != stack2[0] || stack1[1] != stack2[1])
            return false;

        if (__branch_switched(stack1) && __branch_switched(stack2))
        {
            auto b1 = (__stack_branch_switched_buffer_t *)stack1;
            auto b2 = (__stack_branch_switched_buffer_t *)stack2;

            return b1->step == b2->step && b1->to == b2->to;
        }

        return true;
    }

    // Returns the end node.
    __AlwaysInline const analyze_end_node_t * __get_end_node(const analyze_node_t * node)
    {
        const analyze_normal_node_t * normal_node = __to_normal(node);
        if (normal_node == nullptr)
            return nullptr;

        return (const analyze_end_node_t *)normal_node->get_end_unit().node;
    }

    ////////// ////////// ////////// ////////// //////////
    // analyze_nodes_t

    // Appends node.
    void analyze_nodes_t::append(analyze_node_t * node)
    {
        append(__node_unit_t(node));
    }

    // Appends node.
    void analyze_nodes_t::append(const __node_unit_t & u)
    {
        __last = u;

        auto it = __node_units.find(u);
        if (it != __node_units.end())
            __node_units.erase(u);

        __node_units.insert(u);

        if (__is_end(u.node))
        {
            // The alternatives of a rule that the languages add can all be empty (the items of an enum): the branch ends at the same place by each of them,
            // the first one (the language that is first) is its end.
            if (__end == nullptr)
            {
                __end = u;
            }
            else if (!(__end == u))
            {
                _A(((analyze_end_node_t *)__end.node)->owner_branch == ((analyze_end_node_t *)u.node)->owner_branch);
            }
        }
    }

    // Appends nodes.
    void analyze_nodes_t::append(analyze_nodes_t & nodes)
    {
        for (__node_unit_t u : nodes)
        {
            append(u);
        }
    }

    // Removes node unit.
    bool analyze_nodes_t::remove(const __node_unit_t & u)
    {
        if (__node_units.erase(u) > 0)
        {
            if (u == __end)
                __end = nullptr;
            return true;
        }

        return false;
    }

    // Replaces a node collection to another.
    bool analyze_nodes_t::replace(const __node_unit_t & old, const __node_unit_t & new_)
    {
        if (remove(old))
        {
            append(new_);
            return true;
        }

        return false;
    }

    // Returns whether contains the node.
    bool analyze_nodes_t::contains(const __node_unit_t & u)
    {
        if (u == nullptr)
            return false;

        return __node_units.find(u) != __node_units.end();
    }

    // Swap two nodes.
    void analyze_nodes_t::swap(analyze_nodes_t & other)
    {
        std::swap(__node_units, other.__node_units);
        std::swap(__last, other.__last);
        std::swap(__end,  other.__end);
    }

    // Clear nodes.
    void analyze_nodes_t::clear()
    {
        __node_units.clear();
        __last = nullptr;
        __end  = nullptr;
    }

    ////////// ////////// ////////// ////////// //////////
    // analyze_node_t

    // Returns whether two nodes are equals.
    bool analyze_node_t::equals(const analyze_node_t & node) const
    {
        return this == &node;
    }

    // Returns whether a node is less than another.
    bool analyze_node_t::less(const analyze_node_t & node) const
    {
        __node_type_t type1 = node_type(), type2 = node.node_type();
        if (type1 != type2)
            return type1 < type2;

        return index < node.index;
    }

    // Returns whether this unit is before another.
    bool analyze_node_unit_t::operator < (const analyze_node_unit_t & other) const
    {
        uint64_t index1 = node != nullptr? (uint64_t)node->index + 1 : 0;
        uint64_t index2 = other.node != nullptr? (uint64_t)other.node->index + 1 : 0;

        return index1 < index2;
    }

    // Orders nodes by their index.
    bool __node_index_less_t::operator () (const analyze_node_t * node1, const analyze_node_t * node2) const
    {
        return node1->index < node2->index;
    }

    // Converts to string.
    const string_t analyze_node_t::to_string() const
    {
        string_t str = this->__to_string();

        if (flag.length() == 0)
            return str;

        return _F(_T("%1%:%2%"), flag, str);
    }

    ////////// ////////// ////////// ////////// //////////
    // analyze_root_node_t

    const __node_key_t analyze_root_node_t::key = __node_key_t(
            analyze_node_type_t::branch, (__node_value_t)special_node_value_t::root);

    ////////// ////////// ////////// ////////// //////////
    // analyze_tree_build_context_t

    // Returns path node from cache.
    analyze_path_node_t * analyze_tree_build_context_t::get_node_from_cache(
                                               const __path_node_cache_key_t & key)
    {
        auto it = __path_node_cache.find(key);
        if (it != __path_node_cache.end())
            return it->second;

        return nullptr;
    }

    // Returns path node from cache.
    analyze_path_node_t * analyze_tree_build_context_t::get_node_from_cache(
                                        const std::vector<analyze_node_t *> & nodes)
    {
        const analyze_node_t * cache_nodes[nodes.size()];
        std::copy(nodes.cbegin(), nodes.cend(), cache_nodes);
        std::sort(cache_nodes, cache_nodes + nodes.size());

        __path_node_cache_key_t cache_key(range_t<const analyze_node_t **>(
            (const analyze_node_t **)cache_nodes,
            (const analyze_node_t **)cache_nodes + nodes.size())
        );

        return get_node_from_cache(cache_key);
    }

    // Adds path node to cache.
    void analyze_tree_build_context_t::add_node_to_cache(analyze_path_node_t * node)
    {
        _A(node != nullptr);
        __path_node_cache[node->to_cache_key()] = node;
    }

    // Adds a branch.
    void analyze_tree_build_context_t::add_branch(analyze_branch_node_t * branch)
    {
        _A(branch != nullptr);
        __branch_map[branch->key.value] = branch;
    }

    // Gets branch of specified node value.
    analyze_branch_node_t * analyze_tree_build_context_t::get_branch(
                                                        __node_value_t value) const
    {
        auto it = __branch_map.find(value);
        if (it != __branch_map.end())
            return it->second;

        return nullptr;
    }

    // Creates new analyze node with subnodes.
    template<typename itor_t>
    analyze_node_t ** analyze_tree_build_context_t::to_stack_path(itor_t begin, itor_t end)
    {
        size_t size = end - begin;
        analyze_node_t * nodes[size];
        std::copy(begin, end, nodes);

        __stack_path_cache_key_t cache_key(range_t<analyze_node_t **>(
            (analyze_node_t **)nodes, (analyze_node_t **)nodes + size
        ));

        auto it = __stack_path_cache.find(cache_key);
        if (it != __stack_path_cache.end())
            return it->second;

        analyze_node_t ** path = new_ptr_array<analyze_node_t>(size);
        std::copy(begin, end, path);

        __stack_path_cache[
            __stack_path_cache_key_t(range_t<analyze_node_t **>(path, path + size))
        ] = path;

        return path;
    }

    // Returns length of a array.
    size_t analyze_tree_build_context_t::__len(void ** arr)
    {
        void ** arr1 = arr;
        while (*arr1++ != nullptr);
        return arr1 - arr;
    }

    ////////// ////////// ////////// ////////// //////////

    // Picks a standalone child.
    static analyze_node_t * __pick_standalone_child(analyze_node_t * owner,
                                                    analyze_nodes_t & nodes)
    {
        analyze_node_t * ret_node = nullptr;
        for (analyze_node_t * node : nodes)
        {
            if (node->index > owner->index && node->node_type() != __node_type_t::end) 
            {
                if (ret_node == nullptr)
                    ret_node = node;
                else if (ret_node != nullptr)
                    return nullptr;
            }
        }

        return ret_node;
    }

    // Returns whether it is a final node.
    static bool __is_final_node(analyze_normal_node_t * normal_node)
    {
        for (analyze_node_t * node : normal_node->nodes)
        {
            if (node->index > normal_node->index && node->node_type() != __node_type_t::end)
                return false;
        }

        return true;
    }

    // Combines repeat types.
    static __repeat_type_t __combine_repeat_type(__repeat_type_t type1, __repeat_type_t type2)
    {
        if (type2 == __repeat_type_t::once)
            return type1;

        switch (type1)
        {
            case __repeat_type_t::once:
                return type2;

            case __repeat_type_t::question:
                if (type2 == __repeat_type_t::plus)  // (A+)? -> (A*)
                    return __repeat_type_t::star;
                break;

            case __repeat_type_t::star:     // (A*)* -> (A*)  (A*)+ -> (A*)  (A*)? -> (A*)
                return __repeat_type_t::star;

            case __repeat_type_t::plus:     // (A+)? -> (A*)  (A+)* -> (A*)
                if (type2 == __repeat_type_t::question || type2 == __repeat_type_t::star)
                    return __repeat_type_t::star;
                break;

            default:
                break;
        }

        return type2;
    }

    // Substract repeat types.
    static __repeat_type_t __substract_repeat_type(__repeat_type_t type1, __repeat_type_t type2)
    {
        if (type2 == __repeat_type_t::once)      // (A)*
            return type1;

        switch (type1)
        {
            case __repeat_type_t::once:         // (A*) -> (A*), (A+) -> (A+), (A?) -> (A?)
                return __repeat_type_t::once;

            case __repeat_type_t::star:

                switch (type2)
                {
                    case __repeat_type_t::star:         // (A*)* -> (A*)
                        return __repeat_type_t::once;

                    case __repeat_type_t::plus:         // (A+)* -> (A+)?
                        return __repeat_type_t::question;

                    case __repeat_type_t::question:     // (A?)* -> (A?)+
                        return __repeat_type_t::plus;

                    default:
                        throw _ECF(unexpected, _T("unexpected repeat type '%1%'"), type2);
                }

                break;

            case __repeat_type_t::plus:

                switch (type2)
                {
                    case __repeat_type_t::star:         // (A*)+ -> (A*)
                        return __repeat_type_t::once;

                    case __repeat_type_t::plus:         // (A+)+ -> (A+)
                        return __repeat_type_t::once;

                    case __repeat_type_t::question:     // (A?)+ -> (A?)+
                        return __repeat_type_t::plus;

                    default:
                        throw _ECF(unexpected, _T("unexpected repeat type '%1%'"), type2);
                }

                break;

            case __repeat_type_t::question:

                switch (type2)
                {
                    case __repeat_type_t::star:         // (A*)? -> (A*)
                        return __repeat_type_t::once;

                    case __repeat_type_t::plus:         // (A+)? -> (A+)?
                        return __repeat_type_t::question;

                    case __repeat_type_t::question:     // (A?)? -> (A?)
                        return __repeat_type_t::once;

                    default:
                        throw _ECF(unexpected, _T("unexpected repeat type '%1%'"), type2);
                }

            default:
                throw _ECF(unexpected, _T("unexpected repeat type '%1%'"), type1);
        }
    }

    // Picks a standalone child.
    static analyze_node_t * __pick_standalone_child(analyze_branch_node_t * branch)
    {
        return __pick_standalone_child(branch, branch->subnodes);
    }

    // Returns a standalone child.
    static analyze_node_t * __get_standalone_child(analyze_branch_node_t * branch)
    {
        analyze_nodes_t & subnodes = branch->subnodes;
        analyze_node_t * standalone_node = __pick_standalone_child(branch);

        analyze_normal_node_t * normal_node = __to_normal(standalone_node);
        if (normal_node != nullptr && __is_final_node(normal_node))
            return normal_node;

        return nullptr;
    }

    // Returns branch repeat type.
    static __repeat_type_t __get_branch_repeat_type(analyze_branch_node_t * branch)
    {
        analyze_node_t * standalone_node = __get_standalone_child(branch);
        if (standalone_node != nullptr)
            return standalone_node->repeat_type;

        return __repeat_type_t::once;
    }

    ////////// ////////// ////////// ////////// //////////

    // Context for exchanging analyze tree.
    struct analyze_tree_exchange_context_t
    {
        analyze_tree_exchange_context_t(analyze_tree_build_context_t * build_context)
            : build_context(build_context) { }

        analyze_tree_build_context_t * build_context;
        std::map<analyze_branch_node_t *, bool> illusory_nodes;
    };

    // Exchanges analyze tree.
    void __exchange(analyze_tree_exchange_context_t & context,
                                        analyze_branch_node_t * branch);

    // Revise repeat branch.
    void __revise_repeat(analyze_branch_node_t * branch);

    // Deal with left cycle.
    void __process_left_cycle(analyze_tree_build_context_t & context,
                                        analyze_branch_node_t * branch);

    // Cuts the cycles that are left after the places of the rules decided the references that go on (see __left_cycle_t).
    void __break_expandable_cycles(analyze_tree_build_context_t & context);

    //-------- ---------- ---------- ---------- ----------

    // Build analyze tree.
    analyze_root_node_t * analyze_tree_builder_t::build()
    {
        analyze_root_node_t * root = nullptr;
        char_t c;

        __read_branch_context_t ctx;

        // The public rules: the rules that are read before %public_end (the common patterns), their names do not begin with _. Only they can be extended.
        std::set<__node_value_t> public_values;
        bool public_end = false;

        while (true)
        {
            if (!skip_whitespace(__p))
                break;

            if (*__p == _T('%'))
            {
                __p++;
                string_t directive = __read_name();

                if (directive == _T("public_end"))
                {
                    if (public_end)
                        throw __F(_T("format error: duplicate directive %public_end"));

                    public_end = true;
                    for (auto it : __build_context->all_branches())
                    {
                        analyze_branch_node_t * branch = it.second;
                        if (branch->level == 0 && !branch->name.empty() && branch->name[0] != _T('_'))
                        {
                            public_values.insert(it.first);
                            __build_context->public_rules.insert(it.first);
                            __public_names.insert(branch->name);
                        }
                    }
                }
                else if (directive == _T("language"))
                {
                    // %language name: the rules that follow are those of the language, up to the next %language. They are private to it.
                    if (!public_end)
                        throw __F(_T("format error: %language is before %public_end: the common patterns are not of a language"));

                    skip_whitespace(__p);
                    __owner = __read_name();

                    // The nodes of the segment are of the next language (their rank is the order of the patterns, the order of `using language`).
                    __build_context->next_language(__owner);
                }
                else
                {
                    throw __FF(_T("format error: unknown directive \"%1%\" (the directives that are known are public_end and language)"), directive);
                }
            }
            else if (*__p == _T('$'))
            {
                __p++;

                // $+name: ... ; adds the alternatives to a public rule (a rule of the common patterns, read before %public_end); $+: ... ; adds them to the root.
                bool extend = (*__p == _T('+'));
                if (extend)
                    __p++;

                string_t branch_name = __read_name();

                bool hidden_mark = false;
                std::set<string_t> hide_marks;
                hide_marks.swap(__pending_hide);
                if (!__pending_complete.empty())
                {
                    hidden_mark = (string_t(_T(",")) + __pending_complete + _T(",")).find(_T(",hidden,")) != string_t::npos;
                    __build_context->completes[branch_name] = __pending_complete;
                    __pending_complete.clear();
                }

                char_t next_char = __next_char();
                switch (next_char)
                {
                    case _T('\0'):
                        throw __F(_T("format error: branch name empty"));

                    case _T(':'): {

                        if (extend)
                        {
                            analyze_branch_node_t * target = root;

                            if (!al::is_empty(branch_name))
                            {
                                if (branch_name[0] == _T('_'))
                                    throw __FF(_T("format error: $+%1% extends a private rule: a name that begins with _ is not public"), branch_name);

                                __node_value_t value = __branch_value(branch_name, false);
                                target = __build_context->get_branch(value);

                                if (target == nullptr || !public_values.count(value))
                                    throw __FF(_T("format error: $+%1% extends a rule that is not public: only the rules of the common patterns can be extended"), branch_name);
                            }
                            else if (target == nullptr)
                            {
                                throw __F(_T("format error: $+: has no root branch before it"));
                            }

                            // The place of a public rule in the text decides its left cycles (a reference that is before the place of the rule does not go on
                            // with it, the ones after it do: see __left_cycle_t). The rule has no place of its own: every language that adds alternatives to
                            // a rule that is empty in the common patterns places it where the language adds its first ones, and the references of the language
                            // are read against that place; the others, against the first place. So the languages are one as the others, the order of the
                            // patterns is the order of the alternatives.
                            if (target != root)
                                __build_context->place_rule(target);

                            __read_branch(ctx, branch_name, branch_name, 0, false, target);
                            break;
                        }

                        // A public rule is made by the common patterns: the others add their alternatives to it.
                        if (public_end && __public_names.count(branch_name))
                            throw __FF(_T("format error: $%1% is a public rule, it is not defined again: add the alternatives with $+%1%"), branch_name);

                        analyze_branch_node_t * branch = __read_branch(ctx, branch_name, 0);
                        branch->hidden = hidden_mark;
                        branch->hide = hide_marks;

                        if (!al::is_empty(branch_name) && __build_context->get_branch(branch->key.value) != nullptr)
                            throw __FF(_T("format error: duplicate rule $%1%"), branch_name);

                        if (al::is_empty(branch_name))
                        {
                            if (root != nullptr)
                                throw __F(_T("format error: duplicate root branch $"));

                            root = (analyze_root_node_t *)branch;
                        }

                        __build_context->add_branch(branch);

                    }   break;

                    default:
                        throw __FF(_T("format error: unexpected char '%1%'"), next_char);
                }
            }
            else if (*__p == _T('#'))
            {
                __skip_comment();
            }
            else if (*__p == _T('['))
            {
                // [complete: type, name]: what an editor completes in the place of the rule that follows (type, name, member, none).
                const char_t * end = __p;
                while (*end != 0 && *end != _T(']'))
                    end++;

                if (*end == 0)
                    throw __F(_T("format error: the mark [ is not closed"));

                string_t mark(__p + 1, end);
                size_t colon = mark.find(_T(':'));
                string_t key = colon == string_t::npos? mark : mark.substr(0, colon);
                key.erase(std::remove_if(key.begin(), key.end(), [](char_t c) { return c == _T(' ') || c == _T('\t') || c == _T('\r') || c == _T('\n'); }), key.end());
                if ((key != _T("complete") && key != _T("hide")) || colon == string_t::npos)
                    throw __FF(_T("format error: unknown mark [%1%] (the marks that are known are [complete: ...] and [hide: ...])"), mark);

                string_t kinds;
                for (char_t c : mark.substr(colon + 1))
                {
                    if (c != _T(' ') && c != _T('\t') && c != _T('\r') && c != _T('\n'))
                        kinds += c;
                }

                if (kinds.empty())
                    throw __F(_T("format error: [complete: ] has no kind"));

                if (key == _T("hide"))
                {
                    // [hide: abstract, override]: tokens, separated by commas.
                    string_t token;
                    for (char_t c : kinds + _T(","))
                    {
                        if (c != _T(','))
                        {
                            token += c;
                        }
                        else if (!token.empty())
                        {
                            __pending_hide.insert(token);
                            token.clear();
                        }
                    }
                }
                else
                {
                    __pending_complete = kinds;
                }

                __p = end + 1;
            }
            else
            {
                throw __FF(_T("format error: branch name unexpect char \"%1%\""), *__p);
            }
        }

        if (root == nullptr)
            throw __F(_T("no root branch $"));

#if __EnableTrace >= 2
        //__print_branches();
#endif

        for (analyze_branch_ref_node_t * ref_node : ctx.branch_ref_nodes)
        {
            __node_value_t branch_value = ref_node->key.value;
            if (__build_context->get_branch(branch_value) == nullptr)
            {
                if (branch_value < 0)
                    throw __FF(_T("unknown branch \"%1%\""), __branch_name(branch_value));

                ref_node->expandable = false;
            }
        }

        analyze_tree_exchange_context_t exchange_context(__build_context);
        for (auto it : __build_context->all_branches())
        {
            analyze_branch_node_t * branch = it.second;
            __revise_repeat(branch);
        }

        for (auto it : __build_context->all_branches())
        {
            analyze_branch_node_t * branch = it.second;
            __exchange(exchange_context, branch);
        }

        for (auto it : __build_context->all_branches())
        {
            analyze_branch_node_t * branch = it.second;
            __process_left_cycle(*__build_context, branch);
        }

        __break_expandable_cycles(*__build_context);

        return root;
    }

    // Split tag.
    template<typename f_t> void __split_tag(const string_t & tag, f_t f)
    {
        char_t s[tag.length() + 1], * p0 = s;
        for (const char_t * p = tag.c_str(); ; p++)
        {
            char_t c = *p;
            switch (c)
            {
                case _T('\0'):
                    *p0 = _T('\0');
                    f(s, p0 - s);
                    return;

                case _T(','):
                    *p0 = _T('\0');
                    f(s, p0 - s);
                    p0 = s;
                    break;

                default:
                    *p0++ = c;
                    break;
            }
        }
    }

    // Analyze tag.
    void __analyze_tag(string_t & tag, string_t * out_flag, __weight_t * out_weight)
    {
        __split_tag(tag, [&out_weight, &out_flag](const char_t * s, size_t len) {

            switch (s[0])
            {
                case _T('!'): {
                    int weight;
                    if (*(s + 1) == _T('\0'))
                    {
                        weight = 1;
                    }
                    else
                    {
                        try
                        {
                            weight = boost::lexical_cast<int>(s + 1, len - 1);
                        }
                        catch (boost::bad_lexical_cast & e)
                        {
                            throw _EC(convert_error, _F(_T("analyze node weight format error:")
                                _T("cannot convert '%1%' to int"), s + 1));
                        }
                    }

                    if (weight >= max_value<__weight_t>() || weight <= min_value<__weight_t>())
                        throw _EC(overflow, _T("analyze node weight overflow"));

                    *out_weight = (__weight_t)weight;
                }   break;

                default:
                    *out_flag = string_t(s);
                    break;
            }
        });
    }

    // Reads token.
    string_t analyze_tree_builder_t::__read_token(string_t & out_tag)
    {
        string_t s;
        bool flag_assigned = false;

        while (true)
        {
            char_t c = *__p;
            if (c == _T('\\'))
            {
                if (*++__p == _T('\0'))
                    throw _E(__e_t::format_error);
                s.push_back(*__p++);
            }
            else if (c == _T(':'))
            {
                if (flag_assigned)
                    throw __FF(_T("multipy flags of \"%1%\""), s);

                flag_assigned = true;
                out_tag = std::move(s);

                if (out_tag.length() == 0)
                    throw __F(_T("empty token flag"));

                if (al::is_whitespace(*++__p))
                    throw __FF(_T("unexpected empty char after flag \"%1%\""), out_tag);

                s.clear();
            }
            else if (is_analyze_tree_token_end(c))
            {
                break;
            }
            else
            {
                s.push_back(*__p++);
            }
        }

        if (s.length() == 0)
            throw _E(__e_t::format_error, _T("format error: empty token name"));

        return s;
    }

    // Reads branch.
    analyze_branch_node_t * analyze_tree_builder_t::__read_branch(
            __read_branch_context_t & ctx, const string_t & branch_name,
            const string_t & current_name, int level, bool inner, analyze_branch_node_t * existing)
    {
        __skip_whitespace_with_expect();

        analyze_branch_node_t * current;
        bool is_root = al::is_empty(branch_name);
        if (existing != nullptr)
        {
            // The alternatives are added to the branch that has been read ($+name: ... ;): they are after its alternatives, so those that were first have the
            // priority when two of them match the same code (see __leaf_less).
            current = existing;
        }
        else if (is_root)
        {
            current = __new_node<analyze_root_node_t>();
        }
        else
        {
            current = __new_node<analyze_branch_node_t>(
                current_name.length()? __branch_value(current_name) : 0,
                current_name, level, inner
            );
        }

        analyze_normal_node_t * last = nullptr;

        auto append_node = [&last, &current](analyze_normal_node_t * node) {

            if (last == nullptr)
                current->subnodes.append(node);
            else
                last->nodes.append(node);

            last = node;
            node->branch = current;
        };

        auto append_end = [&last, &current, this]() {

            if (last != nullptr)
            {
                last->nodes.append(__new_node<analyze_end_node_t>(
                    current->subnodes.last(), current
                ));

                last = nullptr;
            }
        };

        bool semicolon = false;

        char_t c;
        while ((c = *__p))
        {
            // [hide: a, b] in a group (or in the body of a rule): the words that the group accepts and an editor does not offer. ( [ is a token too, so the text tells.)
            if (c == _T('[') && string_t(__p, std::min<size_t>(6, string_t(__p).size())) == _T("[hide:"))
            {
                const char_t * end = __p;
                while (*end != 0 && *end != _T(']'))
                    end++;

                if (*end == 0)
                    throw __F(_T("format error: the mark [hide: is not closed"));

                string_t token;
                for (const char_t * q = __p + 6; q <= end; q++)
                {
                    if (q == end || *q == _T(','))
                    {
                        if (!token.empty())
                            current->hide.insert(token);

                        token.clear();
                    }
                    else if (*q != _T(' ') && *q != _T('\t') && *q != _T('\r') && *q != _T('\n'))
                    {
                        token += *q;
                    }
                }

                __p = end + 1;
                continue;
            }

            switch (c)
            {
                case _T('('): {
                    __p++;

                    string_t subname = __read_subname();
                    if (subname.length() > 0)
                    {
                        subname = __join_branch_name(branch_name, subname);
                        auto node = __read_branch(ctx, branch_name, subname, level + 1, true);
                        __build_context->add_branch(node);

                        append_node(__new_node<analyze_branch_ref_node_t>(
                            node->key.value, subname, _T(""), 0
                        ));
                    }
                    else
                    {
                        auto node = __read_branch(ctx, branch_name, subname, level + 1, true);
                        append_node(node);
                    }

                } break;

                case _T(';'):
                    if (level != 0)
                        throw __F(__format_error(_T("format error: missing \")\"")));
                    __p++;
                    append_end();
                    semicolon = true;
                    goto label_end;

                case _T(')'):
                    if (level == 0)
                        throw __F(__format_error(_T("format error: unexpect \")\"")));
                    __p++;
                    append_end();
                    goto label_end;

                case _T('|'):
                    append_end();
                    __p++;
                    break;

                case _T('*'):
                case _T('+'):
                case _T('?'):
                    if (last == nullptr)
                        throw __F(__format_error(_T("format error: unexpect char \"%1%\""), c));

                    if (last->repeat_type != analyze_node_repeat_type_t::once)
                        throw __F(__format_error(_T("format error: duplicate repeat type")));

                    typedef analyze_node_repeat_type_t repeat_type_t;
                    last->repeat_type = (c == _T('*'))? repeat_type_t::star
                            : (c == _T('+'))? repeat_type_t::plus : repeat_type_t::question;
                    __p++;
                    break;

                case _T('#'):
                    __skip_comment();
                    break;

                case _T(':'):
                    throw __F(_T("format error: unexpected char ':'"));

                default:
                    if (!al::is_whitespace(c))
                    {
                        string_t tag;
                        string_t name = __read_token(tag);

                        if (name.length() == 0)
                            throw __F(_T("format error: token name empty"));

                        __weight_t weight = 0;
                        string_t flag;
                        __analyze_tag(tag, &flag, &weight);

                        if (name[0] == _T('$'))      // branch ref
                        {
                            name = name.substr(1);
                            if (name.length() == 0)
                                throw __F(_T("format error: branch ref name missing"));

                            string_t subname = __join_branch_name(branch_name, name);
                            __node_value_t value = __branch_value(subname, false);

                            analyze_branch_ref_node_t * node;
                            if (!__is_unknown(value))
                                node = __new_node<analyze_branch_ref_node_t>(value, subname,
                                                                            flag, weight);
                            else
                                node = __new_node<analyze_branch_ref_node_t>(
                                                __branch_value(name), name, flag, weight);

                            ctx.branch_ref_nodes.push_back(node);
                            append_node(node);
                        }
                        else    // token
                        {
                            __node_value_t value = __token_value(name);
                            auto node = __new_node<analyze_token_node_t>(value, name, flag, weight);
                            append_node(node);
                        }
                    }
                    else
                    {
                        __p++;
                    }

                    break;
            }
        }

    label_end:
        if (!semicolon && level == 0)
        {
            throw __F(__format_error(_T("format error: missing ';' in %1%"),
                is_root? string_t(_T("root branch")) : sprintf(_T("branch %1%"),  branch_name)
            ));
        }

        return current;
    }

    // Reads branch.
    analyze_branch_node_t * analyze_tree_builder_t::__read_branch(__read_branch_context_t & ctx,
                                        const string_t & branch_name, int level)
    {
        return __read_branch(ctx, branch_name, branch_name, level);
    }

    // Reads name.
    string_t analyze_tree_builder_t::__read_name()
    {
        const char_t * p = __p;
        read_token(__p);
        return string_t(p, __p);
    }

    // Reads subname.
    string_t analyze_tree_builder_t::__read_subname()
    {
        const char_t * p = __p;

        __skip_whitespace_with_expect();
        if (*__p == _T('$'))
        {
            __p++;
            string_t subname = __read_name();

            if (subname.length() == 0)
                throw __F(__format_error(_T("format error: sub branch name empty")));

            if (__is_expect(_T(':')))
            {
                return std::move(subname);
            }
        }

        __p = p;
        return _T("");
    }

    // Returns whether it is an expected char.
    bool analyze_tree_builder_t::__is_expect(char_t c)
    {
        if (skip_whitespace(__p) && *__p == c)
        {
            __p++;
            return true;
        }

        return false;
    }

    // Returns next char.
    char_t analyze_tree_builder_t::__next_char()
    {
        if (!skip_whitespace(__p))
            return _T('\0');

        return *__p++;
    }

    // Returns an expected char, raises exception if it's unexpected.
    void analyze_tree_builder_t::__expect(char_t c)
    {
        if (!__is_expect(c))
        {
            throw _E(__e_t::format_error,
                sprintf(_T("format error: expect %1%, find %2%"), c, *__p));
        }
    }

    // Skip comment.
    bool analyze_tree_builder_t::__skip_comment()
    {
        while (*++__p)
        {
            if (*__p == _T('\n'))
            {
                __p++;
                return true;
            }
        }

        return false;
    }

    // Skips whitespace with excepted.
    void analyze_tree_builder_t::__skip_whitespace_with_expect()
    {
        if (!skip_whitespace(__p))
            throw _E(__e_t::format_error);
    }

    // Join branch names.
    string_t analyze_tree_builder_t::__join_branch_name(
                                    const string_t & name1, const string_t & name2)
    {
        if (!name1.length())
            return name2;

        if (!name2.length())
            return name1;

        return name1 + _T(".") + name2;
    }

    // Returns branch value.
    __node_value_t analyze_tree_builder_t::__branch_value(const string_t & name, bool auto_create)
    {
        // A rule that is private to its owner has the name with the owner (owner::name): the provider gets it, the languages that give the
        // values of their rules look for the name after the owner. The names of the public rules, and all the names when the patterns have no owner, are as they are.
        const string_t scoped = __scope(name);
        return al::map_get(__branch_node_value_map, scoped, [&] () {

            if (name.empty())
                return __root_node_value;

            __node_value_t value = __provider->get_node_value(scoped, __node_type_t::branch);
            if (value < __unknown_node_value)
                throw _E(__e_t::unknown_branch, sprintf(_T("custom branch value must >= 0")));

            if (__is_unknown(value) && auto_create)
                value =  --__next_custome_branch_value;

            __branch_node_name_map[value] = scoped;

            return value;

        });
    }

    // Returns the name that a rule has in the maps of the values.
    string_t analyze_tree_builder_t::__scope(const string_t & name) const
    {
        // The root, and the rules when there is no owner.
        if (__owner.empty() || name.empty())
            return name;

        // A public rule has its own name (the names of its inner branches, `atom.__item`, are private).
        if (__public_names.count(name))
            return name;

        return __owner + _T("::") + name;
    }

    // Print branches.
    void analyze_tree_builder_t::__print_branches()
    {
        struct item_t { string_t name; __node_value_t value; };
        std::vector<item_t> items;

        al::transform(__branch_node_value_map, std::back_inserter(items), [](auto & it) {
            return item_t { it.first, it.second };
        });

        al::sort(items, [](auto & it1, auto & it2) { return it1.value < it2.value; });
        for (auto & it : items)
        {
            if (!__is_unknown(it.value))
                _PF(_T("branch %1%: %2%"), it.value, it.name);
        }
    }

    // Returns token value of name.
    __node_value_t analyze_tree_builder_t::__token_value(const string_t & name)
    {
        // The tokens that a segment of a language names are asked with the owner before them (owner::name): the language that has a token of the name
        // in its lexicon gives its own, the others go on with the name that cs has.
        const string_t scoped = (__owner.empty() || name == _T("code_end") || name == _T("flag_start"))? name : __owner + _T("::") + name;

        return al::map_get(__token_node_value_map, scoped, [&] () {

            __node_value_t value = __provider->get_node_value(scoped, __node_type_t::token);

            // No language knows it with the owner: it is the token that the languages before it have.
            if (__is_unknown(value) && scoped != name)
                value = __provider->get_node_value(name, __node_type_t::token);

            if (__is_unknown(value))
                throw _EF(__e_t::unknown_token, _title(__e_t::unknown_token), name);

            __token_node_name_map[value] = name;
            return value;

        });
    }

    // Returns branch name of node value.
    const string_t & analyze_tree_builder_t::__branch_name(const __node_value_t & value)
    {
        auto it = __branch_node_name_map.find(value);
        if (it != __branch_node_name_map.end())
            return it->second;

        return empty_str;
    }

    // Returns token name of node value.
    const string_t & analyze_tree_builder_t::__token_name(const __node_value_t & value)
    {
        auto it = __token_node_name_map.find(value);
        if (it != __token_node_name_map.end())
            return it->second;

        return empty_str;
    }

    ////////// ////////// ////////// ////////// //////////

    // Node equals wrapper for compare.
    struct __node_equals_wrapper_t
    {
        // Constructor.
        __node_equals_wrapper_t(const analyze_node_t * node)
            : node(node) { }

        const analyze_node_t * node;

        // Returns whether a wrapper is less than another.
        bool operator < (const __node_equals_wrapper_t & other) const
        {
            return node->less(*other.node);
        }

        // Returns whether two wrappers are equals.
        bool operator == (const __node_equals_wrapper_t & other) const
        {
            return node->equals(*other.node);
        }
    };

    // Wraps a node.
    __AlwaysInline __node_equals_wrapper_t __wrap(const analyze_node_t * node)
    {
        return __node_equals_wrapper_t(node);
    }

    // Compare two nodes.
    __AlwaysInline int __cmp(const analyze_node_t * node1, const analyze_node_t * node2)
    {
        __node_equals_wrapper_t w1 = __wrap(node1), w2 = __wrap(node2);
        return w1 == w2? 0 : w1 < w2? -1 : 1;
    }

    ////////// ////////// ////////// ////////// //////////

    // Analyze tree exchange.
    class analyze_tree_exchange_t
    {
    public:

        // Constructor.
        analyze_tree_exchange_t(analyze_tree_exchange_context_t & context,
                analyze_branch_node_t * branch)
            : __context(context), __build_context(context.build_context)
            , __branch(branch)
        {
            _A(branch != nullptr);
        }

        // Do exchange.
        void exchange()
        {
            __exchange_branch(__branch);

#if __EnableEmptyNode
            __exchange_empty();
#endif
            __merge_branch(__branch);
            //__print(__branch);
        }

    private:
        analyze_tree_exchange_context_t & __context;
        analyze_tree_build_context_t * __build_context;
        analyze_branch_node_t * __branch;

        struct __empty_node_data_t
        {
            analyze_empty_node_t * node;
            std::vector<analyze_normal_node_t *> prenodes;
        };

        std::set<analyze_node_t *> __exchanged_set;
        std::queue<analyze_normal_node_t *> __exchange_queue;
        std::map<analyze_nodes_t *, __empty_node_data_t> __empty_node_map;

        // Returns new empty node.
        analyze_empty_node_t * __new_empty_node()
        {
            return __build_context->new_node<analyze_empty_node_t>();
        }

        // Exchange branch.
        void __exchange_branch(analyze_branch_node_t * branch)
        {
            for (__node_unit_t u : branch->subnodes)
            {
                __join(branch, u);
            }

            while (!__exchange_queue.empty())
            {
                analyze_normal_node_t * normal_node = __exchange_queue.front();
                __exchange_queue.pop();

                __exchange(normal_node);
            }

            branch->subnodes.swap(branch->nodes);
            branch->nodes.clear();
        }

        // Exchange empty.
        void __exchange_empty()
        {
            std::vector<__empty_node_data_t *> datas;
            for (auto & it : __empty_node_map)
                datas.push_back(&it.second);

            std::sort(datas.begin(), datas.end(), [](__empty_node_data_t * d1, __empty_node_data_t * d2) {
                return d1->node->index < d2->node->index;
            });

            for (__empty_node_data_t * p_data : datas)
            {
                __empty_node_data_t & data = *p_data;
                if (data.prenodes.size() <= 1)
                {
                    analyze_normal_node_t * prenode = data.prenodes[0];
                    analyze_nodes_t & nodes = __is_branch(prenode)?
                            ((analyze_branch_node_t *)prenode)->subnodes : prenode->nodes;

                    nodes.append(data.node->nodes);
                    nodes.remove(__node_unit_t(data.node));
                }
            }
        }

        // Exchange normal node.
        void __exchange(analyze_normal_node_t * normal_node)
        {
            analyze_nodes_t nodes;
            normal_node->nodes.swap(nodes);

            for (__node_unit_t u0 : nodes)
            {
                __join(normal_node, u0);
            }

            __repeat_type_t repeat_type = __get_repeat_type(normal_node);
            if (repeat_type == __repeat_type_t::star || repeat_type == __repeat_type_t::plus)
            {
                __join(normal_node, normal_node);
            }
        }

        // Pushes a node unit.
        void __push(__node_unit_t u)
        {
            analyze_normal_node_t * normal_node;
            if (!__exchanged_set.insert(*u).second || !(normal_node = __to_normal(*u)))
                return;

            __exchange_queue.push(normal_node);
        }

        // Joins two nodes.
        void __join(analyze_normal_node_t * prenode, __node_unit_t u)
        {
            switch (u->node_type())
            {
                case __node_type_t::branch:
                    __join_subnodes(prenode, ((analyze_branch_node_t *)*u)->subnodes);
                    break;

                case __node_type_t::branch_ref:
                case __node_type_t::token:
                case __node_type_t::empty:
                    __join_node(prenode, u);
                    __push(u);
                    break;

                case __node_type_t::end: {
                    analyze_branch_node_t * branch = __owner_branch(u);
                    if (branch->branch == nullptr)
                    {
                        __join_node(prenode, *u);
                    }
                    else
                    {
                        __join_subnodes(prenode, branch->nodes);

                        typedef __repeat_type_t t;
                        __repeat_type_t repeat_type = branch->repeat_type;
                        if (repeat_type == t::star || repeat_type == t::plus)
                        {
                            __join_subnodes(prenode, branch->subnodes);
                        }
                    }
                }   break;

                default:
                    X_UNEXPECTED_F("unexpect branch type: %1%", u->node_type());
            }

            analyze_normal_node_t * normal_node;
            if ((analyze_node_t *)prenode != *u && (normal_node = __to_normal(*u)))
            {
                switch (__get_repeat_type(normal_node))
                {
                    case __repeat_type_t::question:
                        __join_subnodes(prenode, normal_node->nodes);
                        break;

                    case __repeat_type_t::star:
                        __join_subnodes(prenode, normal_node->nodes);
                        break;

                    case __repeat_type_t::plus:
                    default:
                        if (__is_illusory(*u))
                            __join_subnodes(prenode, normal_node->nodes);
                        break;
                }
            }
        }

        // Returns repeat type.
        __repeat_type_t __get_repeat_type(analyze_node_t * node)
        {
            __repeat_type_t repeat_type = node->repeat_type;
            if (!__is_branch_ref(node))
                return repeat_type;

            analyze_branch_node_t * branch = __build_context->get_branch(
                ((analyze_branch_ref_node_t *)node)->branch_value
            );

            if (branch == nullptr)
                return repeat_type;

            return __substract_repeat_type(repeat_type, branch->repeat_type);
        }

        // Join subnodes.
        void __join_subnodes(analyze_normal_node_t * prenode, analyze_nodes_t & subnodes)
        {
            auto is_self = [&subnodes](analyze_node_t * node) {
                analyze_normal_node_t * normal_node = __to_normal(node);
                return normal_node && &normal_node->nodes == &subnodes;
            };

#if __EnableEmptyNode
            if (subnodes.size() - (int)al::any_of(subnodes, is_self) >= 2)
            {
                __empty_node_data_t & data = __empty_node_map[&subnodes];
                if (data.node == nullptr)
                {
                    data.node = __new_empty_node();
                    __join_node(prenode, data.node, 0);
                    data.prenodes.push_back(prenode);
                    prenode = data.node;
                }
                else
                {
                    __join_node(prenode, data.node, 0);
                    data.prenodes.push_back(prenode);
                    return;
                }
            }
#endif

            for (__node_unit_t u : subnodes)
            {
                if (is_self(u.node))
                    continue;

                __join(prenode, u.node); 
            }
        }

        // Joins node.
        void __join_node(analyze_normal_node_t * prenode, analyze_node_t * node)
        {
            prenode->nodes.append(node);
            node->branch = __branch;
        }

        //-------- ---------- ---------- ---------- ----------

        // Argumenst for determined whether it's illusory.
        struct __is_illusory_args_t
        {
            std::set<analyze_node_t *> walk_set;

            bool record(analyze_node_t * node)
            {
                return walk_set.insert(node).second;
            }
        };

        // Returns whether it's illusory.
        bool __is_illusory(analyze_node_t * node)
        {
            if (al::in(node->repeat_type, __repeat_type_t::star, __repeat_type_t::question))
                return true;

            switch (node->node_type())
            {
                case __node_type_t::branch_ref:
                    return __do_is_illusory((analyze_branch_ref_node_t *)node);

                case __node_type_t::branch:
                    return __do_is_illusory((analyze_branch_node_t *)node);

                default:
                    return false;
            }
        }

        // Returns whether the branch ref is illusory.
        bool __do_is_illusory(analyze_branch_ref_node_t * branch_ref)
        {
            analyze_branch_node_t * branch = __build_context->get_branch(branch_ref->branch_value);
            if (branch == nullptr)
                return false;

            return __do_is_illusory(branch);
        }

        // Returns whether a branch node is illusory.
        bool __do_is_illusory(analyze_branch_node_t * branch)
        {
            std::map<analyze_branch_node_t *, bool> & illusory_nodes = __context.illusory_nodes;
            auto it = illusory_nodes.find(branch);
            if (it != illusory_nodes.end())
                return it->second;

            illusory_nodes[branch] = false;
            __is_illusory_args_t args;
            bool is_illusory = __do_is_illusory(args, branch->subnodes);
            illusory_nodes[branch] = is_illusory;

            return is_illusory;
        }

        // Returns nodes is ilusory.
        bool __do_is_illusory(__is_illusory_args_t & args, analyze_nodes_t & nodes)
        {
            for (analyze_node_t * node : nodes)
            {
                if (node->node_type() == __node_type_t::end)
                    return true;

                if (__is_illusory(node))
                {
                    if (__do_is_illusory(args, node))
                        return true;
                }
            }

            return false;
        }

        // Returns whether node is illusory.
        bool __do_is_illusory(__is_illusory_args_t & args, analyze_node_t * node)
        {
            if (args.record(node))
            {
                analyze_normal_node_t * normal_node = __to_normal(node);
                if (normal_node != nullptr)
                    return __do_is_illusory(args, normal_node->nodes);
            }

            return false;
        }

        //-------- ---------- ---------- ---------- ----------

        typedef std::vector<analyze_node_t *> __analyze_node_vector_t;

        // Arguments for building relation.
        struct __build_relation_args_t
        {
            // Constructor.
            __build_relation_args_t(analyze_branch_node_t * branch)
                : branch(branch) { }

            analyze_branch_node_t * branch;
            std::map<analyze_node_t *, sp_t<__analyze_node_vector_t>, __node_index_less_t> relation_map;
            std::set<analyze_node_t *> walk_set;
            std::map<analyze_node_t *, analyze_node_t *, __node_index_less_t> exchange_map;

            // Records a node.
            bool record(analyze_node_t * node)
            {
                return walk_set.insert(node).second;
            }

            // Adds exchange.
            void add_exchange(analyze_node_t * from, analyze_node_t * to)
            {
                exchange_map[from] = to;
            }
        };

        // Merges branch.
        void __merge_branch(analyze_branch_node_t * branch)
        {
            while (__do_merge_branch(branch))
            {
                __remove_redundance_empty_nodes(branch);
            }
        }

        // Merges branch.
        bool __do_merge_branch(analyze_branch_node_t * branch)
        {
            __build_relation_args_t args(branch);
            __build_relations(args, branch->subnodes);
            __merge_nodes(args);

            return args.exchange_map.size() > 0;
        }

        // Builds relations.
        void __build_relations(__build_relation_args_t & args, analyze_nodes_t & nodes)
        {
            for (analyze_node_t * node : nodes)
            {
                __build_relation(args, node);
            }
        }

        // Builds relations.
        void __build_relation(__build_relation_args_t & args, analyze_node_t * node)
        {
            if (args.record(node))
            {
                analyze_normal_node_t * normal_node = __to_normal(node);
                if (normal_node != nullptr)
                    __build_relation(args, normal_node);
            }
        }

        // Builds relations.
        void __build_relation(__build_relation_args_t & args, analyze_normal_node_t * normal_node)
        {
            for (analyze_node_t * node : normal_node->nodes)
            {
                auto it = args.relation_map.find(node);
                if (it == args.relation_map.end())
                {
                    auto node_vector = new_sp<__analyze_node_vector_t>();
                    args.relation_map[node] = node_vector;
                    node_vector->push_back(normal_node);
                }
                else
                {
                    it->second->push_back(normal_node);
                }

                __build_relation(args, node);
            }
        }

        // Merge nodes.
        void __merge_nodes(__build_relation_args_t & args)
        {
            struct item_t
            {
                analyze_node_t * to;
                __analyze_node_vector_t * froms;
            };

            std::vector<item_t> items;
            al::transform(args.relation_map, std::back_inserter(items), [](auto it) {
                std::sort(it.second->begin(), it.second->end(), __node_index_less_t());
                return item_t { it.first, it.second.get() };
            });

            // The nodes that are merged are those that have the same froms: the froms are compared by their indexes (the same in every
            // run), not by their addresses.
            typedef al::multikey_t<std::vector<uint64_t>> key_t;
            auto indexes_of = [](const __analyze_node_vector_t & nodes) {
                std::vector<uint64_t> indexes;
                for (analyze_node_t * node : nodes)
                    indexes.push_back(node->index);

                return indexes;
            };

            std::stable_sort(items.begin(), items.end(), [&indexes_of](const item_t & it1, const item_t & it2) {
                int r = __cmp(it1.to, it2.to);
                if (r != 0)
                    return r < 0;

                std::vector<uint64_t> k1 = indexes_of(*it1.froms), k2 = indexes_of(*it2.froms);
                if (k1 != k2)
                    return k1 < k2;

                return it1.to->index < it2.to->index;
            });

            typedef __node_equals_wrapper_t wrapper_t;
            al::split_array(items,
                [&indexes_of](const item_t & it) { return std::make_tuple(__wrap(it.to), key_t(indexes_of(*it.froms))); },
                [this, &args](auto & key, auto begin, auto end) { __merge(args, begin, end); }
            );

            // Find all exchanged nodes and replace them.
            if (args.exchange_map.size() > 0)
            {
                __build_relation_exchange_args_t exchange_args(args.exchange_map);
                __relation_exchange(exchange_args, args.branch->subnodes);
            }
        }

        // Merges nodes.
        template<typename itor_t>
        void __merge(__build_relation_args_t & args, itor_t begin, itor_t end)
        {
            if (end - begin <= 1)
                return;

            analyze_node_t * new_node = __merge(begin, end);
            for (itor_t it = begin; it != end; it++)
            {
                args.add_exchange(it->to, new_node);
            }
        }

        // Merges nodes.
        template<typename itor_t>
        analyze_node_t * __merge(itor_t begin, itor_t end)
        {
            analyze_node_t * node = begin->to;
            __node_type_t node_type = node->node_type();
            analyze_normal_node_t * normal_node;

            switch (node_type)
            {
                case __node_type_t::token: {
                    auto first = (analyze_token_node_t *)node;
                    normal_node = __build_context->new_node<analyze_token_node_t>(
                        first->value, first->name
                    );
                }   break;

                case __node_type_t::branch_ref: {
                    auto first = (analyze_branch_ref_node_t *)node;
                    normal_node = __build_context->new_node<analyze_branch_ref_node_t>(
                        first->branch_value, first->name
                    );
                }   break;

                default:
                    throw _ECF(not_supported, _T("node type '%1%' not supported"), node_type);
            }

            for (itor_t it = begin; it != end; it++)
            {
                normal_node->nodes.append(((analyze_normal_node_t *)it->to)->nodes);
            }

            return normal_node;
        }

        // Arguments for building relation exchange.
        struct __build_relation_exchange_args_t
        {
            __build_relation_exchange_args_t(
                std::map<analyze_node_t *, analyze_node_t *, __node_index_less_t> & exchange_map)
                : exchange_map(exchange_map) { }

            std::set<analyze_node_t *> walk_set;
            std::map<analyze_node_t *, analyze_node_t *, __node_index_less_t> & exchange_map;

            bool record(analyze_node_t * node)
            {
                return walk_set.insert(node).second;
            }
        };

        // Relation exchange.
        void __relation_exchange(__build_relation_exchange_args_t & args, analyze_node_t * node)
        {
            if (args.record(node))
            {
                analyze_normal_node_t * normal_node = __to_normal(node);
                if (normal_node != nullptr)
                    __relation_exchange(args, normal_node->nodes);
            }
        }

        // Relation exchange.
        void __relation_exchange(__build_relation_exchange_args_t & args, analyze_nodes_t & nodes)
        {
            for (auto it : args.exchange_map)
            {
                analyze_node_t * from = it.first, * to = it.second;
                nodes.replace(from, to);

                for (analyze_node_t * node : nodes)
                {
                    __relation_exchange(args, node);
                }
            }
        }

        //-------- ---------- ---------- ---------- ----------

        // Arguments for remove redundance empty nodes.
        struct __remove_redundance_empty_node_args_t
        {
            std::set<analyze_node_t *> walk_set;

            bool record(analyze_node_t * node)
            {
                return walk_set.insert(node).second;
            }
        };

        // Removes redundance empty nodes.
        void __remove_redundance_empty_nodes(analyze_branch_node_t * branch)
        {
            __remove_redundance_empty_node_args_t args;
            __remove_redundance_empty_nodes(args, branch->subnodes);
        }

        // Removes redundance empty nodes.
        void __remove_redundance_empty_node(__remove_redundance_empty_node_args_t & args,
                                                                    analyze_node_t * node)
        {
            if (args.record(node))
            {
                analyze_normal_node_t * normal_node = __to_normal(node);
                if (normal_node != nullptr)
                    __remove_redundance_empty_nodes(args, normal_node->nodes);
            }
        }

        // Removes redundance empty nodes.
        void __remove_redundance_empty_nodes(__remove_redundance_empty_node_args_t & args,
                                                        analyze_nodes_t & nodes)
        {
            al::svector_t<analyze_empty_node_t *> removing_nodes;
            for (analyze_node_t * node : nodes)
            {
                analyze_empty_node_t * empty_node;
                if (node->node_type() == __node_type_t::empty &&
                        (empty_node = (analyze_empty_node_t *)node)->nodes.size() == 1)
                {
                    removing_nodes.push_back(empty_node);
                }

                __remove_redundance_empty_node(args, node);
            }

            for (analyze_empty_node_t * empty_node : removing_nodes)
            {
                nodes.remove(empty_node);
                nodes.append(*empty_node->nodes.begin());
            }
        }

        //-------- ---------- ---------- ---------- ----------

        // Prints analyze branch.
        void __print(analyze_branch_node_t * branch)
        {
            _P(_T("\nBRANCH:"), _str(branch));
            std::set<analyze_node_t *> printed_set;

            __print_node(branch, branch->subnodes);
            __print(branch, printed_set);
        }

        // Prints analyze node.
        void __print(analyze_node_t * node, std::set<analyze_node_t *> & printed_set)
        {
            analyze_normal_node_t * normal_node;
            if (!printed_set.insert(node).second || !(normal_node = __to_normal(node)))
                return;

            __print_node(normal_node, normal_node->nodes);

            if (node->node_type() == __node_type_t::branch)
            {
                for (analyze_node_t * subnode : ((analyze_branch_node_t *)normal_node)->subnodes)
                {
                    __print(subnode, printed_set);
                }
            }

            for (analyze_node_t * subnode : normal_node->nodes)
            {
                __print(subnode, printed_set);
            }
        }

        // Prints analyze node.
        void __print_node(analyze_node_t * node, analyze_nodes_t & nodes)
        {
            for (__node_unit_t u : nodes)
            {
                _P(sprintf(_T("%1% => %2%(%3%)"), _str(node), _str(*u)));
            }
        }
    };

    // Exchange branch node.
    void __exchange(analyze_tree_exchange_context_t & context, analyze_branch_node_t * branch)
    {
        analyze_tree_exchange_t(context, branch).exchange();
    }

    // Revise repeat types.
    void __revise_repeat_type(analyze_branch_node_t * branch)
    {
        analyze_node_t * standalone_child = __get_standalone_child(branch);
        if (standalone_child != nullptr)
        {
            standalone_child->repeat_type = __combine_repeat_type(branch->repeat_type,
                                            standalone_child->repeat_type);
            branch->repeat_type = __repeat_type_t::once;
        }

        for (analyze_node_t * subnode : branch->subnodes)
        {
            if (__is_branch(subnode))
            {
                __revise_repeat_type((analyze_branch_node_t *)subnode);
            }
        }

        for (analyze_node_t * node : branch->nodes)
        {
            if (__is_branch(node))
            {
                __revise_repeat_type((analyze_branch_node_t *)node);
            }
        }
    }

    // Revise repeat branch nodes.
    void __revise_repeat(analyze_branch_node_t * branch)
    {
        __revise_repeat_type(branch);

        analyze_node_t * standalone_child = branch;
        analyze_node_t * node;

        while (__is_branch(standalone_child) && 
            (node = __get_standalone_child((analyze_branch_node_t *)standalone_child)) != nullptr)
        {
            standalone_child = node;
        }

        branch->repeat_type = standalone_child->repeat_type;
    }

    ////////// ////////// ////////// ////////// //////////

    // Revise left cyclies.
    class __left_cycle_t
    {
    public:

        // Constructor.
        __left_cycle_t(analyze_tree_build_context_t & context, analyze_branch_node_t * branch)
            : __context(context), __branch(branch)
        { }

        // Execute it.
        void execute()
        {
            __execute_left_cycle_process(__branch->subnodes);
        }

    private:
        analyze_tree_build_context_t & __context;
        analyze_branch_node_t * __branch;

        struct __ctx_t
        {
            std::set<analyze_branch_node_t *> __nodes;

            bool record_branch(analyze_branch_node_t * branch)
            {
                return __nodes.insert(branch).second;
            }
        };

        // Do execute left cycle process.
        void __execute_left_cycle_process(analyze_nodes_t & nodes)
        {
            for (analyze_node_t * node : nodes)
            {
                if (__is_branch_ref(node))
                {
                    analyze_branch_ref_node_t * ref_node = (analyze_branch_ref_node_t *)node;
                    ref_node->is_left_cycle = __exists_left_cycle(ref_node);

                    analyze_branch_node_t * ref_branch = __get_branch(ref_node->branch_value);
                    if (ref_branch != nullptr)
                    {
                        // The alternatives that a language adds to a public rule are read where the language adds them, after the rules that it wrote for them
                        // (a rule that is written after the line that adds it is the same as one before it): a reference of them to a rule of the language is
                        // after that rule. The others are read against the place of the rule (a public rule: its place, the other: the rule itself).
                        bool in_extension = __context.is_placed(__branch);
                        bool is_public = __context.is_public(ref_branch);
                        bool after = in_extension && !is_public? true
                                   : (is_public? ref_node->index > __context.place_of(ref_node, ref_branch) : ref_node->index > ref_branch->index);

                        ref_node->expandable = !ref_node->is_left_cycle || (after && __branch != ref_branch);

                        ref_node->is_dead_cycle = ref_node->is_left_cycle &&
                                                   __is_dead_cycle(ref_node);
                    }
                    else
                    {
                        ref_node->expandable = false;
                    }
                }
            }
        }

        // Returns whether it is has left cycles.
        bool __exists_left_cycle(analyze_branch_ref_node_t * ref_node)
        {
            __ctx_t ctx;
            return __exists_left_cycle(ctx, ref_node);
        }

        // Returns whether it is has left cycles.
        bool __exists_left_cycle(__ctx_t & ctx, analyze_branch_ref_node_t * ref_node)
        {
            analyze_branch_node_t * ref_branch = __get_branch(ref_node->branch_value);
            if (ref_branch == nullptr)
                return false;

            if (__branch == ref_branch)
                return true;

            if (!ctx.record_branch(ref_branch))
                return false;

            for (analyze_node_t * node : ref_branch->subnodes)
            {
                if (__is_branch_ref(node) &&
                    __exists_left_cycle(ctx, (analyze_branch_ref_node_t *)node))
                {
                    return true;
                }
            }

            return false;
        }

        // Returns whether it is dead cycle.
        bool __is_dead_cycle(analyze_branch_ref_node_t * ref_node)
        {
            __ctx_t ctx;
            return __is_dead_cycle(ctx, ref_node);
        }

        // Returns whether it is dead cycle.
        bool __is_dead_cycle(__ctx_t & ctx, analyze_branch_ref_node_t * ref_node)
        {
            analyze_branch_node_t * ref_branch = __get_branch(ref_node->branch_value);

            if (ref_branch == nullptr)
                return false;

            if (__branch == ref_branch)
                return __is_final_node(ref_node);

            if (!ctx.record_branch(ref_branch))
                return false;

            for (analyze_node_t * node : ref_branch->subnodes)
            {
                if (!__is_branch_ref(node))
                    continue;

                auto * sub_ref = (analyze_branch_ref_node_t *)node;

                // A reference on the way back to this branch that is not the last of its rule lets the cycle consume something: the cycle goes on only
                // through the references that end their rules (a: b ; b: c x ; c: a | y is not a dead cycle of a: it is a: a x). The closing
                // reference is checked by the call itself.
                if (__get_branch(sub_ref->branch_value) != __branch && !__is_final_node(sub_ref))
                    continue;

                if (__is_dead_cycle(ctx, sub_ref))
                    return true;
            }

            return false;
        }

        // Returns analyze branch for specified node value.
        analyze_branch_node_t * __get_branch(__node_value_t value)
        {
            return __context.get_branch(value);
        }
    };

    // Process left cycles.
    void __process_left_cycle(analyze_tree_build_context_t & context, analyze_branch_node_t * branch)
    {
        __left_cycle_t(context, branch).execute();
    }

    // The places of the rules in the text decide which references of a cycle go on, and they are those of one language: the alternatives that a language adds
    // to a rule of the common patterns are read at its place, the rules of it that refer to the rule are before or after it as it wrote them. The rules of
    // the languages that are together can make a cycle of references that all go on (a language that adds `$type_name *` to $type_name, with the places of
    // the others). The rules are visited by their order (the common patterns first); the reference that goes back to a rule that is being visited is the one
    // that closes the cycle, it is the left recursion of the rule that the repeat of the rule makes: it does not go on.
    void __break_expandable_cycles(analyze_tree_build_context_t & context)
    {
        std::vector<analyze_branch_node_t *> branches;
        for (auto it : context.all_branches())
            branches.push_back(it.second);

        std::sort(branches.begin(), branches.end(), [](analyze_branch_node_t * a, analyze_branch_node_t * b) { return a->index < b->index; });

        std::set<analyze_branch_node_t *> done, visiting;
        std::function<void (analyze_branch_node_t *)> visit = [&](analyze_branch_node_t * branch) {
            if (done.count(branch) > 0)
                return;

            visiting.insert(branch);
            for (analyze_node_t * node : branch->subnodes)
            {
                if (!__is_branch_ref(node))
                    continue;

                auto * ref_node = (analyze_branch_ref_node_t *)node;
                if (!ref_node->expandable)
                    continue;

                analyze_branch_node_t * target = context.get_branch(ref_node->branch_value);
                if (target == nullptr)
                    continue;

                if (visiting.count(target) > 0)
                    ref_node->expandable = false;
                else
                    visit(target);
            }

            visiting.erase(branch);
            done.insert(branch);
        };

        for (analyze_branch_node_t * branch : branches)
            visit(branch);
    }

    ////////// ////////// ////////// ////////// //////////

    // Parses analyze tree.
    analyze_tree_t * parse_analyze_tree(const char_t * pattern, memory_t * memory,
            analyze_tree_builder_provider_t * provider)
    {
        _A(pattern != nullptr);

        analyze_tree_build_context_t * build_context
                = memory_t::new_obj<analyze_tree_build_context_t>(memory, memory);

        analyze_tree_builder_t builder(build_context, pattern, provider);
        analyze_root_node_t * root = builder.build();

        std::vector<analyze_node_t *> nodes({ root });
        analyze_normal_path_node_t * path_node = build_context->
                new_path_node<analyze_normal_path_node_t>(nodes,  _T("<root>"));

        analyze_tree_t * tree = memory_t::new_obj<analyze_tree_t>(memory, root, path_node);
        tree->language_names = build_context->language_names;
        tree->completes = build_context->completes;

        return tree;
    }

    ////////// ////////// ////////// ////////// //////////
    // analyze_path_node_stack_t

    // Returns nodes of specified stack type.
    __stack_range_t analyze_path_node_stack_t::all(__stack_type_t type) const
    {
        __stack_unit_t * units = (__stack_unit_t *)this->units;
        switch (type)
        {
            case __stack_type_t::normal:
                return __stack_range_t(units, units + normal_count);

            case __stack_type_t::branch_switched:
                return __stack_range_t(units + normal_count, units + count);

            case __stack_type_t::all:
                return __stack_range_t(units, units + count);

            default:
                return __stack_range_t(units, units);
        }
    }

    // Creates a new analyze path node stack.
    analyze_path_node_stack_t * analyze_path_node_stack_t::new_stack(
            analyze_tree_build_context_t * context,
            const analyze_node_t * head, __node_count_t count)
    {
        size_t size = sizeof(analyze_path_node_stack_t) - sizeof(units)
                + count * sizeof(units[0]);

        return memory_t::new_obj<analyze_path_node_stack_t>(size, context->memory, head, count);
    }

    // Assigns path node.
    template<typename itor_t> void analyze_path_node_stack_t::assign(
                    analyze_tree_build_context_t * context, itor_t begin, itor_t end)
    {
        std::transform(begin, end, units, [](void ** stack) {
            const analyze_node_t * node = __next_stack_node(stack);
            __stack_unit_t unit(
                node, __stack_step(stack), __stack_path(stack), __stack_entrance(stack),
                node->key.value
            );

            unit.tolerated = __tolerated_stacks.count(stack) > 0;
            return unit;
        });
    }

    // Returns a new stack.
    template<typename itor_t>
    analyze_path_node_stack_t * analyze_path_node_stack_t::new_stack(
            analyze_tree_build_context_t * context,
            const analyze_node_t * head, itor_t begin, itor_t end)
    {
        size_t count = 0, normal_count = 0;
        for (auto it = begin; it != end; it++)
        {
            if (__stack_step(*it) == 0)
                normal_count++;

            count++;
        }

        __path_node_stack_t * node_stack = __path_node_stack_t::new_stack(context, head, count);

        node_stack->assign(context, begin, end);
        node_stack->normal_count = normal_count;

        return node_stack;
    }

    ////////// ////////// ////////// ////////// //////////
    // analyze_path_node_stacks_t

    // When build completed.
    void analyze_path_node_stacks_t::on_build_complete(analyze_tree_build_context_t * build_context,
                                                                                size_t count)
    {
        //_P(_T("on_build_complete, count ="), count);
    }

    // Returns path node stack of specified head.
    __AlwaysInline const __path_node_stack_t * analyze_path_node_stacks_t::stack_of(
                                                    const analyze_node_t * head) const
    {
        for (const __path_node_stack_t * stack = this->stack; stack; stack = stack->next)
        {
            if (stack->head == head)
            {
                return stack;
            }
        }

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////
    // analyze_path_node_t

    std::atomic<size_t> analyze_path_node_t::__counter(0);

    // Returns stacks of specified path node.
    __AlwaysInline const __path_node_stacks_t * analyze_path_node_t::stacks_of(
                                            const analyze_path_node_t * src) const
    {
        if (__stacks_count != __use_stacks_map)
        {
            for (__path_node_stacks_t * stacks = __stacks; stacks; stacks = stacks->next)
            {
                if ((void *)stacks->src == (void *)src)
                {
                    return stacks;
                }
            }
        }
        else
        {
            auto it = __stacks_map->find(src);
            if (it != __stacks_map->end())
                return it->second;
        }

        return nullptr;
    }

    // Prints stack.
    static void __print_stack(const analyze_node_t * const * stack)
    {
        std::wcout << (*stack)->to_string() 
                << _T("(") << (void *)*(stack) << _T(")")
                << _T(" -> ");

        if (*(stack + 1) == nullptr)
        {
            std::wcout << _T("... -> ") << (*(stack + 2))->to_string()
                << _T("(") << (void *)*(stack + 2) << _T(")");
        }
        else
        {
            std::wcout << (*(stack + 1))->to_string()
                << _T("(") << (void *)*(stack + 1) << _T(")");
        }
    }

    // Appends stacks.
    void analyze_path_node_t::append_stacks(analyze_path_node_t * src, std::vector<void **> & stacks)
    {
        append_stacks(__build_stacks(src, stacks));
    }

    // Appends stacks.
    void analyze_path_node_t::append_stacks(__path_node_stacks_t * stacks)
    {
        if (__stacks_count != __use_stacks_map)
        {
            if (++__stacks_count > __stacks_list_max_count)
            {
                __stacks_count = __use_stacks_map;

                typedef obj_wrap_t<__stacks_map_t> __x_stacks_map_t;
                __stacks_map_t * m = __build_context->new_obj<__x_stacks_map_t>();

                for (__path_node_stacks_t * s = __stacks; s; s = s->next)
                {
                    (*m)[s->src] = s;
                }

                (*m)[stacks->src] = stacks;
                __stacks_map = m;
            }
            else
            {
                stacks->next = __stacks;
                __stacks = stacks;
            }
        }
        else
        {
            (*__stacks_map)[stacks->src] = stacks;
        }
    }

    // Build stacks.
    __path_node_stacks_t * analyze_path_node_t::__build_stacks(analyze_path_node_t * src,
            std::vector<void **> & stacks)
    {
        _A(stacks.size() > 0);

        // The first of a stack is a node. The second is a node too, or a small number (a stack that switched branch).
        auto order_of = [](void * item) -> uint64_t {
            if ((arch_uint_t)item < __StackBufferMaxStep)
                return (uint64_t)(arch_uint_t)item;

            return (uint64_t)((analyze_node_t *)item)->index + __StackBufferMaxStep;
        };

        al::sort(stacks, [&order_of](void ** n1, void ** n2) {
            return al::cmp(order_of(n1[0]), order_of(n2[0]), order_of(n1[1]), order_of(n2[1])) > 0;
        });

        __path_node_stacks_t * node_stacks = __build_context->new_obj<__path_node_stacks_t>(src);
        __path_node_stack_t ** p_node_stack = &node_stacks->stack;
        size_t count = 0;

        typedef __stack_nodes_itor_t itor_t;

        al::split_array(stacks.begin(), stacks.end(),
            [](void ** stack) { return *stack; },
            [this, &p_node_stack, &count](void * head, itor_t begin, itor_t end) {
                *p_node_stack = this->__build_stack((analyze_node_t *)head, begin, end);
                p_node_stack = &(*p_node_stack)->next;
                count++;
            }
        );

        node_stacks->on_build_complete(__build_context, count);
        return node_stacks;
    }

    // Build stacks.
    __path_node_stack_t * analyze_path_node_t::__build_stack(analyze_node_t * head,
                                __stack_nodes_itor_t begin, __stack_nodes_itor_t end)
    {
        return __path_node_stack_t::new_stack(__build_context, head, begin, end);
    }

    ////////// ////////// ////////// ////////// //////////
    // analyze_normal_path_node_t

    // Enters a specified key, returns the path node.
    __AlwaysInline analyze_path_node_t * analyze_normal_path_node_t::enter(
                                                        const __node_key_t & key)
    {
        __ensure_init();

        auto it = __subnode_map.find(key);
        if (it != __subnode_map.end())
        {
            return it->second;
        }

        return nullptr;
    }

    // Returns all subnode keys.
    svector_t<__node_key_t> analyze_normal_path_node_t::all_subnode_keys(bool visible_only)
    {
        std::set<__node_key_t> key_set;
        svector_t<__node_key_t> keys;

        each_subnodes([&](__node_key_t key, auto &&) {

            if (visible_only && __hidden_keys.count(key) > 0)
                return;

            if (key_set.insert(key).second)
                keys.push_back(key);
        });

        return std::move(keys);
    }

    // Returns a string of descripts sub nodes.
    string_t analyze_normal_path_node_t::all_subnodes_string()
    {
        __ensure_init();

        stringstream_t ss;

        int index = 0;
        for (auto && it : __subnode_map)
        {
            if (index++ > 0)
                ss << _T(", ");

            ss << (string_t)(it.first);
        }

        return ss.str();
    }

    // Appends subnodes.
    void analyze_normal_path_node_t::__append_subnodes(__append_ctx_t & ctx,
                                analyze_nodes_t & nodes, analyze_node_t * parent)
    {
        for (__node_unit_t u : nodes)
        {
            if (u->key == __empty_node_key)
            {
                __append_subnodes(ctx, ((analyze_empty_node_t *)*u)->nodes);
            }
            else
            {
                __build_node_info_t & info = ctx.nodes_map[u->key];
                info.nodes.insert(*u);

                __node_type_t node_type = u->this_type();

                // A place in a hidden rule, or the reference to one, does not make the key visible.
                bool hidden_here = ctx.hidden_depth > 0;
                if (!hidden_here && node_type == __node_type_t::token && !ctx.hide_stack.empty())
                {
                    const string_t & token_name = ((analyze_token_node_t *)*u)->name;
                    for (const std::set<string_t> * list : ctx.hide_stack)
                        hidden_here = hidden_here || list->count(token_name) > 0;
                }

                if (!hidden_here && node_type == __node_type_t::branch_ref)
                {
                    analyze_branch_ref_node_t * ref = (analyze_branch_ref_node_t *)*u;
                    if (ref->expandable)
                    {
                        analyze_branch_node_t * target = __get_branch_node(ref->branch_value);
                        hidden_here = target != nullptr && target->hidden;
                    }
                }

                if (!hidden_here)
                    info.visible = true;

                // The stack of the place tells it too: a reading that goes through a place that a hide mark names does not win (the tolerance of the leaf).
                __append_current_stack(ctx, info, hidden_here, u);

                if (node_type == __node_type_t::branch_ref)
                {
                    analyze_branch_ref_node_t * ref_node = (analyze_branch_ref_node_t *)*u;
                    if (ref_node->expandable)
                    {
                        analyze_branch_node_t * branch = __get_branch_node(ref_node->branch_value);
                        __append_branch_subnodes(ctx, u, branch);
                    }
                }
                else if (node_type == __node_type_t::branch)
                {
                    analyze_branch_node_t * branch = (analyze_branch_node_t *)*u;
                    __append_branch_subnodes(ctx, u, branch);
                }
            }
        }
    }

    // Appends branch subnodes.
    void analyze_normal_path_node_t::__append_branch_subnodes(__append_ctx_t & ctx,
                                        __node_unit_t u, analyze_branch_node_t * branch)
    {
        ctx.branch_stack_push(branch, u);
        if (branch->hidden)
            ctx.hidden_depth++;

        if (!branch->hide.empty())
            ctx.hide_stack.push_back(&branch->hide);

        __append_subnodes(ctx, branch->subnodes, branch);

        if (!branch->hide.empty())
            ctx.hide_stack.pop_back();

        if (branch->hidden)
            ctx.hidden_depth--;

        ctx.branch_stack_pop();
    }

    // Appends current stack.
    bool analyze_normal_path_node_t::__append_current_stack(__append_ctx_t & ctx,
                                    __build_node_info_t & info, bool tolerated, __node_unit_t new_top)
    {
        ctx.branch_stack_push(new_top);
        void ** stack = ctx.current_branch_stack(__build_context);
        bool success = info.append_stack(stack);
        if (success && tolerated)
            __tolerated_stacks.insert(stack);

        ctx.branch_stack_pop();

        return success;
    }

    // Append subnodes.
    void analyze_normal_path_node_t::__append_subnodes(__append_ctx_t & ctx, __node_unit_t u)
    {
        analyze_normal_node_t * normal_node = __to_normal(*u);
        if (normal_node != nullptr)
        {
            ctx.branch_stack_push(normal_node);
            __append_subnodes(ctx, __is_branch(normal_node)?
                ((analyze_branch_node_t *)normal_node)->subnodes : normal_node->nodes
            );
            ctx.branch_stack_pop();
        }
    }

    // Gets branch nodes.
    analyze_branch_node_t * analyze_normal_path_node_t::__get_branch_node(__node_value_t value)
    {
        analyze_branch_node_t * branch = __build_context->get_branch(value);
        if (branch == nullptr)
            throw _E(__e_t::format_error, sprintf(_T("branch node \"%1%\" not exists"), value));

        return branch;
    }

    // Initialize.
    void analyze_normal_path_node_t::__initialize()
    {
        __append_ctx_t ctx;
        __tolerated_stacks.clear();

        for (analyze_node_t * node : nodes())
        {
            __append_subnodes(ctx, node);
        }

        for (auto && it : ctx.nodes_map)
        {
            __node_key_t key = it.first;
            __build_node_info_t & info = it.second;
            auto & node_set = info.nodes;

            // The set is ordered by the index of the nodes already.
            __nodes_t nodes(node_set.begin(), node_set.end());
            analyze_path_node_t * subnode = __build_context->get_node_from_cache(nodes);

            if (subnode == nullptr)
            {
                if (key == __node_type_t::end)
                {
                    subnode = __build_context->new_path_node<analyze_end_path_node_t>(nodes);
                }
                else
                {
                    subnode = __build_context->new_path_node<analyze_normal_path_node_t>(
                                                                nodes, nodes[0]->to_string());
                }

                subnode->append_stacks(this, info.stacks);
                __build_context->add_node_to_cache(subnode);
            }
            else
            {
                X_LOCK_THIS;
                subnode->append_stacks(this, info.stacks);
            }

            __subnode_map[key] = subnode;
            if (!info.visible)
                __hidden_keys.insert(key);
        }

        // The stacks are freed with the context: their addresses are made again later.
        __tolerated_stacks.clear();
    }

    // Prints this normal path node.
    void analyze_normal_path_node_t::__print()
    {
        for (auto it : __subnode_map)
        {
            _P(_T("  ->"), (string_t)(it.first), it.second->to_string());
        }
    }

    // Appends stack.
    bool analyze_normal_path_node_t::__build_node_info_t::append_stack(void ** stack)
    {
        if (!__exist_stack(stack))
        {
            stacks.push_back(stack);
            return true;
        }

        return false;
    }

    // Returns whether the stack is exists.
    bool analyze_normal_path_node_t::__build_node_info_t::__exist_stack(void ** stack)
    {
        for (void ** stack0 : stacks)
        {
            if (__stack_equals(stack0, stack))
            {
                return true;
            }
        }

        return false;
    }

    // Append current branch stack.
    void ** analyze_normal_path_node_t::__append_ctx_t::current_branch_stack(
                                                analyze_tree_build_context_t * context)
    {
        if (branch_stack.empty())
            return nullptr;

        size_t size = branch_stack.size();
        _A(size >= 2);

        void ** buffer;

        #define __BufferSize(buffer_t) _alignf(sizeof(buffer_t), sizeof(void *))

        if (size == 2)
        {
            buffer = __analyze_node_heap.acquire(__BufferSize(__stack_normal_buffer_t));
            __stack_normal_buffer_t & s = *(__stack_normal_buffer_t *)buffer;
            s.from  = *branch_stack[0];
            s.to    = *branch_stack[1];
        }
        else
        {
            buffer = __analyze_node_heap.acquire(__BufferSize(__stack_branch_switched_buffer_t));
            __stack_branch_switched_buffer_t & s = *(__stack_branch_switched_buffer_t *)buffer;
            s.from  = *branch_stack[0];
            s.step  = (arch_uint_t)(size - 2);
            s.to    = *branch_stack[size - 1];
            s.path  = context->to_stack_path(branch_stack.begin() + 1, branch_stack.end());
            s.entrance = this->entrance;
        }

        #undef __BufferSize

        return buffer;
    }

    // Pushes a node unit.
    void analyze_normal_path_node_t::__append_ctx_t::branch_stack_push(
                                    __node_unit_t u, __node_unit_t entrance)
    {
        if (entrance != nullptr && this->entrance == nullptr)
            this->entrance = entrance;

        branch_stack.push_back(u);
    }

    // Returns current branch stack string.
    string_t analyze_normal_path_node_t::__append_ctx_t::current_branch_stack_string()
    {
        return al::join_str(branch_stack.begin(), branch_stack.end(), _T(" -> "), 
            [](analyze_node_t * node) { return node->to_string(); });
    }

    // Pops a node unit.
    void analyze_normal_path_node_t::__append_ctx_t::branch_stack_pop()
    {
        branch_stack.pop_back();
        if (branch_stack.size() <= 1)
            this->entrance = nullptr;
    }

    // Prints stack.
    void analyze_normal_path_node_t::__append_ctx_t::print_stack() const
    {
        for (auto it_begin = branch_stack.begin(), it = it_begin;
                                            it != branch_stack.end(); it++)
        {
            if (it != it_begin)
                print(_T(" -> "));
            print((*it)->to_string());
        }

        _PL();
    }

    ////////// ////////// ////////// ////////// //////////
    // __stack_node_value_t

    // Converts an action to string.
    static string_t __action_to_string(__stack_node_action_t * action)
    {
        stringstream_t ss;
        int index = 0;

        while (action != nullptr)
        {
            if (index++ > 0)
                ss << _T("~");

            if (action->action_type() == __stack_node_action_type_t::raise_matched_event)
            {
                auto * a = (__stack_node_raise_matched_event_action_t *)action;
                ss << a->get_value();
            }
            else if (action->action_type() == __stack_node_action_type_t::assign_key)
            {
                auto * a = (__stack_node_assign_key_action_t *)action;
                ss << _T("[") << a->get_value() << _T("]");
            }

            action = action->next;
        }

        return ss.str();
    }

    // Converts stack node value to string.
    __stack_node_value_t::operator string_t() const
    {
        //return _str(node);
        if (node == nullptr)
            return _T("");

        if (node->weight == 0)
            return _str(node);

        return _F(_T("%1% %2%"), _str(node), node->weight);

        //return _F(_T("%1%(%2%)"), _str(node), (void *)node);
        //return _F("%1% %2% %3%", _str(node), node? node->index : 0, step);
        //return _F("%1% %2% %3%", _str(node), holes, affinity);

        /*
        string_t action_str = __action_to_string(this->action);

        if (action_str.length() > 0)
            return sprintf(_T("%1%:%2%"), _str(node), action_str);

        return sprintf(_T("%1%"), _str(node));*/
    }

    ////////// ////////// ////////// ////////// //////////
    // __stack_node_action_type_t

    // Stack node action types.
    X_ENUM_INFO(__stack_node_action_type_t)

        // Assign key.
        X_C(assign_key)

        // Raise matched event.
        X_C(raise_matched_event)

        // A lane of a fork is chosen.
        X_C(fork_choice)

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Execute the matched event action.
    void __stack_node_raise_matched_event_action_t::execute()
    {
        __node_value_t value = __branch_ref->branch_value;

        if (value == 0)
            return;

        __context.__append_matched_items(__branch_ref, value, __begin_tag, __end_tag);
    }

    // Execute the fork choice action.
    void __stack_node_fork_choice_action_t::execute()
    {
        __fork->chosen = __lane;

        if (__context.on_fork_chosen)
            __context.on_fork_chosen(__fork, __lane);
    }

    // Returns next action index.
    __AlwaysInline static int __next_action_index(__stack_node_action_t * action)
    {
        while (action != nullptr)
        {
            if (action->action_type() == __stack_node_action_type_t::raise_matched_event)
            {
                return ((__stack_node_raise_matched_event_action_t *)action)->action_index() + 1;
            }

            action = action->next;
        }

        return 1;
    }

    // Returns action index.
    __AlwaysInline int __stack_node_raise_matched_event_action_t::action_index() const
    {
        __self_t * action = const_cast<__self_t *>(this);

        if (action->__action_index < 0)
        {
            action->__action_index = __next_action_index(next);
        }

        return action->__action_index;
    }

    // Returns action back track.
    __AlwaysInline static int __action_back_track(
                        __stack_node_raise_matched_event_action_t * action)
    {
        __stack_node_action_t * next = action->next;
        while (next != nullptr)
        {
            typedef __stack_node_raise_matched_event_action_t action_t;
            
            if (next->action_type() == __stack_node_action_type_t::raise_matched_event)
            {
                int begin_index1 = action->begin_index();
                int begin_index2 = ((action_t *)next)->begin_index();

                if (begin_index1 < begin_index2)
                    return ((action_t *)next)->back_track() + (begin_index2 - begin_index1);

                return ((action_t *)next)->back_track();
            }

            next = next->next;
        }

        return 0;
    }

    // Returns back track.
    __AlwaysInline int __stack_node_raise_matched_event_action_t::back_track() const
    {
        __self_t * action = const_cast<__self_t *>(this);

        if (action->__back_track < 0)
        {
            action->__back_track = __action_back_track(action);
        }

        return action->__back_track;
    }

    ////////// ////////// ////////// ////////// //////////
    // analyze_context_t

    // Constructor.
    analyze_context_t::analyze_context_t(lang_t * lang, analyze_tree_t * tree,
                                         analyzer_element_reader_t * reader)
        : __lang(lang), __tree(tree), __reader(reader)
        , __sn_heap(_T("analyze_context")), __leaves(&__sn_heap)
        , __service_helper(lang), __token_property_cache(&__service_helper)
        , __raise_matched_event_action_factory(&__sn_heap)
    {
        _A(lang != nullptr);
        _A(tree != nullptr);
        _A(reader != nullptr);

        __reset();
    }

    // Reset state.
    void analyze_context_t::reset()
    {
        this->__reset();
    }

    // Resets
    void analyze_context_t::__reset()
    {
        __stack_root = al::new_lr_tree_root<__stack_node_value_t>(&__sn_heap,
            __stack_node_value_t()
        );

        __set_merge_identity(__stack_root);
        
        __stack_node_t * current_node = __stack_root->append_child(&__sn_heap,
            __stack_node_value_t(__tree->root, nullptr, __tree->path_root/*, 0*/)
        );

        __set_merge_identity(current_node);

        __leaves.clear();
        __leaves.push_back(current_node);

        __matched_items.clear();
        __clear_actions();
    }

    // Matches the next token.
    void analyze_context_t::go(const __node_key_t * keys, __tag_t * tag,
                                                            __node_value_t * out_value)
    {
        if (keys[0] != __end_node_key) // Normal node: stack grow
        {

#if __EnableTrace >= 2

            if (!disable_trace)
            {
                std::wcout << _T("push token: ")
                    << __service_helper.get_token_string(keys[0]).c_str()
                    << std::endl;
            }
#endif

            __stack_push_args_t args(this, keys, tag, out_value);

            for (__stack_node_t * stack_node : __leaves)
            {
                __stack_push(args, stack_node);
            }

            if (!args.new_stack_nodes.empty())
            {
                __leaves.clear();
                __append_leaves(args.new_stack_nodes);

#if __EnableTrace >= 2

                if (!disable_trace)
                {
                    std::wcout << _T("TREE  1: ") << al::_detail(__stack_root) << std::endl;
                    std::wcout << _T("LEAFS 1: ") << __leaves << std::endl;
                }
#endif
                if (__leaves.size() == 0)
                    throw _EF(__e_t::format_error, _T("format error"));

                __merge_leaves();

#if __EnableTrace >= 2

                if (!disable_trace)
                {
                    std::wcout << _T("TREE  2: ") << al::_detail(__stack_root) << std::endl;
                    std::wcout << _T("LEAFS 2: ") << __leaves << std::endl << std::endl;
                }
#endif
                // The lanes of a fork: what the code means is known when the fork ends.
                if (__leaves.size() == 1 && !__in_fork)
                    __execute_actions();
            }
            else    // format error.
            {
                throw _EF(__e_t::format_error, _T("format error"));
            }
        }
        else  // End node: close stack
        {
#if __EnableTrace >= 2

            if (!disable_trace)
            {
                std::wcout << _T("TREE  3: ") << al::_detail(__stack_root) << std::endl;
                std::wcout << _T("LEAFS 3: ") << __leaves << std::endl << std::endl;
            }
#endif

            __stack_pop_args_t args(tag);
            __leaves.walk([this, &args](__stack_node_t * stack_node) {
                return __stack_pop(args, stack_node), false;
            });


            __append_leaves(args.new_stack_nodes);

#if __EnableTrace >= 2

            if (!disable_trace)
            {
                std::wcout << _T("TREE  4: ") << al::_detail(__stack_root) << std::endl;
                std::wcout << _T("LEAFS 4: ") << __leaves << std::endl;
            }
#endif

            __pick_final_leaves();

            // Nothing is complete: the code ends before the end of a statement or a block.
            if (__leaves.size() == 0 && !allow_incomplete_end)
                throw _EF(__e_t::format_error, _T("unexpected end of file"));

#if __EnableTrace >= 2

            if (!disable_trace)
            {
                std::wcout << _T("TREE  5: ") << al::_detail(__stack_root) << std::endl;
                std::wcout << _T("LEAFS 5: ") << __leaves << std::endl;
            }
#endif

            if (__leaves.size() >= 2)
                throw _EF(__e_t::format_error, _T("conflict"));

            if (__leaves.size() > 0)
                __execute_actions();

            // Root branch matched.
            __append_matched_items(__tree->root, __root_node_value);
        }
    }

    // Starts a fork: the leaves that are now are the ones that every lane starts with.
    void analyze_context_t::fork_begin(fork_run_t & run, analyze_fork_t * fork)
    {
        _A(!__in_fork);

        run.fork = fork;
        run.templates.assign(__leaves.begin(), __leaves.end());
        run.results.clear();

        __in_fork = true;
    }

    // Starts a lane: it goes on from a copy of the leaves of the fork (the copies of a lane are changed by the tokens of it), the
    // action of each copy tells which lane the leaf is of.
    void analyze_context_t::fork_lane_begin(fork_run_t & run, size_t lane)
    {
        __leaves.clear();

        for (__stack_node_t * leaf : run.templates)
        {
            __stack_node_value_t value = leaf->value;
            __stack_node_t * copy = __new_stack_node(std::move(value));
            leaf->append_sibling(copy);

            __append_node_action(copy, __fork_choice_action_factory.new_obj(*this, run.fork, lane));
            __leaves.push_back(copy);
        }
    }

    // Ends a lane.
    void analyze_context_t::fork_lane_end(fork_run_t & run, bool alive)
    {
        // The nodes of a dead lane are removed by the token that it could not match.
        if (alive)
        {
            for (__stack_node_t * leaf : __leaves)
                run.results.push_back(leaf);
        }

        __leaves.clear();
    }

    // Ends the fork: the leaves are the ones of the lanes that went on.
    bool analyze_context_t::fork_end(fork_run_t & run)
    {
        __in_fork = false;
        __leaves.clear();

        if (run.results.empty())
            return false;

        for (__stack_node_t * leaf : run.templates)
            __remove_leaf(leaf);

        __append_leaves(run.results);

        // Leaves that are the same go on as one, the lane that came first is the one (a reading tie is a warning, __check_ambiguity).
        __merge_leaves();

        if (__leaves.size() == 1)
            __execute_actions();

        return true;
    }

    // Detect next possible keys.
    __node_keys_t analyze_context_t::detect_next_keys(bool visible_only)
    {
        __node_keys_t keys;
        __detect_visible_only = visible_only;

        for (__stack_node_t * leaf : __leaves)
        {
            analyze_normal_path_node_t * path_node = (*leaf)->current;

            // Add sub nodes.
            al::copy(path_node->all_subnode_keys(visible_only), std::back_inserter(keys));

            // Add nodes from parent branches.
            auto * current_node = (analyze_normal_node_t *)(*leaf)->node;
            __node_unit_t end_unit = current_node->get_end_unit();

            if (end_unit != nullptr)
                __detect_check_end_node(keys, leaf->parent, leaf, end_unit);
        }

        return al::distinct(keys);
    }

    // When pushes a node to stack.
    __AlwaysInline void analyze_context_t::__stack_push(__stack_push_args_t & args,
                                                        __stack_node_t * stack_node)
    {
        auto * current_node = (analyze_normal_node_t *)(*stack_node)->node;

        __stack_push_task_t task(args);
        __stack_grow_args_t grow_args(task);
        __stack_grow(grow_args, stack_node);

        // check end nodes
        __node_unit_t end_unit = current_node->get_end_unit();

        if (end_unit != nullptr)
        {
            __check_end_node_args_t args(task);

            // check end nodes
            __check_end_node(args, stack_node->parent, stack_node,
                end_unit, (*stack_node)->action, (*stack_node)->weight, (*stack_node)->tolerance
            );
        }

        if (!grow_args.found)
            __remove_leaf(stack_node);
    }

    // Join actions.
    __AlwaysInline static __stack_node_action_t * __join_actions(__stack_node_action_t * action1,
                                                  __stack_node_action_t * action2)
    {
        if (action1 == nullptr)
            return action2;

        if (action2 == nullptr)
            return action1;

        __stack_node_action_t ** p_action = &action1;
        while (*p_action != nullptr)
        {
            p_action = &(*p_action)->next;
        }

        *p_action = action2;

        return action1;
    }

    // Returns next begin index.
    __AlwaysInline static int __next_begin_index(__stack_node_action_t * action)
    {
        while (action != nullptr)
        {
            if (action->action_type() == __stack_node_action_type_t::raise_matched_event)
            {
                return ((__stack_node_raise_matched_event_action_t *)action)->begin_index();
            }

            action = action->next;
        }

        return 0;
    }

    // Checks the node node.
    __AlwaysInline void analyze_context_t::__check_end_node(__check_end_node_args_t & args,
        __stack_node_t * parent, __stack_node_t * current, __node_unit_t end_unit,
        __stack_node_action_t * next_action, int weight, int tolerance)
    {
        if (__is_root(__owner_branch(end_unit)))
            return;

        __stack_push_task_t & task = args.task;
        __stack_push_args_t & push_args = task.push_args;

        __node_value_t end_node_value = __owner_branch_value(end_unit);
        __node_key_t ref_key = to_branch_ref_key(end_node_value);
        analyze_normal_path_node_t * parent_current = (*parent)->current;

        auto ref_path_node = (analyze_normal_path_node_t *)parent_current->enter(ref_key);
        _A(ref_path_node != nullptr);

        const __path_node_stacks_t * ref_stacks = ref_path_node->stacks_of(parent_current);
        _A(ref_stacks != nullptr);

        const __path_node_stack_t * ref_stack = ref_stacks->stack_of((*parent)->node);
        _A(ref_stack != nullptr);

        for (__stack_unit_t & ref_unit : ref_stack->all())
        {
            //_P(_T("__NewAction: %1% -> %2%"), (*parent)->child_tag, push_args.tag);

            #define __NewAction()  __new_raise_matched_event_action(                    \
                (const analyze_branch_ref_node_t *)ref_unit.node,                       \
                (*parent)->child_tag, push_args.tag, (*current)->begin_node,            \
                next_action                                                             \
            )

            __stack_node_action_t * current_action = nullptr;
            #define __CurrentAction()                                                   \
                (current_action? current_action : (current_action = __NewAction()))

            #define __Action() __CurrentAction()

            __stack_items_t stack_items;
            for (const __node_key_t * p_key = push_args.keys; *p_key != __empty_node_key; p_key++)
            {
                const __node_key_t & key = *p_key;
                auto dst = (analyze_normal_path_node_t *)ref_path_node->enter(key);

                if (dst == nullptr)
                    continue;

                const __path_node_stacks_t * stacks = dst->stacks_of(ref_path_node);
                _A(stacks != nullptr);

                const __path_node_stack_t * stack = stacks->stack_of(ref_unit.node);
                if (stack != nullptr)
                    stack_items.push_back(__stack_item_t { stack, dst });
            }

            if (stack_items.size() > 0)
            {
                __stack_node_t * stack_node = __new_stack_node(__stack_node_value_t(
                    ref_unit.node,  (*parent)->child_tag, ref_path_node,
                    weight + ref_unit.node->weight
                ));
                (*stack_node)->tolerance = tolerance + (ref_unit.tolerated? 1 : 0);

                if (ref_unit.step > 0)
                    parent->append_child(stack_node);
                else
                    parent->append_sibling(stack_node);

                __set_merge_identity(stack_node);

                __stack_grow_args_t grow_args(task);
                grow_args.apply_state = args.task_state;
                __do_stack_grow(grow_args, stack_node, stack_items);

                if (grow_args.found)
                {
                    for (__stack_node_t * stack_node0 : grow_args)
                    {
                        __append_node_action(stack_node0, __Action(), true);
                    }
                }
                else
                {
                    __remove_leaf(stack_node);
                }
            }

            auto ref_node = (const analyze_branch_ref_node_t *)ref_unit.node;
            __node_unit_t end_unit1;

            //_PF("ref_node: %1%, expandable: %2%", _str(ref_node), ref_node->expandable);

            if (!ref_node->is_dead_cycle && (end_unit1 = ref_node->get_end_unit()) != nullptr)
            {
                __check_end_node_args_t args1(args);
                int weight1 = ref_unit.node->weight + weight;
                int tolerance1 = tolerance + (ref_unit.tolerated? 1 : 0);

                if (ref_unit.step > 0)
                {
                    __check_end_node(args1,
                        parent, current, end_unit1, __Action(), weight1, tolerance1
                    );
                }
                else
                {
                    __check_end_node(args1,
                        parent->parent, parent, end_unit1, __Action(), weight1, tolerance1
                    );
                }
            }

            #undef __NewAction
            #undef __CurrentAction
            #undef __Action
        }
    }

    // When stack grows.
    __AlwaysInline void analyze_context_t::__stack_grow(__stack_grow_args_t & args,
                                                        __stack_node_t * stack_node)
    {
        __stack_push_args_t & push_args = args.task.push_args;

        __stack_node_value_t & value = stack_node->value;
        analyze_normal_path_node_t * src = value.current;

        // search stacks
        __stack_items_t stack_items;

        for (const __node_key_t * p_key = push_args.keys; *p_key != __empty_node_key; p_key++)
        {
            const __node_key_t & key = *p_key;

            auto * dst = (analyze_normal_path_node_t *)src->enter(key);
            if (dst != nullptr)
            {
                const __path_node_stacks_t * stacks = dst->stacks_of(src);
                _A(stacks != nullptr);

                const __path_node_stack_t * stack = stacks->stack_of(value.node);
                if (stack != nullptr)
                    stack_items.push_back(__stack_item_t { stack, dst });
            }
            else
            {
                // Only tokens can be invisible, e.g. comments.
                if (key.type == __node_type_t::token && __is_invisible(key))
                {
                    // The stack is kept by the task, the path of the unit is its address.
                    __invisible_stack_t & invisible = args.task.invisible_stacks.emplace_back(
                        value.node
                    );

                    invisible.stack.normal_count = 1;

                    invisible.stack.units[0] = __stack_unit_t(
                        value.node, 0, invisible.buffer, nullptr, key.value
                    );

                    stack_items.push_back(__stack_item_t { &invisible.stack, src });
                }
            }
        }

        __do_stack_grow(args, stack_node, stack_items);
    }

    // Do stack grow.
    __AlwaysInline void analyze_context_t::__do_stack_grow(__stack_grow_args_t & args,
                            __stack_node_t * stack_node, const __stack_item_t & stack_item)
    {
        __do_stack_grow(args, stack_node, &stack_item, 1);
    }

    // Do stack grow.
    __AlwaysInline void analyze_context_t::__do_stack_grow(__stack_grow_args_t & args,
                    __stack_node_t * stack_node, const __stack_items_t & stack_items)
    {
        __do_stack_grow(args, stack_node, stack_items.begin(), stack_items.size());
    }

    // Do stack grow.
    __AlwaysInline void analyze_context_t::__do_stack_grow(__stack_grow_args_t & args,
            __stack_node_t * stack_node, const __stack_item_t * items, size_t count)
    {
        if (count == 0)
            return;

        const __stack_item_t * items_end = items + count;

        args.found = false;
        __stack_push_args_t & push_args = args.task.push_args;
        __stack_node_t * next_stack_node = (args.model == __overwrite)? stack_node : nullptr;
        //__holes_t holes = (*stack_node)->holes;

        // branch_switched stacks
        for (const __stack_item_t * p_item = items; p_item != items_end; p_item++)
        {
            const __stack_item_t & stack_item = *p_item;
            for (const __stack_unit_t & unit :
                                    stack_item.stack->all(__stack_type_t::branch_switched))
            {
                _A(unit.step > 0);

                if (!args.check_stack_unit(unit))
                    continue;

                next_stack_node = nullptr;

                const analyze_node_t * node = unit.node;
                __stack_node_t * new_leaf = __new_stack_node(__stack_node_value_t(
                    node, push_args.tag, stack_item.dst /*, unit.step*/
                ));

                stack_node->append_child(new_leaf);
                (*new_leaf)->action = (*stack_node)->action;

                if (push_args.tag != nullptr)
                    (*stack_node)->child_tag = push_args.tag;

                //(*new_leaf)->holes = (*stack_node)->holes;
                //(*new_leaf)->affinity = (*stack_node)->affinity + unit.affinity;
                (*new_leaf)->weight = (*stack_node)->weight + node->weight;
                (*new_leaf)->tolerance = (*stack_node)->tolerance + (unit.tolerated? 1 : 0);

                __set_merge_identity(new_leaf);
                push_args.append_new_stack_node(new_leaf, unit.node_value);
                args.found = true;
            }
        }

        // normal stacks
        for (const __stack_item_t * p_item = items; p_item != items_end; p_item++)
        {
            const __stack_item_t & stack_item = *p_item;
            for (const __stack_unit_t & unit : stack_item.stack->all(__stack_type_t::normal))
            {
                if (!args.check_stack_unit(unit))
                    continue;

                const analyze_node_t * node = unit.node;
                if (next_stack_node != nullptr)
                {
                    __stack_node_value_t & value = next_stack_node->value;
                    value.node = node;
                    value.current = stack_item.dst;
                    value.weight += node->weight;
                    value.tolerance += unit.tolerated? 1 : 0;
                    __set_merge_identity(next_stack_node);

                    push_args.append_new_stack_node(next_stack_node, unit.node_value);
                    next_stack_node = nullptr;
                }
                else
                {
                    __stack_node_value_t value = stack_node->value;
                    value.node = node;
                    value.current = stack_item.dst;
                    value.weight += node->weight;
                    value.tolerance += unit.tolerated? 1 : 0;

                    __stack_node_t * new_leaf = __new_stack_node(value);
                    stack_node->append_sibling(new_leaf);
                    push_args.append_new_stack_node(new_leaf, unit.node_value);

                    __set_merge_identity(new_leaf);
                }

                args.found = true;
            }
        }
    }

    // Save current state.
    analyze_state_t analyze_context_t::keep_state()
    {
        analyze_state_t state;

        state.__tree_state.store(__stack_root);
        state.__matched_item_count = __matched_items.size();

        return std::move(state);
    }

    // Restore state.
    void analyze_context_t::restore(const analyze_state_t & state)
    {
        al::walk_tree(__stack_root, [&](__stack_node_t * node) {
            __stack_node_factory.release(node);
        });

        __stack_root = state.__tree_state.restore([&]() {
            return __stack_node_factory.new_obj();
        });

        __leaves.clear();
        al::pick_leaves(__stack_root, __leaves);

        _A(state.__matched_item_count <= __matched_items.size());
        __matched_items.resize(state.__matched_item_count);
    }

    // Record stack units.
    __AlwaysInline size_t analyze_context_t::__stack_push_task_t::record_stack_unit(
                                                        const __stack_unit_t & unit)
    {
        void * path = unit.path;

        for (auto it_begin = stack_paths.begin(), it_end = stack_paths.end(), it = it_begin;
            it != it_end; it++)
        {
            if (*it == path)
                return it - it_begin;
        }

        stack_paths.push_back(path);
        return stack_paths.size() - 1;
    }

    // Returns current state.
    analyze_context_t::__stack_push_task_state_t
                analyze_context_t::__stack_push_task_t::current_state()
    {
        return stack_paths.size();
    }

    // Restore to the specified state.
    void analyze_context_t::__stack_push_task_t::restore(
            const analyze_context_t::__stack_push_task_state_t & state)
    {
        stack_paths.truncate(state);
    }

    // Checks stack unit.
    __AlwaysInline bool analyze_context_t::__stack_grow_args_t::check_stack_unit(
                                                        const __stack_unit_t & unit)
    {
        return task.record_stack_unit(unit) >= apply_state;
    }

    // Returns action index at a leaf.
    __AlwaysInline static int __leaf_action_index(__stack_node_t * leaf)
    {
        __stack_node_action_t * action = (*leaf)->action;
        while (action != nullptr)
        {
            if (action->action_type() == __stack_node_action_type_t::raise_matched_event)
            {
                return ((__stack_node_raise_matched_event_action_t *)action)->action_index();
            }

            action = action->next;
        }

        return 0;
    }

    // Returns back track of a leaf.
    __AlwaysInline static int __leaf_action_back_track(__stack_node_t * leaf)
    {
        __stack_node_action_t * action = (*leaf)->action;
        while (action != nullptr)
        {
            if (action->action_type() == __stack_node_action_type_t::raise_matched_event)
            {
                return ((__stack_node_raise_matched_event_action_t *)action)->back_track();
            }

            action = action->next;
        }

        return 0;
    }

    // Returns first action of a leaf.
    __AlwaysInline static __stack_node_raise_matched_event_action_t * __leaf_first_action(
                                                                __stack_node_t * leaf)
    {
        __stack_node_action_t * action = (*leaf)->action;
        __stack_node_raise_matched_event_action_t * ret_action = nullptr;

        while (action != nullptr)
        {
            if (action->action_type() == __stack_node_action_type_t::raise_matched_event)
                ret_action = (__stack_node_raise_matched_event_action_t *)action;

            action = action->next;
        }

        return ret_action;
    }

    // List all actions of a leaf.
    template<typename _output_iterator_t>
    __AlwaysInline void __list_match_actions(__stack_node_t * leaf, _output_iterator_t itor)
    {
        __stack_node_action_t * action = (*leaf)->action;

        while (action != nullptr)
        {
            if (action->action_type() == __stack_node_action_type_t::raise_matched_event)
                *itor++ = (__stack_node_raise_matched_event_action_t *)action;

            action = action->next;
        }
    }

    #define __LessReturn(v1, v2)                                                        \
        do                                                                              \
        {                                                                               \
            if ((v1) < (v2)) return true;                                               \
            if ((v2) < (v1)) return false;                                              \
        } while (0)

    // Returns where two lists of actions are the same list (the first action that both have), or null when they have nothing in common. The lists are
    // walked together, a step of each at a time, and the actions that were passed are marked: the first action of a list that the other list has marked is
    // the place. The time is the length of what is not common (the lists have thousands of actions in a code with a long array, and the common part is
    // almost all of them).
    static __stack_node_action_t * __common_tail(__stack_node_action_t * action1, __stack_node_action_t * action2)
    {
        if (action1 == action2)
            return action1;

        // The marks are of this thread: the actions are of the analysis that it is doing.
        static thread_local uint64_t stamp = 0;
        stamp += 2;

        const uint64_t mark1 = stamp, mark2 = stamp + 1;

        while (action1 != nullptr || action2 != nullptr)
        {
            if (action1 != nullptr)
            {
                if (action1->mark == mark2)
                    return action1;

                action1->mark = mark1;
                action1 = action1->next;
            }

            if (action2 != nullptr)
            {
                if (action2->mark == mark1)
                    return action2;

                action2->mark = mark2;
                action2 = action2->next;
            }
        }

        return nullptr;
    }

    // The raise actions of two leaves, newest first, without those that the two have in common. A leaf takes the list of actions of the stack node
    // that it grows from, and puts its own actions before them: the lists of leaves that come from the same place are the same objects at their ends
    // (the old actions), and these are equal in any comparison of the two leaves. A comparison goes only over the actions that differ (the lists of a
    // code that has a long list of elements, an array of numbers, have thousands of actions: comparing all of them at each token made the time of the
    // parse the square of the length of the list). The lists are on the stack, an allocation in a comparison is paid by the threads that wait for each
    // other for the heap.
    template<size_t n>
    static void __list_own_actions(__stack_node_t * leaf1, __stack_node_t * leaf2,
                al::svector_t<__stack_node_raise_matched_event_action_t *, n> & own1,
                al::svector_t<__stack_node_raise_matched_event_action_t *, n> & own2)
    {
        typedef __stack_node_raise_matched_event_action_t action_t;

        __stack_node_action_t * action1 = (*leaf1)->action, * action2 = (*leaf2)->action;
        __stack_node_action_t * tail = __common_tail(action1, action2);

        auto take = [](__stack_node_action_t * action, al::svector_t<action_t *, n> & own) {
            if (action->action_type() == __stack_node_action_type_t::raise_matched_event)
                own.push_back((action_t *)action);
        };

        for (; action1 != tail; action1 = action1->next)
            take(action1, own1);

        for (; action2 != tail; action2 = action2->next)
            take(action2, own2);
    }

    // Compares the languages of two leaves at the first rule that they do not share: the rules that the leaves matched are listed from the first one, and the
    // first pair that is different tells it. -1: the first leaf is of the earlier language, 1: the second one, 0: the same language (or nothing tells them apart).
    static int __languages_order(__stack_node_t * leaf1, __stack_node_t * leaf2)
    {
        typedef __stack_node_raise_matched_event_action_t action_t;

        al::svector_t<action_t *, 32> own1, own2;
        __list_own_actions(leaf1, leaf2, own1, own2);

        for (size_t k1 = own1.size(), k2 = own2.size(); k1 > 0 && k2 > 0; )
        {
            action_t * action1 = own1.begin()[--k1], * action2 = own2.begin()[--k2];

            if (action1->begin_node->index == action2->begin_node->index)
                continue;

            int rank1 = action1->begin_node->language_rank, rank2 = action2->begin_node->language_rank;
            return rank1 < rank2? -1 : rank1 > rank2? 1 : 0;
        }

        return 0;
    }

    // Compares the languages of the rules of two leaves that read the same code: the rules that only one of the leaves has are the ones that tell, by the
    // language that has the reference of each rule (the rank of the segment of the patterns that names it). The leaf that has a rule of the language that is
    // first in the file is the reading of that language. The places of the tree where a rule begins are not used: the first element of a rule of a language can
    // be a public rule, that is in the segment of another one. -1: the first leaf is of the earlier language, 1: the second one, 0: the same language (or
    // nothing tells them apart).
    static int __languages_of_rules(__stack_node_t * leaf1, __stack_node_t * leaf2)
    {
        typedef __stack_node_raise_matched_event_action_t action_t;

        al::svector_t<action_t *, 32> own1, own2;
        __list_own_actions(leaf1, leaf2, own1, own2);

        // The first language of the rules that the leaf has alone, and the sum of the ranks of them (the leaf that has less of the later languages is the
        // reading of the earlier one, when two languages read the same code through each other's rules).
        auto languages = [](al::svector_t<action_t *, 32> & own, al::svector_t<action_t *, 32> & other, int & sum) {
            int first = 256;
            sum = 0;
            for (action_t * action : own)
            {
                bool shared = false;
                for (action_t * action2 : other)
                {
                    if (action2->branch_index() == action->branch_index())
                    {
                        shared = true;
                        break;
                    }
                }

                if (!shared)
                {
                    first = std::min(first, action->branch_language_rank());
                    sum += action->branch_language_rank();
                }
            }

            return first;
        };

        int sum1, sum2;
        int first1 = languages(own1, own2, sum1), first2 = languages(own2, own1, sum2);
        if (first1 != first2)
            return first1 < first2? -1 : 1;

        return sum1 < sum2? -1 : sum1 > sum2? 1 : 0;
    }

    // The weights work between the rules of one language: a weight of a language that is after the one that reads the code in the other leaf does not win
    // against it (`Int32* p` is a pointer of c, which says it with a weight, only when c is before cs: when cs is first, cs reads it as a product). The rules that
    // only one of the leaves has tell the last language that each of them needs. Returns -1 when the first leaf is of the earlier language, 1 when the
    // second, 0 when it does not tell.
    static int __languages_of_weights(__stack_node_t * leaf1, __stack_node_t * leaf2, bool first_is_heavier)
    {
        typedef __stack_node_raise_matched_event_action_t action_t;

        al::svector_t<action_t *, 32> own1, own2;
        __list_own_actions(leaf1, leaf2, own1, own2);

        auto last_language = [](al::svector_t<action_t *, 32> & own, al::svector_t<action_t *, 32> & other) {
            int last = 0;
            for (action_t * action : own)
            {
                bool shared = false;
                for (action_t * action2 : other)
                {
                    if (action2->begin_node->index == action->begin_node->index)
                    {
                        shared = true;
                        break;
                    }
                }

                if (!shared)
                    last = std::max(last, (int)action->begin_node->language_rank);
            }

            return last;
        };

        int last1 = last_language(own1, own2), last2 = last_language(own2, own1);
        if (first_is_heavier)
            return last1 > last2? 1 : 0;

        return last2 > last1? -1 : 0;
    }

    // Set when two leaves are ordered by their serial: nothing else tells them apart.
    static thread_local bool __leaf_tie_by_serial = false;

    // Returns whether a leaf is less than another leaf.
    __AlwaysInline static bool __leaf_less(__stack_node_t * leaf1, __stack_node_t * leaf2)
    {
        typedef __stack_node_action_type_t atype_t;
        typedef __stack_node_raise_matched_event_action_t action_t;

        // _PF(_T("__leaf_less: %1%, %2%"), leaf1, leaf2);
        // _PF(_T("__leaf_less height: %1%, %2%"), leaf1->height(), leaf2->height());

        // tolerance: a reading that goes through a place that a hide mark names ([hide: ...]) does not win against another that does not, whatever the language is.
        int tolerance1 = (*leaf1)->tolerance, tolerance2 = (*leaf2)->tolerance;
        if (tolerance1 != tolerance2)
            return tolerance1 < tolerance2;

        // weight
        int weight1 = (*leaf1)->weight, weight2 = (*leaf2)->weight;
        // _P(_T("weight : "), weight1, weight2);
        if (weight1 != weight2)
        {
            // The weights work between the rules of one language. When the two leaves are first different at the rules of two languages, the language
            // that is before the other one (the order of `using language`, cs first) wins, whatever the weights are.
            int order = __languages_order(leaf1, leaf2);
            if (order == 0)
                order = __languages_of_weights(leaf1, leaf2, weight1 > weight2);

            if (order != 0)
                return order < 0;

            return weight2 < weight1;
        }

        // branch node index.
        {
            al::svector_t<action_t *, 32> own1, own2;
            __list_own_actions(leaf1, leaf2, own1, own2);

            for (size_t k1 = own1.size(), k2 = own2.size(); ; )
            {
                action_t * action1 = k1 > 0? own1.begin()[--k1] : nullptr;
                action_t * action2 = k2 > 0? own2.begin()[--k2] : nullptr;

                if (action1 == nullptr)
                {
                    if (action2 != nullptr)
                        break;

                    return false;
                }

                if (action2 == nullptr)
                    return true;

                __node_index_t index1 = action1->begin_node->index;
                __node_index_t index2 = action2->begin_node->index;;

                __LessReturn(index1, index2);
            }
        }

        /*
        // begin node index
        const analyze_node_t * begin_node1 = (*leaf1)->begin_node;
        const analyze_node_t * begin_node2 = (*leaf2)->begin_node;

        // _PF(_T("begin node: %1%(%2%,%3%), %4%(%5%,%6%)"),
        //     _str(begin_node1), begin_node1->index, (void *)begin_node1,
        //     _str(begin_node2), begin_node2->index, (void *)begin_node2
        // );

        int begin_index1 = (*leaf1)->begin_node->index;
        int begin_index2 = (*leaf2)->begin_node->index;
        __LessReturn(begin_index1, begin_index2);
        */

        // leaf affinity
        //_PF(_T("affinity: %1%, %2%"), (*leaf1)->affinity, (*leaf2)->affinity);
        //__LessReturn((*leaf2)->affinity, (*leaf1)->affinity);

        // action back track
        int back_track1 = __leaf_action_back_track(leaf1);
        int back_track2 = __leaf_action_back_track(leaf2);
        __Tracef(_T("back track: %1%, %2%"), back_track1, back_track2);
        __LessReturn(back_track1, back_track2);

        // action index
        // int action_index1 = __leaf_action_index(leaf1);
        // int action_index2 = __leaf_action_index(leaf2);
        //_PF(_T("action index: %1%, %2%"), index1, index2);
        // __LessReturn(action_index1, action_index2);

        // leaf holes
        //_PF(_T("holes: %1%, %2%"), (*leaf1)->holes, (*leaf2)->holes);
        //__LessReturn((*leaf1)->holes, (*leaf2)->holes);

        // action value
        // action_t * action1 = __leaf_first_action(leaf1), * action2 = __leaf_first_action(leaf2);
        // __node_value_t value1 = action1? action1->get_value() : __unknown_node_value;
        // __node_value_t value2 = action2? action2->get_value() : __unknown_node_value;
        //_PF(_T("action value: %1%, %2%"), value1, value2);
        // __LessReturn(value2, value1);

        // Nothing else tells them apart: the rules of two languages that read the same code (the languages that read whole files, with the same words) are
        // told by the order of the languages, the first one of the file wins (rule 4 of the merged patterns).
        {
            int order = __languages_of_rules(leaf1, leaf2);
            if (order != 0)
                return order < 0;
        }

        // The leaves are the same for the grammar: the first one created wins, in every run.
        __leaf_tie_by_serial = true;
        return (*leaf1)->serial < (*leaf2)->serial;
    };

    #undef __LessReturn

    // Prints identity.
    static void __print_identity(const __stack_node_t * s)
    {
        printf(_T("-- %1% | %2% :"),
            (*s)->merge_identity, (__merge_identity_t)(*s)->node
        );

        for (const __stack_node_t * s0 = s; s0 != nullptr; s0 = s0->parent)
        {
            printf(_T("%1% "), (__merge_identity_t)(*s)->current);
        }

        _PL();
    }

    // Prints leaf identities.
    static void __print_leaf_identities(__leaves_t & leaves)
    {
        for (__stack_node_t * n : leaves)
        {
            __print_identity(n);
        }
    }

    #define __I(n)   ((*(n))->merge_identity)

    // Sorts leaves.
    __AlwaysInline void __sort_leaves(__leaves_t & leaves)
    {
        leaves.sort([](__stack_node_t * n1, __stack_node_t * n2) {
            return __I(n1) == __I(n2)? __leaf_less(n1, n2) : __I(n1) < __I(n2);
        });
    }

    // Whether two leaves went through different lanes of a fork.
    bool analyze_context_t::__note_reading_tie(__stack_node_t * kept, __stack_node_t * removed)
    {
        bool found = false;

        // A leaf chooses a lane of a fork once: what the two leaves have in common (the end of the lists) cannot tell them apart.
        __stack_node_action_t * tail = __common_tail((*kept)->action, (*removed)->action);

        for (__stack_node_action_t * a = (*kept)->action; a != tail; a = a->next)
        {
            if (a->action_type() != __stack_node_action_type_t::fork_choice)
                continue;

            auto * choice = (__stack_node_fork_choice_action_t *)a;

            for (__stack_node_action_t * b = (*removed)->action; b != tail; b = b->next)
            {
                if (b->action_type() != __stack_node_action_type_t::fork_choice)
                    continue;

                auto * other = (__stack_node_fork_choice_action_t *)b;
                if (other->fork() != choice->fork() || other->lane() == choice->lane())
                    continue;

                found = true;

                bool told = std::any_of(reading_ties.begin(), reading_ties.end(),
                    [&](const reading_tie_t & tie) { return tie.fork == choice->fork(); });

                if (!told)
                    reading_ties.push_back(reading_tie_t { choice->fork(), choice->lane(), other->lane() });
            }
        }

        return found;
    }

    // Keeps the two leaves that are rules of two languages that read the same code: the first rules of the leaves that are not the same (the oldest ones)
    // are of two languages and they begin and end at the same tokens (`Int32 y;` as a declaration of cs and as a rule of a language). The rules that
    // do not cover the same code are not told: a rule that is still open in one leaf (a pipeline that goes on) is not a reading of the same code.
    void analyze_context_t::__note_language_tie(__stack_node_t * kept, __stack_node_t * removed)
    {
        typedef __stack_node_raise_matched_event_action_t action_t;

        al::svector_t<action_t *, 32> own1, own2;
        __list_own_actions(kept, removed, own1, own2);

        // The newest rules are the ones that end where the code that the leaves have read ends: the rules that the leaves have in common are the same
        // node (the public rules), and the first ones that are not are the readings.
        for (size_t k = 0; k < own1.size() && k < own2.size(); k++)
        {
            action_t * action1 = own1.begin()[k], * action2 = own2.begin()[k];

            if (action1->begin_node->index == action2->begin_node->index)
                continue;

            int taken = action1->begin_node->language_rank, dropped = action2->begin_node->language_rank;
            const __tag_t * begin1 = action1->begin_tag(), * begin2 = action2->begin_tag();
            const __tag_t * end1 = action1->end_tag(), * end2 = action2->end_tag();

            // Only the rule of a language that is later in the file that loses is told (it is the reading that the author of it does not get): a rule of a
            // later language that wins, the way the words of lm (`par xs | ...`) win over a declaration of cs, is what the language is for.
            if (taken >= dropped || begin1 == nullptr || begin2 == nullptr || end1 == nullptr || end2 == nullptr
                    || begin1->index != begin2->index || end1->index != end2->index)
                return;

            for (const language_tie_t & tie : language_ties)
            {
                if (tie.begin_tag == begin1 && tie.taken == taken && tie.dropped == dropped)
                    return;
            }

            language_ties.push_back(language_tie_t { taken, dropped, (__tag_t *)begin1 });
            return;
        }
    }

    // Two leaves that are the same for everything but the actions that they have: the grammar
    // has two ways to match the elements, and the first one created is taken.
    __AlwaysInline void analyze_context_t::__check_ambiguity(__stack_node_t * kept,
                                                             __stack_node_t * removed)
    {
        typedef __stack_node_raise_matched_event_action_t __action_t;

        // The leaves went through other lanes of a fork: both readings are right, the rank of them decided (a warning).
        if (__note_reading_tie(kept, removed))
            return;

        // The leaves are the rules of two languages: the one that is first in the file decided (a warning).
        if (__tree->language_names.size() > 1)
            __note_language_tie(kept, removed);

        __leaf_tie_by_serial = false;
        __leaf_less(kept, removed);
        __leaf_less(removed, kept);

        if (!__leaf_tie_by_serial)
            return;

        // The actions that the two leaves have in common are equal: only the others are compared (the lists have the same length when these have).
        al::svector_t<__action_t *, 32> own1, own2;
        __list_own_actions(kept, removed, own1, own2);

        bool same = own1.size() == own2.size();
        for (size_t index = 0; same && index < own1.size(); index++)
            same = own1.begin()[index]->equals(*own2.begin()[index]);

        if (!same)
        {
            if (!ambiguity.empty())
                return;

            // The first rule of each leaf (the oldest one).
            __action_t * first1 = __leaf_first_action(kept), * first2 = __leaf_first_action(removed);

            ambiguity = _F(_T("%1% or %2%"),
                first1 == nullptr? string_t(_T("(none)")) : _str(first1),
                first2 == nullptr? string_t(_T("(none)")) : _str(first2)
            );
        }
    }

    // TEMP: the trace of the merges of the leaves (APRIL_PARSE_TRACE), to see whether the parse is the same in every run.
    static uint64_t __trace_hash = 1469598103934665603ULL, __trace_merges = 0, __trace_leaves = 0;
    static void __trace_report()
    {
        std::wcerr << L"parse trace: " << __trace_merges << L" merges, hash " << __trace_hash << L", leaves " << __trace_leaves << std::endl;
    }
    static void __trace_merge(uint32_t kept, uint32_t removed)
    {
        static bool registered = (std::getenv("APRIL_PARSE_TRACE") != nullptr)? (std::atexit(__trace_report), true) : false;
        if (!registered)
            return;

        __trace_merges++;
        uint64_t x = (((uint64_t)kept << 32) | removed) + 0x9E3779B97F4A7C15ULL;
        x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9ULL;
        x = (x ^ (x >> 27)) * 0x94D049BB133111EBULL;
        __trace_hash += x ^ (x >> 31);
    }

    // Merges leaves.
    __AlwaysInline void analyze_context_t::__merge_leaves()
    {
        if (__leaves.size() <= 1)
            return;

        __sort_leaves(__leaves);

#if __EnableTrace >= 3
        if (!disable_trace)
            __print_leaf_identities(__leaves);
#endif

        __merge_identity_t last = __I(__leaves[0]);
        __stack_node_t * kept = __leaves[0];

        __leaves.walk([&last, &kept, this](__stack_node_t * n) {
            if (__I(n) == last)
            {
                __trace_merge((*kept)->serial, (*n)->serial);
                __check_ambiguity(kept, n);
                __remove_leaf(n);
                return false;
            }

            last = __I(n);
            kept = n;
            return true;
        }, 1);

#if __EnableTrace >= 3
        if (!disable_trace)
        {
            _P(_T("|"));
            __print_leaf_identities(__leaves);
        }
#endif
    }

    // Prints actions.
    void __print_actions(__stack_node_action_t * action)
    {
        if (action != nullptr)
        {
            __print_actions(action->next);

            _P(_T("ACTION: "), _str(action));
        }
    }

    // Picks final leaves.
    void analyze_context_t::__pick_final_leaves()
    {
        //_P(_T("__pick_final_leaves"));

        if (__leaves.size() <= 1)
            return;

        __sort_leaves(__leaves);

        /*
        for (const __stack_node_t * node : __leaves)
        {
            _P(_T("=============="));
            __print_actions((*node)->action);
        }
        */

        // The leaves that are left went through other lanes of a fork than the one that is taken: the order of the readings decided.
        __stack_node_t * first = __leaves[0];

        __leaves.walk([this, first](__stack_node_t * n) {
            __note_reading_tie(first, n);
            return __remove_leaf(n), false;
        }, 1);
    }

    #undef __I

    // Stack pop.
    void analyze_context_t::__stack_pop(__stack_pop_args_t & args, __stack_node_t * stack_node)
    {
        __stack_node_t * parent = stack_node;
        _A(parent != nullptr && parent->parent != nullptr);

        __do_stack_pop(args, stack_node);
    }

    // Do stack pop.
    void analyze_context_t::__do_stack_pop(__stack_pop_args_t & args, __stack_node_t * stack_node)
    {
        __stack_node_t * parent = stack_node->parent;
        analyze_normal_node_t * node = (analyze_normal_node_t *)(*stack_node)->node;
        __node_unit_t end_unit = node->get_end_unit();

        if (end_unit == nullptr)
        {
            __remove_leaf(stack_node);
            return;
        }

        if (parent->is_root())
        {
            args.new_stack_nodes.push_back(stack_node);
            return;
        }

        __node_value_t branch_value = __owner_branch_value(end_unit);
        __node_key_t ref_key = to_branch_ref_key(branch_value);
        __node_key_t keys[] = { ref_key, __empty_node_key };

        __stack_push_args_t push_args(this, keys, nullptr);
        __stack_push_task_t task(push_args);
        __stack_grow_args_t grow_args(task, __grow_only);
        __stack_grow(grow_args, parent);

        _A(push_args.new_stack_nodes.size() > 0);

        for (__stack_node_t * leaf : push_args.new_stack_nodes)
        {
            (*leaf)->action = __new_raise_matched_event_action(
                (const analyze_branch_ref_node_t *)(*leaf)->node, (*parent)->child_tag,
                args.end_tag, (*leaf)->begin_node, (*stack_node)->action
            );

            __do_stack_pop(args, leaf);
        }

        __remove_leaf(stack_node);
    }

    // Executes actions.
    void analyze_context_t::__execute_actions()
    {
        __stack_node_t * leaf = __leaves[0];
        if (__execute_actions(leaf))
        {
            while (leaf != nullptr)
            {
                (*leaf)->action = nullptr;
                leaf = leaf->parent;
            }

            __clear_actions();
        }
    }

    // Executes action.
    __AlwaysInline bool analyze_context_t::__execute_actions(__stack_node_t * leaf)
    {
        __stack_node_action_t * action = (*leaf)->action;
        if (action != nullptr)
        {
            __execute_action(action);
            return true;
        }

        return false;
    }

    // Executes action.
    __AlwaysInline void analyze_context_t::__execute_action(__stack_node_action_t * action)
    {
        if (action != nullptr)
        {
            __execute_action(action->next);

            if (!disable_trace)
                __Trace(_T("ACTION:"), _str(action));

            action->execute();
        }
    }

    // Append leaves.
    template<typename itor_t>
    __AlwaysInline void analyze_context_t::__append_leaves(itor_t begin, itor_t end)
    {
        std::copy(begin, end, std::back_inserter(__leaves));
    }

    // Append leaves.
    template<typename container_t>
    __AlwaysInline void analyze_context_t::__append_leaves(container_t & container)
    {
        __append_leaves(container.begin(), container.end());
    }

    // Removes leaf unitl prediacte function.
    template<typename pred_t>
    __AlwaysInline void analyze_context_t::__remove_leaf_until(
                                        __stack_node_t * stack_node, pred_t pred)
    {
        while (stack_node->is_leaf() && !stack_node->is_root() && !pred(stack_node))
        {
            __stack_node_t * stack_node0 = stack_node;
            stack_node = stack_node->parent;
            __remove_stack_node(stack_node0);
        }
    }

    // Removes specified node.
    __AlwaysInline void analyze_context_t::__remove_leaf(__stack_node_t * stack_node)
    {
        __remove_leaf_until(stack_node, [](__stack_node_t *) { return false; });
    }

    // Removes stack node.
    __AlwaysInline void analyze_context_t::__remove_stack_node(__stack_node_t * stack_node)
    {
        stack_node->remove();
        __stack_node_factory.release(stack_node);
    }

    // Creates new stack node.
    template<typename stack_node_value_t>
    __AlwaysInline __stack_node_t * analyze_context_t::__new_stack_node(stack_node_value_t && value)
    {
        __stack_node_t * node = __stack_node_factory.new_obj(
            std::forward<stack_node_value_t>(value)
        );

        (*node)->serial = ++__node_serial;
        return node;
    }

    // Appends matched items.
    __AlwaysInline void analyze_context_t::__append_matched_items(
        const analyze_node_t * node, __node_value_t value, __tag_t * begin_tag, __tag_t * end_tag)
    {
        __matched_items.push_back(analyze_matched_item_t {
            node, value,
            begin_tag? begin_tag : __reader->begin_tag(),
            end_tag? end_tag : __reader->end_tag()
        });
    }

    // Returns whether it's invisible, e.g. comments.
    bool analyze_context_t::__is_invisible(token_value_t value)
    {
        const token_property_t * token_property = __token_property_cache.get_property(value);
        return token_property->is_invisible;
    }

    // Clear actions.
    void analyze_context_t::__clear_actions()
    {
        // The actions are not released: a kept state (error recovery tries something, then
        // restores the state) may still refer to them, reusing their memory made the
        // restored action lists cyclic.
    }

    // Check end nodes in detecting next keys model.
    void analyze_context_t::__detect_check_end_node(__node_keys_t & out_keys,
        __stack_node_t * parent, __stack_node_t * current, __node_unit_t end_unit)
    {
        // The end of the root branch: nothing follows it.
        if (__is_root(__owner_branch(end_unit)))
            return;

        __node_value_t end_node_value = __owner_branch_value(end_unit);
        __node_key_t ref_key = to_branch_ref_key(end_node_value);
        analyze_normal_path_node_t * parent_current = (*parent)->current;

        auto ref_path_node = (analyze_normal_path_node_t *)parent_current->enter(ref_key);
        _A(ref_path_node != nullptr);

        const __path_node_stacks_t * ref_stacks = ref_path_node->stacks_of(parent_current);
        _A(ref_stacks != nullptr);

        const __path_node_stack_t * ref_stack = ref_stacks->stack_of((*parent)->node);
        _A(ref_stack != nullptr);

        al::copy(ref_path_node->all_subnode_keys(__detect_visible_only), std::back_inserter(out_keys));

        for (__stack_unit_t & ref_unit : ref_stack->all())
        {

            auto ref_node = (const analyze_branch_ref_node_t *)ref_unit.node;
            __node_unit_t end_unit1;

            if (!ref_node->is_dead_cycle && (end_unit1 = ref_node->get_end_unit()) != nullptr)
            {
                if (ref_unit.step > 0)
                    __detect_check_end_node(out_keys, parent, current, end_unit1);
                else
                    __detect_check_end_node(out_keys, parent->parent, parent, end_unit1);
            }
        }
    }

    //-------- ---------- ---------- ---------- ----------

    // Apend node action.
    void analyze_context_t::__append_node_action(__stack_node_t * node,
                                 __stack_node_action_t * action, bool push_back)
    {
        __stack_node_value_t & value = node->value;
        if (push_back)
        {
            value.action = __join_actions(value.action, action);
        }
        else  // push front
        {
            value.action = __join_actions(action, value.action);
        }
    }

    // Creates a new raise matched event action.
    __AlwaysInline __stack_node_raise_matched_event_action_t *
    analyze_context_t::__new_raise_matched_event_action(
            const analyze_branch_ref_node_t * branch_ref, __tag_t * begin_tag, __tag_t * end_tag,
            const analyze_node_t * begin_node, __stack_node_action_t * next_action)
    {
        auto action = __raise_matched_event_action_factory.new_obj(
            *this, branch_ref, begin_tag, end_tag, begin_node
        );

        action->next = next_action;

        return action;
    }

    // Appends a new stack node.
    __AlwaysInline void analyze_context_t::__stack_push_args_t::append_new_stack_node(
                                    __stack_node_t * leaf, __node_value_t node_value)
    {
        new_stack_nodes.push_back(leaf);
        if (out_value != nullptr)
        {
            auto action = __owner->__assign_key_action_factory.new_obj(out_value, node_value);
            __owner->__append_node_action(leaf, action);
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns token reader of language.
    token_reader_t * __token_reader_context_t::token_reader_of(lang_id_t lang_id)
    {
        return al::map_get(__token_reader_cache, lang_id, [this, lang_id]() {
            lang_t * lang = this->compile_context.global_context.lang_of(lang_id);
            token_reader_t * reader = __Helper(lang).create_token_reader(*this);

            // APRIL_PROBE_READ=1: the tokens are read at a place, one after the other with the probe of the language (it has to give the same tokens:
            // the suites are run with it, docs/common-lexer.md L1).
            static const bool probe_read = std::getenv("APRIL_PROBE_READ") != nullptr;
            if (probe_read && reader != nullptr)
                reader = this->new_obj<probe_driven_reader_t>(*this, reader);

            return reader;
        });
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns whether two elements are equals.
    bool analyze_element_t::operator == (const analyze_element_t & other) const
    {
        if (type != other.type)
            return false;

        switch (type)
        {
            case analyze_element_type_t::token:
                return token == other.token;

            case analyze_element_type_t::ast_node:
                return ast_node == other.ast_node;

            default:
                return true;
        }
    }

    // Returns whether two elements are node equals.
    bool analyze_element_t::operator != (const analyze_element_t & other) const
    {
        return !operator == (other);
    }

    ////////// ////////// ////////// ////////// //////////

    // Analyze element read models.
    X_ENUM_INFO(analyzer_element_read_model_t)

        // Normal.
        X_C(normal)

        // Read all
        X_C(all)

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Analyzes ast node.
    ast_node_t * __analyze_ast(__token_reader_context_t & context, code_section_t ** &p_section,
                                                std::vector<analyze_entry_record_t> * entries = nullptr);

    // Constructor of analyzer element reader.
    analyzer_element_reader_t::analyzer_element_reader_t(__token_reader_context_t & context,
                                                         code_section_t ** &p_section)
        : __context(context)
        , __p_section(p_section), __section(*__p_section), __depth(__section->depth)
        , __heap(_T("analyzer_element_reader"))
    {
        __flag_start_pending = __section->flag_start;
        __reader = __context.token_reader_of(__section->lang);
        __enumerator = __reader->read(__section->source_code, __section->length, __section->file());
    }

    // Returns element at specified tag.
    X_ALWAYS_INLINE_METHOD analyze_element_t & analyzer_element_reader_t::element_at(
                                                __tag_t * tag, __model_t model)
    {
        __item_t & item = __items[tag->index];
        if (model == __model_t::normal && item.flag != nullptr)
            return item.flag->element;

        return item;
    }

    // Returns element at specified tag.
    X_ALWAYS_INLINE_METHOD analyze_element_t * analyzer_element_reader_t::element_at(size_t index)
    {
        while (index >= __items.size())
        {
            if (!__read_next_element())
                return __end_element();
        }

        return std::addressof(__items[index]);
    }

    // Returns next element at specifed tag.
    X_ALWAYS_INLINE_METHOD analyze_element_t * analyzer_element_reader_t::next()
    {
        while (__index >= __items.size())
        {
            if (!__read_next_element())
                return __end_element();
        }

        return std::addressof(__items[__index++]);
    }

    // Reached the end of this reader.
    bool analyzer_element_reader_t::at_end()
    {
        return element_at(__index)->type == analyze_element_type_t::__unknown__;
    }

    // Returns next tag of specified tag.
    X_ALWAYS_INLINE_METHOD __tag_t * analyzer_element_reader_t::next_tag(
                                                __tag_t * tag, __model_t model)
    {
        __item_t & item = __items[tag->index];

        if (model == __model_t::normal && item.flag != nullptr)
            return item.flag->end_tag;

        // The last item of a lane of a fork goes on with what follows the fork.
        return __resolve_tag(item.hop != nullptr? item.hop->end : tag->index + 1);
    }

    // Returns the tag at the index: a fork is followed to the lane that the code is read with.
    X_ALWAYS_INLINE_METHOD __tag_t * analyzer_element_reader_t::__resolve_tag(size_t index)
    {
        __item_t * item = std::addressof(__items[index]);

        while (item->type == analyze_element_type_t::fork)
        {
            const analyze_fork_t * fork = item->fork;
            const analyze_fork_t::lane_t & lane = fork->lanes[fork->chosen];

            index = lane.begin < lane.end? lane.begin : fork->end;
            item = std::addressof(__items[index]);
        }

        return item->get_tag();
    }

    // Insert token.
    analyze_element_t * analyzer_element_reader_t::insert(size_t index, token_t * token)
    {
        _A(token != nullptr);

        return insert(index, analyze_element_t(token));
    }

    // Insert element.
    analyze_element_t * analyzer_element_reader_t::insert(size_t index,
                                                    const analyze_element_t & element)
    {
        analyze_element_t * element1 = __items.insert(index, element);

        __shift_forks(index, 1);

        for (size_t size = __items.size(), i = index; i < size; i++)
        {
            __items[i].tag.index = i;
        }

        return element1;
    }

    // Delete element.
    void analyzer_element_reader_t::delete_(size_t index)
    {
        __items.delete_(index);

        __shift_forks(index, -1);

        for (size_t size = __items.size(), i = index; i < size; i++)
        {
            __items[i].tag.index = i;
        }
    }

    // The indices of the forks follow the elements that are inserted or deleted.
    void analyzer_element_reader_t::__shift_forks(size_t index, ptrdiff_t delta)
    {
        // A fork that the element is inside of does not happen: the forks are flattened before the elements are repaired.
        for (analyze_fork_t * fork : __forks)
        {
            if (fork->index < index)
                continue;

            fork->index += delta;
            fork->end += delta;

            for (analyze_fork_t::lane_t & lane : fork->lanes)
            {
                lane.begin += delta;
                lane.end += delta;
            }
        }
    }

    // Appends the fork element and the items of its lanes.
    bool analyzer_element_reader_t::__append_fork(token_t * token)
    {
        const token_data_t * data = (const token_data_t *)token->data;
        _A(data != nullptr && data->lanes != nullptr);

        analyze_fork_t * fork = __context.compile_context.new_obj<analyze_fork_t>();
        fork->index = __items.size();
        fork->token = token;

        __item_t * item = __items.new_obj(analyze_element_type_t::fork, __items.size());
        item->fork = fork;

        for (const std::vector<token_t *> & lane_tokens : *data->lanes)
        {
            analyze_fork_t::lane_t lane { __items.size(), __items.size() };

            for (token_t * lane_token : lane_tokens)
            {
                __last_token = lane_token;
                __append_element(lane_token);
            }

            lane.end = __items.size();
            if (lane.end > lane.begin)
                __items[lane.end - 1].hop = fork;

            fork->lanes.push_back(lane);
        }

        fork->end = __items.size();
        __forks.push_back(fork);

        return true;
    }

    // Flattens a fork: its first lane stays.
    void analyzer_element_reader_t::__flatten_fork(analyze_fork_t * fork)
    {
        __forks.erase(std::find(__forks.begin(), __forks.end(), fork));

        const analyze_fork_t::lane_t first = fork->lanes[0];
        if (first.end > first.begin)
            __items[first.end - 1].hop = nullptr;

        std::vector<analyze_fork_t::lane_t> lanes = fork->lanes;
        size_t index = fork->index;

        for (size_t lane = lanes.size() - 1; lane > 0; lane--)
        {
            for (size_t i = lanes[lane].end; i > lanes[lane].begin; i--)
                delete_(i - 1);
        }

        delete_(index);
    }

    // The forks of the code are replaced by their first lane, when they are after the position and before the end position.
    bool analyzer_element_reader_t::flatten_forks(size_t position, size_t end_position)
    {
        std::vector<analyze_fork_t *> forks;
        for (analyze_fork_t * fork : __forks)
        {
            if (fork->end > position && fork->index < end_position)
                forks.push_back(fork);
        }

        for (analyze_fork_t * fork : forks)
            __flatten_fork(fork);

        return !forks.empty();
    }

    // Reads next element.
    __AlwaysInline bool analyzer_element_reader_t::__read_next_element()
    {
        // The code of an embedded language ends with a token, it is empty.
        auto read_code_end = [this]() {
            if (__depth == 0 || __code_end_read || __last_token == nullptr)
                return false;

            __code_end_read = true;

            const code_unit_t & cu = __last_token->code_unit;
            __append_element(__context.compile_context.new_obj<token_t>(
                code_end_token_value, cu.s + cu.length, 0, cu.file
            ));

            return true;
        };

        // The code of a flag starts with a token of its own (it is empty): the grammar of the language has the code of a flag in an alternative.
        if (__flag_start_pending)
        {
            __flag_start_pending = false;
            __append_element(__context.compile_context.new_obj<token_t>(
                flag_start_token_value, __section->source_code, 0, __section->file()
            ));

            return true;
        }

        token_t * token = __enumerator->next();
        if (token != nullptr)
        {
            if (token->value == embed_token_value)
                return __read_embedded(token);

            if (token->value == fork_token_value)
                return __append_fork(token);

            __last_token = token;
            __append_element(token);
            return true;
        }

        // A reader leaves the section pointer at its last section: the one that reads the sections
        // of a lower depth goes on from the next one.
        __section = *++__p_section;
        if (__section == nullptr)
        {
            __section = *--__p_section;
            return read_code_end();
        }

        if (__section->depth > __depth)
        {
            // The code of a language that has no end flag: its analyzer tells where it ends.
            if (__section->open_ended)
            {
                return __read_embedded_code(__section->lang, __section->source_code,
                    __section->source_code + __section->length, string_t(), nullptr, true);
            }

            lang_id_t embedded_lang = __section->lang;
            const char_t * embedded_start = __section->source_code;
            size_t embedded_length = __section->length;

            ast_node_t * node = __analyze_ast(__context, __p_section);
            if (!__append_translation(embedded_lang, node, embedded_start, embedded_length, 0, string_t()))
                expand_ast_node(node, [this](ast_node_t * node0) { __append_element(node0); });

            return true;
        }

        if (__section->depth == __depth)
        {
            __enumerator = __reader->read(__section->source_code, __section->length,
                                          __section->file());
            return __read_next_element();
        }

        __section = *--__p_section;
        return read_code_end();
    }

    // Logs an error of the code of an embedded language, at the flag that starts it.
    static void __log_embedded_error(compile_context_t & compile_context, lang_id_t lang_id,
            compile_log_code_t code, const string_t & argument, const char_t * s, size_t length,
            const code_file_t * file)
    {
        global_context_t & global_context = compile_context.global_context;

        ast_context_t & ast_context = *compile_context.new_obj<ast_context_t>(
            compile_context, global_context.lang_of(lang_id)
        );

        token_t * token = compile_context.new_obj<token_t>(
            unknown_token_value, s, (int32_t)length, file
        );

        xlogger_t logger(ast_context.logger);
        int value = (int)code;
        if (value >= 4000 && value < 5000)
            logger.logger.log(token, log_level_t::warning, _title(code), value, _F(_desc(code), argument));
        else if (value >= 1000 && value < 2000)
            logger.log_info(token, code, _F(_desc(code), argument));
        else
            logger.log_error(token, code, _F(_desc(code), argument));
        output_code_description(ast_context.logger, token, &token->code_unit);
    }

    // Reads the code of an embedded language that starts with the token (``lq). The analyzer of
    // that language finds where its code ends, then the code is analyzed as a section, and the ast
    // node takes the place of the code. The code of the language that has it goes on after it.
    bool analyzer_element_reader_t::__read_embedded(token_t * token)
    {
        compile_context_t & compile_context = __context.compile_context;
        global_context_t & global_context = compile_context.global_context;

        const code_unit_t & cu = token->code_unit;
        string_t name(cu.s + 2, cu.length - 2);

        // The parameters of the language, against its name: ``lq(case: insensitive) from ...
        lang_params_t site;
        {
            string_t::size_type open = name.find(_T('('));
            if (open != string_t::npos)
            {
                string_t message;
                parse_lang_params(name.c_str() + open, name.length() - open, site, message);
                name.resize(open);
            }
        }

        lang_id_t lang_id = global_context.lang_id_in(__section->code, name);
        if (lang_id == unknown_lang_id)
        {
            __log_embedded_error(compile_context, __section->lang,
                compile_log_code_t::unknown_embedded_language, name, cu.s, cu.length,
                __section->file());

            // Its code is not known: it is skipped to the end of the statement.
            while (token_t * skipped = __enumerator->next())
            {
                if (skipped->code_unit.length == 1 && *skipped->code_unit.s == _T(';'))
                {
                    __append_element(skipped);
                    return true;
                }
            }

            return __read_next_element();
        }

        // The language of the block is the first of the languages of the code that has it. (What is wrong with its parameters is told, and the code
        // is skipped to the end of the statement, as the one of an unknown language is.)
        try
        {
            lang_id = global_context.block_lang_id_of(lang_id, __section->lang, site, 1);
        }
        catch (const logic_error_base_t & e)
        {
            __log_embedded_error(compile_context, __section->lang,
                compile_log_code_t::embedded_translate_error, e.message, cu.s, cu.length,
                __section->file());

            while (token_t * skipped = __enumerator->next())
            {
                if (skipped->code_unit.length == 1 && *skipped->code_unit.s == _T(';'))
                {
                    __append_element(skipped);
                    return true;
                }
            }

            return __read_next_element();
        }

        return __read_embedded_code(lang_id, cu.s + cu.length,
                    __section->source_code + __section->length, name, &cu, false);
    }

    // Reads the code of an embedded language that starts at the position, and ends where its
    // analyzer tells (the code goes on to the end of the section at most). The ast node takes the
    // place of the code, the code of the language of this reader goes on after it. The code of a
    // section that has no end flag (<%lq without %>) is read so: the section is the code, and it
    // has no flag in the host code.
    bool analyzer_element_reader_t::__read_embedded_code(lang_id_t lang_id, const char_t * start,
            const char_t * end, const string_t & name, const code_unit_t * flag, bool open_ended)
    {
        compile_context_t & compile_context = __context.compile_context;
        global_context_t & global_context = compile_context.global_context;

        analyzer_lease_t lease(global_context, lang_id);
        analyzer_t * analyzer = lease.get();

        // Where the code ends.
        size_t length = 0;
        {
            code_section_t probe(global_context, start, end - start, lang_id, __depth + 1,
                                                                        __section->code);
            probe.flag_start = analyzer->has_flag_start();
            code_section_t * sections[] = { &probe, nullptr };
            code_section_t ** p_probe = sections;

            analyzer_element_reader_t reader(__context, p_probe);

            lang_t * lang = global_context.lang_of(lang_id);
            ast_context_t & ast_context = *compile_context.new_obj<ast_context_t>(
                                                                compile_context, lang);

            size_t count = analyzer->find_prefix_end(ast_context, &reader);

            if (count > 0)
            {
                const code_unit_t * last = reader[count - 1]->code_unit();
                length = last->s + last->length - start;
            }
        }

        if (length == 0)
        {
            // The end flag that is missing was told, with the section.
            if (flag != nullptr)
            {
                __log_embedded_error(compile_context, __section->lang,
                    compile_log_code_t::embedded_code_missing, name, flag->s, flag->length,
                    __section->file());
            }

            // Nothing of the section is code of the host language.
            if (open_ended)
                __enumerator = __reader->read(end, 0, __section->file());

            return __read_next_element();
        }

        // The code is analyzed.
        {
            code_section_t section(global_context, start, length, lang_id, __depth + 1,
                                                                        __section->code);
            section.flag_start = analyzer->has_flag_start();
            code_section_t * sections[] = { &section, nullptr };
            code_section_t ** p_section = sections;

            ast_node_t * node = __analyze_ast(__context, p_section);
            // How the code is written: after the flag ``x, or between <%x and %>.
            int form = (flag != nullptr && flag->length >= 2 && flag->s[0] == _T('`'))? 1 : 0;

            if (!__append_translation(lang_id, node, start, length, form, name))
                expand_ast_node(node, [this](ast_node_t * node0) { __append_element(node0); });
        }

        // The code of the language that has it goes on after it.
        __enumerator = __reader->read(start + length, end - start - length, __section->file());
        return true;
    }

    namespace
    {
        // A text that lives as long as the compile (the text of a token that the translation of a language made).
        class __generated_text_t : public object_t
        {
        public:
            __generated_text_t(const string_t & text) : text(text) { }

            string_t text;

            X_TO_STRING_IMPL(_T("generated_text_t"))
        };
    }

    static lang_id_t __language_of_second_reading(global_context_t & global_context, lang_id_t lang_id);

    // Translates the code of an embedded language that gives text, and appends the tokens of the text in the place of the code. The text
    // is an expression of the language that has the code: it is read with the reader of that language, between brackets; the tokens have
    // the place of the code (what is wrong in the text is told there), and the characters of their own.
    bool analyzer_element_reader_t::__append_translation(lang_id_t lang_id, ast_node_t * node,
                                                        const char_t * start, size_t length, int form, const string_t & name)
    {
        compile_context_t & compile_context = __context.compile_context;
        global_context_t & global_context = compile_context.global_context;

        lang_t * lang = global_context.lang_of(lang_id);
        auto * service = lang == nullptr? nullptr
                        : (lang_translate_service_t *)lang->get_service(lang_service_type_t::translate);

        if (service == nullptr)
            return false;

        const code_file_t * file = __section->file();
        code_unit_t block(start, (int32_t)length, file);

        string_t text;
        lang_translate_error_t error;

        lang_translate_info_t info;
        info.form = form;
        info.name = name;

        // The word that tells the language in `<%word code %>` is before the code: it is read back from the source.
        if (info.name.empty() && file != nullptr && file->get_source_code() != nullptr)
        {
            const char_t * source = file->get_source_code();
            const char_t * word_end = start;
            const char_t * word_start = word_end;

            while (word_start > source && (std::iswalnum((wint_t)word_start[-1]) || word_start[-1] == _T('.') || word_start[-1] == _T('_')))
                word_start--;

            if (word_start > source + 1 && word_start[-1] == _T('%') && word_start[-2] == _T('<'))
                info.name = string_t(word_start, word_end - word_start);
        }

        bool translated = node != nullptr && service->translate(node, block, info, text, error);

        // The messages that come with the translation: the warnings and the informations, and the errors after the first one. A place is the line
        // and the column of the code of the block.
        auto place_of = [&](int line, int column, size_t & offset, size_t & item_length) {
            offset = 0;
            if (line > 0)
            {
                int current = 1;
                while (offset < length && current < line)
                {
                    if (start[offset++] == _T('\n'))
                        current++;
                }

                offset = std::min(length, offset + (size_t)std::max(column - 1, 0));
            }

            item_length = line > 0? std::min<size_t>(1, length - offset) : length;
        };

        if (!translated)
        {
            // Where the language says it is: the line and the column of the code.
            size_t offset = 0;
            if (error.line > 0)
            {
                int line = 1;
                while (offset < length && line < error.line)
                {
                    if (start[offset++] == _T('\n'))
                        line++;
                }

                offset = std::min(length, offset + (size_t)std::max(error.column - 1, 0));
            }

            size_t error_length = error.line > 0? std::min<size_t>(1, length - offset) : length;

            __log_embedded_error(compile_context, lang_id, compile_log_code_t::embedded_translate_error,
                error.message, start + offset, error_length, file);

            text = _T("0");
        }

        for (const lang_translate_error_t & other : error.others)
        {
            size_t offset, item_length;
            place_of(other.line, other.column, offset, item_length);

            compile_log_code_t code = other.level == 1? compile_log_code_t::embedded_translate_warning
                                    : other.level == 2? compile_log_code_t::embedded_translate_info
                                    : compile_log_code_t::embedded_translate_error;

            __log_embedded_error(compile_context, lang_id, code, other.message, start + offset, item_length, file);
        }

        // APRIL_DUMP_LANG=translate (`april lang translate`): the text is written, and the block is the number 0 (the rest of the program is not a test of it).
        if (const char * dump = std::getenv("APRIL_DUMP_LANG"))
        {
            if (std::string(dump) == "translate" && error.message.empty())
            {
                std::cout << string_convert<char_t, char>(text) << std::endl;
                text = _T("0");
            }
        }

        // The expression is in brackets: it is an operand of the code that has it.
        auto * generated = compile_context.new_obj<__generated_text_t>(_T("(") + text + _T(")"));

        // The marks that the language wrote (LanguageContext.Mark: /*@line:column*/, the line and the column in the code of the block): the tokens after a mark
        // have its place in the block, so an error of C# is told there and not at the whole block.
        struct __mark_t { size_t at; size_t offset; };
        std::vector<__mark_t> marks;

        for (size_t p = generated->text.find(_T("/*@")); p != string_t::npos && p < generated->text.length();
                                                                        p = generated->text.find(_T("/*@"), p + 3))
        {
            size_t q = p + 3;
            int numbers[2] = { 0, 0 };
            bool good = true;

            for (int k = 0; k < 2 && good; k++)
            {
                size_t digits = 0;
                while (q < generated->text.length() && generated->text[q] >= _T('0') && generated->text[q] <= _T('9') && digits < 9)
                {
                    numbers[k] = numbers[k] * 10 + (generated->text[q] - _T('0'));
                    q++;
                    digits++;
                }

                good = digits > 0 && (k == 1 || (q < generated->text.length() && generated->text[q++] == _T(':')));
            }

            if (!good || q + 2 > generated->text.length() || generated->text[q] != _T('*') || generated->text[q + 1] != _T('/') || numbers[0] <= 0)
                continue;

            size_t offset = 0, mark_length = 0;
            place_of(numbers[0], numbers[1], offset, mark_length);
            marks.push_back({ q + 2, offset });
        }

        // The text is cs: it is read without the members that translate (their own lexers would read it too).
        lang_id_t text_lang = __language_of_second_reading(global_context, __section->code != nullptr? __section->code->lang : __section->lang);
        token_reader_t * text_reader = text_lang == unknown_lang_id? __reader : __context.token_reader_of(text_lang);

        token_enumerator_t * enumerator = text_reader->read(generated->text.c_str(),
                                                    generated->text.length(), file);

        while (token_t * token = enumerator->next())
        {
            auto * own = compile_context.new_obj<__generated_text_t>(string_t(*token));

            token_data_t * data = token->data != nullptr?
                compile_context.new_obj<token_data_t>(*(token_data_t *)token->data)
              : compile_context.new_obj<token_data_t>();

            data->text = own->text.c_str();

            token->data = data;

            // The place of the token: the last mark before it, or the whole block.
            size_t token_at = (size_t)(token->code_unit.s - generated->text.c_str());
            const __mark_t * mark = nullptr;
            for (const __mark_t & item : marks)
            {
                if (item.at <= token_at)
                    mark = &item;
            }

            if (mark != nullptr && mark->offset < length)
                token->code_unit = code_unit_t(start + mark->offset, (int32_t)std::min<size_t>(own->text.length(), length - mark->offset), file);
            else
                token->code_unit = code_unit_t(start, (int32_t)length, file);

            __last_token = token;
            __append_element(token);
        }

        return true;
    }

    // Appends ast node.
    void analyzer_element_reader_t::append_ast(__tag_t * from_tag, __tag_t * end_tag,
                ast_node_t * ast_node, const analyze_node_t * node)
    {
        _A(ast_node != nullptr);

        __item_t & item = __items[from_tag->index];
        __ast_flag_t * flag = memory_t::new_obj<__ast_flag_t>(
            &__heap, ast_node, end_tag, node
        );

        __item_t & item2 = __items[end_tag->index - 1];

        flag->next = item.flag;
        item.flag = flag;
    }

    // Gets root ast node.
    ast_node_t * analyzer_element_reader_t::get_root_ast()
    {
        if (__items.size() == 0)
            return nullptr;

        __item_t & item = __items[0];
        if (item.flag != nullptr)
            return item.flag->ast_node;

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////

    #define __KeepStateGuard() __state_keep_guard_t __state_keep_guard_##__COUNTER__(this)

    static bool __is_core_lib(code_section_t * cs)
    {
        const code_file_t * cf;
        if (cs == nullptr || (cf = cs->file()) == nullptr)
            return false;

        auto index = cf->get_file_path().find(_T("/core_lib/"));
        return index != string_t::npos;
    }

    // Do analyzer.
    analyzer_result_t __analyzer_t::analyze()
    {
        // The errors are told at the end (also when the analysis leaves with an exception).
        struct __flusher_t
        {
            __analyzer_t * analyzer;
            ~__flusher_t()
            {
                try { analyzer->__flush_format_errors(); } catch (...) { }
            }
        } flusher{ this };

        __context.disable_trace = __is_core_lib(__reader->current_code_section());
        __context.on_fork_chosen = [this](analyze_fork_t * fork, size_t lane) { __on_fork_chosen(fork, lane); };
        __state_t last_state = __keep_state();

        // The repairs that do not end: a repair that inserts an element (`=` before `(`) can make the code fail again at the same place, and
        // inserts it again. The code cannot have more errors than elements, so after that many repairs the error is told and the elements
        // that fail are deleted (below).
        size_t repairs = 0;
        const size_t max_repairs = __reader->size() * 2 + 64;

        while (!__try_analyze())
        {
            // Restore to the last state and find the last step before format error.
            size_t position = __reader->position();
            bool repairing = ++repairs <= max_repairs;

            #define __BeginAction(_position_offset)                                     \
                if (position >= -_position_offset)                                      \
                {                                                                       \
                    __restore_state(last_state);                                        \
                    __analyze(position + _position_offset);                             \
                    __state_t state = __keep_state();                                   \
                    if (

            #define __EndAction()                                                       \
                    )                                                                   \
                    {                                                                   \
                        last_state = std::move(state);                                  \
                        continue;                                                       \
                    }                                                                   \
                }

            #define __Action(_position_offset, _action_expr)                            \
                __BeginAction(_position_offset)                                         \
                    _action_expr                                                        \
                __EndAction()

            // The readings that disagree are left to the first one: the repairs of the errors work on elements, not on lanes.
            if (__reader->flatten_forks(last_state.position, position))
            {
                __end_failing = false;
                __restore_state(last_state);
                continue;
            }

            // The code is not complete at its end: what closes it is missing.
            if (__end_failing)
            {
                __end_failing = false;

                __restore_state(last_state);
                __analyze_until_end();

                __state_t state = __keep_state();
                if (__try_repair())
                {
                    last_state = std::move(state);
                    continue;
                }

                // Nothing closes the code: the error is told, the code is taken as it is.
                if (__element != nullptr && __reported_token_errors.empty())
                {
                    __log_format_error(compile_log_code_t::unexpected_end_of_file,
                        _desc(compile_log_code_t::unexpected_end_of_file), *__element);
                }

                __context.allow_incomplete_end = true;
                __restore_state(last_state);
                __analyze();
                break;
            }

            if (repairing)
            {
            // The best of inserting, deleting and replacing the current element.
            __Action(-1, __try_repair())

            // Try insert missing elements or delete current element.
            __Action(-1, __try_insert_missing_elements())

            // Try delete current element and insert missing elements.
            __Action(-1, __try_replace_unexpected_elements(32))

            // Try delete previous element and insert missing elements.
            __Action(-2, __try_replace_unexpected_elements(32))

            // Try delete current element.
            __Action(-1, __try_delete_unexpected_elements(32))

            // Try delete previous element.
            __Action(-2, __try_delete_unexpected_elements(32))
            }

            // No repair goes far enough: the tokens end before the code can (after a character that the lexer of a language cannot read the rest
            // of the text is not read). The error is told, and the code is taken as it is.
            //
            // The rest of the code can fail again (a form that the grammar does not have, like `T F<T>(T x) { ... }` in a method, has many elements
            // that nothing matches): the element that fails is deleted, one by one, and the error of the first one is the one that is told (the
            // others follow from it). The analysis never ends with an exception that the compiler does not tell.
            for (size_t round = 0; ; round++)
            {
                __restore_state(last_state);
                // The element that failed was read: it is the one before the position.
                size_t failed = position > 0? position - 1 : 0;
                __reader->set_position(failed);

                analyze_element_t * unexpected = __reader->next();

                if (round == 0)
                {
                    // The error of a token that nothing reads (an unknown character) is told by the syntax, here.
                    bool unknown = false;
                    if (unexpected != nullptr && unexpected->type == analyze_element_type_t::token && unexpected->token->data != nullptr)
                    {
                        token_error_t * token_error = ((token_data_t *)unexpected->token->data)->error;
                        unknown = token_error != nullptr && token_error->code == token_error_code_t::unknown_token;
                    }

                    if (unexpected != nullptr && (unknown || __reported_token_errors.empty()))
                    {
                        __log_format_error(compile_log_code_t::unexpected_token,
                            _F(_desc(compile_log_code_t::unexpected_token), _str(unexpected)), *unexpected);
                    }
                }

                if (unexpected != nullptr)
                    __reader->delete_(failed);

                __context.allow_incomplete_end = true;
                __restore_state(last_state);

                // Nothing is left to delete: the failure is not handled here (as it was).
                if (unexpected == nullptr)
                {
                    __analyze();
                    break;
                }

                if (__try_analyze())
                    break;

                position = __reader->position();
            }

            break;

            #undef __Action
            #undef __EndAction
            #undef __BeginAction
        }

        __report_keywords();
        return analyzer_result_t { std::move(__context.__matched_items) };
    }

    // The words that got the value of a keyword: each language says what its tokens are (a name and a constant are kinds of words, a keyword is the word itself).
    void __analyzer_t::__report_keywords()
    {
        if (!symbol_query_enabled())
            return;

        lang_service_helper_t h(__lang);
        size_t position = __reader->position();
        size_t count = __reader->size();

        for (size_t index = 0; index < count; index++)
        {
            __reader->set_position(index);
            analyze_element_t * element = __reader->next();
            if (element == nullptr || element->type != analyze_element_type_t::token || element->token == nullptr)
                continue;

            token_t * token = element->token;
            const code_unit_t & cu = token->code_unit;
            if (token->value == unknown_token_value || cu.s == nullptr || cu.length <= 0 || h.is_token_kind(token->value))
                continue;

            // A word, not a sign.
            char_t c = cu.s[0];
            if (!((c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c == _T('_')))
                continue;

            string_t text = h.get_token_string(token->value);
            if (text.empty() || text.compare(0, 2, _T("__")) == 0)
                continue;

            symbol_query_keyword(&cu);
        }

        __reader->set_position(position);
    }

    // Returns the count of the elements at the start of the code, that are a complete code. The
    // elements are pushed until one cannot go on, the code is complete where the end of the code
    // can be pushed.
    size_t __analyzer_t::find_prefix_end()
    {
        // The elements are analyzed again with the code of the language: their errors are told
        // then.
        __quiet = true;

        size_t best = 0, pushed = 0;

        while (true)
        {
            size_t position = __reader->position();
            analyze_element_t * element = __reader->next();

            if (element == nullptr || element->type == __end)
                break;

            __element = element;

            try
            {
                __push_element(element);
            }
            catch (const logic_error_t<__e_t> & e)
            {
                if (e.code != __e_t::format_error)
                    throw e;

                break;
            }

            size_t after = __reader->position();    // a fork is followed by the items of its lanes
            pushed = after;
            __state_t state = __keep_state();

            try
            {
                __push_end(&__element->tag);
                best = after;
            }
            catch (const logic_error_t<__e_t> & e)
            {
                if (e.code != __e_t::format_error)
                    throw e;
            }

            __restore_state(state);
        }

        // The code is not complete: the elements that fit are taken, the analysis of them tells
        // what is missing.
        return best > 0? best : pushed;
    }

    // Try to do analyzing, return true when succeed.
    bool __analyzer_t::__try_analyze(size_t break_point)
    {
        __failed_fork = nullptr;

        try
        {
            __analyze(break_point);
        }
        catch (const logic_error_t<__e_t> & e)
        {
            if (e.code != __e_t::format_error)
                throw e;

            return false;
        }

        return true;
    }

    // Returns whether the token closes a bracket.
    static bool __is_closing_token(lang_service_helper_t & h, const analyze_element_t & element)
    {
        if (element.type != analyze_element_type_t::token)
            return false;

        string_t s = (string_t)element;
        return s == _T(")") || s == _T("]") || s == _T("}");
    }

    // Returns whether the element is one that is usually missing: ; , a closing bracket, an
    // expression.
    static bool __is_natural_missing(lang_service_helper_t & h, const analyze_element_t & element)
    {
        if (element.type == analyze_element_type_t::ast_node)
            return true;

        if (element.type != analyze_element_type_t::token)
            return false;

        string_t s = (string_t)element;
        return s == _T(";") || s == _T(",") || s == _T(")") || s == _T("]") || s == _T("}");
    }

    // Returns how far the analyzing goes after a repair.
    int __analyzer_t::__repair_score(analyze_element_t * inserted, bool delete_unexpected,
                                     analyze_element_t * unexpected, analyze_element_t * second)
    {
        __state_t state = __keep_state();
        analyze_element_t * saved_element = __element;
        if (__element == nullptr)
            __element = unexpected;

        int score = 0;

        try
        {
            if (inserted != nullptr)
                __push_element(inserted);

            if (second != nullptr)
                __push_element(second);

            if (delete_unexpected)
                __reader->next();

            bool reach_end = false;
            score = __detect(__empty_node_key, 32, &reach_end);

            // The elements that are matched, counted from the unexpected element.
            score = reach_end? 1000 : score + (delete_unexpected? 1 : 0);
        }
        catch (const logic_error_t<__e_t> & e)
        {
            if (e.code != __e_t::format_error)
                throw e;

            score = 0;
        }

        __element = saved_element;
        __restore_state(state);
        return score;
    }

    // Returns the expected elements as a text.
    string_t __analyzer_t::__expected_text(const __node_keys_t & keys)
    {
        lang_service_helper_t h(__lang);
        std::vector<string_t> names;

        for (const __node_key_t & key : keys)
        {
            if (key == __end_node_key)
                continue;

            // The expected elements are tokens when they are told.
            if (key.type != analyze_node_type_t::token
                    || (token_value_t)key.value == unknown_token_value)
                return string_t();

            names.push_back(_F(_T("\"%1%\""), h.get_token_string((token_value_t)key.value)));
        }

        if (names.empty() || names.size() > 3)
            return string_t();

        string_t text;
        for (size_t k = 0; k < names.size(); k++)
        {
            if (k > 0)
                text += (k + 1 == names.size())? _T(" or ") : _T(", ");

            text += names[k];
        }

        return text;
    }

    // Repairs the element that cannot be matched.
    bool __analyzer_t::__try_repair()
    {
        lang_service_helper_t h(__lang);

        __state_t state = __keep_state();
        size_t position = __reader->position();

        // The element that cannot be matched.
        analyze_element_t * unexpected = __reader->next();
        __reader->set_position(position);

        if (unexpected == nullptr)
            return false;

        bool at_end = unexpected->type == __end;

        // The place of an inserted element is the end of the previous element.
        // The code unit is kept by the elements that are inserted.
        const code_unit_t * insert_cu = nullptr;
        const code_unit_t * previous_cu = __element != nullptr && __element != unexpected?
                                                        __element->code_unit() : nullptr;

        if (previous_cu != nullptr)
        {
            insert_cu = __compile_context.new_obj<code_unit_t>(
                previous_cu->s + previous_cu->length, 0, previous_cu->file
            );
        }
        else if (!at_end)
        {
            insert_cu = unexpected->code_unit();
        }

        // The element that can be inserted.
        __node_keys_t keys = __context.detect_next_keys();

        // The editors put the name __april_complete__ where the code is completed: when the grammar does not take a name there, what it takes is what can be written.
        if (symbol_query_enabled() && !at_end && unexpected->code_unit() != nullptr && ((string_t)*unexpected == _T("__april_complete__") || (string_t)*unexpected == _T("`")))
        {
            std::vector<std::pair<string_t, string_t>> items;
            for (const __node_key_t & key : __context.detect_next_keys(true))
            {
                if (key == __end_node_key || key.type == analyze_node_type_t::empty)
                    continue;

                string_t text = key.type == analyze_node_type_t::token? (((token_value_t)key.value != unknown_token_value)? h.get_token_string((token_value_t)key.value) : string_t())
                                                                      : h.get_branch_string((analyze_node_value_t)key.value);

                // The names that the grammar makes for itself (__unknown__, __default__) are not what is written.
                if (text.empty() || text.compare(0, 2, _T("__")) == 0)
                    continue;

                // A kind of words (name, cvalue) is not written as it is: the editor takes what it means.
                string_t kind = key.type == analyze_node_type_t::token? string_t(h.is_token_kind((token_value_t)key.value)? _T("class") : _T("token")) : string_t(_T("rule"));
                if (key.type != analyze_node_type_t::token)
                {
                    // The kinds of things that the mark of the rule says: rule:type,name
                    auto marked = __tree->completes.find(text);
                    if (marked != __tree->completes.end())
                        kind += _T(":") + marked->second;
                }

                items.push_back(std::make_pair(text, kind));
            }

            symbol_query_expected_at(unexpected->code_unit(), __lang->get_info()->simple_name, items);
        }

        __node_key_t  best_key;
        __node_keys_t possible_keys = __try_missing_keys(keys, &best_key);

        analyze_element_t inserted;
        string_t inserted_title;

        if (insert_cu != nullptr)
        {
            detect_missing_element_result result = h.detect_missing_element(
                __ast_context, *__reader, possible_keys, insert_cu
            );

            inserted = result.missing_element;
            inserted_title = result.title;

            if (inserted.is_empty() && best_key != __empty_node_key)
                inserted = __element_from_key(best_key, insert_cu);

            // The code ends inside a block, a call or an index: what closes it is missing. The
            // tokens that close are those of the code.
            if (at_end)
            {
                inserted = analyze_element_t::empty;
                inserted_title.clear();

                int best_closer_score = 0;
                for (const char_t * closer : { _T("}"), _T(")"), _T("]") })
                {
                    token_t * closing = nullptr;

                    for (size_t index = 0; index < position && closing == nullptr; index++)
                    {
                        __reader->set_position(index);
                        analyze_element_t * element = __reader->next();

                        if (element != nullptr && element->type == analyze_element_type_t::token
                                && element->token->value != unknown_token_value
                                && (string_t)*element == closer)
                        {
                            closing = __compile_context.new_obj<token_t>(
                                element->token->value, insert_cu
                            );
                        }
                    }

                    __reader->set_position(position);

                    if (closing == nullptr)
                        continue;

                    analyze_element_t candidate(closing);
                    int score = __repair_score(&candidate, false, unexpected);

                    if (score > best_closer_score)
                    {
                        best_closer_score = score;
                        inserted = candidate;
                        inserted_title = closer;
                    }
                }
            }

            if (!inserted.is_empty() && inserted_title.empty())
                inserted_title = h.get_element_string(inserted);
        }

        bool has_inserted = !inserted.is_empty();

        // The text of what is expected is told when it is a token, or something that is known.
        string_t expected;
        if (has_inserted)
        {
            expected = inserted.type == analyze_element_type_t::token?
                                _F(_T("\"%1%\""), inserted_title) : inserted_title;
        }

        // Scores: the elements that are matched after the repair, the end of the code is the best.
        const int none = -1;
        int insert_score  = has_inserted? __repair_score(&inserted, false, unexpected) : none;
        int replace_score = has_inserted && !at_end?
                                    __repair_score(&inserted, true, unexpected) : none;
        int delete_score  = !at_end? __repair_score(nullptr, true, unexpected) : none;

        // A call or an index that is not closed when a statement starts: it is closed, and the statement that it was in ends (`f(` and the next line `int x = 1;`).
        // The two are missing together: one of them alone does not go far, and the code that follows is read as part of the call.
        analyze_element_t pair_closer, pair_end;
        string_t pair_closer_text;
        int pair_score = none;
        if (!at_end && insert_cu != nullptr)
        {
            // The innermost bracket that is open before the unexpected element.
            std::vector<string_t> open_brackets;
            token_t * closer_token = nullptr;
            token_t * end_token = nullptr;
            std::map<string_t, token_t *> closer_tokens;

            for (size_t index = 0; index < position; index++)
            {
                __reader->set_position(index);
                analyze_element_t * element = __reader->next();
                if (element == nullptr || element->type != analyze_element_type_t::token || element->token->value == unknown_token_value)
                    continue;

                string_t s = (string_t)*element;
                if (s == _T("(") || s == _T("[") || s == _T("{"))
                    open_brackets.push_back(s);
                else if ((s == _T(")") || s == _T("]") || s == _T("}")) && !open_brackets.empty())
                    open_brackets.pop_back();

                if (s == _T(")") || s == _T("]") || s == _T(";"))
                    closer_tokens[s] = element->token;
            }

            __reader->set_position(position);

            if (!open_brackets.empty() && open_brackets.back() != _T("{"))
            {
                string_t closer_text = open_brackets.back() == _T("(")? _T(")") : _T("]");
                auto c = closer_tokens.find(closer_text);
                auto e = closer_tokens.find(_T(";"));
                if (c != closer_tokens.end() && e != closer_tokens.end())
                {
                    closer_token = __compile_context.new_obj<token_t>(c->second->value, insert_cu);
                    end_token = __compile_context.new_obj<token_t>(e->second->value, insert_cu);
                    pair_closer = analyze_element_t(closer_token);
                    pair_closer_text = closer_text;
                    pair_end = analyze_element_t(end_token);
                    pair_score = __repair_score(&pair_closer, false, unexpected, &pair_end);
                }
            }
        }

        bool natural = has_inserted && __is_natural_missing(h, inserted);
        bool closing = !at_end && __is_closing_token(h, *unexpected);

        // The same score: a missing ; or ) is inserted, a bracket that closes nothing is deleted.
        int insert_bias  = natural? 3 : 0;
        int replace_bias = natural? (closing? -1 : 2) : 0;
        int delete_bias  = closing? 4 : 1;

        enum { k_none, k_insert, k_replace, k_delete, k_pair } kind = k_none;
        int best_score = 0, best_bias = -100;

        auto choose = [&](int score, int bias, decltype(kind) k) {
            if (score < 0)
                return;

            if (kind == k_none || score > best_score || (score == best_score && bias > best_bias))
            {
                kind = k;
                best_score = score;
                best_bias = bias;
            }
        };

        choose(insert_score,  insert_bias,  k_insert);
        choose(replace_score, replace_bias, k_replace);
        choose(delete_score,  delete_bias,  k_delete);
        choose(pair_score,    2,            k_pair);

        // A repair that goes a little is a guess: the other ways are tried.
        const int enough = 6;
        if (kind == k_none || best_score < enough)
            return false;

        bool with_end = false;
        if (kind == k_pair)
        {
            // The closer is the element that is told as missing (the `;` after it is no news).
            inserted = pair_closer;
            inserted_title = pair_closer_text;
            expected = _F(_T("\"%1%\""), inserted_title);
            kind = k_insert;
            with_end = true;
        }

        switch (kind)
        {
            case k_insert: {
                // The code ends before many things are closed: the error is told once.
                bool told = at_end && __end_of_file_told;
                __end_of_file_told = __end_of_file_told || at_end;

                // The place of the error is the end of the previous element.
                analyze_element_t place(__compile_context.new_obj<token_t>(
                    inserted.type == analyze_element_type_t::token? inserted.token->value
                                                                   : unknown_token_value,
                    insert_cu
                ));

                        // The end of the code that follows a literal that is not complete is no news.
                if (!told && __reported_token_errors.empty())
                {
                    __log_format_error(compile_log_code_t::expected_element,
                        _F(_desc(compile_log_code_t::expected_element), expected), place, insert_cu);
                }
                        __reader->insert(position, inserted);
                if (with_end)
                    __reader->insert(position + 1, pair_end);
            }   break;

            case k_replace:
                __log_format_error(compile_log_code_t::unexpected_token_expected,
                    _F(_desc(compile_log_code_t::unexpected_token_expected),
                                                        _str(unexpected), expected),
                    *unexpected
                );

                __reader->delete_(position);
                __reader->insert(position, inserted);
                break;

            default: {
                string_t expected_text = __expected_text(keys);

                if (expected_text.empty())
                {
                    __log_format_error(compile_log_code_t::unexpected_token,
                        _F(_desc(compile_log_code_t::unexpected_token), _str(unexpected)),
                        *unexpected);
                }
                else
                {
                    __log_format_error(compile_log_code_t::unexpected_token_expected,
                        _F(_desc(compile_log_code_t::unexpected_token_expected),
                                                    _str(unexpected), expected_text),
                        *unexpected);
                }
                __reader->delete_(position);
            }   break;
        }

        return true;
    }

    // Try add missing elements when parsing error.
    bool __analyzer_t::__try_insert_missing_elements(analyze_element_t * replaced_element)
    {
        lang_service_helper_t h(__lang);

        __state_t state = __keep_state();
        size_t position = __reader->position();

        // Current element that cause the format error.
        analyze_element_t * element = __element;

        const code_unit_t * this_cu = nullptr;

        if (replaced_element != nullptr)  // replace
        {
            this_cu = replaced_element->code_unit();
        }
        else
        {
            // An element that was inserted (a missing expression) has no place in the code.
            const code_unit_t * cu0 = element != nullptr? element->code_unit() : nullptr;
            if (cu0 != nullptr)
                this_cu = __compile_context.new_obj<code_unit_t>(cu0->s + cu0->length, 0, cu0->file);
        }

        // Find the long match distance if insert some element.
        __node_keys_t keys = __context.detect_next_keys();
        __node_key_t  best_key;
        __node_keys_t possible_keys = __try_missing_keys(keys, &best_key);

        detect_missing_element_result result = h.detect_missing_element(
            __ast_context, *__reader, possible_keys, this_cu
        );

        analyze_element_t missing_element = result.missing_element;
        if (missing_element.is_empty())
        {
            if (best_key == __empty_node_key)
                goto __return_false;

            missing_element = __element_from_key(best_key, this_cu);
        }

        if (!missing_element.is_empty())
        {
            string_t title = result.title;
            if (title.empty())
                title = h.get_element_string(missing_element);

            string_t quoted = _F(_T("\"%1%\""), title);
            string_t message = replaced_element?
                _F(_desc(compile_log_code_t::unexpected_token_expected), _str(replaced_element),
                                                                                    quoted)
              : _F(_desc(compile_log_code_t::expected_element), quoted);

            __log_format_error(replaced_element? compile_log_code_t::unexpected_token_expected
                                              : compile_log_code_t::expected_element,
                               message, missing_element, this_cu);

            // A replacement: the element that was read (the reader is after it) is deleted, the missing one takes its place. (The missing
            // elements were found as if the unexpected one was not there, see __try_missing_keys.)
            if (replaced_element != nullptr)
            {
                __reader->delete_(position - 1);
                position--;
            }

            __reader->insert(position, missing_element);
            return true;
        }

    __return_false:
        __restore_state(state);
        return false;
    }

    // Try delete unexpected elements when parsing error.
    bool __analyzer_t::__try_delete_unexpected_elements(int min_steps)
    {
        lang_service_helper_t h(__lang);

        __KeepStateGuard();
        size_t position = __reader->position();

        // Current element that cause the format error.
        analyze_element_t * unexpected_element = __reader->next();

        bool reach_end;
        int step = __detect(__empty_node_key, min_steps, &reach_end);

        if (step >= min_steps || reach_end)
        {
            __log_format_error(compile_log_code_t::unexpected_token,
                _F(_desc(compile_log_code_t::unexpected_token), _str(unexpected_element)),
                *unexpected_element
            );

            __reader->delete_(position);
            return true;
        }

        return false;
    }

    // Try delete unexpected elements and insert missing elements when parsing error.
    bool __analyzer_t::__try_replace_unexpected_elements(int min_steps)
    {
        __state_t state = __keep_state();

        size_t position = __reader->position();

        // Current element that cause the format error.
        analyze_element_t * unexpected_element = __reader->next();

        if (__try_insert_missing_elements(unexpected_element))
            return true;

        __restore_state(state);
        return false;
    }

    // Do analyzer.
    void __analyzer_t::__analyze(size_t break_point)
    {
        while (__reader->position() != break_point
            && (__element = __reader->next())->type != __end)
        {
            // _PP(_str(__element));
            __push_element(__element);
        }

        if (__reader->position() != break_point)
        {
            // It stays true when the code is not complete at its end.
            __end_failing = true;
            __push_end(&__element->tag);
            __end_failing = false;
        }
    }

    // Analyzes all the elements but the end.
    void __analyzer_t::__analyze_until_end()
    {
        while (true)
        {
            size_t position = __reader->position();
            analyze_element_t * element = __reader->next();

            if (element == nullptr || element->type == __end)
            {
                __reader->set_position(position);
                return;
            }

            __element = element;
            __push_element(element);
        }
    }

    // Try specified keys, returns possible keys and the best matched key.
    __node_keys_t __analyzer_t::__try_missing_keys(__node_keys_t & keys,
                                                   __node_key_t * out_best_key)
    {
        __state_t state = __keep_state();

        __node_key_t the_key = __empty_node_key;
        __node_keys_t possible_keys;
        int max_step = -1;

        for (__node_key_t key : keys)
        {
            if (key == __end_node_key)
                continue;

            bool reach_end = false;
            int step = __detect(key, 32, &reach_end);
            if (step > 1 || reach_end)
            {
                possible_keys.push_back(key);
                if (step > max_step)
                {
                    max_step = step;
                    the_key  = key;
                }
            }

            __restore_state(state);
        }

        al::assign(out_best_key, the_key);
        return std::move(possible_keys);
    }

    // Create a new element from specified node key.
    analyze_element_t __analyzer_t::__element_from_key(__node_key_t key, const code_unit_t * cu)
    {
        switch (key.type)
        {
            case analyze_node_type_t::token: {
                token_t * token = __compile_context.new_obj<token_t>(
                    (token_value_t)key.value, cu
                );

                return analyze_element_t(token);
            }   break;

            case analyze_node_type_t::branch:
            case analyze_node_type_t::branch_ref: {
                return analyze_element_t::empty;
            }   break;

            default:
                _PP((analyze_node_type_t)key.type);
                X_UNEXPECTED();
        }
    }

    // Tells the lexical error of a token, once, and does what the token asks: the token is on the code that is left (a lane of a fork that is
    // dropped does not tell and does not do, docs/common-lexer.md L3).
    void __analyzer_t::__log_token_error(analyze_element_t * element)
    {
        token_t * token = element->token;
        if (token == nullptr || token->data == nullptr)
            return;

        if (((token_data_t *)token->data)->effects != 0)
            apply_token_effects(((token_data_t *)token->data)->effects);

        if (__quiet)
            return;

        token_error_t * error = ((token_data_t *)token->data)->error;
        if (error == nullptr || !__reported_token_errors.insert(token).second)
            return;

        typedef compile_log_code_t c_t;
        string_t detail = error->message != nullptr? string_t(error->message) : string_t();

        switch (error->code)
        {
            case token_error_code_t::comment_end_missing:
                __log_format_error(c_t::unterminated_comment, _desc(c_t::unterminated_comment),
                                                                                    *element);
                break;

            case token_error_code_t::string_format_error:
                __log_format_error(c_t::string_literal_error,
                    _F(_desc(c_t::string_literal_error), detail), *element);
                break;

            case token_error_code_t::char_format_error:
                __log_format_error(c_t::char_literal_error,
                    _F(_desc(c_t::char_literal_error), detail), *element);
                break;

            case token_error_code_t::numeric_overflow:
                __log_format_error(c_t::numeric_literal_overflow,
                                    _desc(c_t::numeric_literal_overflow), *element);
                break;

            case token_error_code_t::numeric_format_error:
                __log_format_error(c_t::numeric_literal_error,
                                    _desc(c_t::numeric_literal_error), *element);
                break;

            default:
                // An unknown token is told by the syntax.
                break;
        }
    }

    // Push element.
    __AlwaysInline void __analyzer_t::__push_element(analyze_element_t * element)
    {
        switch (element->type)
        {
            case analyze_element_type_t::token:
                __log_token_error(element);
                __push_token(element->token, &__element->tag);
                break;

            case analyze_element_type_t::ast_node:
                __push_ast_node(element->ast_node, &__element->tag);
                break;

            case analyze_element_type_t::fork:
                __push_fork(element);

                // The element is the last token of the lanes now (the position of what is told about it).
                element = __element;
                break;

            default:
                throw _E(analyze_tree_error_t::unknown_element_type,
                    sprintf(_T("unknown element type: %1%"), element->type)
                );
        }

        // The grammar has two ways to match the elements that nothing tells apart: the one
        // that is taken is not chosen by the program. It is an error of the grammar, it is
        // reported when the program is compiled.
        if (!__context.ambiguity.empty())
        {
            __log_format_error(compile_log_code_t::ambiguous_syntax,
                _F(_desc(compile_log_code_t::ambiguous_syntax), __context.ambiguity), *element,
                nullptr);
            __context.ambiguity.clear();
        }

        __report_reading_ties();
    }

    // Tells the code that two languages of the file read: the rules of the language that is first in the file are the ones that are taken (rule 4 of the
    // merged patterns: the order of `using language`). It is a warning, not an error.
    void __analyzer_t::__report_language_ties()
    {
        if (__context.language_ties.empty())
            return;

        std::vector<analyze_context_t::language_tie_t> ties;
        ties.swap(__context.language_ties);

        if (__quiet)
            return;

        const std::vector<string_t> & names = __tree->language_names;
        auto name_of = [&](int rank) {
            // The rules before the first %language are those of C# and the common patterns.
            return rank <= 0 || (size_t)rank >= names.size()? string_t(_T("cs")) : names[(size_t)rank];
        };

        for (const analyze_context_t::language_tie_t & tie : ties)
        {
            // The grammar of a language that reads whole files (cs, vb) is the base of the others: a language that is before it in the file and wins over it
            // (the pointers of c, the words of lm, `dynamic`) is what the author wrote, it is not told.
            if (tie.dropped > 0 && (size_t)tie.dropped < names.size())
            {
                global_context_t & global = __ast_context.compile_context.global_context;
                auto * dropped = dynamic_cast<lang_base_t *>(global.lang_of(global.lang_id_of(names[(size_t)tie.dropped])));
                if (dropped != nullptr && dropped->get_base_service() != nullptr && dropped->get_base_service()->is_main_language())
                    continue;
            }

            if (!__told_language_ties.insert(std::make_tuple((size_t)tie.begin_tag->index, tie.taken, tie.dropped)).second)
                continue;

            analyze_element_t * begin = __reader->element_at((size_t)tie.begin_tag->index);
            if (begin == nullptr)
                continue;

            xlogger_t logger(__ast_context.logger);

            logger.log_warning(*begin, compile_log_code_t::ambiguous_language,
                _F(_desc(compile_log_code_t::ambiguous_language), name_of(tie.taken), name_of(tie.dropped)));
            output_code_description(__ast_context.logger, *begin, begin->code_unit());
        }
    }

    // Tells the readings that the order decided: the grammar accepts the code in more ways (the tokens of the languages that read the characters
    // differently), the reading of the language that comes first is the code. It is a warning, not an error.
    void __analyzer_t::__report_reading_ties()
    {
        __report_language_ties();

        if (__context.reading_ties.empty())
            return;

        std::vector<analyze_context_t::reading_tie_t> ties;
        ties.swap(__context.reading_ties);

        if (__quiet)
            return;

        // What a lane reads: its tokens.
        auto lane_text = [this](analyze_fork_t * fork, size_t lane) {
            string_t text;
            for (size_t index = fork->lanes[lane].begin; index < fork->lanes[lane].end; index++)
            {
                analyze_element_t * lane_element = __reader->element_at(index);
                token_t * token = lane_element->type == analyze_element_type_t::token? lane_element->token : nullptr;
                if (token == nullptr || __context.is_invisible_token(token->value))
                    continue;

                text += (text.empty()? _T("\"") : _T(" \"")) + (string_t)*token + _T("\"");
            }

            return text.empty()? string_t(_T("a comment")) : _T("the tokens ") + text;
        };

        for (const analyze_context_t::reading_tie_t & tie : ties)
        {
            if (!__told_ties.insert(tie.fork).second || tie.fork->token == nullptr)
                continue;

            // Blanks only (the end of a line that a language reads as a token, and another one skips): the code is the same with either, nothing is told.
            {
                string_t blanks = (string_t)*tie.fork->token;
                if (std::all_of(blanks.begin(), blanks.end(), [](char_t c) { return al::is_whitespace(c); }))
                    continue;
            }

            string_t detail = _F(_T("\"%1%\" is read as %2%, it can be read as %3% too"),
                (string_t)*tie.fork->token, lane_text(tie.fork, tie.taken), lane_text(tie.fork, tie.dropped));

            analyze_element_t element(tie.fork->token);
            xlogger_t logger(__ast_context.logger);

            logger.log_warning(element, compile_log_code_t::ambiguous_reading,
                _F(_desc(compile_log_code_t::ambiguous_reading), detail));
            output_code_description(__ast_context.logger, element, element.code_unit());
        }
    }

    // Detect a long match distance when format error, 
    int __analyzer_t::__detect(__node_key_t key, int max_steps, bool * out_reach_end)
    {
        int steps = 0;

        try
        {
            if (key != __empty_node_key)
            {
                __push(key, nullptr);
                steps++;
            }

            analyze_element_t * element = nullptr;
            for (; steps <= max_steps && (element = __reader->next())->type != __end; steps++)
            {
                __push_element(element);
            }

            // The end of the code is reached when the code is complete there.
            bool reach_end = element != nullptr && element->type == __end;
            if (reach_end && __element != nullptr)
                __push_end(&__element->tag);

            if (out_reach_end != nullptr)
                *out_reach_end = reach_end;
        }
        catch (const logic_error_t<__e_t> & e)
        {
            if (e.code != __e_t::format_error)
                throw e;

            if (out_reach_end != nullptr)
                *out_reach_end = false;
        }

        return steps;
    }

    // Pushes token.
    void __analyzer_t::__push_token(token_t * token, __tag_t * tag)
    {
        if (token->value != unknown_token_value)    // single token
        {
            __push(__node_key_t(__node_type_t::token, token->value), tag);
        }
        else        // multi-tokens
        {
            _A(token->data != nullptr);

            const token_value_t * possible_values = ((token_data_t *)token->data)->possible_values;
            _A(possible_values != nullptr);

            size_t count = __possible_value_count(possible_values);
            _A(count >= 1);

            __node_key_t possible_keys[count + 1];
            std::transform(possible_values, possible_values + count, possible_keys, to_token_key);
            possible_keys[count] = __empty_node_key;

            __push(possible_keys, tag, &token->value);
        }
    }

    // Returns possible value count.
    size_t __analyzer_t::__possible_value_count(const token_value_t * possible_values)
    {
        const token_value_t * value = possible_values;
        while (*value != unknown_token_value)
        {
            value++;
        }

        return value - possible_values;
    }

    // Pushes a fork element: the tokens of every lane, from the same leaves.
    void __analyzer_t::__push_fork(analyze_element_t * element)
    {
        analyze_fork_t * fork = element->fork;
        analyze_context_t::fork_run_t run;

        __context.fork_begin(run, fork);

        for (size_t lane = 0; lane < fork->lanes.size(); lane++)
        {
            __context.fork_lane_begin(run, lane);
            bool alive = true;

            try
            {
                for (size_t index = fork->lanes[lane].begin; index < fork->lanes[lane].end; index++)
                {
                    // The errors of the tokens are told when the lane is the one of the code.
                    __element = __reader->element_at(index);
                    __push_token(__element->token, &__element->tag);
                }
            }
            catch (const logic_error_t<__e_t> & e)
            {
                if (e.code != __e_t::format_error)
                {
                    __context.fork_end(run);
                    throw e;
                }

                alive = false;
            }

            __context.fork_lane_end(run, alive);
        }

        if (!__context.fork_end(run))
        {
            __failed_fork = fork;
            throw _EF(__e_t::format_error, _T("format error"));
        }

        // The tokens that follow are at the end of the lanes.
        __reader->set_position(fork->end);
        __element = __reader->element_at(fork->end - 1);
    }

    // The tokens of the lane that the code is read with tell their errors.
    void __analyzer_t::__on_fork_chosen(analyze_fork_t * fork, size_t lane)
    {
        for (size_t index = fork->lanes[lane].begin; index < fork->lanes[lane].end; index++)
            __log_token_error(__reader->element_at(index));
    }

    // Pushes an ast node.
    void __analyzer_t::__push_ast_node(ast_node_t * node, __tag_t * tag)
    {
        __push(__node_key_t(__node_type_t::branch_ref, node->value()), tag);
    }

    // Pushes with key and tag.
    __AlwaysInline void __analyzer_t::__push(__node_key_t key, __tag_t * tag)
    {
        __node_key_t keys[] = { key, __empty_node_key };
        __push(keys, tag);
    }

    // Pushes with keys and tag.
    __AlwaysInline void __analyzer_t::__push(const __node_key_t * keys, __tag_t * tag,
                                                __node_value_t * out_value)
    {
        __context.go(keys, tag, out_value);
    }

    // Pushes end.
    __AlwaysInline void __analyzer_t::__push_end(__tag_t * tag)
    {
        __push(__end_node_key, tag);
        __report_reading_ties();
        __report_token_notes();
    }

    lang_id_t main_lang_id_of_file(global_context_t & context, const code_file_t * file);   // compile.cpp

    // The tokens that have the values of more languages (the same characters read by each of them): the language of the value that was taken is asked what it has to
    // say about the other values (a warning at the token). It is the language that knows where its reading is not the one that the others expect.
    void __analyzer_t::__report_token_notes()
    {
        if (__quiet || __tree->language_names.size() <= 1)
            return;

        global_context_t & global = __ast_context.compile_context.global_context;

        for (size_t index = 0; index < __reader->size(); index++)
        {
            analyze_element_t * element = __reader->element_at(index);
            if (element == nullptr || element->type != analyze_element_type_t::token || element->token == nullptr)
                continue;

            token_t * token = element->token;
            if (token->value == unknown_token_value || token->data == nullptr || token->data->possible_values == nullptr
                    || __told_token_notes.count(token) > 0)
                continue;

            // (The values below the first range are the ones of cs: it says nothing about the others.)
            lang_id_t owner = lang_token_range_t::owner_of((element_value_t)token->value);
            if (owner == 0 || owner == unknown_lang_id)
                continue;

            // The language of the file (the one of the extension of the file) is the one that the author wrote it in: its reading of its own tokens is the
            // expected one, the others are told about.
            const code_unit_t * unit = element->code_unit();
            if (unit != nullptr && main_lang_id_of_file(global, unit->file) == owner)
                continue;

            auto * lang = dynamic_cast<lang_base_t *>(global.lang_of(owner));
            if (lang == nullptr || lang->get_base_service() == nullptr)
                continue;

            for (const token_value_t * v = token->data->possible_values; *v != unknown_token_value; v++)
            {
                if (*v == token->value || lang_token_range_t::owner_of((element_value_t)*v) == lang_token_range_t::owner_of((element_value_t)token->value))
                    continue;

                string_t note = lang->get_base_service()->get_ambiguous_token_note(token->value, *v);
                if (note.empty())
                    continue;

                __told_token_notes.insert(token);

                xlogger_t logger(__ast_context.logger);
                logger.log_warning(*element, compile_log_code_t::ambiguous_reading, _F(_desc(compile_log_code_t::ambiguous_reading), note));
                output_code_description(__ast_context.logger, *element, element->code_unit());
                break;
            }
        }
    }

    // Process format error.
    void __analyzer_t::__process_format_error(const logic_error_t<__e_t> & e)
    {
        /*
        typedef analyze_element_type_t __element_type_t;

        _A(__element != nullptr);

        switch (__element->type)
        {
            case __element_type_t::token: {

                token_t * token = __element->token;
                _A(token != nullptr);

                code_unit_t * cu = (code_unit_t *)*token;
                if (cu != nullptr)
                    throw _E(__e_t::format_error, __format_error_line(cu, e.get_message()));

            }   break;

            case __element_type_t::ast_node:
                break;

            default:
                X_UNEXPECTED();
        }

        throw e;
        */
    }

    // Save current state.
    __analyzer_t::__state_t __analyzer_t::__keep_state()
    {
        return __state_t {
            __reader->position(),
            __context.keep_state()
        };
    }

    // Set current state.
    void __analyzer_t::__restore_state(const __state_t & state)
    {
        __reader->set_position(state.position);
        __context.restore(state.analyze_state);
    }

    // Log format error.
    void __analyzer_t::__log_format_error(compile_log_code_t code, const string_t & error,
                                          analyze_element_t & element, const code_unit_t * cu)
    {
        xlogger_t logger(__ast_context.logger);

        if (cu == nullptr)
            cu = element.code_unit();

        // A file that says its languages has the grammar of a language of whole files (cs, vb) only when it says it: a mistake of syntax in a file that has none
        // is told with it.
        string_t message = error;
        {
            global_context_t & global_context = __ast_context.compile_context.global_context;
            const std::vector<lang_id_t> * members = global_context.merged_members_of(__ast_context.lang->get_id());
            bool has_whole_files = false;
            for (lang_id_t id : members != nullptr? *members : std::vector<lang_id_t>())
            {
                auto * member = dynamic_cast<lang_base_t *>(global_context.lang_of(id));
                if (member != nullptr && member->get_base_service() != nullptr && member->get_base_service()->is_main_language())
                    has_whole_files = true;
            }

            if (members != nullptr && !has_whole_files)
                message += _T(" (the languages of the file have no grammar of cs: `using language csharp;` adds it)");
        }

        // The same error at the same place is told once.
        if (!__reported_format_errors.insert(std::make_tuple((int)code, (const void *)(cu != nullptr? cu->s : nullptr), message)).second)
            return;

        // (They are told when the analysis ends, __flush_format_errors.)
        __pending_error_t pending;
        pending.code = code;
        pending.message = message;
        pending.element = __ast_context.compile_context.new_obj<analyze_element_t>(element);
        pending.cu = cu;
        __pending_errors.push_back(pending);
    }

    // Tells the errors that wait: the repairs of a line can tell many errors (each of them follows from the first), the first is told and how many more there are.
    void __analyzer_t::__flush_format_errors()
    {
        if (__pending_errors.empty())
            return;

        std::vector<__pending_error_t> pending;
        pending.swap(__pending_errors);

        std::map<std::pair<string_t, size_t>, size_t> first, more;
        std::vector<bool> skipped(pending.size(), false);

        for (size_t i = 0; i < pending.size(); i++)
        {
            string_t file;
            size_t line = 0;
            const code_unit_t * cu = pending[i].cu != nullptr? pending[i].cu : pending[i].element->code_unit();
            if (cu == nullptr || !compile_place_of(cu, file, line))
                continue;

            auto key = std::make_pair(file, line);
            if (first.find(key) == first.end())
            {
                first[key] = i;
            }
            else
            {
                more[key]++;
                skipped[i] = true;
            }
        }

        xlogger_t logger(__ast_context.logger);
        for (size_t i = 0; i < pending.size(); i++)
        {
            if (skipped[i])
                continue;

            string_t message = pending[i].message;
            string_t file;
            size_t line = 0;
            const code_unit_t * cu = pending[i].cu != nullptr? pending[i].cu : pending[i].element->code_unit();
            if (cu != nullptr && compile_place_of(cu, file, line))
            {
                auto it = more.find(std::make_pair(file, line));
                if (it != more.end())
                    message += _T(" (and ") + std::to_wstring(it->second) + _T(" more on this line)");
            }

            logger.log_error(*pending[i].element, pending[i].code, message);
            output_code_description(__ast_context.logger, *pending[i].element, cu);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // analyzer_t

    // Do analyze
    analyzer_result_t analyzer_t::analyze(ast_context_t & ast_context,
                                        analyzer_element_reader_t * reader)
    {
        _A(reader != nullptr);
        return __analyzer_t(ast_context, __lang, __tree, reader).analyze();
    }

    ////////// ////////// ////////// ////////// //////////

    // Analyze tree builder provider.
    class __analyze_tree_builder_provider_t : public analyze_tree_builder_provider_t
    {
    public:

        // Constructors.
        __analyze_tree_builder_provider_t(global_context_t & context,
            lang_statement_analyze_service_t * service)
            : __context(context), __service(service)
        {
            _A(service != nullptr);
        }

        // Returns node value.
        virtual __node_value_t get_node_value(const string_t & name,
                                                    __node_type_t node_type) override
        {
            // The token that ends the code of an embedded language is not one of a language.
            if (node_type == __node_type_t::token && name == _T("code_end"))
                return (__node_value_t)code_end_token_value;

            // The one that starts the code of a flag: the language that names it has a grammar for it.
            if (node_type == __node_type_t::token && name == _T("flag_start"))
            {
                flag_start_used = true;
                return (__node_value_t)flag_start_token_value;
            }

            return __service->get_node_value(__context, name, node_type);
        }

        // Whether the grammar has named flag_start.
        bool flag_start_used = false;

    private:
        global_context_t & __context;
        lang_statement_analyze_service_t * __service;
    };

    // Returns the count of the elements at the start of the code that are a complete code.
    size_t analyzer_t::find_prefix_end(ast_context_t & ast_context,
                                        analyzer_element_reader_t * reader)
    {
        _A(reader != nullptr);
        return __analyzer_t(ast_context, __lang, __tree, reader).find_prefix_end();
    }

    ////////// ////////// ////////// ////////// //////////

    // Makes the tree of the pattern.
    void analyzer_t::build(global_context_t & global_context, const string_t & pattern)
    {
        lang_service_helper_t h(__lang);

        typedef __analyze_tree_builder_provider_t provider_t;
        provider_t * provider = memory_t::new_obj<provider_t>(&__heap, global_context,
            h.require_service<lang_statement_analyze_service_t>()
        );

        __tree = parse_analyze_tree(pattern.c_str(), &__heap, provider);
        __flag_start = provider->flag_start_used;
    }

    // Frees the analyzers.
    analyzer_pool_t::~analyzer_pool_t()
    {
        for (analyzer_t * analyzer : __all)
            delete analyzer;
    }

    // Takes an analyzer of a language.
    analyzer_t * analyzer_pool_t::acquire(global_context_t & global_context, lang_id_t lang_id)
    {
        const string_t * pattern;

        {
            std::lock_guard<std::mutex> lock(__mutex);

            std::vector<analyzer_t *> & idle = __idle[lang_id];
            if (!idle.empty())
            {
                analyzer_t * analyzer = idle.back();
                idle.pop_back();

                return analyzer;
            }

            // The pattern is made once for the language (the services are not asked by threads at the same time).
            auto it = __patterns.find(lang_id);
            if (it == __patterns.end())
            {
                lang_service_helper_t h(global_context.lang_of(lang_id));
                it = __patterns.emplace(lang_id, h.get_analyze_pattern(global_context)).first;
            }

            pattern = &it->second;
        }

        // A new one: its tree is made out of the lock, by the thread that needs it.
        lang_t * lang = global_context.lang_of(lang_id);
        std::unique_ptr<analyzer_t> analyzer(new analyzer_t(lang));

        // A pattern that cannot be built is the error of the language that has it: it is told with its name. (It is not a format error: the analyzer takes those
        // as "the code does not fit", and the code that has the block looked wrong.)
        try
        {
            analyzer->build(global_context, *pattern);
        }
        catch (const logic_error_base_t & e)
        {
            const lang_info_t * info = lang->get_info();
            throw _E(compile_error_code_t::unknown_lang, sprintf(_T("language \"%1%\": the pattern is wrong: %2%"),
                        info->simple_name.empty()? info->name : info->simple_name, e.get_message()));
        }

        std::lock_guard<std::mutex> lock(__mutex);
        __all.push_back(analyzer.get());

        return analyzer.release();
    }

    // Gives an analyzer back.
    void analyzer_pool_t::release(lang_id_t lang_id, analyzer_t * analyzer)
    {
        std::lock_guard<std::mutex> lock(__mutex);
        __idle[lang_id].push_back(analyzer);
    }

    ////////// ////////// ////////// ////////// //////////

    // Analyzes ast node.
    ast_node_t * __analyze_ast(__token_reader_context_t & context, code_section_t ** & p_section,
                                                std::vector<analyze_entry_record_t> * entries)
    {
        // Analyze
        analyzer_element_reader_t reader(context, p_section);

        compile_context_t & compile_context = context.compile_context;
        global_context_t & global_context = compile_context.global_context;

        lang_t * lang = global_context.lang_of((*p_section)->lang);
        ast_context_t & ast_context = *compile_context.new_obj<ast_context_t>(
                                                        compile_context, lang);
        ast_context.entries = entries;

        analyzer_lease_t lease(global_context, (*p_section)->lang);
        analyzer_result_t result = lease->analyze(ast_context, &reader);

        // Match
        ast_factory_t factory(ast_context, reader);
        factory.match(result.matched_items);

        return factory.get_result();
    }

    // Analyzes ast node.
    ast_node_t * __analyze_ast(compile_context_t & context, code_section_t ** p_section,
                                                std::vector<analyze_entry_record_t> * entries = nullptr)
    {
        __token_reader_context_t reader_context(context);
        return __analyze_ast(reader_context, p_section, entries);
    }

    // Logs the errors of the translation of the code of a file, at their places in the code (the line and the column from 1).
    static void __log_file_errors(compile_context_t & context, code_t * code, const lang_translate_error_t & error)
    {
        const char_t * start = code->code.c_str();
        size_t length = code->code.length();

        size_t offset = 0;
        if (error.line > 0)
        {
            int line = 1;
            while (offset < length && line < error.line)
            {
                if (start[offset++] == _T('\n'))
                    line++;
            }

            offset = std::min(length > 0? length - 1 : 0, offset + (size_t)std::max(error.column - 1, 0));
        }

        __log_embedded_error(context, code->lang, compile_log_code_t::dialect_error, error.message,
                                                    start + offset, length > 0? 1 : 0, code->file);

        for (const lang_translate_error_t & other : error.others)
            __log_file_errors(context, code, other);
    }

    // A language that translates the code of a whole file (a .dialect file) has the translation as the code of the file: the C# text
    // is analyzed as the code of cs, and its ast node is the one of the file. The errors that the translation finds are told at their
    // places of the file; the code that is made then is a class that has nothing, so the build goes on with the errors that are told.
    static ast_node_t * __translate_file(compile_context_t & context, code_t * code, ast_node_t * root,
                                                                            size_t errors_before)
    {
        global_context_t & global_context = context.global_context;

        lang_t * lang = global_context.lang_of(code->lang);
        auto * service = lang == nullptr? nullptr
                        : (lang_translate_service_t *)lang->get_service(lang_service_type_t::translate);

        // The errors of the syntax are told: there is no tree to translate.
        if (service == nullptr || root == nullptr || context.error_count() != errors_before)
            return root;

        const char_t * start = code->code.c_str();
        code_unit_t block(start, (int32_t)code->code.length(), code->file);

        string_t text;
        lang_translate_error_t error;

        bool translated = true;

        lang_translate_info_t info;
        info.form = 2;

        if (!service->translate(root, block, info, text, error))
        {
            translated = false;
            __log_file_errors(context, code, error);

            static int placeholders = 0;
            text = _F(_T("class __TranslationError%1% { }"), ++placeholders);
        }

        lang_id_t cs_id = global_context.lang_id_of(_T("cs"));
        code_t * generated = memory_t::new_obj<code_t>(global_context.get_memory(),
                                                global_context, std::move(text), cs_id, code->file);

        // The C# text has the lines of the file (the actions are at their lines): it is the source of the file from now on, so the errors of C# are told with
        // their lines, and with the C# text that has them.
        if (translated)
        {
            auto * file = const_cast<file_t *>(dynamic_cast<const file_t *>(code->file));
            if (file != nullptr)
                file->code = generated;
        }

        return analyze_ast(context, generated);
    }

    // The members of a file that translate their code (languages of April): they are translated, and the file is read again without them.
    // Returns the language of the second reading (the members that do not translate), unknown_lang_id when there is no member that translates.
    static lang_id_t __language_of_second_reading(global_context_t & global_context, lang_id_t lang_id)
    {
        const std::vector<lang_id_t> * members = global_context.merged_members_of(lang_id);
        if (members == nullptr)
            return unknown_lang_id;

        std::vector<lang_id_t> kept;
        bool translating = false;

        for (lang_id_t member : *members)
        {
            lang_t * lang = global_context.lang_of(member);
            if (lang != nullptr && lang->get_service(lang_service_type_t::translate) != nullptr)
                translating = true;
            else
                kept.push_back(member);
        }

        if (!translating)
            return unknown_lang_id;

        // The text that they made is cs: the second reading has the grammar of cs (it is first when the file did not say it).
        lang_id_t cs_id = global_context.lang_id_of(_T("cs"));
        if (std::find(kept.begin(), kept.end(), cs_id) == kept.end())
            kept.insert(kept.begin(), cs_id);

        return global_context.merged_lang_id_of(kept);
    }

    // The place (the offset) of a line and a column of a block, from 1.
    static size_t __offset_in_block(const char_t * start, size_t length, int line, int column)
    {
        size_t offset = 0;
        if (line > 0)
        {
            int current = 1;
            while (offset < length && current < line)
            {
                if (start[offset++] == _T('\n'))
                    current++;
            }

            offset = std::min(length, offset + (size_t)std::max(column - 1, 0));
        }

        return offset;
    }

    // The parts of the text that a language made for its code: the text before a mark is told at the code (or at the place of the mark before it), the
    // text after a mark /*@line:column*/ at the place that the mark says (the line and the column are in the code, from 1). `generated_offset` is where the
    // text is put in the made text, `original_offset` and `original_length` the code that it is made for.
    static void __add_made_spans(std::vector<code_origin_span_t> & spans, size_t generated_offset, const string_t & made,
                                    size_t original_offset, size_t original_length, const char_t * code_start)
    {
        size_t part_start = 0, part_original = original_offset, part_length = original_length;
        bool part_marked = false;

        auto close = [&](size_t end) {
            if (end > part_start)
                spans.push_back({ generated_offset + part_start, end - part_start, part_original, part_length, false, part_marked });
        };

        // (size_t is 32 bits here: the position is a size_type, or npos is never reached.)
        for (string_t::size_type p = made.find(_T("/*@")); p != string_t::npos; p = made.find(_T("/*@"), p + 3))
        {
            // /*@line:column*/
            size_t q = p + 3;
            int numbers[2] = { 0, 0 };

            for (int k = 0; k < 2; k++)
            {
                size_t digits_start = q;
                while (q < made.length() && made[q] >= _T('0') && made[q] <= _T('9') && q - digits_start < 9)
                    numbers[k] = numbers[k] * 10 + (made[q++] - _T('0'));

                if (q == digits_start || q >= made.length() || made[q] != (k == 0? _T(':') : _T('*')))
                {
                    numbers[0] = 0;
                    break;
                }

                if (k == 0)
                    q++;
            }

            if (numbers[0] <= 0 || q + 1 >= made.length() || made[q + 1] != _T('/'))
                continue;

            size_t mark_end = q + 2;
            close(mark_end);

            size_t offset = __offset_in_block(code_start, original_length, numbers[0], numbers[1]);
            part_start = mark_end;
            part_original = original_offset + offset;
            part_length = original_length - offset;
            part_marked = true;
        }

        close(made.length());
    }

    // The place of a code unit of the file in the text that the user wrote.
    code_unit_t code_origin_t::resolve(const code_unit_t & cu) const
    {
        const char_t * original_base = original.c_str();
        const char_t * made_base = generated->source_code();
        size_t made_length = generated->code.length();

        // A place of the text that the user wrote (told before the text was made): it is its own.
        if (cu.s >= original_base && cu.s <= original_base + original.length())
            return code_unit_t(cu.s, cu.length, this);

        if (cu.s == nullptr || cu.s < made_base || cu.s > made_base + made_length || spans.empty())
            return cu;

        auto span_of = [&](size_t offset) -> const code_origin_span_t & {
            auto it = std::upper_bound(spans.begin(), spans.end(), offset,
                                        [](size_t value, const code_origin_span_t & span) { return value < span.generated; });
            return it == spans.begin()? spans.front() : *(it - 1);
        };

        size_t start = cu.s - made_base;
        size_t length = cu.length > 0? (size_t)cu.length : 0;
        const code_origin_span_t & first = span_of(start);

        size_t original_start = first.copied? first.original + (start - first.generated) : first.original;
        size_t original_length;

        if (length == 0)
        {
            original_length = 0;
        }
        else
        {
            const code_origin_span_t & last = span_of(start + length - 1);

            if (&last == &first)
                original_length = first.copied? length : first.marked? std::max<size_t>(1, std::min(length, first.original_length))
                                                                        : first.original_length;
            else
            {
                size_t last_offset = start + length - 1;
                size_t original_end = last.copied? last.original + (last_offset - last.generated) + 1
                                    : last.marked? last.original + 1 : last.original + last.original_length;

                original_length = original_end > original_start? original_end - original_start : 1;
            }
        }

        size_t original_size = (size_t)original.length();
        original_start = std::min(original_start, original_size);
        original_length = std::min(original_length, original_size - original_start);

        return code_unit_t(original_base + original_start, (int32_t)original_length, this);
    }

    // The place of a code unit of the file as the user wrote it.
    code_unit_t file_t::resolve(const code_unit_t & cu) const
    {
        return origin != nullptr? origin->resolve(cu) : cu;
    }

    // Whether the kind of an entry is an operator (the entry is the expression that has it and its operands).
    static bool __is_operator_kind(const string_t & kind)
    {
        return kind == _T("binary_operator") || kind == _T("prefix_operator") || kind == _T("postfix_operator");
    }

    // The code of the languages of a file is translated, and put in the code of the file: the file is read again, with cs and the members that are
    // built in (docs/merged-languages-phase5.md 4.4, 4.5).
    static ast_node_t * __translate_entries(compile_context_t & context, code_t * code, std::vector<analyze_entry_record_t> & records,
                                                                                            lang_id_t second_lang)
    {
        global_context_t & global_context = context.global_context;
        const char_t * source = code->code.c_str();

        std::sort(records.begin(), records.end(), [](const analyze_entry_record_t & a, const analyze_entry_record_t & b) {
            return a.s != b.s? a.s < b.s : a.length > b.length;
        });

        string_t generated_text;
        const char_t * done = source;

        // Where the parts of the made text are in the text of the user (code_origin_t).
        std::vector<code_origin_span_t> spans;

        auto add_copy = [&](const char_t * from, size_t length) {
            if (length == 0)
                return;

            spans.push_back({ (size_t)generated_text.length(), length, (size_t)(from - source), length, true, false });
            generated_text.append(from, length);
        };

        // The code that is inside the code of an operator (its operands are code of cs, and can have the code of the languages) is not translated yet: the
        // text that is made has it, and it is read again with the languages (a round more).
        bool another_round = false;
        const analyze_entry_record_t * outer = nullptr;

        for (const analyze_entry_record_t & record : records)
        {
            // The code that is inside the code of another is the code of the language that has the other.
            if (record.s < done)
            {
                if (outer != nullptr && __is_operator_kind(outer->kind) && (record.s != outer->s || record.length != outer->length))
                    another_round = true;

                continue;
            }

            outer = &record;
            add_copy(done, record.s - done);
            done = record.s + record.length;

            lang_t * lang = global_context.lang_of(record.lang);
            auto * service = (lang_translate_service_t *)lang->get_service(lang_service_type_t::translate);

            code_unit_t block(record.s, (int32_t)record.length, code->file);
            string_t text;
            lang_translate_error_t error;

            lang_translate_info_t info;
            info.form = 2;
            info.name = global_context.lang_factory->get_lang_name(record.lang);

            if (!service->translate(record.node, block, info, text, error))
            {
                size_t offset = __offset_in_block(record.s, record.length, error.line, error.column);
                size_t error_length = error.line > 0? std::min<size_t>(1, record.length - offset) : record.length;

                __log_embedded_error(context, record.lang, compile_log_code_t::embedded_translate_error, error.message,
                                                                            record.s + offset, error_length, code->file);
                text = _T("0");
            }

            for (const lang_translate_error_t & other : error.others)
            {
                size_t offset = __offset_in_block(record.s, record.length, other.line, other.column);
                size_t item_length = other.line > 0? std::min<size_t>(1, record.length - offset) : record.length;

                compile_log_code_t log_code = other.level == 1? compile_log_code_t::embedded_translate_warning
                                            : other.level == 2? compile_log_code_t::embedded_translate_info
                                            : compile_log_code_t::embedded_translate_error;

                __log_embedded_error(context, record.lang, log_code, other.message, record.s + offset, item_length, code->file);
            }

            // An expression is an operand of the code that has it: it is in brackets.
            bool is_expression = record.kind == _T("primary") || record.kind == _T("operand") || __is_operator_kind(record.kind);
            string_t made = is_expression? _T("(") + text + _T(")") : text;

            __add_made_spans(spans, generated_text.length(), made, record.s - source, record.length, record.s);
            generated_text += made;
        }

        add_copy(done, source + code->code.length() - done);

        // A round more reads the made text with the languages (the guard is a language that makes its own operator again).
        static thread_local int rounds = 0;
        another_round = another_round && rounds < 32;

        code_t * generated = memory_t::new_obj<code_t>(global_context.get_memory(), global_context, std::move(generated_text),
                                                                                    another_round? code->lang : second_lang, code->file);

        // It is the source of the file from now on (as the translation of a dialect is). The errors of the code that follows a translation, and of the
        // translation, are told at the places of the text that the user wrote.
        auto * file = const_cast<file_t *>(dynamic_cast<const file_t *>(code->file));
        if (file != nullptr)
        {
            file->code = generated;

            if (file->origin == nullptr)
            {
                file->origin = memory_t::new_obj<code_origin_t>(global_context.get_memory(), file, code->code, generated);
                file->origin->spans = std::move(spans);
            }
        }

        if (!another_round)
            return analyze_ast(context, generated);

        rounds++;
        ast_node_t * result = analyze_ast(context, generated);
        rounds--;

        return result;
    }

    // Analyzes ast node.
    ast_node_t * analyze_ast(compile_context_t & context, code_t * code)
    {
        _A(code != nullptr);

        auto sections = code->sections();
        size_t section_count = sections.size();

        // The errors of the embedded codes that were found when the code was cut.
        for (const code_section_error_t & error : code->section_errors())
        {
            __log_embedded_error(context, code->lang, (compile_log_code_t)error.code,
                error.argument, error.s, error.length, code->file);
        }

        code_section_t * section_array[section_count + 1];
        std::copy(sections.begin(), sections.end(), section_array);
        section_array[section_count] = nullptr;

        size_t errors_before = context.error_count();

        // A file that has languages of April: its code is kept (the entries), and translated when the file has no mistake of syntax.
        lang_id_t second_lang = __language_of_second_reading(context.global_context, code->lang);
        std::vector<analyze_entry_record_t> entries;

        ast_node_t * root = __analyze_ast(context, (code_section_t **)section_array, second_lang != unknown_lang_id? &entries : nullptr);

        if (second_lang != unknown_lang_id)
        {
            if (!entries.empty() && context.error_count() == errors_before)
                return __translate_entries(context, code, entries, second_lang);

            return root;
        }

        return __translate_file(context, code, root, errors_before);
    }

    ////////// ////////// ////////// ////////// //////////

    // Ast build error codes.
    X_ENUM_INFO(ast_build_error_code_t)

        // Build failed.
        X_C(build_failed)

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile

