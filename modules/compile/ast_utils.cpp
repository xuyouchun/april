
#include <compile.h>

namespace X_ROOT_NS::modules::compile {
    // The members that `with` sets may have an init accessor (utils.h).
    void mark_with_init_target(const expression_t * destination);
}

namespace X_ROOT_NS::modules::compile {

    typedef common_log_code_t __c_t;

    // Ascertains type.
    type_t * __ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx, name_t name,
                                                generic_args_t * args = nullptr);

    // Ascertains type.
    type_t * __ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                general_type_name_t * type_name);

    ////////// ////////// ////////// ////////// //////////

    // Converts to name.
    static name_t __to_name(const string_t & s)
    {
        return name_t(__SPool.to_sid(s));
    }

    // Returns vtype of expression.
    static vtype_t __vtype_of(expression_t * exp)
    {
        _A(exp != nullptr);

        type_t * type = exp->get_type();
        if (type != nullptr)
            return type->this_vtype();

        return exp->get_vtype();
    }

    // Converts multi-name to sid.
    sid_t mname_to_sid(const mname_t * mname)
    {
        if (mname == nullptr)
            return sid_t::null;

        return mname->sid;
    }

    // Converts namespace to multi-name.
    const mname_t * ns_to_full_name(namespace_t * ns)
    {
        return ns? ns->full_name : nullptr;
    }

    // Returns expression type.
    type_t * get_expression_type(ast_context_t & cctx, expression_t * expression)
    {
        return get_expression_type(expression);
    }

    // Pick type from current context, includes.
    // int a = [exp];       => exp type is int
    // func([exp]);         => exp type is argument type
    type_t * pick_type_from_current_context(expression_t * exp)
    {
        _A(exp != nullptr);

        expression_t * parent_exp = exp->parent;

        if (parent_exp == nullptr)
            return nullptr;

        expression_family_t family = parent_exp->this_family();

        // An item of a tuple: the tuple tells the type of it.
        if (family == expression_family_t::tuple)
            return nullptr;

        // An item of the initializer of an array (new Tuple<Int32, String>[] { (1, "2") }): the type of the elements.
        if (family == expression_family_t::new_array)
            return ((new_array_expression_t *)parent_exp)->get_element_type();

        // An argument of a call or of a new expression (Take(Method), new Thread(Method)): the type that it is converted to
        // is that of the parameter, which the overload tells later, not the one of what the call is assigned to.
        if (family == expression_family_t::function || family == expression_family_t::new_)
        {
            arguments_t * arguments = ((__arguments_expression_base_t *)parent_exp)->arguments();

            if (arguments != nullptr)
            {
                for (argument_t * argument : *arguments)
                {
                    if (argument->expression == exp)
                        return nullptr;
                }
            }
        }

        if (family == expression_family_t::binary)
        {
            binary_expression_t * binary_exp = (binary_expression_t *)parent_exp;
            if (binary_exp->op() == operator_t::assign)
            {
                expression_t * exp1 = binary_exp->exp1();
                return exp1->get_type();
            }

            return pick_type_from_current_context(parent_exp);
        }
        else if (family == expression_family_t::type_cast)
        {
            type_cast_expression_t * type_cast_exp = (type_cast_expression_t *)parent_exp;
            _A(type_cast_exp->type_name != nullptr);
            return type_cast_exp->type_name->type;
        }

        return pick_type_from_current_context(parent_exp);
    }

    member_t * __get_method_member(type_t * type, analyze_member_args_t & args);

    // Fills argument types.
    void __fill_atypes(ast_context_t & cctx, atypes_t & atypes, arguments_t * arguments)
    {
        if (arguments == nullptr)
            return;

        for (argument_t * argument : *arguments)
        {
            type_t * type = get_expression_type(cctx, argument->expression);

            // The items of a params generic parameter (items ...): their type is the generic
            // parameter, as it is written (TArgs ... items), not the address that they are.
            if (argument->atype == param_type_t::extends && argument->expression != nullptr
                    && argument->expression->this_family() == expression_family_t::name)
            {
                variable_t * variable = ((name_expression_t *)argument->expression)->variable;
                if (variable != nullptr && variable->this_type() == variable_type_t::param)
                {
                    param_t * param = ((param_variable_t *)variable)->param;
                    if (param->ptype == param_type_t::extends && param->get_type() != nullptr)
                        type = param->get_type();
                }
            }

            // The items of a tuple of the items of a params generic parameter (tuple ...): their types
            // are those of the parameter.
            if (argument->atype == param_type_t::extends)
            {
                if (generic_param_t * pack = get_tuple_pack_param(type))
                    type = pack;
            }

            atype_t atype(type, argument->atype);
            atype.lambda = get_lambda_method(argument->expression);

            // [1, 2]: it has no type, the param that takes it tells it.
            if (type == nullptr && argument->expression != nullptr && argument->expression->this_family() == expression_family_t::tuple
                    && ((tuple_expression_t *)argument->expression)->is_collection)
                atype.collection = true;

            if (argument->implicit_ref && argument->atype == param_type_t::__default__ && argument->expression != nullptr)
            {
                expression_t * e = argument->expression;
                atype.implicit_ref = e->this_family() == expression_family_t::name || e->this_family() == expression_family_t::index
                    || (e->this_family() == expression_family_t::binary && ((binary_expression_t *)e)->op() == operator_t::member_point);
            }

            if (argument->name_type == argument_name_type_t::param)
                atype.name = argument->name;

            if (argument->atype == param_type_t::__default__ && type != nullptr && is_integer_vtype(type->this_vtype()))
                atype.constant = argument->expression;

            atypes.push_back(atype);
        }
    }

    // Convets to mname_t *.
    static const mname_t * __to_mname(const emname_t * ns)
    {
        if (ns == nullptr)
            return nullptr;

        return ns->mname;
    }

    // Converts to mname_t *.
    static const mname_t * __to_mname(const using_namespace_t * ns)
    {
        if (ns == nullptr)
            return nullptr;

        return __to_mname(ns->ns);
    }

    ////////// ////////// ////////// ////////// //////////
    // __multi_units_t

    // Multi-units container.
    struct __multi_units_t
    {
        typedef general_type_name_t::unit_iterator_t __unit_iterator_t;

        // Constructor.
        __multi_units_t(const mname_t * mname, __unit_iterator_t begin, __unit_iterator_t end)
            : __mname(mname), __begin(begin), __end(end)
        { }

        // Constructor.
        __multi_units_t(const mname_t * mname, general_type_name_t * type_name)
            : __multi_units_t(mname, type_name->begin(), type_name->end())
        { }

        const mname_t * __mname;
        __unit_iterator_t __begin, __end;

        // Returns part count.
        size_t __mname_part_count() const
        {
            return __mname? __mname->part_count() : 0;
        }

        // Iterator of units.
        struct __itor_t : iterator_base_t<__itor_t>
        {
            // Constructor.
            __itor_t(const __multi_units_t & units, int index) : __units(units)
            {
                __assign_index(index);
            }

            // Returns whether the index is in the units.
            bool __in_mname() { return __index < __units.__mname_part_count(); }

            const __multi_units_t & __units;
            int __index;

            // Assigns index.
            void __assign_index(int index)
            {
                __index = index;

                if (__in_mname())
                    new ((void *)unit) name_unit_t(name_t((*__units.__mname)[index]));
                else
                    punit = *(__units.__begin + (index - __units.__mname_part_count()));
            }

            union
            {
                name_unit_t * punit;
                byte_t        unit[sizeof(name_unit_t)];
            };

            // Returns typename unit.
            name_unit_t * get()
            {
                if (__in_mname())
                    return (name_unit_t *)&unit;

                return punit;
            }

            // Moves to next iterator.
            void increase(int inc)
            {
                __assign_index(__index + inc);
            }

            // Returns whether two iterators are equals.
            bool equals(const __itor_t & it) const
            {
                return __index == it.__index;
            }
        };

        // Returns the begin iterator.
        __itor_t begin() const { return __itor_t(*this, 0); }

        // Returns the end iterator.
        __itor_t end() const
        {
            return __itor_t(*this, __mname_part_count() + (__end - __begin));
        }

        // Converts to string.
        operator string_t() const
        {
            stringstream_t ss;

            int index = 0;
            for (__itor_t it = this->begin(), it_end = this->end(); it != it_end; it++)
            {
                if (index++ > 0)
                    ss << _T(".");

                ss << *it;
            }

            return ss.str();
        }
    };

    // Writes units to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, __multi_units_t & units)
    {
        int index = 0;
        for (auto it : units)
        {
            if (index++ > 0)
                stream << _T(".");

            stream << _str(*it);
        }

        return stream;
    }

    ////////// ////////// ////////// ////////// //////////
    // type resolver

    // Ascertain type error codes.
    X_ENUM_INFO(ascertain_type_error_t)

        // Unknown type.
        X_D(unknown_type,           _T("unknown type: %1%"))

        // Element type empty.
        X_C(element_type_empty,     _T("array element type empty"))

        // Element type not supported.
        X_C(element_type_not_supported,  _T("array element type not supported"))

        // Typedef unsolved.
        X_C(type_def_unsolved,      _T("type def unsolved"))

        // The alias is not accessible.
        X_C(type_def_inaccessible,  _T("type def inaccessible"))

        // The param of the generic type is a constant.
        X_C(generic_value_expected, _T("the argument of a generic param that is a constant must be a constant"))

        // The param of the generic type is a type.
        X_C(generic_type_expected,  _T("the argument of a generic param that is a type must be a type, not a constant"))

        // The constant does not fit the type of the param.
        X_C(generic_value_out_of_range, _T("the constant does not fit the type of the generic param"))

        // The type of the value of a param.
        X_C(generic_value_type_not_supported, _T("the type of a generic param that is a constant must be a number, Bool or Char"))

    X_ENUM_INFO_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Type resolver.
    class __type_resolver_t
    {
    public:

        // Constructor.
        __type_resolver_t(ast_context_t & cctx, ast_walk_context_t & wctx,
                                            general_type_name_t * type_name)
            : __cctx(cctx), __wctx(wctx), __type_name(type_name)
        { }

        // Ascertains type.
        type_t * ascertain_type()
        {
            return __ascertain_type();
        }

    private:

        #define __EmptyTypeDef  ((type_def_t *)-1)

        ast_context_t & __cctx;
        ast_walk_context_t & __wctx;
        general_type_t * __current_type;
        method_t * __current_method;
        general_type_name_t * __type_name;
        type_def_t * __current_type_def = __EmptyTypeDef;
        module_t * __current_module;

        struct __find_ret_t { type_t * type;  bool success; };

        // Ascertains type.
        type_t * __ascertain_type()
        {
            __current_type = as<general_type_t *>(__wctx.current_type());
            __current_method = __wctx.current_method();
            __current_module = __wctx.current_module();

            type_t * type = __ascertain_param_type();
            if (type != nullptr)
                return type;

            return __ascertain_general_type();
        }

        // Ascertains param types.
        generic_param_t * __ascertain_param_type()
        {
            if (__type_name->units.size() != 1)
                return nullptr;

            name_unit_t * unit = __type_name->units[0];
            if (unit == nullptr || unit->is_generic())
                return nullptr;

            name_t name = unit->name;
            
            if (__current_method != nullptr)
            {
                generic_param_t * param = __current_method->find_param(name);
                if (param != nullptr)
                    return param;
            }

            if (__current_type == nullptr)
                return nullptr;

            for (general_type_t * type = __current_type; type != nullptr;
                                    type = as<general_type_t *>(type->host_type))
            {
                generic_param_t * param = type->find_param(name);
                if (param != nullptr)
                    return param;
            }

            return nullptr;
        }

        // Ascertains general type.
        type_t * __ascertain_general_type()
        {
            const mname_t * current_ns = ns_to_full_name(__wctx.current_namespace());
            mname_operate_context_t op_ctx = to_mname_operate_context();

            if (__type_name->global_type == global_type_t::global)
                return __search_global_type(__type_name->begin(), __type_name->end()).type;

            if (__type_name->global_type == global_type_t::root)
            {
                __find_ret_t r = __find_type(
                    &__wctx.assembly, nullptr, __type_name->begin(), __type_name->end()
                );

                if (r.success)
                    return r.type;

                return __search_global_type(__type_name->begin(), __type_name->end()).type;
            }

            // nest type
            if (__current_type != nullptr)
            {
                __find_ret_t r = __find_nest_type(&__wctx.assembly, current_ns,
                    __current_type, __type_name->begin(), __type_name->end()
                );

                if (r.success)
                    return r.type;
            }

            // from the typedefs of the blocks (typedef Name = Type; in a method)
            variable_region_t * region = __wctx.current_region();

            if (region != nullptr && !__type_name->units.empty())
            {
                name_unit_t * first = __type_name->units[0];
                type_def_t * type_def = region->find_type_def(first->name, first->generic_args_count());

                if (type_def != nullptr)
                {
                    type_t * type = __expand_type_def(type_def, first, nullptr);

                    if (__type_name->units.size() == 1)
                        return type;

                    __find_ret_t r = __find_nest_type(&__wctx.assembly, current_ns, type,
                                                      __type_name->begin() + 1, __type_name->end());
                    if (r.success)
                        return r.type;
                }
            }

            // from current & parent namespace
            for (const mname_t * ns = current_ns; ; ns = __wctx.parent_of(ns))
            {
                __find_ret_t r = __find_type(&__wctx.assembly, ns, __type_name->begin(),
                                                                   __type_name->end());
                if (r.success)
                    return r.type;

                if (ns == nullptr)
                    break;
            }

            __find_ret_t r = __search_global_type(__type_name->begin(), __type_name->end());

            if (r.success)
                return r.type;

            // from using namespace
            document_t * document = __wctx.current_document();
            if (document != nullptr)
            {
                for (using_namespace_t * using_ns : document->all_using_namespaces())
                {
                    if (using_ns->is_static)
                        continue;

                    if (using_ns->alias.empty())
                    {
                        __multi_units_t units(__to_mname(using_ns), __type_name);
                        r = __search_global_type(units.begin(), units.end());
                    }
                    else
                    {
                        if (__type_name->units.size() >= 2
                                && *__type_name->units[0] == using_ns->alias)
                        {
                            __multi_units_t units(to_mname(using_ns->ns),
                                    __type_name->begin() + 1, __type_name->end()
                            );
                            r = __search_global_type(units.begin(), units.end());
                        }
                    }

                    if (r.success)
                        return r.type;
                }
            }

            return nullptr;
        }

        // Transforms generic argument.
        type_t * __transform_generic_arg(generic_arg_t * arg)
        {
            if (arg == nullptr || arg->type_name == nullptr)
                return nullptr;

            type_t * type = arg->type_name->type;
            if (type == nullptr)
                return nullptr;

            if (type->this_gtype() == gtype_t::type_def_param)
            {
                if (__get_current_type_def() != nullptr)
                    return type;
            }

            return type;
        }

        // Gets current typedef.
        type_def_t * __get_current_type_def()
        {
            if (__current_type_def == __EmptyTypeDef)
                __current_type_def = __wctx.current_type_def();

            return __current_type_def;
        }

        // Gets type by namespace and name.
        type_t * __get_type(assembly_t * assembly, sid_t ns, sid_t name,
                size_t generic_param_count, type_t * host_type, name_unit_t * unit = nullptr)
        {
            type_t * raw_host_type = host_type;
            if (host_type != nullptr && host_type->this_gtype() == gtype_t::generic)
            {
                raw_host_type = ((generic_type_t *)host_type)->template_;
                assembly = ((general_type_t *)raw_host_type)->assembly;
            }

            // from type_def params
            type_def_t * current_type_def;
            if (!generic_param_count && (current_type_def = __get_current_type_def()))
            {
                type_def_param_t * param = current_type_def->find_param((name_t)name);
                if (param != nullptr)
                    return param;
            }

            // from general_type
            type_t * type = assembly->types.get_general_type(
                ns, name, generic_param_count, raw_host_type
            );

            if (type != nullptr)
            {
                if (unit != nullptr && unit->generic_args_count() > 0)
                    type = __new_generic_type((general_type_t *)type, unit, host_type);

                return type;
            }

            // from type_def
            type_def_t * type_def = assembly->types.get_type_def(
                ns, name, generic_param_count, raw_host_type
            );

            // The aliases of another assembly are those that are public.
            if (type_def && assembly != &__wctx.assembly && !type_def->is_public())
                type_def = nullptr;

            if (type_def && type_def->type_name)
                return __expand_type_def(type_def, unit, host_type);

            return nullptr;
        }

        // The names (and the default values) that a use of a typedef gives to its arguments, at the place of the arguments of the type that the
        // typedef names: the param of the typedef that an argument of that type is, is the one that has the name; the params of a pack
        // (TArgs ...) have the names of all the arguments that are left.
        void __map_names_of_use(type_def_t * type_def, const std::vector<name_t> & use_names,
                                                       const std::vector<expression_t *> & use_defaults)
        {
            std::vector<name_t> names;
            std::vector<expression_t *> defaults;
            bool any_default = false;

            auto push = [&](size_t index) {
                names.push_back(index < use_names.size()? use_names[index] : name_t::null);
                expression_t * value = index < use_defaults.size()? use_defaults[index] : nullptr;
                any_default = any_default || value != nullptr;
                defaults.push_back(value);
            };

            type_t * named = type_def->type_name != nullptr? type_def->type_name->type : nullptr;
            if (named == nullptr || named->this_gtype() != gtype_t::generic)
                return;

            generic_type_t * named_generic = (generic_type_t *)named;
            size_t param_count = type_def->params != nullptr? type_def->params->size() : 0;

            for (size_t index = 0, count = named_generic->argument_count(); index < count; index++)
            {
                int found = -1;
                for (size_t k = 0; k < param_count; k++)
                {
                    if ((type_t *)(*type_def->params)[k] == named_generic->type_at(index))
                        found = (int)k;
                }

                if (found < 0)
                {
                    push(use_names.size());     // The type is not an argument of the use: no name.
                    continue;
                }

                if (type_def->has_pack() && (size_t)found == param_count - 1)
                {
                    for (size_t k = found; k < use_names.size(); k++)
                        push(k);
                }
                else
                {
                    push((size_t)found);
                }
            }

            __type_name->item_names = names;
            __type_name->item_defaults.clear();

            if (any_default)
                __type_name->item_defaults = defaults;
        }

        // The typedef names its pack (typedef Action<TArgs ...> = Delegate<Void, TArgs arg ...>): the items of the pack are arg1, arg2 ... of the
        // count that the use has. The names of the typedef are those of the slots of the type that it names, the one of the pack is the prefix.
        void __name_pack_items(type_def_t * type_def, name_unit_t * unit)
        {
            type_t * named = type_def->type_name->type;
            if (named == nullptr || named->this_gtype() != gtype_t::generic || type_def->params == nullptr)
                return;

            generic_type_t * named_generic = (generic_type_t *)named;
            size_t param_count = type_def->params->size();
            size_t use_count = unit->args != nullptr? unit->args->size() : 0;
            size_t pack_count = use_count >= param_count - 1? use_count - (param_count - 1) : 0;

            const std::vector<name_t> body_names = __type_name->item_names;
            std::vector<name_t> names;

            for (size_t index = 0, count = named_generic->argument_count(); index < count; index++)
            {
                name_t body = index < body_names.size()? body_names[index] : name_t::null;

                if (named_generic->type_at(index) != (type_t *)(*type_def->params)[param_count - 1])
                {
                    names.push_back(body);
                    continue;
                }

                for (size_t k = 1; k <= pack_count; k++)
                {
                    names.push_back(body == name_t::null? name_t::null : __to_name(_F(_T("%1%%2%"), body, k)));
                }
            }

            __type_name->item_names = names;
            __type_name->item_defaults.clear();
        }

        // The type that an alias names, with the args of the name (M<String> of M<T> = List<T>).
        type_t * __expand_type_def(type_def_t * type_def, name_unit_t * unit, type_t * host_type)
        {
            // An alias that is a member of a type has its access.
            if (type_def->host_type != nullptr)
            {
                type_t * current_type = __wctx.current_type();
                bool accessible = current_type != nullptr? check_access(current_type, (member_t *)type_def)
                                                         : check_access(&__wctx.assembly, (member_t *)type_def);
                if (!accessible)
                    throw _E(ascertain_type_error_t::type_def_inaccessible);
            }

            // The alias may not be walked yet: its type is made now.
            type_t * type = type_def->ensure_type(__wctx);
            if (type == nullptr)
                throw _E(ascertain_type_error_t::type_def_unsolved);

            // The names of the items of a tuple that the typedef names, and those in its generic arguments.
            if (type_def->type_name != nullptr
                    && !__type_name->units.empty() && __type_name->units[__type_name->units.size() - 1] == unit)
            {
                std::vector<name_t> use_names = __type_name->item_names;
                std::vector<expression_t *> use_defaults = __type_name->item_defaults;

                __type_name->item_names = type_def->type_name->item_names;
                __type_name->item_defaults = type_def->type_name->item_defaults;

                // Func<Int32 ret, Int32 a = 2>: the typedef has no names, the use of it has them: they are put at the place of the arguments
                // that they are for in the type that the typedef names (Action<Int32 a> is Delegate<Void, Int32 a>).
                bool pack_named = type_def->has_pack() && !__type_name->item_names.empty();

                if ((__type_name->item_names.empty() || pack_named) && !use_names.empty())
                {
                    __type_name->item_names.clear();
                    __map_names_of_use(type_def, use_names, use_defaults);
                }
                else if (pack_named)
                {
                    __name_pack_items(type_def, unit);
                }

                // The arguments of the name are not those of the type that it names: a param of the typedef is the
                // argument that the name is given.
                __type_name->arg_type_names.clear();
                __type_name->args_known = true;

                for (size_t index = 0, count = type_def->type_name->arg_name_count(); index < count; index++)
                {
                    type_name_t * arg = type_def->type_name->arg_name_at(index);

                    general_type_name_t * general = dynamic_cast<general_type_name_t *>(arg);
                    if (general != nullptr && type_def->params != nullptr && unit->args != nullptr
                            && general->units.size() == 1 && general->units[0] != nullptr
                            && general->units[0]->args == nullptr)
                    {
                        for (size_t k = 0; k < type_def->params->size(); k++)
                        {
                            if ((*type_def->params)[k]->name == general->units[0]->name)
                            {
                                arg = k < unit->args->size() && (*unit->args)[k] != nullptr?
                                                                    (*unit->args)[k]->type_name : nullptr;
                                break;
                            }
                        }
                    }

                    __type_name->arg_type_names.push_back(arg);
                }
            }

            return __assign_type_def_param(type, unit, host_type);
        }

        // Finds nest type.
        template<typename itor_t>
        __find_ret_t __find_nest_type(assembly_t * assembly, const mname_t * ns,
                                                type_t * type, itor_t begin, itor_t end)
        {
            if (begin == end)
                return __find_ret_t { type, type != nullptr };

            while (type != nullptr)
            {
                type_t * nest_type = type;

                // The nest type of a generic type, found from inside of it (Cell in Bag<T>): it is that of Bag<T>, as Bag<T>.Cell is.
                if (nest_type->this_gtype() == gtype_t::general && ((general_type_t *)nest_type)->params_count() > 0)
                {
                    general_type_t * host_template = (general_type_t *)nest_type;

                    type_collection_t self_args;
                    for (size_t k = 0; k < host_template->params_count(); k++)
                        self_args.push_back((type_t *)host_template->param_at(k));

                    nest_type = (type_t *)__XPool.new_generic_type(host_template, self_args, nullptr);
                }

                bool found = false;

                for (name_unit_t * unit : _range(begin, end))
                {
                    generic_type_t * generic_type = nullptr;
                    type_t * host_type = nest_type;

                    if (nest_type->this_gtype() == gtype_t::generic)
                    {
                        generic_type = (generic_type_t *)nest_type;
                        nest_type = generic_type->template_;
                    }

                    type_t * nest_type0 = __get_type(assembly, to_sid(ns),
                            (sid_t)unit->name, unit->generic_args_count(), host_type, unit);

                    if (nest_type0 != nullptr)
                    {
                        found = true;

                        if ((generic_type != nullptr || unit->generic_args_count() > 0)
                            && nest_type0->host_type == nest_type
                            && nest_type0->this_gtype() == gtype_t::general)
                        {
                            general_type_t * template_ = (general_type_t *)nest_type0;
                            _A(template_->params_count() == unit->generic_args_count());

                            nest_type0 = __new_generic_type(template_, unit, host_type);
                        }

                        nest_type = nest_type0;
                    }
                    else if (found)
                    {
                        return __find_ret_t { nullptr, false };
                    }
                    else
                    {
                        break;
                    }
                }

                if (found)
                    return __find_ret_t { nest_type, true };

                type = as<general_type_t *>(type->host_type);
            }

            return __find_ret_t { nullptr, false };
        }

        // Search global types.
        template<typename itor_t>
        __find_ret_t __search_global_type(itor_t begin, itor_t end)
        {
            document_t * document = __wctx.current_document();
            if (document == nullptr)
                return __find_ret_t { nullptr, false };

            // From current assembly.
            __find_ret_t r = __search_type(&__wctx.assembly, nullptr, begin, end);
            if (r.success)
                return r;

            // The name of the assembly is the root of its namespaces for the other assemblies (System.ScientificComputing.LinearAlgebra): here too.
            const mname_t * own_name = __wctx.assembly.name;
            if (own_name != nullptr && __starts_with(own_name, begin, end))
            {
                r = __search_type(&__wctx.assembly, nullptr, begin + own_name->part_count(), end);
                if (r.success)
                    return r;
            }

            // From all imports.
            for (import_t * import : document->all_imports())
            {
                int prefix_count = __import_starts_with(import, begin, end);
                if (prefix_count > 0)
                {
                    itor_t it = begin + prefix_count;
                    assembly_t * assembly = __wctx.load_assembly(
                        to_mname(import->package), to_mname(import->assembly)
                    );

                    if (assembly != nullptr)
                    {
                        __find_ret_t r = __search_type(assembly, nullptr, it, end);
                        if (r.success)
                            return r;
                    }
                }
            }

            return __find_ret_t { nullptr, false };
        }

        // Whether the names are the same (without the case, when the code ignores it).
        static bool __same_name(sid_t a, sid_t b)
        {
            return a == b || (ignore_case_now() && fold_case((string_t)a) == fold_case((string_t)b));
        }

        // Determines whether imports starts with specified prefix.
        template<typename itor_t>
        int __import_starts_with(import_t * import, itor_t begin, itor_t end)
        {
            if (begin == end)
                return 0;

            if (!import->alias.empty())
            {
                if (__same_name((sid_t)(*begin)->name, (sid_t)import->alias))
                    return 1;
            }
            else if (__starts_with(to_mname(import->assembly), begin, end))
            {
                return to_mname(import->assembly)->part_count();
            }

            return 0;
        }

        // Determines whether the assembly name starts with specified prefix.
        template<typename itor_t>
        bool __starts_with(const mname_t * assembly_name, itor_t begin, itor_t end)
        {
            if (assembly_name == nullptr)
                return false;

            itor_t it = begin;
            for (sid_t sid : *assembly_name)
            {
                if (it == end || !__same_name((sid_t)(*it++)->name, sid))
                    return false;
            }

            return it != end;
        }

        // Searches types from specified assembly.
        template<typename itor_t>
        __find_ret_t __search_type(assembly_t * assembly, const mname_t * ns,
                                                    itor_t begin, itor_t end)
        {
            if (begin == end)
                return __find_ret_t { nullptr, false };

            itor_t it = begin;

            do
            {
                __find_ret_t r = __find_type(assembly, ns, it, end);
                if (r.success)
                    return r;

            } while ((it + 1) != end && !(*it)->is_generic()
                && (ns = __wctx.combine(ns, (*it++)->name), true));

            return __find_ret_t { nullptr, false };
        }

        // Finds type from specified assembly.
        template<typename itor_t>
        __find_ret_t __find_type(assembly_t * assembly, const mname_t * ns,
                                                    itor_t type_begin, itor_t type_end)
        {
            for (itor_t it = type_begin; it != type_end; it++)
            {
                name_unit_t * unit = *it;
                type_t * type = __get_type(assembly, mname_to_sid(ns),
                    (sid_t)unit->name, unit->generic_args_count(), nullptr, unit
                );

                __find_ret_t r = __find_nest_type(assembly, ns, type, it + 1, type_end);
                if (r.success)
                    return r;

                if (unit->generic_args_count() == 0)
                    ns = __wctx.combine(ns, unit->name);
                else
                    break;
            }

            return __find_ret_t { nullptr, false };
        }

        // Assigns type def param.
        type_t * __assign_type_def_param(type_t * type, name_unit_t * unit,
                                                type_t * host_type = nullptr)
        {
            if (type == nullptr)
                return type;

            gtype_t gtype = type->this_gtype();
            if (gtype == gtype_t::type_def_param)
            {
                type_def_param_t * param = (type_def_param_t *)type;
                _A(unit != nullptr && param->index < unit->generic_args_count());
                return __transform_generic_arg((*unit)[param->index]);
            }
            else if (gtype == gtype_t::array)
            {
                array_type_t * array_type = (array_type_t *)type;
                type_t * element_type1 = __assign_type_def_param(array_type->element_type,
                                                                    unit, host_type);
                if (element_type1 != array_type->element_type)
                {
                    return __new_array_type(element_type1, array_type->dimension);
                }

                return type;
            }
            else if (gtype == gtype_t::generic_param)
            {
                generic_param_t * param = (generic_param_t *)type;
                for (type_t * t = host_type; t != nullptr; t = t->host_type)
                {
                    if (t->this_gtype() == gtype_t::generic)
                    {
                        generic_type_t * generic_type = (generic_type_t *)t;
                        generic_param_t * p = generic_type->template_->find_param(param->name);
                        if (p != nullptr)
                        {
                            _A(p->index < generic_type->args.size());
                            return generic_type->args[p->index];
                        }
                    }
                }

                return type;
            }

            std::stack<type_t *> type_stack;
            type_t * current_type = type;

            for (; current_type; current_type = current_type->host_type)
            {
                type_stack.push(current_type);
            }

            bool break_away = false;
            for (; !type_stack.empty(); type_stack.pop())
            {
                type_t * t = type_stack.top();
                gtype_t gtype = t->this_gtype();

                if (break_away || gtype == gtype_t::generic)
                {
                    generic_type_t * generic_type = (generic_type_t *)t;
                    type_collection_t types;

                    size_t arg_index = 0;
                    for (type_t * t0 : generic_type->args)
                    {
                        arg_index++;

                        // The pack of the alias is all the arguments that follow the ones before it (with their kinds: ref, out, params).
                        if (t0 != nullptr && t0->this_gtype() == gtype_t::type_def_param
                                && ((type_def_param_t *)t0)->extends)
                        {
                            for (size_t k = ((type_def_param_t *)t0)->index; k < unit->generic_args_count(); k++)
                                types.push_back(typex_t(__transform_generic_arg((*unit)[k]), (*unit)[k]->atype));

                            break_away = true;
                            continue;
                        }

                        type_t * t1 = __assign_type_def_param(t0, unit, host_type);

                        // Func<ref Int32, ..>: the return type of the delegate that the alias names is the param that is ref.
                        if (arg_index == 1 && t1 != nullptr && t0 != t1 && generic_type->template_ == __XPool.get_delegate_type()
                                && t0 != nullptr && t0->this_gtype() == gtype_t::type_def_param
                                && ((type_def_param_t *)t0)->index < unit->generic_args_count()
                                && (*unit)[((type_def_param_t *)t0)->index]->atype == generic_arg_type_t::ref)
                        {
                            t1 = __ref_return_type(t1);
                        }

                        types.push_back(t0 == t1? t0 : (break_away = true, t1));
                    }

                    if (break_away)
                    {
                        xtype_collection_t xtypes(types);
                        current_type = __new_generic_type(
                            generic_type->template_, xtypes, current_type
                        );

                        continue;
                    }
                }

                current_type = t;
            }

            return current_type;
        }

        // Creates a new generic type.
        generic_type_t * __new_generic_type(general_type_t * template_, name_unit_t * unit,
                                                                        type_t * host_type)
        {
            type_collection_t types;
            xtype_collection_t xtypes(types);

            if (unit->args != nullptr)
            {
                al::transform(*unit->args, std::back_inserter(types), [this](generic_arg_t * arg) {
                    return typex_t(__transform_generic_arg(arg), arg->atype);
                });
            }

            __check_generic_values(template_, types);

            // Delegate<ref Int32, ..>: the delegate returns a reference (Ref<Int32>).
            if (template_ == __XPool.get_delegate_type() && !types.empty() && types[0].atype() == generic_arg_type_t::ref
                    && types[0].type() != nullptr)
            {
                types[0] = typex_t(__ref_return_type(types[0].type()));
            }

            return __new_generic_type(template_, xtypes, host_type);
        }

        // The type of a return that is ref: Ref<T>.
        type_t * __ref_return_type(type_t * element)
        {
            type_collection_t args = { element };
            xtype_collection_t xargs(args);

            return __new_generic_type(__XPool.get_tref_type(), xargs, nullptr);
        }

        // The arguments that are constants (InlineArray<Int32, 4>) are for the params that are constants (Int32 N), and are converted to their types:
        // the 4 of Foo<Int64 N> is an Int64, so Foo<4> is one type wherever it is written.
        void __check_generic_values(general_type_t * template_, type_collection_t & types)
        {
            for (size_t k = 0, count = std::min((size_t)types.size(), template_->params_count()); k < count; k++)
            {
                generic_param_t * param = template_->param_at(k);
                type_t * arg = (type_t *)types[k];
                if (arg == nullptr)
                    continue;

                bool is_const = arg->this_gtype() == gtype_t::const_value || arg->this_gtype() == gtype_t::const_expr;

                // A param of a generic type that is a constant (N inside the type that has it).
                bool is_value_param = arg->this_gtype() == gtype_t::generic_param && ((generic_param_t *)arg)->is_value();

                if (!param->is_value())
                {
                    if (is_const || is_value_param)
                        throw _E(ascertain_type_error_t::generic_type_expected);

                    continue;
                }

                if (is_value_param)
                    continue;

                if (!is_const)
                    throw _E(ascertain_type_error_t::generic_value_expected);

                type_t * value_type = to_type(param->value_type_name);
                if (value_type == nullptr && param->value_type_name != nullptr)
                {
                    param->value_type_name->resolve(__wctx);
                    value_type = to_type(param->value_type_name);
                }

                // The type of the param is not known yet (the types of the assembly that has the declaration are being made): the argument that is
                // calculated from params (N + 1) keeps the type that it has, it is Int32.
                vtype_t vtype = value_type == nullptr? vtype_t::__unknown__ : value_type->this_vtype();

                bool valid_vtype = is_integer_vtype(vtype) || vtype == vtype_t::bool_ || vtype == vtype_t::char_;

                if (!valid_vtype && arg->this_gtype() == gtype_t::const_expr)
                    continue;

                if (!valid_vtype)
                    throw _E(ascertain_type_error_t::generic_value_type_not_supported);

                // A constant that is calculated from the params of the declaration (N + 1): it takes the type of the param, its value is known when
                // the declaration is instantiated.
                if (arg->this_gtype() == gtype_t::const_expr)
                {
                    if (vtype == vtype_t::bool_ || (value_type != nullptr && is_enum(value_type)))
                        throw _E(ascertain_type_error_t::generic_value_out_of_range);

                    type_t * typed = const_expr::to_type(const_expr::of_type(arg), vtype);
                    if (typed == nullptr)
                        throw _E(ascertain_type_error_t::generic_value_out_of_range);

                    types[k] = typex_t(typed, types[k].atype());
                    continue;
                }

                const_value_type_t * constant = (const_value_type_t *)arg;
                int64_t value = constant->value;

                // An enum param takes the items of that enum, the others take no item of an enum.
                type_t * param_enum = value_type != nullptr && is_enum(value_type)? value_type : nullptr;
                if (constant->enum_type != param_enum)
                    throw _E(ascertain_type_error_t::generic_value_out_of_range);

                // A Bool is the argument of a Bool param, a number of a param that is a number or a Char.
                if ((constant->value_vtype == vtype_t::bool_) != (vtype == vtype_t::bool_))
                    throw _E(ascertain_type_error_t::generic_value_out_of_range);

                // The value fits the type: the bits of the number, as the number of the type.
                int bits = (int)get_vtype_size(vtype) * 8;
                bool source_unsigned = is_unsigned_vtype(constant->value_vtype);
                bool fits;

                if (vtype == vtype_t::bool_)
                    fits = value == 0 || value == 1;
                else if (is_unsigned_vtype(vtype))
                    fits = bits == 64? (value >= 0 || source_unsigned) : (value >= 0 && value < ((int64_t)1 << bits));
                else
                    fits = bits == 64? (!source_unsigned || value >= 0) : (value >= -((int64_t)1 << (bits - 1)) && value < ((int64_t)1 << (bits - 1)));

                if (!fits)
                    throw _E(ascertain_type_error_t::generic_value_out_of_range);

                types[k] = typex_t((type_t *)__XPool.new_const_value_type(vtype, value, param_enum), types[k].atype());
            }
        }

        // Creates a new generic type.
        generic_type_t * __new_generic_type(general_type_t * template_, xtype_collection_t & xtypes,
                                                                        type_t * host_type)
        {
            // A type that is nested in a type that is not generic has that type as its host, whether the name told it or not (Box<T> read in the body
            // of Box<T> is the instance that Program.Box<T> is).
            if (host_type == nullptr && template_->host_type != nullptr && template_->host_type->this_gtype() == gtype_t::general
                    && !((general_type_t *)template_->host_type)->is_generic())
            {
                host_type = template_->host_type;
            }

            generic_type_t * type = __wctx.assembly.types.new_generic_type(
                template_, xtypes, host_type
            );

            return type;
        }

        // Creates a new array type.
        array_type_t * __new_array_type(type_t * element_type, dimension_t dimension)
        {
            return __wctx.assembly.types.new_array_type(element_type, dimension);
        }

        #undef __EmptyTypeDef
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Ascertains type.
    type_t * __ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                general_type_name_t * type_name)
    {
        type_t * type = __type_resolver_t(cctx, wctx, type_name).ascertain_type();

        if (type != nullptr && symbol_query_enabled())
        {
            code_element_t * element = dynamic_cast<code_element_t *>(type_name);
            if (element != nullptr && !type_name->units.empty() && type_name->units[type_name->units.size() - 1] != nullptr)
                symbol_query_type_use(element, type_name->units[type_name->units.size() - 1]->name, type);
        }

        return type;
    }

    // Ascertains type.
    type_t * ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                general_type_name_t * type_name)
    {
        type_t * type = __ascertain_type(cctx, wctx, type_name);

        if (type == nullptr)
            throw _ED(ascertain_type_error_t::unknown_type, type_name);

        return type;
    }

    // Ascertains type.
    type_t * __ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx, name_t name,
                                generic_args_t * args)
    {
        general_type_name_t type_name;
        name_unit_t unit(name, args);
        type_name.units.push_back(&unit);

        return __ascertain_type(cctx, wctx, &type_name);
    }

    // Ascertains type.
    type_t * ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx, name_t name)
    {
        type_t * type = __ascertain_type(cctx, wctx, name);

        if (type == nullptr)
            throw _ED(ascertain_type_error_t::unknown_type, name);

        return type;
    }

    // Ascertains type.
    type_t * ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                array_type_name_t * type_name)
    {
        _A(type_name != nullptr);
        _A(type_name->element_type_name != nullptr);

        type_name_t * element_type_name = type_name->element_type_name;
        type_t * element_type;

        general_type_name_t * general_type_name;
        array_type_name_t   * array_type_name;

        if ((general_type_name = as<general_type_name_t *>(element_type_name)) != nullptr)
            element_type = ascertain_type(cctx, wctx, general_type_name);
        else if ((array_type_name = as<array_type_name_t *>(element_type_name)) != nullptr)
        {
            // The array of an inline array (Int32[4][]): the type of the element is made by its own node.
            if (is_inline_array_type_name(array_type_name))
            {
                array_type_name->resolve(wctx);
                element_type = to_type(array_type_name);
            }
            else
            {
                element_type = ascertain_type(cctx, wctx, array_type_name);
            }
        }
        else
            throw _E(ascertain_type_error_t::element_type_not_supported);

        return wctx.assembly.types.new_array_type(element_type, type_name->dimensions.size());
    }

    ////////// ////////// ////////// ////////// //////////

    // Type for walks expression.
    class __walk_expression_t
    {
    public:

        // Constructor.
        __walk_expression_t(ast_context_t & cctx, ast_walk_context_t & wctx)
            : __cctx(cctx), __wctx(wctx), __region(wctx.current_region())
        { }

        // Walks expression.
        void walk(expression_t * exp)
        {
            _A(exp != nullptr);

            // The names of a file of a language that ignores the case are looked up without it.
            // (An expression is walked while the node that has it is: the language of that node says how its names are compared, ast_ignores_case.)
            ignore_case_scope_t scope(exp->case_mode != 0? exp->case_mode == 2 : ignore_case_now());
            __walk(exp);
        }

        // The tuple literal is made for the type that the context wants: (1, "2") that is given to
        // an ITuple<Int32, String> is made in the heap, to a Tuple<Int32, String> is a struct.
        void retarget(expression_t * exp, type_t * type)
        {
            if (exp == nullptr || type == nullptr || !exp->walked)
                return;

            if (exp->this_family() == expression_family_t::tuple)
            {
                __lower_tuple((tuple_expression_t *)exp, type);
            }
            else if (exp->this_family() == expression_family_t::new_)
            {
                // new(...): it is new Type(...) of the type that the context wants.
                new_ast_node_t * node = dynamic_cast<new_ast_node_t *>(exp);
                if (node != nullptr && !is_void_type(type))
                    node->retarget_type(__wctx, type);
            }
            else if (exp->this_family() == expression_family_t::default_value)
            {
                // The default literal: default is default(Type) of the type that the context wants.
                default_value_expression_t * literal = (default_value_expression_t *)exp;
                if (literal->type_name == nullptr && type->this_gtype() != gtype_t::uncertain && !is_void_type(type))
                    literal->type_name = __new_obj<type_name_t>(type);
            }
        }

    private:
        ast_context_t       & __cctx;
        ast_walk_context_t  & __wctx;
        variable_region_t   * __region;
        type_t              * __current_type = nullptr;

        // Checks walk expression
        bool __check_walk(expression_t * exp)
        {
            if (exp->walked)
                return false;

            exp->walked = true;
            return true;
        }

        #define __CheckWalk(exp)                                                        \
            do                                                                          \
            {                                                                           \
                if (!__check_walk(exp))  return;                                        \
            } while (false)

        // (Double)-x is the subtraction of x from the type Double (the keyword types are casts, the others are not: as in C#): the type is not a value.
        void __check_type_operand(binary_expression_t * exp)
        {
            if (exp->expression_count() != 2 || (exp->op() != operator_t::add && exp->op() != operator_t::sub))
                return;

            expression_t * left = exp->exps[0];
            while (left != nullptr && left->this_family() == expression_family_t::expressions && left->expression_count() == 1)
                left = left->expression_at(0);

            bool is_type = left != nullptr && left->this_family() == expression_family_t::type_name;
            if (left != nullptr && left->this_family() == expression_family_t::name)
            {
                name_expression_type_t kind = ((name_expression_t *)left)->expression_type;
                is_type = kind == name_expression_type_t::type || kind == name_expression_type_t::type_def;
            }

            if (is_type)
                ast_log(__cctx, exp, __c_t::type_used_as_value, _str(left));
        }

        // Walks expression, and keeps what it means for the symbol query.
        void __walk(expression_t * exp)
        {
            // An incomplete expression of an editor can leave an operand empty.
            if (exp == nullptr)
                return;

            // An expression of another language inside the code around it (a block of vb in a call of cs) compares its names as its own language does.
            ignore_case_scope_t case_scope(exp->case_mode != 0? exp->case_mode == 2 : ignore_case_now());

            bool fresh = !exp->walked;
            __walk_impl(exp);

            if (fresh && symbol_query_enabled())
            {
                symbol_query_use(exp);

                // A bare marker name in a body: what the code can name there (the members of the type that the code is in).
                if (exp->this_family() == expression_family_t::name && ((name_expression_t *)exp)->name == _T("__april_complete__")
                        && __wctx.current_type() != nullptr)
                    symbol_query_members(exp->get_code_unit(), __wctx.current_type(), false, __wctx.current_type(), true);

                if (exp->this_family() == expression_family_t::binary
                        && ((binary_expression_t *)exp)->op() == operator_t::member_point)
                {
                    auto * member = (binary_expression_t *)exp;
                    symbol_query_use(member->exp2());

                    // The name that an editor puts after a point to ask what can be there.
                    expression_t * named = member->exp2();
                    if (named->this_family() == expression_family_t::function && ((function_expression_t *)named)->namex != nullptr)
                        named = ((function_expression_t *)named)->namex;

                    if (named->this_family() == expression_family_t::name
                            && ((name_expression_t *)named)->name == _T("__april_complete__"))
                    {
                        expression_t * object = member->exp1();
                        bool is_type = object->this_family() == expression_family_t::name
                                    && ((name_expression_t *)object)->expression_type == name_expression_type_t::type;

                        type_t * type = is_type? ((name_expression_t *)object)->type : object->get_type();
                        symbol_query_members(named->get_code_unit(), type, is_type, __wctx.current_type());
                    }
                }
            }
        }

        // Walks expression.
        void __walk_impl(expression_t * exp)
        {
            __CheckWalk(exp);

            switch (exp->this_family())
            {
                case expression_family_t::name:
                    __walk_name((name_expression_t *)exp);
                    return;

                case expression_family_t::name_unit:
                    __walk_name_unit((name_unit_expression_t *)exp);
                    return;

                case expression_family_t::function:
                    __walk_function((function_expression_t *)exp);
                    return;

                case expression_family_t::binary:
                    switch (((binary_expression_t *)exp)->op())
                    {
                        case operator_t::member_point:
                            __walk_member((binary_expression_t *)exp);
                            return;

                        case operator_t::as:
                            __unwrap_dynamic_operand((binary_expression_t *)exp);
                            __each(exp);
                            __walk_op_expression((binary_expression_t *)exp);
                            break;

                        case operator_t::is:
                            __unwrap_dynamic_operand((binary_expression_t *)exp);
                            __walk_is_var((binary_expression_t *)exp);
                            __each(exp);
                            __walk_op_expression((binary_expression_t *)exp);
                            break;

                        default:
                            // d(k) = v of an indexer (vb).
                            if (__lower_indexer_assign((binary_expression_t *)exp))
                                break;

                            __each(exp);
                            __check_type_operand((binary_expression_t *)exp);
                            __walk_op_expression((binary_expression_t *)exp);
                            break;
                    }   break;

                case expression_family_t::unitary:
                    __each(exp);
                    __walk_op_expression((unitary_expression_t *)exp);
                    break;

                case expression_family_t::new_:
                    __walk_new((new_expression_t *)exp);
                    __each(exp);
                    break;

                case expression_family_t::this_:
                    // The target of an object initializer has the type of the new expression.
                    if (!((this_expression_t *)exp)->is_new_target())
                        ((this_expression_t *)exp)->set_type(__wctx.current_type());

                    __each(exp);
                    break;

                case expression_family_t::base: {
                    type_t * base_type = __wctx.current_type()->get_base_type();
                    if (base_type == nullptr)
                        ast_log(__cctx, exp, __c_t::no_base_type, __wctx.current_type());
                    else
                        ((base_expression_t *)exp)->set_type(base_type);

                    __each(exp);
                }   break;

                case expression_family_t::index: {
                    __walk_index((index_expression_t *)exp);
                    __each(exp);
                }   break;

                case expression_family_t::tuple:
                    __walk_tuple((tuple_expression_t *)exp);
                    break;

                case expression_family_t::default_value: {
                    // The default literal has the type of the context: int a = default;
                    default_value_expression_t * literal = (default_value_expression_t *)exp;
                    if (literal->type_name == nullptr)
                    {
                        // x ?? default, c? x : default: the type of the other operand.
                        type_t * target = nullptr;
                        expression_t * parent = exp->parent;

                        if (parent != nullptr && parent->this_family() == expression_family_t::binary
                                && ((binary_expression_t *)parent)->op() == operator_t::null_coalescing
                                && ((binary_expression_t *)parent)->exp2() == exp)
                        {
                            target = ((binary_expression_t *)parent)->exp1()->get_type();

                            if (type_t * underlying = get_nullable_underlying(target))
                                target = underlying;
                        }
                        else if (parent != nullptr && parent->is_condition() && parent->expression_count() == 3
                                    && parent->expression_at(0) != exp)
                        {
                            expression_t * other = parent->expression_at(1) == exp? parent->expression_at(2)
                                                                                  : parent->expression_at(1);
                            // A throw expression has no type of its own: c? throw e : default has none.
                            bool other_throws = other != nullptr && other->this_family() == expression_family_t::checked
                                                    && ((checked_expression_t *)other)->is_throw;

                            if (other != nullptr && !other_throws)
                            {
                                __walk(other);
                                target = other->get_type();
                            }
                        }
                        else if (parent != nullptr && parent->this_family() == expression_family_t::binary
                                    && parent->expression_count() == 2
                                    && !((binary_expression_t *)parent)->op_property->is_assign
                                    && ((binary_expression_t *)parent)->op() != operator_t::member_point
                                    && ((binary_expression_t *)parent)->op() != operator_t::null_coalescing)
                        {
                            // a == default, a + default: the type of the other operand.
                            expression_t * other = parent->expression_at(0) == exp? parent->expression_at(1)
                                                                                  : parent->expression_at(0);
                            if (other != nullptr)
                                __walk(other);

                            target = other != nullptr? other->get_type() : nullptr;
                        }
                        else
                        {
                            target = pick_type_from_current_context(exp);
                        }

                        if (target != nullptr && target->this_gtype() != gtype_t::uncertain && !is_void_type(target))
                            literal->type_name = __new_obj<type_name_t>(target);
                    }

                    __each(exp);
                }   break;

                case expression_family_t::checked:
                    __each(exp);

                    if (((checked_expression_t *)exp)->is_throw)
                        __walk_throw((checked_expression_t *)exp);

                    break;

                case expression_family_t::type_cast:
                    __each(exp);
                    __check_generic_cast((type_cast_expression_t *)exp);
                    break;

                case expression_family_t::expressions:
                    if (auto * late = dynamic_cast<late_expression_t *>(exp))
                        __walk_late(late);
                    else
                        __each(exp);

                    break;

                default:
                    __each(exp);
                    break;
            }
        }

        // The context that a late expression builds with (the memory is the one of the compiler).
        struct __late_context_t : lang_expression_build_context_t
        {
            using lang_expression_build_context_t::lang_expression_build_context_t;

            virtual expression_t * create_default_expression(const lang_expression_build_args_t & args) override
            {
                throw _E(__c_t::invalid_expression, _T("unexpected expression of a late expression"));
            }
        };

        // Walks an expression that is made for the type of its value: the value, then the expression that is made for it.
        void __walk_late(late_expression_t * late)
        {
            _A(late->expression_count() > 0);

            expression_t * value = late->expression_at(0);
            __walk(value);

            if (late->resolved)
                return;

            late->resolved = true;

            type_t * type = value->get_type();
            if (type == nullptr)
                return;

            __late_context_t ctx(__cctx.get_memory());
            expression_t * made = late->resolve(ctx, type);

            if (made == nullptr)
            {
                if (late->wrong_count >= 0)
                    ast_log(__cctx, late, __c_t::positional_pattern_count, late->wanted_count, late->wrong_count);
                else
                    ast_log(__cctx, late, __c_t::positional_pattern_value, type->to_prototype());

                return;
            }

            late->append(made);
            __walk(made);
        }

        // (Int32)x where x is of a generic param: C# does not allow it (the param is not known to be a number), and the code that is made reads
        // the value of the param as an Int32 (a wrong number). A conversion of the constraints of the param is what makes it right.
        void __check_generic_cast(type_cast_expression_t * cast)
        {
            if (cast->is_implicit || cast->expression() == nullptr)
                return;

            type_t * from = cast->expression()->get_type();
            type_t * to = cast->get_type();

            if (from == nullptr || to == nullptr || !is_generic_param(from) || is_generic_param(to))
                return;

            vtype_t vt = to->this_vtype();
            if (!is_numberic_vtype(vt) && vt != vtype_t::char_)
                return;

            if (find_user_conversion(from, to, true, false) != nullptr)
                return;

            ast_log(__cctx, cast, __c_t::invalid_generic_cast, from->to_prototype(), to->to_prototype());
        }

        // Walks an anonymous type: new { A = 1, B = "x" } is the tuple (A: 1, B: "x"): its members are read by their names, and
        // var keeps them.
        void __walk_anonymous(new_ast_node_t * node)
        {
            auto * tuple = __new_obj<system_expression_t<tuple_expression_t>>();

            for (argument_t * init : node->inits)
            {
                if (init->name_type != argument_name_type_t::field || init->name == name_t::null)
                {
                    ast_log(__cctx, (ast_node_t *)node, __c_t::anonymous_type_not_supported);
                    return;
                }

                tuple->item_names.push_back(init->name);
                tuple->append(init->expression);
            }

            tuple->parent = (expression_t *)node;
            node->lowered = tuple;

            __walk(tuple);

            type_t * type = tuple->get_type();
            if (type == nullptr)
                return;

            node->type_name = __new_obj<type_name_t>(type);
            node->type_name->item_names = tuple->item_names;

            // The names of the members that are anonymous types too.
            node->type_name->args_known = true;
            for (argument_t * init : node->inits)
                node->type_name->arg_type_names.push_back(names_of(init->expression));
        }

        // Walks a with expression: source with { A = a, B = b } is the expressions: t = source, t.A = a, t.B = b, t. The source is
        // a struct (it is copied to t, the copy has the new values).
        void __walk_with(new_ast_node_t * node)
        {
            typedef system_expression_t<binary_expression_t> __binary_t;

            expression_t * source = node->source;
            if (source == nullptr)
                return;

            __walk(source);

            type_t * type = source->get_type();
            if (type == nullptr || type->this_gtype() == gtype_t::uncertain)
                return;

            // A class is copied by its method __Clone() (a record has it: the language records makes it, it is the copy that C# makes with
            // its hidden method): t = (Type)source.__Clone().
            bool is_clone = false;

            if (type->this_ttype() == ttype_t::class_)
            {
                atypes_t no_atypes;
                analyze_member_args_t clone_args(member_type_t::method, __to_name_of(_T("__Clone")), &no_atypes);

                if (type->get_member(clone_args, true) != nullptr)
                {
                    auto * function = __new_obj<system_expression_t<function_expression_t>>();
                    function->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("__Clone"))));

                    expression_t * call = __new_obj<__binary_t>(operator_t::member_point, source, function);
                    source = __new_obj<system_expression_t<type_cast_expression_t>>(__new_obj<type_name_t>(type), call);
                    is_clone = true;
                }
            }

            if (type->this_ttype() != ttype_t::struct_ && !is_clone)
            {
                ast_log(__cctx, (ast_node_t *)node, __c_t::with_not_struct, type);
                return;
            }

            static int with_count = 0;
            name_t temp_name = __to_name_of(_F(_T("__with%1%"), ++with_count).c_str());

            // The copy: a variable of the type, that the copy is made in.
            type_name_t * type_name = __new_obj<type_name_t>(type);
            type_name->take_item_names(names_of(source));

            variable_defination_t vd(__cctx, __wctx, (object_t *)(expression_t *)node);
            vd.use_own_slot();

            local_variable_t * temp = vd.define_local(type_name, temp_name, false, nullptr, (object_t *)(expression_t *)node);
            if (temp == nullptr)
                return;

            auto name_of = [&]() -> expression_t * {
                return __new_obj<system_expression_t<name_expression_t>>((variable_t *)temp);
            };

            auto * sequence = __new_obj<system_expression_t<expressions_t>>();
            sequence->append(__new_obj<__binary_t>(operator_t::assign, name_of(), source));

            for (argument_t * init : node->inits)
            {
                expression_t * member = __new_obj<system_expression_t<name_expression_t>>(init->name);
                expression_t * access = __new_obj<__binary_t>(operator_t::member_point, name_of(), member);
                expression_t * assign = __new_obj<__binary_t>(operator_t::assign, access, init->expression);

                // A property that has an init accessor is set here (as in an object initializer).
                mark_with_init_target(access);
                mark_with_init_target(assign);
                sequence->append(assign);
            }

            sequence->append(name_of());

            node->type_name = __new_obj<type_name_t>(type);
            node->lowered = sequence;
            sequence->parent = (expression_t *)node;

            __walk(sequence);
        }

        // Walks a throw expression (x ?? throw e, c? x : throw e): it stands for a value of the type of the other operand, the
        // call of System.ThrowHelper.Throw<T>(e) that throws the exception and returns that value is what it is lowered to.
        void __walk_throw(checked_expression_t * exp)
        {
            expression_t * parent = exp->parent;
            type_t * type = nullptr;

            if (parent != nullptr && parent->this_family() == expression_family_t::binary
                    && ((binary_expression_t *)parent)->op() == operator_t::null_coalescing
                    && ((binary_expression_t *)parent)->exp2() == exp)
            {
                type = ((binary_expression_t *)parent)->exp1()->get_type();

                if (type_t * underlying = get_nullable_underlying(type))
                    type = underlying;
            }
            else if (parent != nullptr && parent->is_condition() && parent->expression_count() == 3)
            {
                expression_t * other = parent->expression_at(1) == exp? parent->expression_at(2)
                                                                        : parent->expression_at(1);

                if (other != nullptr)
                {
                    __walk(other);

                    bool other_throws = other->this_family() == expression_family_t::checked
                                                && ((checked_expression_t *)other)->is_throw;
                    if (!other_throws)
                        type = other->get_type();
                }
            }

            if (type == nullptr || type->this_gtype() == gtype_t::uncertain || is_void_type(type))
            {
                ast_log(__cctx, exp, __c_t::throw_expression_untyped);
                return;
            }

            general_type_name_t type_name;
            name_unit_t system_unit(__to_name_of(_T("System")), nullptr);
            name_unit_t helper_unit(__to_name_of(_T("ThrowHelper")), nullptr);
            type_name.units.push_back(&system_unit);
            type_name.units.push_back(&helper_unit);

            type_t * helper = ::april::modules::compile::__ascertain_type(__cctx, __wctx, &type_name);
            if (helper == nullptr)
            {
                ast_log(__cctx, exp, __c_t::type_undefined, _T("System.ThrowHelper"));
                return;
            }

            arguments_t * arguments = __new_obj<arguments_t>();
            argument_t * argument = __new_obj<argument_t>();
            argument->expression = exp->expression();
            arguments->push_back(argument);

            auto * type_exp = __new_obj<system_expression_t<name_expression_t>>(helper);
            auto * name_exp = __new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("Throw")));
            auto * member = __new_obj<system_expression_t<binary_expression_t>>(
                operator_t::member_point, type_exp, name_exp
            );

            auto * call = __new_obj<system_expression_t<function_expression_t>>();
            call->set_namex(member);
            call->set_arguments(arguments);
            call->generic_args = __new_obj<generic_args_t>();

            generic_arg_t * generic_arg = __new_obj<generic_arg_t>();
            generic_arg->type_name = __new_obj<type_name_t>(type);
            call->generic_args->push_back(generic_arg);

            exp->set_expression(call);
            __walk(call);
        }

        // Walks a tuple literal: its items first, then the expression that makes it, for the type
        // that the context wants (the declared type of the variable that it is assigned to, the type of
        // a cast). A call, a return and the others tell it later (retarget), the tuple is
        // made of the types of its items until then.
        void __walk_tuple(tuple_expression_t * exp)
        {
            for (expression_t * item : *exp)
                __walk(item);

            type_t * target = pick_type_from_current_context(exp);
            if (target != nullptr && target->this_gtype() == gtype_t::uncertain)
                target = nullptr;

            // A collection expression has no natural type: it waits for the type that the context wants.
            if (exp->is_collection && target == nullptr)
                return;

            __lower_tuple(exp, target);
        }

        // Returns whether the expression is an argument of a call that is passed by out.
        bool __is_out_argument(expression_t * exp)
        {
            expression_t * parent = exp->parent;
            if (parent == nullptr)
                return false;

            expression_family_t family = parent->this_family();
            if (family != expression_family_t::function && family != expression_family_t::new_)
                return false;

            arguments_t * arguments = ((__arguments_expression_base_t *)parent)->arguments();
            if (arguments == nullptr)
                return false;

            for (argument_t * argument : *arguments)
            {
                if (argument->expression == exp)
                    return argument->atype == param_type_t::out;
            }

            return false;
        }

        // Returns the type System.ITuple, that has the method Create.
        type_t * __ituple_class()
        {
            general_type_name_t type_name;
            name_unit_t system_unit(__to_name_of(_T("System")), nullptr);
            name_unit_t ituple_unit(__to_name_of(_T("ITuple")), nullptr);
            type_name.units.push_back(&system_unit);
            type_name.units.push_back(&ituple_unit);

            return ::april::modules::compile::__ascertain_type(__cctx, __wctx, &type_name);
        }

        // Makes the name of the string.
        name_t __to_name_of(const char_t * s)
        {
            return name_t(__SPool.to_sid(s));
        }

        // Returns the class System.Collections.CollectionExpression, that has the functions that a collection expression calls.
        type_t * __collection_expression_class()
        {
            return __collections_type_of(_T("CollectionExpression"), {});
        }

        // Returns the type System.Collections.<name><args>, null when it is not in the library.
        type_t * __collections_type_of(const char_t * name, const std::vector<type_t *> & args)
        {
            general_type_name_t type_name;
            name_unit_t system_unit(__to_name_of(_T("System")), nullptr);
            name_unit_t collections_unit(__to_name_of(_T("Collections")), nullptr);
            name_unit_t class_unit(__to_name_of(name), nullptr);
            type_name.units.push_back(&system_unit);
            type_name.units.push_back(&collections_unit);
            type_name.units.push_back(&class_unit);

            generic_args_t generic_args;
            std::vector<generic_arg_t> holders(args.size());
            for (size_t index = 0; index < args.size(); index++)
            {
                holders[index].type_name = __new_obj<type_name_t>(args[index]);
                generic_args.push_back(&holders[index]);
            }

            if (!args.empty())
                class_unit.args = &generic_args;

            return ::april::modules::compile::__ascertain_type(__cctx, __wctx, &type_name);
        }

        // Makes the call of a function of CollectionExpression: With<T, E>(collection, item).
        expression_t * __collection_call(type_t * helper, const char_t * function, const std::vector<type_t *> & generics,
                                                                            const std::vector<expression_t *> & values)
        {
            arguments_t * arguments = __new_obj<arguments_t>();
            for (expression_t * value : values)
            {
                argument_t * argument = __new_obj<argument_t>();
                argument->expression = value;
                arguments->push_back(argument);
            }

            auto * type_exp = __new_obj<system_expression_t<name_expression_t>>(helper);
            auto * name_exp = __new_obj<system_expression_t<name_expression_t>>(__to_name_of(function));
            auto * member = __new_obj<system_expression_t<binary_expression_t>>(operator_t::member_point, type_exp, name_exp);

            auto * call = __new_obj<system_expression_t<function_expression_t>>();
            call->set_namex(member);
            call->set_arguments(arguments);

            // (The types are inferred when none is given.)
            if (!generics.empty())
                call->generic_args = __new_obj<generic_args_t>();

            for (type_t * generic : generics)
            {
                generic_arg_t * generic_arg = __new_obj<generic_arg_t>();
                generic_arg->type_name = __new_obj<type_name_t>(generic);
                call->generic_args->push_back(generic_arg);
            }

            return call;
        }

        // Makes the expression that a collection expression is for the type that the context wants:
        //   List<Int32> l = [1, ..a, 3];   ->   With(WithRange(With(new List<Int32>(), 1), a), 3)    (the functions of System.Collections.CollectionExpression)
        //   Int32[] r = [1, 2];            ->   ToArray(With(With(new List<Int32>(), 1), 2))
        // The collection that is made is a list (that is converted to an array, or to a Span), a List<E> that the type is assigned from (IEnumerable<E>,
        // IList<E>, ...), or the type itself: a class that has a constructor without params and is an ICollection<E> (HashSet<E>, ...); the items that are
        // pairs (k: v) make a Dictionary<K, V>, or the type itself.
        void __lower_collection(tuple_expression_t * exp, type_t * target)
        {
            exp->target = target;
            exp->lowered = nullptr;

            if (target == nullptr || target->this_gtype() == gtype_t::uncertain)
                return;

            type_t * type = target;
            if (type_t * underlying = get_nullable_underlying(type); underlying != nullptr)
                type = underlying;

            xpool_t & xpool = __XPool;
            bool has_pairs = false;
            for (auto kind : exp->item_kinds)
                has_pairs = has_pairs || kind == tuple_expression_t::item_kind_t::key;

            type_t * element = nullptr;     // E
            type_t * key = nullptr;         // K, V (the pairs)
            type_t * value = nullptr;
            type_t * make = nullptr;        // The collection that is made.
            bool to_array = false;

            const char_t * reason = _T("it is not a collection");
            if (!has_pairs && type->this_gtype() == gtype_t::generic && ((generic_type_t *)type)->args.size() == 2)
                reason = _T("the items of a dictionary are pairs (key: value)");

            if (type->this_gtype() == gtype_t::array)
            {
                if (has_pairs)
                {
                    reason = _T("an array has no pairs");
                }
                else
                {
                    element = ((array_type_t *)type)->element_type;
                    to_array = true;
                }
            }
            else if (type->this_gtype() == gtype_t::generic)
            {
                generic_type_t * generic = (generic_type_t *)type;
                name_t template_name = generic->template_->get_name();

                if (!has_pairs && generic->args.size() == 1
                        && (template_name == __to_name_of(_T("Span")) || template_name == __to_name_of(_T("ReadOnlySpan"))))
                {
                    element = generic->args[0];
                    to_array = true;
                }
                else if (!has_pairs && generic->args.size() == 1)
                {
                    type_collection_t list_args;
                    list_args.push_back(generic->args[0]);

                    general_type_t * list_template = xpool.get_list_type();
                    type_t * list_type = list_template == nullptr? nullptr : xpool.new_generic_type(list_template, list_args, nullptr);
                    __wctx.commit_types();

                    element = generic->args[0];
                    if (list_type != nullptr && is_type_compatible(list_type, type))
                        make = list_type;
                    else
                        make = type;
                }
                else if (has_pairs && generic->args.size() == 2)
                {
                    key = generic->args[0];
                    value = generic->args[1];
                    make = type;

                    // IDictionary<K, V>, IReadOnlyDictionary<K, V>: a Dictionary<K, V>.
                    if (type->this_ttype() == ttype_t::interface_)
                    {
                        type_t * dictionary = __collections_type_of(_T("Dictionary"), { key, value });
                        make = dictionary != nullptr && is_type_compatible(dictionary, type)? dictionary : nullptr;
                    }
                }
            }

            bool pair_items = key != nullptr;
            if (element == nullptr && !pair_items)
            {
                ast_log(__cctx, exp, __c_t::collection_target_invalid, target, reason);
                return;
            }

            if (pair_items && make == nullptr)
            {
                ast_log(__cctx, exp, __c_t::collection_target_invalid, target, _T("it is not a dictionary"));
                return;
            }

            // The collection that is made of an array, or a Span: a list.
            if (to_array)
            {
                type_collection_t list_args;
                list_args.push_back(element);

                make = xpool.new_generic_type(xpool.get_list_type(), list_args, nullptr);
                __wctx.commit_types();
            }

            type_t * helper = __collection_expression_class();
            if (helper == nullptr)
            {
                ast_log(__cctx, exp, __c_t::type_undefined, _T("System.Collections.CollectionExpression"));
                return;
            }

            arguments_t * no_arguments = __new_obj<arguments_t>();

            auto * new_exp = __new_obj<system_expression_t<new_expression_t>>();
            new_exp->type_name = __new_obj<type_name_t>(make);
            new_exp->set_arguments(no_arguments);
            new_exp->parent = exp;

            __walk(new_exp);

            new_exp->constructor = find_constructor(__cctx, make, no_arguments);
            if (new_exp->constructor == nullptr)
            {
                ast_log(__cctx, exp, __c_t::collection_target_invalid, target, _T("it has no constructor without params"));
                return;
            }

            expression_t * current = new_exp;

            // A set (HashSet<E>) is added to by its own Add: it tells whether the item was added.
            bool is_set = false;
            if (!pair_items && !to_array && element != nullptr)
            {
                type_t * collection_type = __collections_type_of(_T("ICollection"), { element });
                type_t * set_type = __collections_type_of(_T("ISet"), { element });
                bool is_collection = collection_type != nullptr && is_type_compatible(make, collection_type);
                is_set = !is_collection && set_type != nullptr && is_type_compatible(make, set_type);

                if (!is_collection && !is_set)
                {
                    ast_log(__cctx, exp, __c_t::collection_target_invalid, target, _T("it is not an ICollection<E>, nor an ISet<E>"));
                    return;
                }
            }
            else if (pair_items)
            {
                type_t * dictionary_type = __collections_type_of(_T("IDictionary"), { key, value });
                if (dictionary_type == nullptr || !is_type_compatible(make, dictionary_type))
                {
                    ast_log(__cctx, exp, __c_t::collection_target_invalid, target, _T("it is not an IDictionary<K, V>"));
                    return;
                }
            }

            for (size_t index = 0, count = exp->expression_count(); index < count; index++)
            {
                typedef tuple_expression_t::item_kind_t __kind_t;

                expression_t * item = exp->expression_at(index);
                __kind_t kind = index < exp->item_kinds.size()? exp->item_kinds[index] : __kind_t::value;

                // A collection expression, or a tuple, that is an item is made for the type of the item.
                type_t * item_type = kind == __kind_t::key? key : kind == __kind_t::pair_value? value : element;
                if (kind != __kind_t::spread && item_type != nullptr && item->this_family() == expression_family_t::tuple)
                    retarget(item, item_type);

                switch (kind)
                {
                    case __kind_t::value:
                        current = __collection_call(helper, is_set? _T("WithSet") : _T("With"), { make, element }, { current, item });
                        break;

                    case __kind_t::spread:
                        if (pair_items)
                            current = __collection_call(helper, _T("WithPairs"), { make, key, value }, { current, item });
                        else
                            current = __collection_call(helper, is_set? _T("WithSetRange") : _T("WithRange"), { make, element }, { current, item });

                        break;

                    case __kind_t::key:
                        // The key, and the value that follows it.
                        if (index + 1 < count)
                        {
                            expression_t * item_value = exp->expression_at(index + 1);
                            if (item_value->this_family() == expression_family_t::tuple)
                                retarget(item_value, value);

                            current = __collection_call(helper, _T("WithPair"), { make, key, value }, { current, item, item_value });
                        }

                        break;

                    case __kind_t::pair_value:
                        continue;
                }

                __walk(current);
            }

            if (to_array)
            {
                current = __collection_call(helper, _T("ToArray"), { element }, { current });
                __walk(current);
            }

            current->parent = exp;
            exp->lowered = current;
        }

        // Makes the expression that makes the tuple: new Tuple<..>(items) for a struct,
        // ITuple.Create<..>(items) for a reference type.
        void __lower_tuple(tuple_expression_t * exp, type_t * target)
        {
            if (exp->is_collection)
            {
                __lower_collection(exp, target);
                return;
            }

            xpool_t & xpool = __XPool;
            size_t count = exp->expression_count();

            type_t * type = target;
            if (type != nullptr)
            {
                if (type_t * underlying = get_nullable_underlying(type); underlying != nullptr)
                    type = underlying;
            }

            // The target tells the kind of the tuple, and the types of the items.
            bool by_ref = false, has_item_types = false;
            type_collection_t types;

            if (type != nullptr && type->this_gtype() == gtype_t::generic)
            {
                generic_type_t * generic_type = (generic_type_t *)type;
                general_type_t * template_ = generic_type->template_;

                if (template_ == xpool.get_tuple_type() || template_ == xpool.get_ituple_type())
                {
                    by_ref = template_ == xpool.get_ituple_type();

                    if (generic_type->args.size() != count)
                    {
                        ast_log(__cctx, exp, __c_t::tuple_item_count_mismatch, count, target);
                        return;
                    }

                    for (type_t * arg : generic_type->args) types.push_back(arg);
                    has_item_types = true;
                }
            }

            // A reference that is not a tuple (Object, ITuple): the tuple is made in the heap.
            if (!has_item_types && type != nullptr && type->this_gtype() != gtype_t::uncertain
                    && can_be_null(type))
                by_ref = true;

            for (size_t index = 0; index < count; index++)
            {
                expression_t * item = exp->expression_at(index);

                if (has_item_types)
                {
                    // A tuple that is an item is made for the type of the item.
                    if (item->this_family() == expression_family_t::tuple)
                        __lower_tuple((tuple_expression_t *)item, types[index]);
                }
                else
                {
                    type_t * item_type = get_expression_type(__cctx, item);
                    if (item_type == nullptr || is_null(item_type))
                    {
                        ast_log(__cctx, item, __c_t::tuple_item_undetermined, index + 1);
                        return;
                    }

                    types.push_back(item_type);
                }
            }

            arguments_t * arguments = __new_obj<arguments_t>();
            for (expression_t * item : *exp)
            {
                argument_t * argument = __new_obj<argument_t>();
                argument->expression = item;
                arguments->push_back(argument);
            }

            exp->target = target;

            if (!by_ref)
            {
                type_t * tuple_type = xpool.new_generic_type(xpool.get_tuple_type(), types, nullptr);
                __wctx.commit_types();

                auto * new_exp = __new_obj<system_expression_t<new_expression_t>>();
                new_exp->type_name = __new_obj<type_name_t>(tuple_type);
                new_exp->set_arguments(arguments);
                new_exp->parent = exp;
                exp->lowered = new_exp;

                __walk(new_exp);

                new_exp->constructor = find_constructor(__cctx, tuple_type, arguments);
                if (new_exp->constructor == nullptr)
                {
                    ast_log(__cctx, exp, __c_t::type_constructor_not_match, tuple_type,
                                                        to_arg_types_str(__cctx, arguments));
                    return;
                }

                convert_arguments(__cctx, __wctx, arguments, new_exp->constructor);
                return;
            }

            type_t * ituple = __ituple_class();
            if (ituple == nullptr)
            {
                ast_log(__cctx, exp, __c_t::type_undefined, _T("System.ITuple"));
                return;
            }

            auto * type_exp = __new_obj<system_expression_t<name_expression_t>>(ituple);
            auto * name_exp = __new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("Create")));
            auto * member = __new_obj<system_expression_t<binary_expression_t>>(
                operator_t::member_point, type_exp, name_exp
            );

            auto * call = __new_obj<system_expression_t<function_expression_t>>();
            call->set_namex(member);
            call->set_arguments(arguments);
            call->generic_args = __new_obj<generic_args_t>();

            for (type_t * item_type : types)
            {
                generic_arg_t * generic_arg = __new_obj<generic_arg_t>();
                generic_arg->type_name = __new_obj<type_name_t>(item_type);
                call->generic_args->push_back(generic_arg);
            }

            call->parent = exp;
            exp->lowered = call;

            __walk(call);
        }

        // Avoid to walk expression.
        // The variable of the scope that has the name; null when there is no scope (the code that is not in a method: it is in a file that has errors), or no variable.
        X_NO_INLINE variable_t * __lookup_variable(const name_t & name)
        {
            variable_region_t * volatile region = __region;
            return region == nullptr? nullptr : region->get(name);
        }

        void __avoid_walk(expression_t * exp)
        {
            if (exp != nullptr)
                exp->walked = true;
        }

        // Enums expression.
        void __each(expression_t * exp)
        {
            each_expression(exp, [this](expression_t * exp0) { __walk(exp0); return true; });
        }

        // Walks name expression.
        void __walk_name(name_expression_t * name_exp)
        {
            if (name_exp->expression_type != name_expression_type_t::__default__)
                return;

            // out _ : the argument is a discard, a variable of the type of the param that nothing reads.
            if (name_exp->declare_type_name == nullptr && name_exp->name == __to_name_of(_T("_"))
                    && __is_out_argument(name_exp))
            {
                static int discard_count = 0;

                name_exp->declare_type_name = __new_obj<type_name_t>(uncertain_type_t::instance());
                name_exp->name = __to_name_of(_F(_T("__discard%1%"), ++discard_count).c_str());
            }

            // A name that declares a variable: out int value, o is string s.
            if (name_exp->declare_type_name != nullptr)
            {
                __walk_declaration(name_exp);
                return;
            }

            name_t name = name_exp->name;

            variable_t * variable;
            if (__region != nullptr && (variable = __region->get(name)) != nullptr)
            {
                // ref Int32 r = ref x; : r is x.
                variable = ref_alias_of(variable);

                if (variable->this_type() == variable_type_t::method
                        && ((method_variable_t *)variable)->method->is_lambda)
                {
                    // The name of a lambda is that of its method, nothing else has it.
                    name_exp->set(variable);
                }
                else if (variable->this_type() == variable_type_t::method)
                {
                    type_t * context_type;

                    type_t * host_type = ((method_variable_t *)variable)->method->host_type;
                    method_t * method = __pick_method_from_current_context(
                        host_type, name_exp, &context_type
                    );

                    if (method != nullptr)
                    {
                        _A(method->variable != nullptr);
                        name_exp->set(method->variable);
                    }
                    else
                    {
                        if (context_type != nullptr)
                        {
                            ast_log(__cctx, name_exp, __c_t::cannot_find_method_with_prototype,
                                                    __to_method_prototype(context_type));
                        }
                        else
                        {
                            // If context_type is not nullptr, maybe it's defined by var.
                            // TODO: need check duplicated methods.
                            name_exp->set(variable);
                        }
                    }
                }
                else if (__is_name_of_own_type(name_exp, variable) && __walk_type(name_exp))
                {
                    // Encoding.UTF8 where Encoding is a property of the type Encoding: the type, as the member is static.
                }
                else
                {
                    name_exp->set(variable);

                    // The names of the local variables of the method that does the work of an
                    // iterator are the fields of the state object.
                    method_t * current = __wctx.current_method();
                    if (variable->this_type() == variable_type_t::local
                            && current != nullptr && current->iterator_info != nullptr)
                    {
                        ((iterator_info_t *)current->iterator_info)->refs.push_back(name_exp);
                    }
                }
            }
            else
            {
                if (!__walk_inherited_field(name_exp) && !__walk_type(name_exp) && !__walk_static_using_member(name_exp))
                {
                    // A local function that has type params is a method of the type: the variables of its method are not seen.
                    method_t * current = __wctx.current_method();
                    bool outer = current != nullptr && current->generic_local_outer != nullptr
                        && std::find(current->generic_local_outer->begin(), current->generic_local_outer->end(), name) != current->generic_local_outer->end();

                    if (outer)
                        ast_log(__cctx, name_exp, __c_t::generic_local_function_uses_variable, current->generic_local_name, name);
                    else
                        ast_log_root(__cctx, name_exp, __c_t::variable_undefined, name);
                }
            }
        }

        // The types of the `using static` of the document.
        std::vector<type_t *> __static_using_types()
        {
            std::vector<type_t *> types;

            document_t * document = __wctx.current_document();
            if (document == nullptr)
                return types;

            for (using_namespace_t * using_ns : document->all_using_namespaces())
            {
                if (!using_ns->is_static)
                    continue;

                const mname_t * mname = to_mname(using_ns->ns);
                if (mname == nullptr)
                    continue;

                general_type_name_t type_name;
                std::vector<name_unit_t> units;
                units.reserve(mname->part_count());

                for (size_t k = 0; k < mname->part_count(); k++)
                    units.emplace_back(name_t((*mname)[k]));

                for (name_unit_t & unit : units)
                    type_name.units.push_back(&unit);

                try
                {
                    if (type_t * type = ::april::modules::compile::__ascertain_type(__cctx, __wctx, &type_name); type != nullptr)
                        types.push_back(type);
                }
                catch (const logic_error_t<ascertain_type_error_t> &) { }
            }

            return types;
        }

        // A name that is a static field or property of a type of `using static` (PI of using static System.Math).
        bool __walk_static_using_member(name_expression_t * name_exp)
        {
            for (type_t * type : __static_using_types())
            {
                member_t * member = nullptr;

                try
                {
                    analyze_member_args_t args(member_type_t::all, name_exp->name);
                    member = type->get_member(args, true);
                }
                catch (const logic_error_t<common_error_code_t> &) { }

                if (member == nullptr)
                    continue;

                if (member->this_type() == member_type_t::field && ((field_t *)member)->is_static()
                        && ((field_t *)member)->variable != nullptr)
                {
                    name_exp->set(((field_t *)member)->variable);
                    return true;
                }

                if (member->this_type() == member_type_t::property && ((property_t *)member)->is_static()
                        && ((property_t *)member)->variable != nullptr)
                {
                    name_exp->set(((property_t *)member)->variable);
                    return true;
                }
            }

            return false;
        }

        // A call of a name that is a static method of a type of `using static` (Abs(x) of using static System.Math): the method is looked
        // for in that type.
        bool __walk_static_using_method(name_t name, function_expression_t * function_exp)
        {
            atypes_t atypes;
            if (function_exp->arguments() != nullptr)
                __fill_atypes(__cctx, atypes, function_exp->arguments());

            for (type_t * type : __static_using_types())
            {
                analyze_member_args_t args(member_type_t::method, name, &atypes, function_exp->generic_args);
                args.throw_on_not_found = true;

                try
                {
                    method_t * method = (method_t *)type->get_member(args, false);
                    if (method == nullptr || !method->is_static())
                        continue;
                }
                catch (const method_compare_error_t &) { continue; }
                catch (const logic_error_t<common_error_code_t> &) { continue; }

                __walk_method(type, name, function_exp);
                return true;
            }

            return false;
        }

        // A field or a property that has the name of its type (Encoding Encoding), where the name is the left of a member that is static
        // in the type: the name is the type.
        bool __is_name_of_own_type(name_expression_t * name_exp, variable_t * variable)
        {
            if (variable->this_type() != variable_type_t::field && variable->this_type() != variable_type_t::property)
                return false;

            expression_t * parent = name_exp->parent;
            if (parent == nullptr || parent->this_family() != expression_family_t::binary
                    || ((binary_expression_t *)parent)->op() != operator_t::member_point
                    || ((binary_expression_t *)parent)->exp1() != name_exp)
                return false;

            type_t * type = variable->get_type();
            if (type == nullptr || type->this_gtype() != gtype_t::general
                    || ((general_type_t *)type)->name != name_exp->name)
                return false;

            // The member that follows: a name (T.Field) or a call (T.Method()).
            expression_t * right = ((binary_expression_t *)parent)->exp2();
            name_expression_t * member_name = nullptr;

            if (right != nullptr && right->this_family() == expression_family_t::name)
                member_name = (name_expression_t *)right;
            else if (right != nullptr && right->this_family() == expression_family_t::function
                    && ((function_expression_t *)right)->namex != nullptr
                    && ((function_expression_t *)right)->namex->this_family() == expression_family_t::name)
                member_name = (name_expression_t *)((function_expression_t *)right)->namex;

            if (member_name == nullptr)
                return false;

            members_t members;
            type->get_all_members(members);

            bool has_static = false, has_instance = false;
            for (member_t * member : members)
            {
                if (member->get_name() != member_name->name)
                    continue;

                if (member->is_static())
                    has_static = true;
                else
                    has_instance = true;
            }

            return has_static && !has_instance;
        }

        // A name that is a field of a base class: the field of this.
        bool __walk_inherited_field(name_expression_t * name_exp)
        {
            type_t * current = __wctx.current_type();
            if (current == nullptr)
                return false;

            method_t * method = __wctx.current_method();

            for (type_t * type = current->get_base_type(); type != nullptr;
                                                          type = type->get_base_type())
            {
                // A base type that is generic (Base<T> of Derived<T>): its field has the types of
                // the arguments (the T of Derived<T>), the type finds it like this.Value does.
                if (type->this_gtype() == gtype_t::generic)
                {
                    member_t * member = nullptr;

                    try
                    {
                        analyze_member_args_t args(member_type_t::all, name_exp->name);
                        member = type->get_member(args, true);
                    }
                    catch (const logic_error_t<common_error_code_t> &)
                    {
                    }

                    if (member == nullptr)
                        continue;

                    if (member->this_type() == member_type_t::property)
                    {
                        property_t * property = (property_t *)member;
                        if (property->variable == nullptr
                                || to_access_value(property->decorate) == access_value_t::private_
                                || (method != nullptr && method->is_static()
                                                                && !property->is_static()))
                            continue;

                        name_exp->set(property->variable);
                        return true;
                    }

                    if (member->this_type() != member_type_t::field)
                        continue;

                    field_t * field = (field_t *)member;
                    if (field->variable == nullptr
                            || to_access_value(field->decorate) == access_value_t::private_
                            || (method != nullptr && method->is_static() && !field->is_static()))
                        continue;

                    name_exp->set(field->variable);
                    return true;
                }

                if (type->this_gtype() != gtype_t::general)
                    continue;

                for (field_t * field : ((general_type_t *)type)->fields)
                {
                    if (field->name != name_exp->name || field->variable == nullptr)
                        continue;

                    if (to_access_value(field->decorate) == access_value_t::private_)
                        continue;

                    if (method != nullptr && method->is_static() && !field->is_static())
                        continue;

                    name_exp->set(field->variable);
                    return true;
                }

                // A property of the base type (static or not).
                for (property_t * property : ((general_type_t *)type)->properties)
                {
                    if (property->name != name_exp->name || property->variable == nullptr)
                        continue;

                    if (to_access_value(property->decorate) == access_value_t::private_)
                        continue;

                    if (method != nullptr && method->is_static() && !property->is_static())
                        continue;

                    name_exp->set(property->variable);
                    return true;
                }

                // An event of the base type: E += H; in the derived type is this.E += H;.
                for (event_t * event : ((general_type_t *)type)->events)
                {
                    if (event->name != name_exp->name || event->variable == nullptr)
                        continue;

                    if (to_access_value(event->decorate) == access_value_t::private_)
                        continue;

                    if (method != nullptr && method->is_static() && !event->is_static())
                        continue;

                    name_exp->set(event->variable);
                    return true;
                }
            }

            return false;
        }

        // Walks name_unit expression.
        void __walk_name_unit(name_unit_expression_t * name_unit_exp)
        {
            if (!__walk_type(name_unit_exp))
            {
                ast_log_root(__cctx, name_unit_exp, __c_t::type_undefined, name_unit_exp);
            }
        }

        // o is var v: the type of v is the type of o.
        void __walk_is_var(binary_expression_t * is_exp)
        {
            expression_t * right = is_exp->exp2();
            if (right == nullptr || right->this_family() != expression_family_t::name)
                return;

            name_expression_t * declared = (name_expression_t *)right;
            if (declared->declare_type_name == nullptr || declared->declare_type_name->type == nullptr
                    || declared->declare_type_name->type->this_gtype() != gtype_t::uncertain)
                return;

            expression_t * left = is_exp->exp1();
            __walk(left);

            type_t * type = left->get_type();
            if (type == nullptr)
                return;

            declared->declare_type_name->type = type;
            declared->declare_var_pattern = true;
        }

        // Walks a name that declares a variable: it is defined in the region of the expression,
        // the names that follow it are those of the variable.
        void __walk_declaration(name_expression_t * name_exp)
        {
            variable_defination_t vd(__cctx, __wctx, (object_t *)name_exp);
            vd.use_own_slot();

            local_variable_t * variable = vd.define_local(
                name_exp->declare_type_name, name_exp->name, false, nullptr, (object_t *)name_exp
            );

            if (variable == nullptr)
                return;

            name_exp->set(variable);

            // The local variables of the method that does the work of an iterator are the fields
            // of the state object.
            method_t * current = __wctx.current_method();
            if (current != nullptr && current->iterator_info != nullptr)
                ((iterator_info_t *)current->iterator_info)->refs.push_back(name_exp);
        }

        // ---- a[^1], a[i], a[1..3], a[r]: the position of an item (System.Index) or of the items (System.Range). The syntax is that of the language
        // `ranges`; the compiler tells what it is by the types.

        // Returns the type System.<name>, null when it is not in the library.
        type_t * __system_type_of(const char_t * name)
        {
            general_type_name_t type_name;
            name_unit_t system_unit(__to_name_of(_T("System")), nullptr);
            name_unit_t class_unit(__to_name_of(name), nullptr);
            type_name.units.push_back(&system_unit);
            type_name.units.push_back(&class_unit);

            return ::april::modules::compile::__ascertain_type(__cctx, __wctx, &type_name);
        }

        // What the type is: 1 is System.Index, 2 is System.Range, 0 is any other type.
        int __position_kind(type_t * type)
        {
            if (type == nullptr || type->this_gtype() != gtype_t::general)
                return 0;

            if (type == __system_type_of(_T("Index")))
                return 1;

            if (type == __system_type_of(_T("Range")))
                return 2;

            return 0;
        }

        // Whether an expression can be evaluated twice: it does nothing when it is evaluated (a name, a constant, a member, an index, an
        // operator that is not an assignment, and the range 1..3 that is a call that makes a value).
        bool __is_pure(expression_t * exp)
        {
            if (exp == nullptr)
                return true;

            switch (exp->this_family())
            {
                case expression_family_t::name:
                case expression_family_t::cvalue:
                case expression_family_t::this_:
                    return true;

                case expression_family_t::unitary: {
                    operator_t op = ((unitary_expression_t *)exp)->op();
                    if (op == operator_t::left_increment || op == operator_t::left_decrement
                            || op == operator_t::right_increment || op == operator_t::right_decrement)
                        return false;
                }   break;

                case expression_family_t::binary: {
                    const operator_property_t * property = get_system_operator_property(((binary_expression_t *)exp)->op());
                    if (property != nullptr && property->is_assign)
                        return false;
                }   break;

                case expression_family_t::index:
                    break;

                case expression_family_t::function: {
                    // 1..3, ^k.
                    if (dynamic_cast<index_range_ast_node_t *>(exp) == nullptr)
                        return false;

                    arguments_t * arguments = ((function_expression_t *)exp)->arguments();
                    if (arguments != nullptr)
                    {
                        for (argument_t * argument : *arguments)
                        {
                            if (argument != nullptr && !__is_pure(argument->expression))
                                return false;
                        }
                    }

                    return true;
                }

                default:
                    return false;
            }

            for (size_t index = 0, count = exp->expression_count(); index < count; index++)
            {
                if (!__is_pure(exp->expression_at(index)))
                    return false;
            }

            return true;
        }

        // Whether the compiler has the functions of System.RangeHelper for the type (they evaluate the object once): an array, a string, a list, a Span.
        bool __is_position_builtin(type_t * type)
        {
            if (is_array(type))
                return true;

            xpool_t & xpool = __XPool;
            if (type == xpool.get_string_type())
                return true;

            if (type->this_gtype() != gtype_t::generic)
                return false;

            generic_type_t * generic = (generic_type_t *)type;
            if (generic->args.size() != 1)
                return false;

            name_t template_name = generic->template_->get_name();
            return generic->template_ == xpool.get_list_type()
                || template_name == __to_name_of(_T("Span")) || template_name == __to_name_of(_T("ReadOnlySpan"));
        }

        // The name of the member that tells how many items an object has (Length, or Count): null when it has neither.
        name_t __count_member_of(type_t * type)
        {
            // (An array has Length, its Count is that of an interface that is not public.)
            if (is_array(type))
                return __to_name_of(_T("Length"));

            for (const char_t * text : { _T("Length"), _T("Count") })
            {
                name_t name = __to_name_of(text);

                analyze_member_args_t args(member_type_t::property, name);
                if (type->get_member(args, true) != nullptr)
                    return name;
            }

            return name_t::null;
        }

        // Whether the object has a method of the name.
        bool __has_method(type_t * type, name_t name)
        {
            analyze_members_args_t args(member_type_t::method, name);
            type->get_members(args);

            return !args.out_members.empty();
        }

        // Whether the expression is what an assignment, or ++, or -- changes.
        bool __is_assign_target(expression_t * exp)
        {
            expression_t * parent = exp->parent;
            if (parent == nullptr)
                return false;

            if (parent->this_family() == expression_family_t::binary)
            {
                binary_expression_t * binary = (binary_expression_t *)parent;
                const operator_property_t * property = get_system_operator_property(binary->op());
                return property != nullptr && property->is_assign && binary->exp1() == exp;
            }

            if (parent->this_family() == expression_family_t::unitary)
            {
                operator_t op = ((unitary_expression_t *)parent)->op();
                return op == operator_t::left_increment || op == operator_t::left_decrement
                    || op == operator_t::right_increment || op == operator_t::right_decrement;
            }

            return false;
        }

        // The member of an object: object.name .
        expression_t * __member_of(expression_t * object, expression_t * member)
        {
            return __new_obj<system_expression_t<binary_expression_t>>(operator_t::member_point, object, member);
        }

        // The call of a method of an object: object.name(values) .
        expression_t * __method_call_of(expression_t * object, const char_t * name, const std::vector<expression_t *> & values)
        {
            arguments_t * arguments = __new_obj<arguments_t>();
            for (expression_t * value : values)
            {
                argument_t * argument = __new_obj<argument_t>();
                argument->expression = value;
                arguments->push_back(argument);
            }

            auto * call = __new_obj<system_expression_t<function_expression_t>>();
            call->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name_of(name)));
            call->set_arguments(arguments);

            return __member_of(object, call);
        }

        // Walks an index that has a position as its argument: a[^1], a[1..3], a[i] (i is an Index), a[r] (r is a Range). Returns false when the
        // index is an ordinary one: the type has an indexer that takes the position (this[Index], this[Range]).
        //
        //   a[^k]    a[i]  ->  a[RangeHelper.Offset(i, a.Length)]      an indexer of Int32 that the type has (Length, or Count, tells how many items)
        //   a[1..3]  a[r]  ->  RangeHelper.Slice(a, r)                 an array, a string, a list, a Span
        //                      a.Slice(RangeHelper.Start(r, a.Length), RangeHelper.Count(r, a.Length))     a type that has the method Slice(start, count)
        // The object, and the range, are evaluated twice by the second forms of a type of the code: they must not do anything.
        bool __walk_position_index(index_expression_t * index_exp, expression_t * body_exp, type_t * body_type, arguments_t * arguments)
        {
            if (arguments == nullptr || arguments->size() != 1)
                return false;

            argument_t * argument = (*arguments)[0];
            if (argument == nullptr || argument->expression == nullptr || argument->atype != param_type_t::__default__)
                return false;

            expression_t * position = argument->expression;
            int kind = __position_kind(position->get_type());
            if (kind == 0)
                return false;

            // The type takes the position itself: this[Index], this[Range].
            if (!is_array(body_type))
            {
                atypes_t atypes;
                __fill_atypes(__cctx, atypes, arguments);

                analyze_member_args_t args(member_type_t::property, name_t::null, &atypes);
                if (body_type->get_member(args, true) != nullptr)
                    return false;
            }

            const char_t * what = kind == 1? _T("an index from the end") : _T("a range");
            type_t * helper = __system_type_of(_T("RangeHelper"));
            if (helper == nullptr)
            {
                ast_log(__cctx, index_exp, __c_t::type_undefined, _T("System.RangeHelper"));
                return true;
            }

            bool built_in = __is_position_builtin(body_type);
            bool pure = __is_pure(body_exp);

            expression_t * body_parent = body_exp->parent;
            expression_t * position_parent = position->parent;

            auto restore = [&]() {
                body_exp->parent = body_parent;
                position->parent = position_parent;
            };

            // The expression that tells how many items the object has.
            auto count_of = [&](name_t member) -> expression_t * {
                return __member_of(body_exp, __new_obj<system_expression_t<name_expression_t>>(member));
            };

            if (kind == 2)
            {
                if (built_in)
                {
                    index_exp->lowered = __collection_call(helper, _T("Slice"), {}, { body_exp, position });
                }
                else
                {
                    name_t count_name = __count_member_of(body_type);
                    if (count_name == name_t::null || !__has_method(body_type, __to_name_of(_T("Slice"))))
                    {
                        ast_log(__cctx, index_exp, __c_t::position_not_supported, body_type->to_prototype(), what,
                                _T("it has no indexer of a Range, or no method Slice(start, count) with Length or Count"));
                        return true;
                    }

                    if (!pure || !__is_pure(position))
                    {
                        ast_log(__cctx, index_exp, __c_t::position_evaluated_twice, what);
                        return true;
                    }

                    expression_t * start = __collection_call(helper, _T("Start"), {}, { position, count_of(count_name) });
                    expression_t * count = __collection_call(helper, _T("Count"), {}, { position, count_of(count_name) });
                    index_exp->lowered = __method_call_of(body_exp, _T("Slice"), { start, count });
                }

                if (__is_assign_target(index_exp))
                {
                    ast_log(__cctx, index_exp, __c_t::position_not_assignable, what);
                    restore();
                    return true;
                }
            }
            else if (!pure)
            {
                // A call, or any other expression that does something: it is evaluated once, by the functions of the compiler (they only read).
                if (!built_in)
                {
                    ast_log(__cctx, index_exp, __c_t::position_evaluated_twice, what);
                    return true;
                }

                index_exp->lowered = __collection_call(helper, _T("At"), {}, { body_exp, position });

                if (__is_assign_target(index_exp))
                {
                    ast_log(__cctx, index_exp, __c_t::position_not_assignable, what);
                    restore();
                    return true;
                }
            }
            else
            {
                name_t count_name = __count_member_of(body_type);
                if (count_name == name_t::null)
                {
                    ast_log(__cctx, index_exp, __c_t::position_not_supported, body_type->to_prototype(), what,
                            _T("it has no indexer of an Index, and no Length or Count"));
                    return true;
                }

                // a[i] is a[RangeHelper.Offset(i, a.Length)]: the object is that of the index, an array is indexed by the offset.
                expression_t * offset = __collection_call(helper, _T("Offset"), {}, { position, count_of(count_name) });
                argument->expression = offset;
                offset->parent = index_exp;

                __walk(offset);
                body_exp->parent = body_parent;

                return false;
            }

            expression_t * lowered = index_exp->lowered;
            lowered->parent = index_exp;
            __walk(lowered);

            restore();

            // The items of a struct are those of a call that is the object of a member (a[1..3].Count): the struct is not made as an object of the member
            // of an index, the type has an indexer of a Range for it.
            type_t * result = lowered->get_type();
            if (kind == 2 && result != nullptr && !is_ref_type(result))
            {
                ast_log(__cctx, index_exp, __c_t::position_not_supported, body_type->to_prototype(), what,
                        _T("the result of Slice is a struct: the type has an indexer of a Range (this[Range]) for it"));
            }

            return true;
        }

        // Walks index expression.
        void __walk_index(index_expression_t * index_exp)
        {
            expression_t * body_exp = index_exp->namex();
            __walk(body_exp);

            // The type of the object is not known when it has an error (m[0][0] where m[0] is not an array): it is told.
            type_t * body_type = body_exp->get_type();
            if (body_type == nullptr)
                return;

            // The object of ?[ is a reference.
            if (index_exp->null_conditional && !can_be_null(body_type))
            {
                ast_log(__cctx, index_exp, __c_t::null_conditional_wrong_type,
                                                                    body_type->to_prototype());
                return;
            }

            arguments_t * arguments = index_exp->arguments();
            __walk_arguments(arguments);

            // a[^1], a[1..3]
            if (__walk_position_index(index_exp, body_exp, body_type, arguments))
                return;

            if (is_array(body_type)) // array index
            {
                // An array of any dimension is read as an array of one dimension (the items are
                // in the order of the rows, it is its base type Array<T>), or by one index for each
                // dimension. It is not read as an array of more dimensions than it has.
                array_type_t * array_type = (array_type_t *)body_type;
                size_t index_count = arguments == nullptr? 0 : arguments->size();

                if (index_count != 1 && index_count != (size_t)array_type->dimension)
                {
                    ast_log(__cctx, index_exp, __c_t::array_index_count_mismatch,
                        array_type->to_prototype(), index_count,
                        array_type->dimension == 1? string_t(_T("1"))
                            : _F(_T("1 or %1%"), (int)array_type->dimension));

                    // The expression has its type, the errors that follow are not told.
                }

                index_exp->variable = __new_obj<array_index_variable_t>(
                    body_exp, ((array_type_t *)body_type)->element_type, arguments
                );
            }
            else   // property index
            {
                atypes_t atypes;
                __fill_atypes(__cctx, atypes, arguments);

                analyze_member_args_t args(member_type_t::property, name_t::null, &atypes);

                member_t * member = body_type->get_member(args, true);
                if (member == nullptr)
                {
                    ast_log(__cctx, index_exp, __c_t::property_index_undetermind, index_exp);
                    return;
                }

                _A(member->this_type() == member_type_t::property);
                property_t * property = (property_t *)member;

                // An implicit operator of the types converts an index to the type of the param of the indexer (a[0] of this[Dynamic index]).
                if (arguments != nullptr && property->params != nullptr)
                {
                    for (size_t k = 0, count = std::min((size_t)arguments->size(), (size_t)property->params->size()); k < count; k++)
                    {
                        type_t * param_type = property->params->at(k)->get_type();
                        if (param_type != nullptr && !is_generic_param(param_type) && !has_generic_params(param_type) && arguments->at(k)->atype == param_type_t::__default__)
                            arguments->at(k)->expression = insert_user_conversion(arguments->at(k)->expression, param_type);
                    }
                }

                index_exp->variable = __new_obj<property_index_variable_t>(
                    property, arguments
                );
            }
        }

        // Walks type.
        bool __walk_type(name_expression_t * name_exp)
        {
            type_t * type = this->__ascertain_type(name_exp->name, nullptr);

            if (type != nullptr)
            {
                __current_type = type;

                name_exp->set(type);
                return true;
            }

            return false;
        }

        // Walks type.
        bool __walk_type(name_unit_expression_t * name_unit_exp)
        {
            type_t * type = __ascertain_type(name_unit_exp->name, name_unit_exp->generic_args);
            if (type != nullptr)
            {
                name_unit_exp->set(type);
                return true;
            }

            return false;
        }

        // Asscertain type with specified name and generic arguments.
        type_t * __ascertain_type(name_t name, generic_args_t * generic_args)
        {
            type_t * type = ::april::modules::compile::__ascertain_type(
                __cctx, __wctx, name, generic_args
            );

            __wctx.commit_types();

            return type;
        }

        enum class __exp2_walked_t { yes, no };

        // Collects the names of a path: A.B.C . Returns false if it has other expressions.
        bool __collect_path_names(expression_t * exp, std::vector<name_t> & names)
        {
            if (exp->this_family() == expression_family_t::name)
            {
                name_expression_t * name_exp = (name_expression_t *)exp;
                if (name_exp->expression_type != name_expression_type_t::__default__
                        || name_exp->declare_type_name != nullptr)
                    return false;

                names.push_back(name_exp->name);
                return true;
            }

            if (exp->this_family() == expression_family_t::binary)
            {
                binary_expression_t * binary = (binary_expression_t *)exp;
                if (binary->op() != operator_t::member_point || binary->null_conditional
                        || binary->exp2()->this_family() != expression_family_t::name)
                    return false;

                return __collect_path_names(binary->exp1(), names)
                    && __collect_path_names(binary->exp2(), names);
            }

            return false;
        }

        // The object of a member is a type that has a namespace: Shapes.Circle.Count, the
        // object is the type.
        void __walk_qualified_type(binary_expression_t * exp)
        {
            expression_t * object = exp->exp1();
            if (object->this_family() != expression_family_t::binary)
                return;

            std::vector<name_t> names;
            if (!__collect_path_names(object, names) || names.size() < 2)
                return;

            // The first name is a variable or a type: the path is not a namespace.
            if (__region != nullptr && __region->get(names[0]) != nullptr)
                return;

            if (__ascertain_type(names[0], nullptr) != nullptr)
                return;

            general_type_name_t type_name;
            std::vector<name_unit_t> units;
            units.reserve(names.size());

            for (name_t name : names)
            {
                units.push_back(name_unit_t(name, nullptr));
                type_name.units.push_back(&units.back());
            }

            type_t * type = ::april::modules::compile::__ascertain_type(__cctx, __wctx, &type_name);
            __wctx.commit_types();

            if (type == nullptr)
                return;

            name_expression_t * type_exp = __new_obj<system_expression_t<name_expression_t>>(type);
            type_exp->parent = exp;
            exp->exps[0] = type_exp;
        }

        // Whether the type is the type of `dynamic` (System.Dynamic).
        static bool __is_dynamic_type(type_t * type)
        {
            return is_dynamic_type(type);
        }

        // A string constant.
        expression_t * __string_constant(name_t name)
        {
            return __new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(name.c_str()));
        }

        // The arguments of a call that has the name of the member first: Invoke("Name", arguments).
        arguments_t * __named_arguments(name_t name, arguments_t * arguments)
        {
            arguments_t * result = __new_obj<arguments_t>();

            argument_t * first = __new_obj<argument_t>();
            first->expression = __string_constant(name);
            result->push_back(first);

            if (arguments != nullptr)
            {
                for (argument_t * argument : *arguments)
                    result->push_back(argument);
            }

            return result;
        }

        // d.Name of a value of the type Dynamic (`dynamic`): the member is found when the program runs. It is read as the call d.GetMember("Name"), and it is
        // assigned, combined with an operator, incremented as the element d.Members["Name"] (the indexer of the view of the members, that gets and sets).
        bool __walk_dynamic_member(binary_expression_t * exp, expression_t * exp1, expression_t * exp2)
        {
            if (exp2->this_family() != expression_family_t::name)
                return false;

            type_t * type = get_expression_type(__cctx, exp1);
            if (!__is_dynamic_type(type))
                return false;

            name_t name = ((name_expression_t *)exp2)->name;
            if (name == name_t::null)
                return false;

            // A member of the type Dynamic itself (Members, Value, ...) is not a dynamic one.
            try
            {
                analyze_member_args_t args(member_type_t::all, name);
                if (type->get_member(args, true) != nullptr)
                    return false;
            }
            catch (const logic_error_t<common_error_code_t> &)
            {
                return false;
            }

            expression_t * parent = exp->parent;

            if (__is_assign_target(exp))
            {
                // d.Members
                auto * members = __new_obj<system_expression_t<binary_expression_t>>(
                    operator_t::member_point, exp1, __new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("Members")))
                );
                exp1->parent = members;

                // d.Members["Name"]
                auto * element = __new_obj<system_expression_t<index_expression_t>>();
                element->set_namex(members);
                arguments_t * arguments = __new_obj<arguments_t>();
                argument_t * key = __new_obj<argument_t>();
                key->expression = __string_constant(name);
                arguments->push_back(key);
                element->set_arguments(arguments);

                element->parent = parent;
                if (parent->this_family() == expression_family_t::binary)
                {
                    auto * binary = (binary_expression_t *)parent;
                    if (binary->exps[0] == exp)
                        binary->exps[0] = element;
                }
                else if (parent->this_family() == expression_family_t::unitary)
                {
                    ((unitary_expression_t *)parent)->exps[0] = element;
                }

                __walk(element);
                return true;
            }

            auto * function = __new_obj<system_expression_t<function_expression_t>>();
            function->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("GetMember"))));
            function->set_arguments(__named_arguments(name, nullptr));
            function->parent = exp;
            exp->exps[1] = function;

            __walk_function(function, type);
            return true;
        }

        // d is T, d as T, a switch on d: the type is tested on the value that d holds (d.Value), not on the struct Dynamic.
        expression_t * __dynamic_value_of(expression_t * exp)
        {
            return make_dynamic_value(exp);
        }

        void __unwrap_dynamic_operand(binary_expression_t * exp)
        {
            expression_t * left = exp->exp1();
            __walk(left);

            if (!__is_dynamic_type(get_expression_type(__cctx, left)))
                return;

            // d is var v (the hidden variable of the patterns): v is dynamic too, the tests about it (> 3, { X: 5 }) are those of a dynamic value.
            expression_t * right = exp->exp2();
            if (exp->op() == operator_t::is && right != nullptr && right->this_family() == expression_family_t::name
                    && ((name_expression_t *)right)->declare_type_name != nullptr
                    && ((name_expression_t *)right)->declare_type_name->type != nullptr
                    && ((name_expression_t *)right)->declare_type_name->type->this_gtype() == gtype_t::uncertain)
                return;

            expression_t * value = __dynamic_value_of(left);
            left->parent = value;
            value->parent = exp;
            exp->exps[0] = value;
        }

        // d.Name(arguments) of a value of the type Dynamic: the call d.Invoke("Name", arguments).
        void __make_dynamic_call(type_t * type, function_expression_t * function_exp)
        {
            expression_t * namex = function_exp->namex;
            if (namex == nullptr || namex->this_family() != expression_family_t::name)
                return;

            // A method of the type Dynamic itself (Invoke, Call, GetEnumerator, To<T>, ...) is not a dynamic one.
            try
            {
                analyze_member_args_t args(member_type_t::method, ((name_expression_t *)namex)->name);
                if (type->get_member(args, true) != nullptr)
                    return;
            }
            catch (const logic_error_t<common_error_code_t> &)
            {
            }

            if (function_exp->generic_args_count() > 0)
            {
                ast_log(__cctx, function_exp, __c_t::dynamic_not_supported, _T("a call with generic arguments"));
                return;
            }

            name_t name = ((name_expression_t *)namex)->name;
            function_exp->set_arguments(__named_arguments(name, function_exp->arguments()));
            function_exp->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("Invoke"))));
        }

        // obj.Name, when the type of obj has no member Name: the property of an extension block (the method get_Name(this ...) that the language `extensions`
        // makes) is the call obj.get_Name(). The member is changed to the call, and walked as the call of an extension method; it is not changed when no
        // static class has the method.
        bool __walk_extension_property(binary_expression_t * exp, expression_t * exp1, expression_t * exp2)
        {
            if (exp->null_conditional || exp2->this_family() != expression_family_t::name)
                return false;

            auto * name_exp = (name_expression_t *)exp2;
            if (name_exp->name == name_t::null)
                return false;

            type_t * type = get_expression_type(__cctx, exp1);
            if (type == nullptr || __is_tuple_type(type))
                return false;

            try
            {
                analyze_member_args_t args(member_type_t::all, name_exp->name);
                if (type->get_member(args, true) != nullptr)
                    return false;
            }
            catch (const logic_error_t<common_error_code_t> &)
            {
                return false;
            }

            name_t getter = __to_name(_F(_T("get_%1%"), name_exp->name));

            auto * function = __new_obj<system_expression_t<function_expression_t>>();
            function->set_namex(__new_obj<system_expression_t<name_expression_t>>(getter));
            function->parent = exp;
            exp->exps[1] = function;

            if (__walk_extension_method(getter, function))
                return true;

            exp->exps[1] = name_exp;
            return false;
        }

        // Walks Binary expression member.
        void __walk_member(binary_expression_t * exp)
        {
            __walk_qualified_type(exp);

            // A method has no members: the name of a method that is the name of a type too is the
            // type (Match.Empty, in a class that has the method Match).
            if (expression_t * object = exp->exp1(); object->this_family() == expression_family_t::name)
            {
                name_expression_t * object_name = (name_expression_t *)object;
                variable_t * variable;

                if (object_name->expression_type == name_expression_type_t::__default__
                        && object_name->declare_type_name == nullptr
                        && __region != nullptr
                        && (variable = __region->get(object_name->name)) != nullptr
                        && variable->this_type() == variable_type_t::method)
                {
                    __walk_type(object_name);
                }
            }

            expression_t * exp1 = exp->exp1(), * exp2 = exp->exp2();

            __walk(exp1);

            // The object of ?. is a reference.
            if (exp->null_conditional)
            {
                type_t * type1 = exp1->get_type();
                if (type1 != nullptr && !can_be_null(type1) && !is_delegate_value(type1))
                {
                    ast_log(__cctx, exp, __c_t::null_conditional_wrong_type, type1->to_prototype());
                    return;
                }
            }

            // obj.arr(i) of a field or a property of an array type (the index of vb): the member of the type ArrayHelper, ArrayHelper.Item(obj.arr, i).
            if (exp2->this_family() == expression_family_t::function)
            {
                auto * call = (function_expression_t *)exp2;
                type_t * helper = exp->null_conditional? nullptr : __system_type_of(_T("ArrayHelper"));

                if (helper != nullptr && call->namex != nullptr && call->namex->this_family() == expression_family_t::name
                        && call->arguments() != nullptr && !call->arguments()->empty()
                        && __is_array_member(get_expression_type(__cctx, exp1), ((name_expression_t *)call->namex)->name))
                {
                    expression_t * member_name = call->namex;
                    member_name->walked = false;

                    // obj.arr
                    auto * array_exp = __new_obj<system_expression_t<binary_expression_t>>(operator_t::member_point, exp1, member_name);
                    exp1->parent = array_exp;
                    member_name->parent = array_exp;

                    arguments_t * arguments = __new_obj<arguments_t>();
                    argument_t * target = __new_obj<argument_t>();
                    target->expression = array_exp;
                    array_exp->parent = call;
                    arguments->push_back(target);
                    for (argument_t * argument : *call->arguments())
                        arguments->push_back(argument);

                    auto * item_name = __new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("Item")));
                    item_name->parent = call;
                    call->set_namex(item_name);
                    call->set_arguments(arguments);

                    auto * helper_name = __new_obj<system_expression_t<name_expression_t>>(helper);
                    helper_name->parent = exp;
                    exp->exps[0] = helper_name;
                    __walk_member(exp);
                    return;
                }

                // obj.d(k) of a field or a property that has an indexer: (obj.d).get_Item(k).
                if (call->namex != nullptr && call->namex->this_family() == expression_family_t::name
                        && call->arguments() != nullptr && !call->arguments()->empty()
                        && __is_indexer_member(get_expression_type(__cctx, exp1), ((name_expression_t *)call->namex)->name))
                {
                    expression_t * member_name = call->namex;
                    member_name->walked = false;

                    auto * holder = __new_obj<system_expression_t<binary_expression_t>>(operator_t::member_point, exp1, member_name);
                    holder->null_conditional = exp->null_conditional;       // a?.d(k) is (a?.d)?.get_Item(k)
                    exp1->parent = holder;
                    member_name->parent = holder;
                    holder->parent = exp;

                    auto * accessor = __new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("get_Item")));
                    accessor->parent = call;
                    call->set_namex(accessor);
                    exp->exps[0] = holder;
                    __walk_member(exp);
                    return;
                }
            }

            if (__walk_dynamic_member(exp, exp1, exp2))
                return;

            if (__walk_extension_property(exp, exp1, exp2))
                return;

            if (__walk_member(exp1, exp2) != __exp2_walked_t::yes)
                __walk(exp2);
        }

        // Returns whether the type is string: its operators are methods of the type.
        static bool __is_string(type_t * type)
        {
            return type != nullptr && type->this_vtype() == vtype_t::string_;
        }

        // Returns whether the operator is the remainder (x % y, x %= y) and the type is a floating point number: the language has no
        // code for it, the operator of the type does it (Single.op_Mod, Double.op_Mod).
        static bool __is_float_modulus(operator_t op, type_t * type)
        {
            if (op != operator_t::mod && op != operator_t::mod_assign)
                return false;

            vtype_t vtype = type != nullptr? type->this_vtype() : vtype_t::__unknown__;
            return vtype == vtype_t::float_ || vtype == vtype_t::double_;
        }

        // Walks binary expression.
        template<size_t _exp_count>
        void __walk_op_expression(op_expression_t<_exp_count> * exp)
        {
            // Check operator.
            const operator_property_t * op_property = exp->op_property;
            _A(op_property != nullptr);

            // The member of ?. is not assigned.
            if (_exp_count == 2 && op_property->is_assign)
            {
                expression_t * left = exp->expression_at(0);
                if (in_null_conditional_chain(left))
                {
                    ast_log(__cctx, exp, __c_t::null_conditional_assign);
                    return;
                }
            }

            // A lambda that is assigned to a delegate gets the return type of it.
            if (_exp_count == 2 && op_property->op == operator_t::assign)
            {
                bind_lambda_to_type(exp->expression_at(1 % _exp_count),
                                    exp->expression_at(0)->get_type());

                // An implicit operator of the types converts the value that is assigned.
                if (expression_t * converted = insert_user_conversion(exp->expression_at(1),
                                                                      exp->expression_at(0)->get_type());
                        converted != exp->expression_at(1))
                {
                    exp->exps[1] = converted;
                    converted->parent = exp;
                }
            }

            if (op_property->overload == operator_overload_model_t::no_check)
                return;

            operator_t op = op_property->op;

            // E += handler, E -= handler: the add method, or the remove method, of the event is
            // called with the handler: it is a delegate of the type of the event.
            if (_exp_count == 2 && (op == operator_t::add_assign || op == operator_t::sub_assign))
            {
                event_variable_t * event_var = __event_of(exp->expression_at(0));
                if (event_var != nullptr)
                {
                    event_t * event = event_var->event;
                    type_t * handler_type = to_type(event->type_name);

                    method_t * accessor = op == operator_t::add_assign? event->add_method
                                                                      : event->remove_method;
                    if (accessor == nullptr)
                    {
                        ast_log(__cctx, exp, __c_t::event_accessor_missing, event->name,
                                op == operator_t::add_assign? _T("add") : _T("remove"));
                        return;
                    }

                    bind_lambda_to_type(exp->expression_at(1), handler_type);
                    type_t * type2 = exp->expression_at(1)->get_type();

                    if (handler_type != nullptr && type2 != nullptr
                            && !is_type_compatible(type2, handler_type)
                            && !is_constant_compatible(exp->expression_at(1), handler_type))
                    {
                        ast_log(__cctx, exp, __c_t::invalid_type_cast, type2->to_prototype(),
                                                                       handler_type->to_prototype());
                    }

                    return;
                }
            }

            if (op == operator_t::assign)
            {
                _A(_exp_count == 2);

                type_t * type1 = exp->expression_at(0)->get_type();
                bind_lambda_to_type(exp->expression_at(1), type1);
                type_t * type2 = exp->expression_at(1)->get_type();

                // An operand of undefined type has been reported.
                if (type1 == nullptr || type2 == nullptr)
                    return;

                if (!is_type_compatible(type2, type1)
                        && !is_constant_compatible(exp->expression_at(1), type1))
                {
                    ast_log(__cctx, exp, __c_t::invalid_type_cast, type2->to_prototype(),
                                                                   type1->to_prototype());
                }

                return;
            }

            // Collect argument types.
            atypes_t atypes;
            bool exists_custom_type = false;
            bool exists_null = false;
            bool exists_string = false;

            for (expression_t * exp : exp->exps)
            {
                type_t * arg_type = exp->get_type();

                // An operand of undefined type has been reported: the operator is not analyzed.
                if (arg_type == nullptr)
                    return;

                if (is_null(arg_type))
                    exists_null = true;
                else if (__is_string(arg_type))
                    exists_custom_type = exists_string = true;
                else if (is_object(arg_type) || is_generic_param(arg_type) || is_ptr_type(arg_type))
                    exists_custom_type = true;       // A pointer (Ptr, Ptr<T>) has the operators of its type.
                else if (__is_float_modulus(op, arg_type))
                    exists_custom_type = true;       // x % y of floating point numbers: the operator of the type (Double.op_Mod).

                atypes.push_back(arg_type);
            }

            // d == null, d != null of a dynamic value: the value that it holds is compared.
            if (exists_null && (op == operator_t::equal || op == operator_t::not_equal))
            {
                bool changed = false;
                for (size_t k = 0; k < atypes.size() && k < exp->expression_count(); k++)
                {
                    if (is_dynamic_type(atypes[k].type))
                    {
                        expression_t * value = make_dynamic_value(exp->exps[k]);
                        value->parent = exp;
                        exp->exps[k] = value;
                        walk_expression(__cctx, __wctx, value);
                        changed = true;
                    }
                }

                if (changed)
                    return;
            }

            if (!exists_custom_type)
                return;

            // null types only support equal or not_equal operators. (The operators of strings
            // take null, as a null string.)
            // (A delegate is null when it has no method: d == null is the operator == of the delegate, with the null delegate.)
            bool exists_delegate = false;
            for (atype_t atype : atypes)
                exists_delegate = exists_delegate || is_delegate_value(atype.type);

            if (exists_null && !exists_string && !exists_delegate
                    && (op == operator_t::equal || op == operator_t::not_equal))
            {
                // A struct (a delegate, a tuple) is never null: x == null is an error, Delegate<..>? is the type that can be.
                for (atype_t atype : atypes)
                {
                    if (atype.type != nullptr && !is_null(atype.type) && is_custom_struct(atype.type)
                            && get_nullable_underlying(atype.type) == nullptr && !is_delegate_value(atype.type))
                    {
                        string_t types = al::join_str(atypes.begin(), atypes.end(), _T(", "));
                        ast_log(__cctx, exp, __c_t::operator_overload_not_defined, op_property->op, types);
                        return;
                    }
                }

                // x == null, x != null of a value of a generic param: the value is an object (a reference, or a boxed value
                // that is not null).
                __box_generic_null_operand(exp);
                return;
            }

            if (op_property->overload == operator_overload_model_t::no_overloaded)
            {
                ast_log(__cctx, exp, __c_t::operator_cannot_be_overloaded, op_property->op);
                return;
            }

            // x += y of a type that has the instance operator +=: x.op_AddAssign(y).
            if constexpr (_exp_count == 2)
            {
                if (is_compound_assign_operator(op))
                {
                    if (auto * binary = dynamic_cast<binary_expression_t *>(exp); binary != nullptr
                            && __walk_compound_operator(binary, atypes))
                        return;
                }
            }

            // Finds method. x += y is x = x + y: the method is that of the operator +.
            const operator_property_t * name_property = exp->op_property;
            switch (op)
            {
                case operator_t::add_assign:
                    name_property = get_system_operator_property(operator_t::add);
                    break;

                case operator_t::sub_assign:
                    name_property = get_system_operator_property(operator_t::sub);
                    break;

                case operator_t::mul_assign:
                    name_property = get_system_operator_property(operator_t::mul);
                    break;

                case operator_t::div_assign:
                    name_property = get_system_operator_property(operator_t::div);
                    break;

                case operator_t::mod_assign:
                    name_property = get_system_operator_property(operator_t::mod);
                    break;


                default:
                    break;
            }

            const char_t * op_name = name_property->name;
            _A(op_name != nullptr);

            name_t name = __to_name(_F(_T("op_%1%"), op_name));

            // One operator method does x++ and ++x: it is declared as operator ++.
            name_t other_name = name;
            switch (op)
            {
                case operator_t::left_increment:
                    other_name = __to_name(_F(_T("op_%1%"),
                        get_system_operator_property(operator_t::right_increment)->name));
                    break;

                case operator_t::right_increment:
                    other_name = __to_name(_F(_T("op_%1%"),
                        get_system_operator_property(operator_t::left_increment)->name));
                    break;

                case operator_t::left_decrement:
                    other_name = __to_name(_F(_T("op_%1%"),
                        get_system_operator_property(operator_t::right_decrement)->name));
                    break;

                case operator_t::right_decrement:
                    other_name = __to_name(_F(_T("op_%1%"),
                        get_system_operator_property(operator_t::left_decrement)->name));
                    break;

                default:
                    break;
            }

            al::svector_t<method_t *> methods;
            for (atype_t atype : atypes)
            {
                if (!is_object(atype.type) && !__is_string(atype.type)
                        && !is_generic_param(atype.type) && !is_ptr_type(atype.type)
                        && !__is_float_modulus(op, atype.type))
                    continue;

                method_t * method = nullptr;

                try
                {
                    method = find_method(
                        atype.type, method_trait_t::default_, name, nullptr, &atypes
                    );

                    if (method == nullptr && other_name != name)
                    {
                        method = find_method(
                            atype.type, method_trait_t::default_, other_name, nullptr, &atypes
                        );
                    }
                }
                catch (const method_compare_error_t & e)
                {
                    string_t s = al::join_str(atypes.begin(), atypes.end(), _T(", "));
                    ast_log(__cctx, exp, __c_t::operator_overload_ambiguous, op_property->op, s);

                    return;
                }

                if (method == nullptr)
                    continue;

                // The operator method of an operand type: static, takes all the operands.
                methods.push_back(method);
                if (method->is_static())
                    break;
            }

            if (methods.empty())
            {
                // a == b, a != b of two references that have no operator: the same object (the language has it for all the classes).
                if ((op == operator_t::equal || op == operator_t::not_equal) && _exp_count == 2
                        && atypes[0].type != nullptr && atypes[1].type != nullptr
                        && is_ref_type(atypes[0].type) && is_ref_type(atypes[1].type))
                    return;

                // The operands that an implicit operator converts to a primitive type are operands of the
                // operator that the language has for it: t + 1 of a Tagged that converts to an Int32.
                if (__convert_operands(exp))
                    return;

                // The operators of the nullable numbers: a + 1 of an Int32? is Invoke of NullableAddOperator<Int32>.
                if (__lift_nullable_operator(exp, op, atypes))
                    return;

                string_t s = al::join_str(atypes.begin(), atypes.end(), _T(", "));
                ast_log(__cctx, exp, __c_t::operator_overload_not_defined, op_property->op, s);

                return;
            }

            if (methods.size() > 1)
            {
                // TODO:
            }

            exp->overload_method = methods[0];

            // The operands that an implicit operator converts to the types of the params (d * 2 of a decimal d).
            method_t * chosen = methods[0];
            if (chosen->is_static() && chosen->param_count() == _exp_count)
            {
                for (size_t k = 0; k < _exp_count; k++)
                {
                    type_t * param_type = chosen->param_type_at(k).type();
                    type_t * operand_type = exp->exps[k]->get_type();

                    if (param_type == nullptr || operand_type == nullptr || param_type == operand_type
                            || is_generic_param(param_type) || has_generic_params(param_type))
                        continue;

                    expression_t * converted = insert_user_conversion(exp->exps[k], param_type);
                    if (converted != exp->exps[k])
                    {
                        exp->exps[k] = converted;
                        converted->parent = exp;
                    }
                }
            }
        }

        // x += y, when the type of x has the operator += as an instance method (public void operator +=(Y y)): the operation is the call x.op_AddAssign(y).
        bool __walk_compound_operator(binary_expression_t * exp, atypes_t & atypes)
        {
            type_t * type = atypes[0].type;
            if (type == nullptr || !al::in(type->this_ttype(), ttype_t::class_, ttype_t::struct_))
                return false;

            name_t name = __to_name(_F(_T("op_%1%"), exp->op_property->name));

            atypes_t arg_types;
            arg_types.push_back(atypes[1]);

            method_t * method = nullptr;
            try
            {
                method = find_method(type, method_trait_t::default_, name, nullptr, &arg_types);
            }
            catch (const method_compare_error_t &)
            {
                return false;
            }

            if (method == nullptr || method->is_static())
                return false;

            auto * function = __new_obj<system_expression_t<function_expression_t>>();
            function->set_namex(__new_obj<system_expression_t<name_expression_t>>(name));

            arguments_t * arguments = __new_obj<arguments_t>();
            argument_t * argument = __new_obj<argument_t>();
            argument->expression = exp->exps[1];
            arguments->push_back(argument);
            function->set_arguments(arguments);

            auto * call = __new_obj<system_expression_t<binary_expression_t>>(operator_t::member_point, exp->exps[0], function);
            call->parent = exp;
            exp->lowered = call;

            __walk(call);
            return true;
        }

        // The method of the operator, for the operands where one is a nullable (a + 1, a < b of Int32?): it is Invoke of the class
        // of the operator, of the type of the numbers (System.NullableAddOperator<Int32>). Returns whether it is found.
        template<size_t _exp_count>
        bool __lift_nullable_operator(op_expression_t<_exp_count> * exp, operator_t op, atypes_t & atypes)
        {
            const char_t * class_name = nullptr;

            switch (op)
            {
                case operator_t::add:               case operator_t::add_assign:        class_name = _T("NullableAddOperator"); break;
                case operator_t::sub:               case operator_t::sub_assign:        class_name = _T("NullableSubtractOperator"); break;
                case operator_t::mul:               case operator_t::mul_assign:        class_name = _T("NullableMultiplyOperator"); break;
                case operator_t::div:               case operator_t::div_assign:        class_name = _T("NullableDivideOperator"); break;
                case operator_t::mod:               case operator_t::mod_assign:        class_name = _T("NullableModulusOperator"); break;
                case operator_t::bit_and:           case operator_t::bit_and_assign:    class_name = _T("NullableBitAndOperator"); break;
                case operator_t::bit_or:            case operator_t::bit_or_assign:     class_name = _T("NullableBitOrOperator"); break;
                case operator_t::bit_xor:           case operator_t::bit_xor_assign:    class_name = _T("NullableBitXorOperator"); break;
                case operator_t::left_shift:        case operator_t::left_shift_assign: class_name = _T("NullableLeftShiftOperator"); break;
                case operator_t::right_shift:       case operator_t::right_shift_assign: class_name = _T("NullableRightShiftOperator"); break;
                case operator_t::less:              class_name = _T("NullableLessThanOperator"); break;
                case operator_t::less_equal:        class_name = _T("NullableLessThanOrEqualOperator"); break;
                case operator_t::greater:           class_name = _T("NullableGreaterThanOperator"); break;
                case operator_t::greater_equal:     class_name = _T("NullableGreaterThanOrEqualOperator"); break;
                case operator_t::equal:             class_name = _T("NullableEqualOperator"); break;
                case operator_t::not_equal:         class_name = _T("NullableNotEqualOperator"); break;
                case operator_t::minus:             class_name = _T("NullableNegateOperator"); break;
                case operator_t::bit_not:           class_name = _T("NullableComplementOperator"); break;
                default:                            return false;
            }

            // The type of the numbers: the operands are of it, or are nullables of it.
            type_t * underlying = nullptr;
            for (atype_t atype : atypes)
            {
                if (type_t * u = atype.type != nullptr? get_nullable_underlying(atype.type) : nullptr)
                {
                    if (underlying != nullptr && underlying != u)
                        return false;

                    underlying = u;
                }
            }

            if (underlying == nullptr)
                return false;

            bool shift = op == operator_t::left_shift || op == operator_t::right_shift
                            || op == operator_t::left_shift_assign || op == operator_t::right_shift_assign;

            for (size_t index = 0; index < atypes.size(); index++)
            {
                type_t * type = atypes[index].type;
                if (type == nullptr)
                    return false;

                // The count of a shift is an Int32.
                if (shift && index == 1)
                    continue;

                if (get_nullable_underlying(type) == nullptr && !is_type_compatible(type, underlying)
                        && type->this_gtype() != gtype_t::null)
                    return false;
            }

            generic_args_t * generic_args = __new_obj<generic_args_t>();
            generic_arg_t * generic_arg = __new_obj<generic_arg_t>();
            generic_arg->type_name = __new_obj<type_name_t>(underlying);
            generic_args->push_back(generic_arg);

            general_type_name_t type_name;
            name_unit_t system_unit(__to_name(_T("System")), nullptr);
            name_unit_t class_unit(__to_name(class_name), generic_args);
            type_name.units.push_back(&system_unit);
            type_name.units.push_back(&class_unit);

            type_t * operator_class = ::april::modules::compile::__ascertain_type(__cctx, __wctx, &type_name);
            if (operator_class == nullptr)
                return false;

            __wctx.commit_types();

            method_t * method = nullptr;

            try
            {
                method = find_method(operator_class, method_trait_t::default_, __to_name(_T("Invoke")), nullptr, &atypes);
            }
            catch (const method_compare_error_t &)
            {
                return false;
            }

            if (method == nullptr)
                return false;

            exp->overload_method = method;
            return true;
        }

        // x == null of a value of a generic param is (Object)x == null.
        template<size_t _exp_count>
        bool __box_generic_null_operand(op_expression_t<_exp_count> * exp)
        {
            if (_exp_count != 2 || (exp->op() != operator_t::equal && exp->op() != operator_t::not_equal))
                return false;

            for (size_t k = 0; k < 2; k++)
            {
                type_t * type = exp->exps[k]->get_type(), * other = exp->exps[1 - k]->get_type();
                if (type == nullptr || other == nullptr || !is_generic_param(type) || other->this_gtype() != gtype_t::null)
                    continue;

                auto * cast = __XPool.new_obj<system_expression_t<type_cast_expression_t>>(
                    __XPool.to_type_name(__XPool.get_object_type()), exp->exps[k]
                );

                cast->is_implicit = true;
                cast->parent = exp;
                exp->exps[k] = cast;
                return true;
            }

            return false;
        }

        // Converts the operands of custom types to primitive types, by their implicit operators. It is done only
        // if no operand is of a custom type after that (the operator is that of the language).
        template<size_t _exp_count>
        bool __convert_operands(op_expression_t<_exp_count> * exp)
        {
            expression_t * original[_exp_count];
            bool converted = false;

            for (size_t k = 0; k < _exp_count; k++)
            {
                original[k] = exp->exps[k];

                type_t * type = original[k]->get_type();
                if (type == nullptr || !is_object(type) || __is_string(type) || is_generic_param(type))
                    continue;

                // The type of the other operand: the conversion that is to it, when there is.
                type_t * other = nullptr;
                if (_exp_count == 2)
                {
                    other = exp->exps[1 - k]->get_type();
                    if (other != nullptr && is_object(other) && !__is_string(other))
                        other = nullptr;
                }

                type_t * target = find_user_conversion_target(type, other);
                if (target == nullptr)
                    continue;

                expression_t * cast = insert_user_conversion(original[k], target);
                if (cast != original[k])
                {
                    exp->exps[k] = cast;
                    cast->parent = exp;
                    converted = true;
                }
            }

            if (!converted)
                return false;

            // Nothing of a custom type must be left.
            bool left = false;
            for (size_t k = 0; k < _exp_count; k++)
            {
                type_t * type = exp->exps[k]->get_type();
                if (type != nullptr && is_object(type) && !__is_string(type))
                    left = true;
            }

            if (left)
            {
                for (size_t k = 0; k < _exp_count; k++)
                {
                    exp->exps[k] = original[k];
                    original[k]->parent = exp;
                }

                return false;
            }

            return true;
        }

        // Returns whether the type is a tuple.
        static bool __is_tuple_type(type_t * type)
        {
            if (type == nullptr || type->this_gtype() != gtype_t::generic)
                return false;

            general_type_t * template_ = ((generic_type_t *)type)->template_;
            return template_ == __XPool.get_tuple_type() || template_ == __XPool.get_ituple_type();
        }

        // The type name that the member of a generic type declares: the instance of a member has the types that
        // replace the params, the raw member has the params (T this[Int32 index]).
        static type_name_t * __raw_type_name(field_t * field)
        {
            impl_field_t * impl = dynamic_cast<impl_field_t *>(field);
            return impl != nullptr && impl->raw != nullptr? impl->raw->type_name : field->type_name;
        }

        static type_name_t * __raw_type_name(property_t * property)
        {
            impl_property_t * impl = dynamic_cast<impl_property_t *>(property);
            return impl != nullptr && impl->raw != nullptr? impl->raw->type_name : property->type_name;
        }

        static type_name_t * __raw_type_name(method_t * method)
        {
            impl_method_t * impl = dynamic_cast<impl_method_t *>(method);
            return impl != nullptr && impl->raw != nullptr? impl->raw->type_name : method->type_name;
        }

        // The declared type name of the expression, that has the names of the items of a tuple: of a
        // variable, a field, a property, a method that is called, a member of them, a cast.
        static type_name_t * __declared_type_name_of(variable_t * variable)
        {
            if (variable == nullptr)
                return nullptr;

            switch (variable->this_type())
            {
                case variable_type_t::local:
                    return ((local_variable_t *)variable)->type_name;

                case variable_type_t::param:
                    return ((param_variable_t *)variable)->param->type_name;

                case variable_type_t::field:
                    return __raw_type_name(((field_variable_t *)variable)->field);

                case variable_type_t::property:
                    return __raw_type_name(((property_variable_t *)variable)->property);

                default:
                    return nullptr;
            }
        }

        static type_name_t * __declared_type_name(expression_t * exp)
        {
            if (exp == nullptr)
                return nullptr;

            switch (exp->this_family())
            {
                case expression_family_t::name:
                    return __declared_type_name_of(((name_expression_t *)exp)->variable);

                case expression_family_t::binary:
                    if (((binary_expression_t *)exp)->op() == operator_t::member_point)
                        return __declared_type_name(((binary_expression_t *)exp)->exp2());

                    return nullptr;

                case expression_family_t::function: {
                    function_expression_t * function_exp = (function_expression_t *)exp;
                    if (function_exp->get_ftype() != function_expression_type_t::method)
                        return nullptr;

                    method_base_t * method = function_exp->get_method();
                    if (method == nullptr || dynamic_cast<method_t *>(method) == nullptr)
                        return nullptr;

                    return __raw_type_name((method_t *)method);
                }

                case expression_family_t::type_cast:
                    return ((type_cast_expression_t *)exp)->type_name;

                default:
                    return nullptr;
            }
        }

        // The index of the param in the params of the generic type, -1 if it is not one of them.
        static int __param_index_of(type_t * owner_type, type_t * param)
        {
            if (owner_type == nullptr || param == nullptr || owner_type->this_gtype() != gtype_t::generic)
                return -1;

            general_type_t * template_ = ((generic_type_t *)owner_type)->template_;
            if (template_ == nullptr || template_->params == nullptr)
                return -1;

            for (size_t index = 0, count = template_->params->size(); index < count; index++)
            {
                if ((*template_->params)[index] == param)
                    return (int)index;
            }

            return -1;
        }

        // The names of a member of a generic type: the type of the member is declared with the params of the type
        // (T this[Int32 index], KeyValuePair<K, V> Current), the arguments of the object give the names that they have.
        type_name_t * __substitute_names(type_name_t * declared, type_name_t * owner, type_t * owner_type,
                                                                                        int depth = 0)
        {
            if (declared == nullptr || owner == nullptr || depth > 8)
                return declared;

            int index = __param_index_of(owner_type, declared->type);
            if (index >= 0)
                return owner->arg_name_at(index);

            size_t count = declared->arg_name_count();
            if (count == 0)
                return declared;

            std::vector<type_name_t *> args;
            bool changed = false;

            for (size_t k = 0; k < count; k++)
            {
                type_name_t * arg = declared->arg_name_at(k);
                type_name_t * substituted = __substitute_names(arg, owner, owner_type, depth + 1);

                changed = changed || substituted != arg;
                args.push_back(substituted);
            }

            if (!changed)
                return declared;

            type_name_t * result = __new_obj<type_name_t>(declared->type);
            result->item_names = declared->item_names;
            result->item_defaults = declared->item_defaults;
            result->nullable = declared->nullable;
            result->arg_type_names = args;
            result->args_known = true;

            return result;
        }

    public:

        // The type name that has the names of the items of the tuples that the expression is, or has in its generic
        // arguments: of a variable, a field, a property, an indexer, a method that is called, a member of them, a cast.
        type_name_t * names_of(expression_t * exp)
        {
            if (exp == nullptr)
                return nullptr;

            // A lambda: the names of the value that it returns are the first argument of its delegate type.
            if (auto * lambda = dynamic_cast<lambda_ast_node_t *>(exp))
                return __lambda_names(lambda);

            switch (exp->this_family())
            {
                case expression_family_t::function:
                    return __function_result_names((function_expression_t *)exp);

                // A tuple that is written with names, (Id: 1, Name: x): its names, and those of its items.
                case expression_family_t::tuple: {
                    tuple_expression_t * tuple = (tuple_expression_t *)exp;
                    type_t * type = tuple->get_type();
                    if (type == nullptr)
                        return nullptr;

                    type_name_t * tuple_names = __new_obj<type_name_t>(type);
                    tuple_names->item_names = tuple->item_names;
                    tuple_names->args_known = true;

                    for (size_t k = 0; k < tuple->expression_count(); k++)
                        tuple_names->arg_type_names.push_back(names_of(tuple->expression_at(k)));

                    return tuple_names->has_item_names()? tuple_names : nullptr;
                }

                // (a.Select(f)): the names of the only expression.
                case expression_family_t::expressions:
                    return exp->expression_count() == 1? names_of(exp->expression_at(0)) : nullptr;

                case expression_family_t::name:
                case expression_family_t::type_cast:
                    return __declared_type_name(exp);

                case expression_family_t::binary: {
                    binary_expression_t * binary = (binary_expression_t *)exp;
                    if (binary->op() != operator_t::member_point)
                        return nullptr;

                    expression_t * exp1 = binary->exp1(), * exp2 = binary->exp2();
                    type_name_t * owner = names_of(exp1);
                    type_t * owner_type = exp1->get_type();

                    // Item2 of a tuple is its second argument.
                    if (owner != nullptr && exp2->this_family() == expression_family_t::name && __is_tuple_type(owner_type))
                    {
                        string_t text = (string_t)(sid_t)((name_expression_t *)exp2)->name;
                        if (text.size() > 4 && text.compare(0, 4, _T("Item")) == 0
                                && text.find_first_not_of(_T("0123456789"), 4) == string_t::npos)
                            {
                            size_t number = 0;
                            for (size_t k = 4; k < text.size(); k++)
                                number = number * 10 + (size_t)(text[k] - _T('0'));

                            return number > 0? owner->arg_name_at(number - 1) : nullptr;
                        }
                    }

                    type_name_t * declared = exp2->this_family() == expression_family_t::function?
                                    __function_result_names((function_expression_t *)exp2) : __declared_type_name(exp2);
                    return __substitute_names(declared, owner, owner_type);
                }

                // An anonymous type: it has the names of its members.
                case expression_family_t::new_: {
                    new_expression_t * new_exp = (new_expression_t *)exp;
                    return new_exp->lowered != nullptr? new_exp->type_name : nullptr;
                }

                case expression_family_t::index: {
                    index_expression_t * index_exp = (index_expression_t *)exp;
                    expression_t * namex = index_exp->namex();
                    if (namex == nullptr)
                        return nullptr;

                    type_name_t * owner = names_of(namex);
                    type_t * owner_type = namex->get_type();

                    variable_t * variable = index_exp->variable;
                    if (variable != nullptr && variable->this_type() == variable_type_t::property_index)
                    {
                        return __substitute_names(__raw_type_name(((property_index_variable_t *)variable)->property),
                                                                                            owner, owner_type);
                    }

                    // The element of an array.
                    if (owner != nullptr && owner_type != nullptr && owner_type->this_gtype() == gtype_t::array)
                        return owner->arg_name_at(0);

                    return nullptr;
                }

                default:
                    return nullptr;
            }
        }

        // The type name of the delegate that a lambda is, that has the names of the value that it returns (an expression, or a return).
        type_name_t * __lambda_names(lambda_ast_node_t * lambda)
        {
            method_t * method = lambda->function_method();
            if (method == nullptr)
                return nullptr;

            expression_t * result = method->lambda_expression;
            if (result == nullptr && method->body != nullptr)
            {
                for (statement_t * statement : method->body->statements)
                {
                    if (auto * ret = dynamic_cast<return_statement_t *>(statement); ret != nullptr && ret->expression != nullptr)
                    {
                        result = ret->expression;
                        break;
                    }
                }
            }

            type_name_t * returned = names_of(result);
            type_t * type = ((expression_t *)lambda)->get_type();
            if (returned == nullptr || type == nullptr)
                return nullptr;

            type_name_t * delegate_names = __new_obj<type_name_t>(type);
            delegate_names->arg_type_names.push_back(returned);
            delegate_names->args_known = true;
            return delegate_names;
        }

        // The params of a generic method or type that a type has (IEnumerable<T>, Func<T, R>) get the names that the argument has.
        void __bind_names(type_t * param_type, type_name_t * names, std::map<type_t *, type_name_t *> & bound, int depth)
        {
            if (param_type == nullptr || names == nullptr || depth > 8)
                return;

            if (is_generic_param(param_type))
            {
                if (bound.find(param_type) == bound.end())
                    bound[param_type] = names;

                return;
            }

            if (param_type->this_gtype() == gtype_t::array)
            {
                __bind_names(((array_type_t *)param_type)->element_type, names->arg_name_at(0), bound, depth + 1);
                return;
            }

            if (param_type->this_gtype() != gtype_t::generic)
                return;

            generic_type_t * generic = (generic_type_t *)param_type;
            for (size_t k = 0; k < generic->argument_count(); k++)
                __bind_names(generic->type_at(k), names->arg_name_at(k), bound, depth + 1);
        }

        // The type name that has the names of the params that are bound, in the arguments of a type: IEnumerable<TResult> where TResult has them.
        type_name_t * __bound_names_of_type(type_t * type, const std::map<type_t *, type_name_t *> & bound, int depth)
        {
            if (type == nullptr || depth > 8)
                return nullptr;

            if (auto it = bound.find(type); it != bound.end())
                return it->second;

            std::vector<type_name_t *> args;

            if (type->this_gtype() == gtype_t::array)
                args.push_back(__bound_names_of_type(((array_type_t *)type)->element_type, bound, depth + 1));
            else if (type->this_gtype() == gtype_t::generic)
            {
                generic_type_t * generic = (generic_type_t *)type;
                for (size_t k = 0; k < generic->argument_count(); k++)
                    args.push_back(__bound_names_of_type(generic->type_at(k), bound, depth + 1));
            }
            else
                return nullptr;

            bool any = false;
            for (type_name_t * arg : args)
                any = any || arg != nullptr;

            if (!any)
                return nullptr;

            type_name_t * result = __new_obj<type_name_t>(type);
            result->arg_type_names = args;
            result->args_known = true;
            return result;
        }

        // The params of a lambda that is an argument of a generic method (Where(x => x.Id > 1)) have the names of the items of the
        // tuple that the type of the param is: the generic params of the method get them from the arguments that are not lambdas.
        // The names that the generic params of a method get from the arguments that are not lambdas.
        void __bound_names_of_arguments(method_t * raw, arguments_t * arguments, std::map<type_t *, type_name_t *> & bound)
        {
            if (raw->params == nullptr || arguments == nullptr)
                return;

            size_t count = std::min((size_t)arguments->size(), (size_t)raw->params->size());

            for (size_t k = 0; k < count; k++)
            {
                expression_t * argument = arguments->at(k)->expression;
                type_t * param_type = (*raw->params)[k]->get_type();

                if (param_type != nullptr && has_generic_params(param_type) && get_lambda_method(argument) == nullptr)
                    __bind_names(param_type, names_of(argument), bound, 0);
            }
        }

        void __name_lambda_params(method_t * raw, arguments_t * arguments)
        {
            if (raw->params == nullptr)
                return;

            std::map<type_t *, type_name_t *> bound;
            size_t count = std::min((size_t)arguments->size(), (size_t)raw->params->size());

            __bound_names_of_arguments(raw, arguments, bound);
            if (bound.empty())
                return;

            for (size_t k = 0; k < count; k++)
            {
                method_t * lambda = get_lambda_method(arguments->at(k)->expression);
                type_t * param_type = (*raw->params)[k]->get_type();

                if (lambda == nullptr || lambda->params == nullptr || param_type == nullptr
                        || param_type->this_gtype() != gtype_t::generic)
                    continue;

                generic_type_t * delegate_type = (generic_type_t *)param_type;
                if (delegate_type->template_ != __XPool.get_delegate_type()
                        || delegate_type->args.size() != lambda->params->size() + 1)
                    continue;

                for (size_t i = 0; i < lambda->params->size(); i++)
                {
                    param_t * param = (*lambda->params)[i];
                    if (param->type_name == nullptr || !lambda->lambda_implicit)
                        continue;

                    type_name_t * names = __bound_names_of_type(delegate_type->type_at(i + 1), bound, 0);
                    if (names != nullptr)
                        param->type_name->take_item_names(names);
                }
            }
        }

        // The type name where the params that are bound are replaced by their names.
        type_name_t * __substitute_bound(type_name_t * declared, const std::map<type_t *, type_name_t *> & bound, int depth = 0)
        {
            if (declared == nullptr || depth > 8)
                return declared;

            if (auto it = bound.find(declared->type); it != bound.end())
                return it->second;

            size_t count = declared->arg_name_count();
            if (count == 0)
                return declared;

            std::vector<type_name_t *> args;
            bool changed = false;

            for (size_t k = 0; k < count; k++)
            {
                type_name_t * arg = declared->arg_name_at(k);
                type_name_t * substituted = __substitute_bound(arg, bound, depth + 1);

                changed = changed || substituted != arg;
                args.push_back(substituted);
            }

            if (!changed)
                return declared;

            type_name_t * result = __new_obj<type_name_t>(declared->type);
            result->item_names = declared->item_names;
            result->item_defaults = declared->item_defaults;
            result->nullable = declared->nullable;
            result->arg_type_names = args;
            result->args_known = true;
            return result;
        }

        // The names of the type that a call returns: a method whose generic params (T of Select<T, R>) are the arguments of the call
        // that are tuples or anonymous types, a delegate that returns one.
        type_name_t * __function_result_names(function_expression_t * call)
        {
            switch (call->get_ftype())
            {
                case function_expression_type_t::method: {
                    method_base_t * base = call->get_method();
                    method_t * method = dynamic_cast<method_t *>(base);

                    // The call of a generic method: the method that has the generic params is the template.
                    if (method == nullptr)
                    {
                        if (auto * generic = dynamic_cast<generic_method_t *>(base))
                            method = generic->template_;
                    }

                    if (method == nullptr)
                        return nullptr;

                    method_t * raw = method;
                    if (auto * impl = dynamic_cast<impl_method_t *>(method); impl != nullptr && impl->raw != nullptr)
                        raw = impl->raw;

                    type_name_t * declared = raw->type_name;
                    arguments_t * arguments = call->arguments();
                    if (declared == nullptr || arguments == nullptr || raw->params == nullptr)
                        return declared;

                    std::map<type_t *, type_name_t *> bound;
                    size_t count = std::min((size_t)arguments->size(), (size_t)raw->params->size());

                    for (size_t k = 0; k < count; k++)
                    {
                        type_t * param_type = (*raw->params)[k]->get_type();
                        if (param_type == nullptr || !has_generic_params(param_type))
                            continue;

                        __bind_names(param_type, names_of(arguments->at(k)->expression), bound, 0);
                    }

                    if (bound.empty())
                        return declared;

                    if (declared->arg_name_count() > 0)
                        return __substitute_bound(declared, bound);

                    // The type name has no names of its arguments: they are made from the arguments of its type (IEnumerable<TResult>).
                    type_name_t * made = __bound_names_of_type(declared->type, bound, 0);
                    return made != nullptr? made : declared;
                }

                case function_expression_type_t::variable: {
                    type_name_t * delegate_names = __declared_type_name_of(call->get_variable());
                    return delegate_names != nullptr? delegate_names->arg_name_at(0) : nullptr;
                }

                default:
                    return nullptr;
            }
        }

        // The names of the element that a foreach gets from the iterator: the element is an argument of the type of the
        // iterator (List<T>), or has them (KeyValuePair<K, V> of Dictionary<K, V>).
        type_name_t * element_names(expression_t * iterator, type_t * element_type)
        {
            type_name_t * source = names_of(iterator);
            type_t * type = iterator != nullptr? iterator->get_type() : nullptr;

            if (source == nullptr || type == nullptr || element_type == nullptr)
                return nullptr;

            if (type->this_gtype() == gtype_t::array)
                return source->arg_name_at(0);

            if (type->this_gtype() != gtype_t::generic)
                return nullptr;

            generic_type_t * generic = (generic_type_t *)type;
            for (size_t k = 0; k < generic->argument_count(); k++)
            {
                if (generic->type_at(k) == element_type)
                    return source->arg_name_at(k);
            }

            if (element_type->this_gtype() != gtype_t::generic)
                return nullptr;

            generic_type_t * element = (generic_type_t *)element_type;
            type_name_t * result = __new_obj<type_name_t>(element_type);
            result->args_known = true;

            for (size_t j = 0; j < element->argument_count(); j++)
            {
                type_name_t * arg = nullptr;
                for (size_t k = 0; k < generic->argument_count() && arg == nullptr; k++)
                {
                    if (generic->type_at(k) == element->type_at(j))
                        arg = source->arg_name_at(k);
                }

                result->arg_type_names.push_back(arg);
            }

            return result->has_item_names()? result : nullptr;
        }

    private:

        // The name of an item of a tuple is that of its declaration: tuple.Number is tuple.Item1. When
        // the item has a name, Item1 is not its name. Returns whether the lookup goes on.
        bool __use_item_name(expression_t * object, name_expression_t * name_exp, type_t * type)
        {
            type_name_t * type_name = names_of(object);
            if (type_name == nullptr || type_name->item_names.empty())
                return true;

            const std::vector<name_t> & names = type_name->item_names;
            const string_t & text = (string_t)(sid_t)name_exp->name;

            for (size_t index = 0; index < names.size(); index++)
            {
                if (names[index] != name_t::null && names[index] == name_exp->name)
                {
                    name_exp->name = __to_name_of(_F(_T("Item%1%"), index + 1).c_str());
                    return true;
                }
            }

            // ItemN of an item that has a name.
            for (size_t index = 0; index < names.size(); index++)
            {
                if (names[index] != name_t::null && text == _F(_T("Item%1%"), index + 1))
                {
                    ast_log_root(__cctx, name_exp, __c_t::member_not_found, name_exp->name, type);
                    return false;
                }
            }

            return true;
        }

        // Walks member.
        __exp2_walked_t __walk_member(expression_t * exp1, expression_t * exp2)
        {
            type_t * type = get_expression_type(__cctx, exp1);

            // [1, 2].Length: a collection expression that nothing tells the type of is an array.
            if (type == nullptr && settle_collection_as_array(__cctx, __wctx, exp1))
                type = get_expression_type(__cctx, exp1);

            if (type == nullptr)
            {
                // The type of the object is not known because of an error that is told: the
                // member of it cannot be found, and it is not an error of its own.
                if (__cctx.compile_context.error_count() == 0)
                {
                    ast_log(__cctx, exp1, __c_t::type_undetermind, exp1);
                    ast_poison(as<code_element_t *>(exp1));
                }

                return __exp2_walked_t::yes;
            }

            // The items of a tuple that is written with names have them: tuple.Number.
            if (exp2->this_family() == expression_family_t::name && __is_tuple_type(type))
            {
                if (!__use_item_name(exp1, (name_expression_t *)exp2, type))
                    return __exp2_walked_t::yes;
            }

            // field & property
            switch (exp2->this_family())
            {
                case expression_family_t::name:
                    return __walk_fieldx(type, (name_expression_t *)exp2);

                case expression_family_t::name_unit:
                    return __walk_fieldx(type, (name_unit_expression_t *)exp2);

                case expression_family_t::function:
                    if (__is_dynamic_type(type))
                        __make_dynamic_call(type, (function_expression_t *)exp2);

                    __walk_function((function_expression_t *)exp2, type);
                    return __exp2_walked_t::yes;

                default:
                    break;
            }

            ast_log(__cctx, exp2, __c_t::unexpected_symbol, exp2);
            return __exp2_walked_t::no;
        }

        // Try convert to a delegate type.
        generic_type_t * __try_fetch_delegate_type(type_t * type)
        {
            if (type == nullptr)
                return nullptr;

            // A nullable delegate (Delegate<..>? d = F;): the method or the lambda is converted to the delegate.
            if (type_t * underlying = get_nullable_underlying(type); underlying != nullptr)
                type = underlying;

            if (type->this_gtype() == gtype_t::generic)
            {
                xpool_t & xpool = __XPool;

                generic_type_t * generic_type = (generic_type_t *)type;
                general_type_t * general_type = generic_type->template_;

                if (general_type == xpool.get_delegate_type()
                    || general_type == xpool.get_multicast_delegate_type())
                {
                    return generic_type;
                }
            }

            return nullptr;
        }

        bool __pick_argument_types_from_context_type(type_t * context_type, atypes_t & atypes,
            type_t ** out_return_type)
        {
            generic_type_t * delegate_type = __try_fetch_delegate_type(context_type);
            if (delegate_type != nullptr)
            {
                auto & args = delegate_type->args;
                _A(args.size() > 0);

                al::assign(out_return_type, get_delegate_return_type(delegate_type));

                if (args.size() >= 2)   // The first is return type.
                    al::copy(args, std::back_inserter(atypes), 1);

                return true;
            }

            return false;
        }

        // Returns a method prototype from a generic type.
        string_t __to_method_prototype(type_t * type)
        {
            generic_type_t * delegate_type = __try_fetch_delegate_type(type);

            if (delegate_type != nullptr)
            {
                auto & args = delegate_type->args;
                _A(args.size() > 0);

                stringstream_t ss;
                ss << get_delegate_return_type(delegate_type) << _T(" (");

                for (size_t index = 1, count = args.size(); index < count; index++)
                {
                    if (index > 1)
                        ss << _T(", ");

                    ss << args[index];
                }

                ss << _T(")");

                return ss.str();
            }

            return _T("?");
        }

        // Pick a method from current context type.
        method_t * __pick_method_from_current_context(type_t * type, name_expression_t * name_exp,
            type_t ** out_context_type = nullptr)
        {
            _A(name_exp != nullptr);

            type_t * context_type = pick_type_from_current_context(name_exp);
            al::assign(out_context_type, context_type);

            if (context_type == nullptr)
                return nullptr;

            atypes_t atypes;
            type_t * return_type;

            __pick_argument_types_from_context_type(context_type, atypes, &return_type);

            analyze_member_args_t args1(
                member_type_t::method, name_exp->name, &atypes, nullptr, return_type
            );

            return (method_t *)type->get_member(args1, true);
        }

        bool __try_get_member(type_t * type, name_expression_t * name_exp, member_t ** out_member)
        {
            name_t name = name_exp->name;
            analyze_member_args_t args(member_type_t::all, name);

            name_unit_expression_t * name_unit_exp =
                                        dynamic_cast<name_unit_expression_t *>(name_exp);

            if (name_unit_exp != nullptr)
            {
                args.generic_args = name_unit_exp->generic_args;
                args.generic_args_count = name_unit_exp->generic_args_count();
            }

            try
            {
                *out_member = type->get_member(args, true);

                if (*out_member == nullptr)
                {
                    ast_log_root(__cctx, name_exp, __c_t::member_not_found, name, type);
                    return false;
                }

                member_t * & member = *out_member;
                if (member->this_type() == member_type_t::type && name_unit_exp != nullptr
                        && name_unit_exp->generic_args_count() > 0)
                {
                    general_type_t * template_ = _M(general_type_t *, member);
                    type_collection_t args;

                    al::transform(*name_unit_exp->generic_args, std::back_inserter(args),
                        [](generic_arg_t * arg) { return arg->get_type(); }
                    );

                    member = __XPool.new_generic_type(template_, args, type);
                    __wctx.commit_types();
                }

                return true;
            }
            catch (const logic_error_t<common_error_code_t> & e)
            {
                if (e.code == common_error_code_t::conflict)
                {
                    try
                    {
                        *out_member = __pick_method_from_current_context(type, name_exp);

                        if (*out_member == nullptr)
                        {
                            ast_log_root(__cctx, name_exp, __c_t::member_not_found, name, type);
                            return false;
                        }

                        return true;
                    }
                    catch (const logic_error_t<common_error_code_t> & e)
                    {
                        ast_log(__cctx, name_exp, __c_t::method_conflict, name, type, _T(""));
                        return false;
                    }
                }
                else
                {
                    ast_log_root(__cctx, name_exp, __c_t::member_not_found, name, type);
                    return false;
                }
            }
        }

        // Walks field, property, event, type, type_def, method.
        __exp2_walked_t __walk_fieldx(type_t * type, name_expression_t * name_exp)
        {
            member_t * member;
            if (!__try_get_member(type, name_exp, &member))
                return __exp2_walked_t::yes;    // The error is told, the name is not looked up again.

            // _PP(member->this_type());
            switch (member->this_type())
            {
                case member_type_t::property:
                    name_exp->set(((property_t *)member)->variable);
                    break;

                case member_type_t::field:
                    name_exp->set(((field_t *)member)->variable);
                    break;

                case member_type_t::event: {
                    event_t * event = (event_t *)member;
                    name_exp->set(event->variable);

                    // Outside of its type, an event is only added to and removed from.
                    if (!__is_event_accessor_target(name_exp)
                            && !__is_inside_event_type(event))
                    {
                        ast_log(__cctx, name_exp, __c_t::event_cannot_be_used, event->name);
                    }

                }   break;

                case member_type_t::method:
                    name_exp->set(((method_t *)member)->variable);
                    break;

                case member_type_t::type:
                    name_exp->set((type_t *)member);
                    break;

                case member_type_t::type_def:
                    name_exp->set((type_def_t *)member);
                    break;

                default:
                    X_UNEXPECTED_F("unexpect member type '%1%'", member->this_type());
            }

            if (!check_access(__wctx.current_type(), member))
                ast_log(__cctx, name_exp, __c_t::inaccessible_protection_level, name_exp);

            return __exp2_walked_t::yes;
        }

        // Walks method.
        __exp2_walked_t __walk_fieldx(type_t * type, name_unit_expression_t * name_unit_exp)
        {
            member_t * member;
            if (!__try_get_member(type, name_unit_exp, &member))
                return __exp2_walked_t::yes;    // The error is told, the name is not looked up again.

            switch (member->this_type())
            {
                case member_type_t::method: {
                    method_t * method = (method_t *)member;

                    impl_method_t * impl_method = __XPool.new_obj<impl_method_t>();
                    type_collection_t types;
                    fill_type_collection(types, name_unit_exp->generic_args);
                    impl_method->build(method, types);

                    name_unit_exp->set(impl_method->variable);

                }   break;

                case member_type_t::type:
                    name_unit_exp->set((type_t *)member);
                    break;

                default:
                    _PP(member->this_type());
                    throw _EC(unexpected);
            }

            return __exp2_walked_t::yes;
        }

        // Returns the name of the method that is called by E(args), when E is an event: its raise
        // method.
        name_t __event_raise_name(event_t * event)
        {
            return __to_name(_F(_T("raise_%1%"), event->name));
        }

        // Returns the event of a type that has the name, or null.
        event_t * __event_in(type_t * type, name_t name)
        {
            if (type == nullptr)
                type = __wctx.current_type();

            if (type == nullptr)
                return nullptr;

            analyze_member_args_t args(member_type_t::all, name);
            member_t * member = nullptr;

            try
            {
                member = type->get_member(args, true);
            }
            catch (const method_compare_error_t &)
            {
                return nullptr;
            }

            if (member == nullptr || member->this_type() != member_type_t::event)
                return nullptr;

            return (event_t *)member;
        }

        // Walks E(args): the raise method of the event is called.
        void __walk_raise(type_t * type, event_t * event, function_expression_t * function_exp)
        {
            if (event->raise_method == nullptr)
            {
                ast_log(__cctx, function_exp, __c_t::event_raise_not_valid, event->name,
                                                    _T("it has no raise accessor"));
                return;
            }

            __walk_method(type, __event_raise_name(event), function_exp);
        }

        // Walks obj.Name(args): Name is a method, or an event that is raised.
        void __walk_call(type_t * type, name_t name, function_expression_t * function_exp)
        {
            event_t * event = __event_in(type, name);

            if (event != nullptr)
                __walk_raise(type, event, function_exp);
            else
                __walk_method(type, name, function_exp);
        }

        // Returns whether the expression is the left operand of += or -= (E, or obj.E).
        static bool __is_event_accessor_target(expression_t * exp)
        {
            expression_t * e = exp;

            if (e->parent != nullptr && e->parent->this_family() == expression_family_t::binary
                    && ((binary_expression_t *)e->parent)->op() == operator_t::member_point
                    && ((binary_expression_t *)e->parent)->exp2() == e)
            {
                e = e->parent;
            }

            if (e->parent == nullptr || e->parent->this_family() != expression_family_t::binary)
                return false;

            binary_expression_t * parent = (binary_expression_t *)e->parent;
            operator_t op = parent->op();

            return (op == operator_t::add_assign || op == operator_t::sub_assign)
                && parent->exp1() == e;
        }

        // Returns whether the code that is walked is in the type that has the event.
        bool __is_inside_event_type(event_t * event)
        {
            type_t * current = __wctx.current_type();
            type_t * host = event->host_type;

            if (current == nullptr || host == nullptr)
                return false;

            return to_general(current) == to_general(host);
        }

        // Returns the event that an expression is (E, or obj.E), null if it is not an event.
        event_variable_t * __event_of(expression_t * exp)
        {
            if (exp == nullptr)
                return nullptr;

            if (exp->this_family() == expression_family_t::binary
                    && ((binary_expression_t *)exp)->op() == operator_t::member_point)
            {
                exp = ((binary_expression_t *)exp)->exp2();
            }

            if (exp->this_family() != expression_family_t::name)
                return nullptr;

            variable_t * variable = ((name_expression_t *)exp)->variable;
            if (variable == nullptr || variable->this_type() != variable_type_t::event)
                return nullptr;

            return (event_variable_t *)variable;
        }

        // Returns whether the type is a delegate (Delegate<..>, MulticastDelegate<..>).
        static bool __is_delegate_type(type_t * type)
        {
            if (type->this_gtype() != gtype_t::generic)
                return false;

            type_t * template_ = ((generic_type_t *)type)->template_;
            return template_ == __XPool.get_delegate_type()
                || template_ == __XPool.get_multicast_delegate_type();
        }

        // Walks function.
        void __walk_function(function_expression_t * function_exp, type_t * type = nullptr)
        {
            expression_t * namex_exp = function_exp->namex;
            if (namex_exp == nullptr)
                return;

            switch (namex_exp->this_family())
            {
                case expression_family_t::name: {
                    __avoid_walk(namex_exp);
                    name_expression_t * name_exp = (name_expression_t *)namex_exp;
                    variable_t * variable;

                    // d(k) of a variable that has an indexer (the index of vb): the call d.get_Item(k) (the call is what the expression is).
                    if (type == nullptr && (variable = __lookup_variable(name_exp->name)) != nullptr
                            && variable->this_type() != variable_type_t::method && variable->this_type() != variable_type_t::event
                            && function_exp->arguments() != nullptr && !function_exp->arguments()->empty()
                            && __has_indexer(variable->get_type()))
                    {
                        function_exp->lowered = __indexer_call(name_exp, _T("get_Item"), function_exp->arguments(), nullptr, function_exp);
                        __walk(function_exp->lowered);
                        return;
                    }

                    // a(i), a(i, j) of an array (the index of vb): the call ArrayHelper.Item(a, i), which returns the element as a reference
                    // (so that a(i) = x and a(i) += 1 work too).
                    if (type == nullptr && (variable = __lookup_variable(name_exp->name)) != nullptr
                            && variable->this_type() != variable_type_t::method && variable->this_type() != variable_type_t::event
                            && variable->get_type() != nullptr && variable->get_type()->this_gtype() == gtype_t::array
                            && function_exp->arguments() != nullptr && !function_exp->arguments()->empty())
                    {
                        type_t * helper = __system_type_of(_T("ArrayHelper"));
                        if (helper != nullptr)
                        {
                            auto * callee = __new_obj<system_expression_t<binary_expression_t>>(
                                operator_t::member_point,
                                __new_obj<system_expression_t<name_expression_t>>(helper),
                                __new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("Item")))
                            );

                            arguments_t * arguments = __new_obj<arguments_t>();
                            argument_t * target = __new_obj<argument_t>();
                            // The name itself is the first argument (a lambda finds the variables that it captures in its own expressions).
                            name_exp->walked = false;
                            target->expression = name_exp;
                            arguments->push_back(target);

                            for (argument_t * argument : *function_exp->arguments())
                                arguments->push_back(argument);

                            callee->parent = function_exp;
                            function_exp->set_namex(callee);
                            function_exp->set_arguments(arguments);
                            __walk_function(function_exp, nullptr);
                            return;
                        }
                    }

                    // d(args), d holds a dynamic value: the call d.Call(args).
                    if (type == nullptr && (variable = __lookup_variable(name_exp->name)) != nullptr
                            && variable->this_type() != variable_type_t::method && variable->this_type() != variable_type_t::event
                            && __is_dynamic_type(variable->get_type()))
                    {
                        // The target is the first argument of the static method Dynamic.Call(target, arguments).
                        auto * callee = __new_obj<system_expression_t<binary_expression_t>>(
                            operator_t::member_point,
                            __new_obj<system_expression_t<name_expression_t>>(variable->get_type()),
                            __new_obj<system_expression_t<name_expression_t>>(__to_name_of(_T("Call")))
                        );

                        arguments_t * arguments = __new_obj<arguments_t>();
                        argument_t * target = __new_obj<argument_t>();
                        target->expression = __new_obj<system_expression_t<name_expression_t>>(name_exp->name);
                        arguments->push_back(target);

                        if (function_exp->arguments() != nullptr)
                        {
                            for (argument_t * argument : *function_exp->arguments())
                                arguments->push_back(argument);
                        }

                        callee->parent = function_exp;
                        function_exp->set_namex(callee);
                        function_exp->set_arguments(arguments);
                        __walk_function(function_exp, nullptr);
                        return;
                    }

                    // (A call that is a member of a type, Double.IsNaN(x), obj.Min(), is not the one of a name that the scope has: the
                    // member of the scope with the same name, a property of the type that is walked, is not the one that is called.)
                    if (type == nullptr && (variable = __lookup_variable(name_exp->name)) != nullptr
                                && variable->this_type() == variable_type_t::event)
                    {
                        // E(args) calls the raise method of the event.
                        __walk_raise(type, ((event_variable_t *)variable)->event, function_exp);
                    }
                    else if (type == nullptr && (variable = __lookup_variable(name_exp->name)) != nullptr
                                && variable->this_type() != variable_type_t::method)
                    {
                        function_exp->set_variable(variable);
                        __walk_arguments(function_exp->arguments());

                        // A local function that is declared later in the block: the call is a call of its method.
                        if (variable->this_type() == variable_type_t::local)
                        {
                            local_variable_t * local = (local_variable_t *)variable;
                            ast_node_t * call_node = dynamic_cast<ast_node_t *>(function_exp);

                            // Written before the declaration (the walk of the statements of a state machine is not in the order of the code).
                            if (local->function_position != nullptr && call_node != nullptr && call_node->code_unit != nullptr
                                    && call_node->code_unit->s < local->function_position)
                            {
                                function_exp->forward_local_call = true;

                                // The statements of a state machine are not run in the order of the code: the function has no value.
                                method_t * state = __wctx.current_method();
                                if (state != nullptr && state->is_lambda && state->lambda_state_method != nullptr)
                                    ast_log(__cctx, namex_exp, __c_t::local_function_called_early, name_exp->name);
                            }
                        }

                        // Only a delegate is called: x(1) of a number or of a nullable delegate is an error.
                        if (type_t * variable_type = variable->get_type();
                                variable_type != nullptr && !__is_delegate_type(variable_type))
                        {
                            ast_log(__cctx, namex_exp, __c_t::variable_not_callable,
                                                                    name_exp->name, variable_type);
                        }
                        else if (type_t * delegate_type = variable->get_type(); delegate_type != nullptr)
                        {
                            // F(b: 1, a: 5), F(1) of a delegate whose type has the names and the default values of its params.
                            __arrange_delegate_arguments(function_exp, __declared_type_name_of(variable), delegate_type, name_exp->name);

                            // The number of the arguments is the one of the params of the delegate type (its first type is the result).
                            // A delegate that has a params of a generic parameter (its items) is not counted.
                            auto * generic_delegate = (generic_type_t *)delegate_type;
                            size_t takes = generic_delegate->argument_count() - 1;
                            size_t given = function_exp->arguments() == nullptr? 0 : function_exp->arguments()->size();

                            bool has_items = false;
                            for (size_t k = 0; k < generic_delegate->argument_count() && !has_items; k++)
                                has_items = generic_delegate->type_at(k) != nullptr && is_generic_param(generic_delegate->type_at(k));

                            // The last param is a params (Delegate<Int32, params Int32[]>): it takes any count of arguments.
                            bool variadic = takes > 0 && generic_delegate->args[takes].atype() == generic_arg_type_t::params;

                            if (!has_items && generic_delegate->argument_count() > 0 && (variadic? given + 1 < takes : takes != given))
                                ast_log(__cctx, namex_exp, __c_t::delegate_argument_count, name_exp->name, takes, given);
                        }

                        // The call of a delegate takes the items of a params generic parameter as
                        // arguments: they are written with ...
                        if (function_exp->arguments() != nullptr)
                        {
                            for (argument_t * argument : *function_exp->arguments())
                            {
                                if (argument->atype != param_type_t::extends
                                        && __is_items(argument->expression))
                                {
                                    ast_log(__cctx, argument->expression, __c_t::items_without_dots,
                                        ((param_variable_t *)((name_expression_t *)
                                            argument->expression)->variable)->param->name);
                                }
                            }
                        }

                        // The local variables of the method that does the work of an iterator
                        // are the fields of the state object, the delegates that are called too.
                        method_t * current = __wctx.current_method();
                        if (variable->this_type() == variable_type_t::local
                                && current != nullptr && current->iterator_info != nullptr)
                        {
                            ((iterator_info_t *)current->iterator_info)->calls.push_back(function_exp);
                        }
                    }
                    else if (type == nullptr && variable != nullptr
                                && ((method_variable_t *)variable)->method->is_lambda)
                    {
                        __walk_lambda_call(function_exp, ((method_variable_t *)variable)->method);
                    }
                    else
                    {
                        name_t member_name = ((name_expression_t *)namex_exp)->name;

                        // obj.A(args), A holds a delegate; else obj.E(args): the raise method, when the member is an event.
                        if (!__walk_delegate_member_call(type, member_name, function_exp))
                            __walk_call(type, member_name, function_exp);
                    }
                }   return;

                case expression_family_t::binary: {
                    __avoid_walk(namex_exp);
                    binary_expression_t * binary_exp = (binary_expression_t *)namex_exp;

                    if (binary_exp->op() == operator_t::member_point)
                    {
                        expression_t * exp1 = binary_exp->exp1();
                        expression_t * exp2 = binary_exp->exp2();

                        __walk(exp1);
                        __avoid_walk(exp2);

                        switch (exp2->this_family())
                        {
                            case expression_family_t::name: {
                                auto name_exp = (name_expression_t *)exp2;
                                type_t * type = get_expression_type(__cctx, exp1);

                                __walk_call(type, name_exp->name, function_exp);
                            }   break;

                            default:
                                break;
                        }
                    }
                    else
                    {
                        ast_log(__cctx, namex_exp, __c_t::unexpected_expression, namex_exp);
                        return;
                    }
                }   break;

                case expression_family_t::function:
                    // f(1)(2), Type.Method(1)(2): the method is a member of the type, if there is one,
                    // and the delegate that it returns is called.
                    __avoid_walk(namex_exp);
                    __walk_function((function_expression_t *)namex_exp, type);
                    __walk_arguments(function_exp->arguments());
                    break;

                default:
                    __walk(namex_exp);
                    __walk_arguments(function_exp->arguments());
                    break;
            }
        }

        // Whether the type has an indexer that takes the arguments as a call: d(k) of a Dictionary, l(i) of a List (the index of vb): the accessors are the
        // methods get_Item and set_Item. (An array, a delegate and a dynamic value are not: they have their own calls.)
        bool __has_indexer(type_t * type)
        {
            if (type == nullptr || type->this_gtype() == gtype_t::array || __is_delegate_type(type) || __is_dynamic_type(type))
                return false;

            try
            {
                analyze_member_args_t args(member_type_t::all, __to_name_of(_T("get_Item")));
                return type->get_member(args, true) != nullptr;
            }
            catch (const logic_error_t<common_error_code_t> &)
            {
                return false;
            }
            catch (const method_compare_error_t &)
            {
                return false;
            }
        }

        // The call name.accessor(args, value): the accessor of the indexer of the variable.
        expression_t * __indexer_call(expression_t * object, const char_t * accessor, arguments_t * args, expression_t * value, expression_t * parent)
        {
            auto * call = __new_obj<system_expression_t<function_expression_t>>();
            call->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name_of(accessor)));

            arguments_t * arguments = __new_obj<arguments_t>();
            for (argument_t * argument : *args)
                arguments->push_back(argument);

            if (value != nullptr)
            {
                argument_t * last = __new_obj<argument_t>();
                last->expression = value;
                arguments->push_back(last);
            }

            call->set_arguments(arguments);

            auto * member = __new_obj<system_expression_t<binary_expression_t>>(
                operator_t::member_point, object, call
            );

            // (The name of the variable is the object: a lambda finds the variables that it captures in its own names.)
            object->walked = false;
            object->parent = member;
            member->parent = parent;
            call->parent = member;
            return member;
        }

        // d(k) = v of a variable that has an indexer: the call d.set_Item(k, v) is what the assignment is.
        // The operator of d(k) op= v: the operator that is applied to the old value (none for =).
        static bool __indexer_assign_op(operator_t op, operator_t * out)
        {
            switch (op)
            {
                case operator_t::assign:        *out = operator_t::assign; return true;
                case operator_t::add_assign:    *out = operator_t::add; return true;
                case operator_t::sub_assign:    *out = operator_t::sub; return true;
                case operator_t::mul_assign:    *out = operator_t::mul; return true;
                case operator_t::div_assign:    *out = operator_t::div; return true;
                case operator_t::mod_assign:    *out = operator_t::mod; return true;
                default:                        return false;
            }
        }

        bool __lower_indexer_assign(binary_expression_t * exp)
        {
            operator_t binary_op;
            if (exp->expression_count() != 2 || !__indexer_assign_op(exp->op(), &binary_op) || __region == nullptr)
                return false;

            // The target is d(k) (d is a variable) or obj.d(k) (d is a field or a property of obj).
            function_expression_t * target = nullptr;
            expression_t * object = nullptr;
            expression_t * first = exp->exps[0];

            if (first->this_family() == expression_family_t::function)
            {
                target = (function_expression_t *)first;
                if (target->namex == nullptr || target->namex->this_family() != expression_family_t::name)
                    return false;

                auto * name_exp = (name_expression_t *)target->namex;
                variable_t * variable = __region->get(name_exp->name);
                if (variable == nullptr || variable->this_type() == variable_type_t::method || variable->this_type() == variable_type_t::event
                        || !__has_indexer(variable->get_type()))
                    return false;

                object = name_exp;
            }
            else if (first->this_family() == expression_family_t::binary && ((binary_expression_t *)first)->op() == operator_t::member_point
                        && ((binary_expression_t *)first)->expression_count() == 2
                        && ((binary_expression_t *)first)->exps[1]->this_family() == expression_family_t::function)
            {
                auto * member = (binary_expression_t *)first;
                target = (function_expression_t *)member->exps[1];
                expression_t * owner = member->exps[0];
                if (target->namex == nullptr || target->namex->this_family() != expression_family_t::name
                        || (owner->this_family() != expression_family_t::name && owner->this_family() != expression_family_t::this_))
                    return false;

                // (The owner is walked here to know its type: the calls that follow see it as walked.)
                __walk(owner);
                if (!__is_indexer_member(get_expression_type(__cctx, owner), ((name_expression_t *)target->namex)->name))
                    return false;

                auto * holder = __new_obj<system_expression_t<binary_expression_t>>(operator_t::member_point, owner, target->namex);
                target->namex->walked = false;
                holder->parent = exp;
                owner->parent = holder;
                target->namex->parent = holder;
                object = holder;
            }
            else
                return false;

            if (target->arguments() == nullptr || target->arguments()->empty())
                return false;

            expression_t * value = exp->exps[1];

            // d(k) += v is d.set_Item(k, d.get_Item(k) + v): the key is used twice, so it is a name or a constant (nothing is evaluated twice).
            if (binary_op != operator_t::assign)
            {
                for (argument_t * argument : *target->arguments())
                {
                    expression_family_t family = argument->expression->this_family();
                    if (family != expression_family_t::name && family != expression_family_t::cvalue)
                        return false;
                }

                auto * old_value = __indexer_call(object, _T("get_Item"), target->arguments(), nullptr, exp);
                auto * sum = __new_obj<system_expression_t<binary_expression_t>>(binary_op, old_value, value);
                old_value->parent = sum;
                value->parent = sum;
                sum->parent = exp;
                value = sum;

            }

            exp->lowered = __indexer_call(object, _T("set_Item"), target->arguments(), value, exp);

            __walk(exp->lowered);
            return true;
        }

        // The type of the field or the property of the type that has the name (nullptr: there is no such member, or it is a method).
        type_t * __member_value_type(type_t * type, name_t name)
        {
            if (type == nullptr)
                return nullptr;

            member_t * member = nullptr;

            try
            {
                analyze_member_args_t args(member_type_t::all, name);
                member = type->get_member(args, true);
            }
            catch (const logic_error_t<common_error_code_t> &)
            {
                return nullptr;
            }
            catch (const method_compare_error_t &)
            {
                return nullptr;
            }

            if (member != nullptr && member->this_type() == member_type_t::field)
                return ((field_t *)member)->get_type();

            if (member != nullptr && member->this_type() == member_type_t::property)
                return ((property_t *)member)->get_type();

            return nullptr;
        }

        // Whether the member of the type is a field or a property of an array type (and not a method).
        bool __is_array_member(type_t * type, name_t name)
        {
            type_t * member_type = __member_value_type(type, name);
            return member_type != nullptr && member_type->this_gtype() == gtype_t::array;
        }

        // Whether the member of the type is a field or a property that has an indexer (a List, a Dictionary).
        bool __is_indexer_member(type_t * type, name_t name)
        {
            return __has_indexer(__member_value_type(type, name));
        }

        // obj.Field(args): the field of the type holds a delegate, that is called. Returns whether the
        // name is such a member.
        bool __walk_delegate_member_call(type_t * type, name_t name, function_expression_t * function_exp)
        {
            if (type == nullptr)
                return false;

            member_t * member = nullptr;

            try
            {
                analyze_member_args_t args(member_type_t::all, name);
                member = type->get_member(args, true);
            }
            catch (const logic_error_t<common_error_code_t> &)
            {
                return false;
            }
            catch (const method_compare_error_t &)
            {
                return false;
            }

            variable_t * variable = nullptr;

            if (member != nullptr && member->this_type() == member_type_t::field
                    && __is_delegate_type(((field_t *)member)->get_type()))
                variable = ((field_t *)member)->variable;
            else if (member != nullptr && member->this_type() == member_type_t::property
                    && __is_delegate_type(((property_t *)member)->get_type()))
            {
                // The getter returns the delegate: a call needs it in a variable.
                ast_log(__cctx, function_exp, __c_t::property_not_callable, name);
                __walk_arguments(function_exp->arguments());
                return true;
            }

            if (variable == nullptr)
                return false;

            function_exp->set_variable(variable);
            __arrange_delegate_arguments(function_exp, ((field_t *)member)->type_name, ((field_t *)member)->get_type(), name);
            __walk_arguments(function_exp->arguments());

            return true;
        }

        // The arguments of a call of a delegate that has the names and the default values of its params in its type (declared:
        // Delegate<Int32 ret, Int32 a, Int32 b = 2>): the arguments that have names (F(b: 1, a: 5)) are put in the order of the params,
        // and the params that have no argument take their default values (constants). The names are cleared, so it is done once.
        void __arrange_delegate_arguments(function_expression_t * function_exp, type_name_t * declared, type_t * delegate_type,
                                                                                                    name_t delegate_name)
        {
            if (delegate_type == nullptr || delegate_type->this_gtype() != gtype_t::generic || !__is_delegate_type(delegate_type))
                return;

            generic_type_t * generic = (generic_type_t *)delegate_type;
            if (generic->argument_count() == 0)
                return;

            size_t takes = generic->argument_count() - 1;
            expression_t * at = function_exp->namex != nullptr? function_exp->namex : (expression_t *)function_exp;
            arguments_t * arguments = function_exp->arguments();

            static const std::vector<name_t> no_names;
            static const std::vector<expression_t *> no_defaults;
            const std::vector<name_t> & names = declared != nullptr? declared->item_names : no_names;
            const std::vector<expression_t *> & defaults = declared != nullptr? declared->item_defaults : no_defaults;

            auto name_of = [](argument_t * argument) {
                return argument->name_type == argument_name_type_t::param? argument->name : name_t::null;
            };

            bool named = false;
            if (arguments != nullptr)
            {
                for (argument_t * argument : *arguments)
                    named = named || name_of(argument) != name_t::null;
            }

            bool has_defaults = false;
            for (size_t slot = 1; slot <= takes && slot < defaults.size(); slot++)
                has_defaults = has_defaults || defaults[slot] != nullptr;

            size_t given = arguments == nullptr? 0 : arguments->size();
            if (!named && (!has_defaults || given >= takes))
                return;

            // The argument that has the default value of the param (a constant): null if the param has none.
            auto default_argument = [&](size_t slot) -> argument_t * {
                expression_t * value = slot < defaults.size()? defaults[slot] : nullptr;
                if (value == nullptr)
                    return nullptr;

                cvalue_t cv;
                try
                {
                    cv = value->execute();
                }
                catch (logic_error_t<expression_execute_error_code_t> & e)
                {
                    ast_log(__cctx, value, __c_t::delegate_type_default_error, e.get_message());
                    return nullptr;
                }

                if (is_nan(cv))
                {
                    ast_log(__cctx, value, __c_t::delegate_type_default_error, _T("the default value of a param is not a constant"));
                    return nullptr;
                }

                argument_t * argument = __new_obj<argument_t>();
                argument->expression = __new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(cv));
                argument->expression->parent = function_exp;
                return argument;
            };

            if (arguments == nullptr)
            {
                arguments = __new_obj<arguments_t>();
                function_exp->set_arguments(arguments);
            }

            if (named)
            {
                bool has_names = false;
                for (size_t slot = 1; slot <= takes && slot < names.size(); slot++)
                    has_names = has_names || names[slot] != name_t::null;

                if (!has_names)
                {
                    ast_log(__cctx, at, __c_t::delegate_argument_name_error,
                            _F(_T("the type of the delegate \"%1%\" has no names of its params: the arguments cannot have names"), delegate_name));
                    return;
                }

                std::vector<param_t *> params;
                for (size_t k = 0; k < takes; k++)
                {
                    param_t * param = __new_obj<param_t>();
                    param->name = k + 1 < names.size()? names[k + 1] : name_t::null;
                    param->default_value = k + 1 < defaults.size()? defaults[k + 1] : nullptr;
                    params.push_back(param);
                }

                std::vector<name_t> argument_names;
                for (argument_t * argument : *arguments)
                    argument_names.push_back(name_of(argument));

                std::vector<size_t> order;
                if (!arrange_named_arguments(argument_names, params, order))
                {
                    ast_log(__cctx, at, __c_t::delegate_argument_name_error,
                            _F(_T("the names of the arguments of the call of the delegate \"%1%\" do not match the names of its params"),
                               delegate_name));
                    return;
                }

                size_t used = 0;
                for (size_t index = 0; index < order.size(); index++)
                {
                    if (order[index] != (size_t)-1)
                        used = index + 1;
                }

                std::vector<argument_t *> items(arguments->begin(), arguments->end());
                arguments->eobjects.clear();

                for (size_t index = 0; index < used; index++)
                {
                    argument_t * argument = order[index] != (size_t)-1? items[order[index]] : default_argument(index + 1);
                    if (argument == nullptr)
                        return;

                    argument->name = name_t::null;
                    arguments->push_back(argument);
                }
            }

            // The params that follow the last argument take their default values.
            for (size_t index = arguments->size(); index < takes; index++)
            {
                argument_t * argument = default_argument(index + 1);
                if (argument == nullptr)
                    break;

                arguments->push_back(argument);
            }
        }

        // Walks a lambda that is called at once: ((Int32 x) => x + 1)(2). It has no delegate that
        // gives its return type, it is the type of its body, if it is an expression. The types of
        // its params, if they have none, are those of the arguments.
        void __walk_lambda_call(function_expression_t * function_exp, method_t * method)
        {
            arguments_t * arguments = function_exp->arguments();
            __walk_arguments(arguments);

            size_t count = arguments == nullptr? 0 : arguments->size();
            if (count != method->param_count())
            {
                ast_log(__cctx, function_exp, __c_t::method_not_match, method->get_name(),
                                                                       method->host_type);
                return;
            }

            for (size_t index = 0; index < count; index++)
            {
                param_t * param = (*method->params)[index];
                type_t * arg_type = arguments->at(index)->expression->get_type();

                if (method->lambda_implicit && param->type_name != nullptr
                        && param->type_name->type == uncertain_type_t::instance()
                        && arg_type != nullptr && !is_null(arg_type))
                {
                    param->type_name->type = arg_type;
                }
            }

            __resolve_lambda_return_type(function_exp, method);

            function_exp->set_method(method);
        }

        // The return type of a lambda that no delegate gives is the type of its body: the body is
        // analyzed, with the types of the params of the lambda that are known.
        void __resolve_lambda_return_type(expression_t * exp, method_t * method)
        {
            // The body is analyzed now: its type is the return type.
            if (method->type_name != nullptr
                    && method->type_name->type == uncertain_type_t::instance())
            {
                __wctx.run_pending((ast_walk_context_t::pending_t *)method->lambda_pending);
            }

            // A block that returns only null: its type is object.
            if (method->type_name != nullptr && method->lambda_return_inferred
                    && is_null(method->type_name->type))
            {
                method->type_name->type = __XPool.get_object_type();
                if (method->variable != nullptr)
                    method->variable->reset_type();
            }

            // A block that returns no value.
            if (method->type_name != nullptr
                    && method->type_name->type == uncertain_type_t::instance()
                    && method->lambda_no_value)
            {
                method->type_name->type = __XPool.get_internal_type(vtype_t::void_);
                if (method->variable != nullptr)
                    method->variable->reset_type();
            }

            // A block that returns a value: nothing tells its type.
            if (method->type_name != nullptr
                    && method->type_name->type == uncertain_type_t::instance())
            {
                ast_log(__cctx, exp, __c_t::lambda_type_undetermined);
                method->type_name->type = __XPool.get_object_type();
            }
        }

        // Returns the index of the params generic parameter of the method that the type is, -1 if
        // it is not one.
        static size_t __pack_index(method_t * method, type_t * type)
        {
            if (!is_generic_param(type)
                    || ((generic_param_t *)type)->param_type != generic_param_type_t::params)
                return (size_t)-1;

            for (size_t k = 0, count = method->generic_param_count(); k < count; k++)
            {
                if ((*method->generic_params)[k]->name == ((generic_param_t *)type)->name)
                    return k;
            }

            return (size_t)-1;
        }

        // The type of a type that has generic params of the method, with the types that are
        // known: nullptr if one of them is not known.
        type_t * __substitute(method_t * method, const std::vector<type_t *> & types, type_t * type)
        {
            if (type == nullptr)
                return nullptr;

            if (is_generic_param(type))
            {
                generic_param_t * gp = (generic_param_t *)type;
                for (size_t k = 0, count = method->generic_param_count(); k < count; k++)
                {
                    if ((*method->generic_params)[k]->name == gp->name)
                        return k < types.size()? types[k] : nullptr;
                }

                return type;    // A param of the type of the method.
            }

            if (!has_generic_params(type))
                return type;

            generic_type_t * generic_type = (generic_type_t *)type;

            type_collection_t args;
            for (typex_t arg : generic_type->args)
            {
                // The types of a params generic parameter are all that are left.
                size_t pack_index = __pack_index(method, (type_t *)arg);
                if (pack_index != (size_t)-1)
                {
                    for (size_t k = pack_index; k < types.size(); k++)
                    {
                        if (types[k] == nullptr)
                            return nullptr;

                        args.push_back(types[k]);
                    }

                    continue;
                }

                type_t * arg_type = __substitute(method, types, (type_t *)arg);
                if (arg_type == nullptr)
                    return nullptr;

                args.push_back(arg_type);
            }

            return __XPool.new_generic_type(generic_type->template_, args, generic_type->host_type);
        }

        // Tells a generic param of the method from a type: Delegate<R, T> and the type of the body.
        void __unify(method_t * method, std::vector<type_t *> & types, type_t * param_type,
                                                                      type_t * type)
        {
            if (param_type == nullptr || type == nullptr)
                return;

            if (__pack_index(method, param_type) != (size_t)-1)
                return;

            if (is_generic_param(param_type))
            {
                generic_param_t * gp = (generic_param_t *)param_type;
                for (size_t k = 0, count = method->generic_param_count(); k < count; k++)
                {
                    if ((*method->generic_params)[k]->name == gp->name && k < types.size()
                            && types[k] == nullptr)
                    {
                        types[k] = type;
                    }
                }

                return;
            }

            if (!is_generic(param_type))
                return;

            // The type is the one of the param, or one of its super types: a List<Int32> is an
            // IEnumerable<Int32> that tells TResult of an IEnumerable<TResult>.
            generic_type_t * pt = (generic_type_t *)param_type;
            std::set<type_t *> visited;

            std::function<generic_type_t *(type_t *)> find = [&](type_t * t) -> generic_type_t * {
                if (t == nullptr || !visited.insert(t).second)
                    return nullptr;

                if (is_generic(t) && ((generic_type_t *)t)->template_ == pt->template_)
                    return (generic_type_t *)t;

                generic_type_t * found = nullptr;
                t->each_super_type([&](type_t * super_type) {
                    found = find(super_type);
                    return found == nullptr;
                });

                return found;
            };

            generic_type_t * at = find(type);
            if (at == nullptr)
                return;

            for (size_t k = 0, count = std::min(pt->args.size(), at->args.size()); k < count; k++)
                __unify(method, types, (type_t *)pt->args[k], (type_t *)at->args[k]);
        }

        // The generic arguments that the lambdas tell: the types of the params of a lambda are
        // those of the delegate (they are known now), the type of its body is the return type.
        // Returns false if a generic argument is not known.
        bool __infer_by_lambdas(method_t * method, function_expression_t * function_exp,
                                arguments_t * arguments, std::vector<type_t *> & types)
        {
            if (arguments == nullptr)
                return false;

            // The names of the tuples (anonymous types) that the arguments that are not lambdas have: the params of the lambdas have them.
            std::map<type_t *, type_name_t *> bound_names;
            __bound_names_of_arguments(method, arguments, bound_names);

            for (size_t index = 0, count = std::min((size_t)arguments->size(),
                                        (size_t)method->param_count()); index < count; index++)
            {
                method_t * lambda = get_lambda_method(arguments->at(index)->expression);
                type_t * param_type = method->param_at(index)->get_type();

                if (lambda == nullptr || param_type == nullptr || !has_generic_params(param_type)
                        || ((generic_type_t *)param_type)->template_ != __XPool.get_delegate_type())
                {
                    continue;
                }

                generic_type_t * delegate_type = (generic_type_t *)param_type;
                size_t lambda_count = lambda->params == nullptr? 0 : lambda->params->size();

                // The last argument of the delegate may be a params generic parameter: the types
                // of the params that are left.
                size_t arg_count = delegate_type->args.size();
                size_t pack_index = arg_count > 1?
                            __pack_index(method, (type_t *)delegate_type->args[arg_count - 1])
                          : (size_t)-1;
                bool has_pack = pack_index != (size_t)-1;
                size_t fixed_count = has_pack? arg_count - 2 : arg_count - 1;

                if (has_pack? lambda_count < fixed_count : lambda_count != fixed_count)
                    return false;

                // The types of the params.
                for (size_t k = 0; k < lambda_count; k++)
                {
                    param_t * lambda_param = (*lambda->params)[k];
                    if (lambda_param->type_name == nullptr
                            || lambda_param->type_name->type != uncertain_type_t::instance())
                    {
                        continue;
                    }

                    type_t * arg_type;
                    if (k < fixed_count)
                    {
                        arg_type = __substitute(method, types, (type_t *)delegate_type->args[k + 1]);
                    }
                    else
                    {
                        size_t pack_item = pack_index + (k - fixed_count);
                        arg_type = pack_item < types.size()? types[pack_item] : nullptr;
                    }

                    if (arg_type == nullptr)
                        return false;

                    lambda_param->type_name->type = arg_type;

                    if (k < fixed_count && !bound_names.empty())
                    {
                        type_name_t * names = __bound_names_of_type((type_t *)delegate_type->args[k + 1], bound_names, 0);
                        if (names != nullptr)
                            lambda_param->type_name->take_item_names(names);
                    }
                }

                // The return type of the lambda is the type of its body.
                if (lambda->type_name != nullptr
                        && lambda->type_name->type == uncertain_type_t::instance())
                {
                    __resolve_lambda_return_type(function_exp, lambda);
                }

                if (lambda->variable != nullptr)
                    lambda->variable->reset_type();

                __unify(method, types, (type_t *)delegate_type->args[0],
                        lambda->type_name != nullptr? lambda->type_name->type : nullptr);
            }

            if (std::find(types.begin(), types.end(), nullptr) != types.end())
                return false;

            // The return type of a lambda is the return type of its delegate, when the type of its
            // body is converted to it (a List<Int32> is an IEnumerable<Int32>).
            for (size_t index = 0, count = std::min((size_t)arguments->size(),
                                        (size_t)method->param_count()); index < count; index++)
            {
                method_t * lambda = get_lambda_method(arguments->at(index)->expression);
                type_t * param_type = method->param_at(index)->get_type();

                if (lambda == nullptr || param_type == nullptr || !has_generic_params(param_type)
                        || ((generic_type_t *)param_type)->template_ != __XPool.get_delegate_type()
                        || lambda->type_name == nullptr || lambda->type_name->type == nullptr)
                {
                    continue;
                }

                type_t * declared = __substitute(method, types,
                                        (type_t *)((generic_type_t *)param_type)->args[0]);

                if (declared != nullptr && declared != lambda->type_name->type
                        && is_type_compatible(lambda->type_name->type, declared))
                {
                    lambda->type_name->type = declared;
                    if (lambda->variable != nullptr)
                        lambda->variable->reset_type();
                }
            }

            return true;
        }

        // Tries to get method.
        // Walks arguments.
        void __walk_arguments(arguments_t * arguments)
        {
            if (arguments == nullptr)
                return;

            for (argument_t * argument : *arguments)
            {
                __walk(argument->expression);

                // Only an out argument declares a variable.
                if (argument->expression != nullptr
                        && argument->expression->this_family() == expression_family_t::name
                        && ((name_expression_t *)argument->expression)->declare_type_name != nullptr
                        && argument->atype != param_type_t::out)
                {
                    ast_log(__cctx, argument->expression, __c_t::unexpected_expression,
                                                                        argument->expression);
                }

                // The items of a params generic parameter are the argument that is written with ...,
                // or a tuple of them (a name, or a member: this.items ...): the type tells it later.
                if (argument->atype == param_type_t::extends && !__is_items(argument->expression)
                        && !__may_be_tuple(argument->expression))
                    ast_log(__cctx, argument->expression, __c_t::items_expected);
            }
        }

        // Returns whether the expression can be a tuple that is a value: a name or a member.
        static bool __may_be_tuple(expression_t * exp)
        {
            return exp != nullptr && (exp->this_family() == expression_family_t::name
                                   || exp->this_family() == expression_family_t::binary);
        }

        // Returns whether the expression is the items of a params generic parameter (TArgs ... args).
        static bool __is_items(expression_t * exp)
        {
            if (exp == nullptr || exp->this_family() != expression_family_t::name)
                return false;

            variable_t * variable = ((name_expression_t *)exp)->variable;
            return variable != nullptr && variable->this_type() == variable_type_t::param
                && ((param_variable_t *)variable)->param->ptype == param_type_t::extends;
        }

        // Returns the text of a name of a namespace or an assembly, empty for null.
        static string_t __text_of(const mname_t * name)
        {
            return name == nullptr? string_t() : (string_t)*name;
        }

        // Returns whether the method is an extension method: the methods of the assembly that is
        // compiled have the param (this Type name), the others have ExtensionAttribute.
        static bool __is_extension_method(method_t * method)
        {
            method_ast_node_t * node = dynamic_cast<method_ast_node_t *>(method);
            if (node != nullptr)
                return node->has_this_param();

            general_type_t * extension_type = __XPool.get_extension_attribute_type();
            return extension_type != nullptr && method->has_attribute(extension_type);
        }

        // Returns the object of a call, in obj.Method(args): the member expression that has it
        // is returned by out_member.
        expression_t * __receiver_of(function_expression_t * function_exp,
                                                    binary_expression_t ** out_member)
        {
            binary_expression_t * member = nullptr;

            expression_t * parent = function_exp->parent;
            expression_t * namex = function_exp->namex;

            if (parent != nullptr && parent->this_family() == expression_family_t::binary
                    && ((binary_expression_t *)parent)->op() == operator_t::member_point
                    && ((binary_expression_t *)parent)->exp2() == function_exp)
            {
                member = (binary_expression_t *)parent;
            }
            else if (namex != nullptr && namex->this_family() == expression_family_t::binary
                    && ((binary_expression_t *)namex)->op() == operator_t::member_point)
            {
                member = (binary_expression_t *)namex;
            }

            *out_member = member;
            return member == nullptr? nullptr : member->exp1();
        }

        // Collects the namespaces where the extension methods are searched: the current
        // namespace and its parents, and the namespaces of the usings.
        void __collect_extension_namespaces(std::vector<const mname_t *> & namespaces)
        {
            for (const mname_t * ns = ns_to_full_name(__wctx.current_namespace()); ;
                                                            ns = __wctx.parent_of(ns))
            {
                namespaces.push_back(ns);
                if (ns == nullptr)
                    break;
            }

            document_t * document = __wctx.current_document();
            if (document == nullptr)
                return;

            for (using_namespace_t * using_ns : document->all_using_namespaces())
            {
                if (using_ns->alias.empty() && !using_ns->is_static)
                    namespaces.push_back(to_mname(using_ns->ns));
            }
        }

        // Finds the extension method that is called as a member of an object: obj.Name(args) is
        // Type.Name(obj, args), the Type is a static class of the namespaces that are used. The
        // call is changed to it, and walked again, when there is one.
        bool __walk_extension_method(name_t name, function_expression_t * function_exp)
        {
            binary_expression_t * member;
            expression_t * receiver = __receiver_of(function_exp, &member);

            if (receiver == nullptr)
                return false;

            // Type.Method(args) is not the call of an extension method.
            if (receiver->this_family() == expression_family_t::name
                    && ((name_expression_t *)receiver)->expression_type
                                                        != name_expression_type_t::variable
                    && ((name_expression_t *)receiver)->expression_type
                                                        != name_expression_type_t::__default__)
            {
                return false;
            }

            type_t * receiver_type = get_expression_type(__cctx, receiver);
            if (receiver_type == nullptr)
                return false;

            arguments_t * arguments = function_exp->arguments();

            atypes_t atypes;
            atypes.push_back(receiver_type);
            if (arguments != nullptr)
                __fill_atypes(__cctx, atypes, arguments);   // Appends them after the object.

            std::vector<const mname_t *> namespaces;
            __collect_extension_namespaces(namespaces);

            std::vector<assembly_t *> assemblies { &__wctx.assembly };
            if (document_t * document = __wctx.current_document())
            {
                for (import_t * import : document->all_imports())
                {
                    assembly_t * assembly = __wctx.load_assembly(
                        to_mname(import->package), to_mname(import->assembly)
                    );

                    if (assembly != nullptr && std::find(assemblies.begin(), assemblies.end(),
                                                                assembly) == assemblies.end())
                        assemblies.push_back(assembly);
                }
            }

            std::set<string_t> used_namespaces;
            for (const mname_t * ns : namespaces)
                used_namespaces.insert(__text_of(ns));

            if (function_exp->implicit_extension_namespace != nullptr)
                used_namespaces.insert(string_t(function_exp->implicit_extension_namespace));

            general_type_t * found_type = nullptr;
            bool ambiguous = false;

            // The assemblies and the classes that have the extension methods are marked with
            // ExtensionAttribute, the others are not looked at. (The marks of the assembly that
            // is compiled are written when its methods are walked: all its classes are looked at.)
            general_type_t * extension_type = __XPool.get_extension_attribute_type();

            // A struct that is a variable is tried by reference first: the methods that take it so (this ref P p, `ref` of a struct) are the ones that are
            // meant for it, and they are better than the ones that take a copy of it (or a boxed one: IEnumerable<T> of an inline array).
            bool by_ref = false;
            expression_family_t receiver_family = receiver->this_family();
            bool addressable = is_value_type(receiver_type) && (receiver_family == expression_family_t::name
                    || receiver_family == expression_family_t::index || receiver_family == expression_family_t::binary);

            for (int pass = addressable? 0 : 1; pass < 2 && found_type == nullptr; pass++)
            {
                by_ref = pass == 0;
                atypes[0].ptype = by_ref? param_type_t::ref : param_type_t::__default__;

                for (assembly_t * assembly : assemblies)
                {
                    bool compiling = assembly == &__wctx.assembly;

                    if (!compiling && (extension_type == nullptr
                                            || !assembly->has_attribute(extension_type)))
                        continue;

                    assembly->types.each_general_types([&](general_type_t * t) {
                        if (!t->is_static() || t->host_type != nullptr || t->is_generic())
                            return;

                        if (!compiling && !t->has_attribute(extension_type))
                            return;

                        // The namespace of the type of another assembly begins with the name of the
                        // assembly: using System; is the namespace of the assembly.
                        string_t type_ns = t->namespace_ == nullptr? string_t()
                                                    : __text_of(t->namespace_->full_name);
                        if (!compiling)
                        {
                            string_t assembly_name = __text_of(assembly->name);
                            type_ns = type_ns.empty()? assembly_name : assembly_name + _T(".") + type_ns;
                        }

                        if (used_namespaces.find(type_ns) == used_namespaces.end())
                            return;

                        analyze_member_args_t args(
                            member_type_t::method, name, &atypes, function_exp->generic_args
                        );
                        args.throw_on_not_found = true;

                        try
                        {
                            method_t * method = (method_t *)t->get_member(args, false);
                            if (method == nullptr || !__is_extension_method(method))
                                return;

                            if (found_type != nullptr && found_type != t)
                                ambiguous = true;

                            found_type = t;
                        }
                        catch (const method_compare_error_t &) { }
                        catch (const logic_error_t<common_error_code_t> &) { }
                    });
                }
            }

            if (found_type == nullptr || ambiguous)
                return false;

            // The object is the first argument, the member is a member of the static class.
            arguments_t * new_arguments = __new_obj<arguments_t>();

            argument_t * first = __new_obj<argument_t>();
            first->expression = receiver;
            if (by_ref)
                first->atype = param_type_t::ref;
            new_arguments->push_back(first);

            if (arguments != nullptr)
            {
                for (argument_t * argument : *arguments)
                    new_arguments->push_back(argument);
            }

            function_exp->set_arguments(new_arguments);

            name_expression_t * type_exp =
                        __new_obj<system_expression_t<name_expression_t>>((type_t *)found_type);
            type_exp->parent = member;
            member->exps[0] = type_exp;

            __walk_method(found_type, name, function_exp);
            return true;
        }

        // Walks methods.
        // A call that has a dynamic argument and that no overload takes (the type Dynamic matches only Dynamic and Object): it is chosen when the program runs.
        //   obj.Add(d)      ->  Dynamic.CallMethod(obj, "Add", d)
        //   Math.Max(d, 1)  ->  Dynamic.CallStatic(typeof(Math), "Max", d, 1)
        //   Add(d)          ->  Dynamic.CallMethod(this, "Add", d)       (typeof(Current) in a static method)
        // The result is a dynamic value. The new call is walked as a call of the static method of Dynamic.
        bool __walk_dynamic_method_call(type_t * type, name_t name, function_expression_t * function_exp, atypes_t & atypes)
        {
            type_t * dyn_type = nullptr;
            for (const atype_t & atype : atypes)
            {
                if (is_dynamic_type(atype.type))
                {
                    dyn_type = atype.type;
                    break;
                }
            }

            if (dyn_type == nullptr || is_dynamic_type(type))
                return false;

            if (function_exp->generic_args != nullptr)
            {
                ast_log(__cctx, function_exp, __c_t::dynamic_not_supported, _T("a call with generic arguments"));
                return true;
            }

            auto type_of = [this](type_t * t) -> expression_t * {
                auto * exp = __new_obj<system_expression_t<type_of_expression_t>>();
                exp->type_name = __new_obj<type_name_t>(t);
                return exp;
            };

            expression_t * parent = function_exp->parent;
            bool has_receiver = parent != nullptr && parent->this_family() == expression_family_t::binary
                && ((binary_expression_t *)parent)->op() == operator_t::member_point
                && ((binary_expression_t *)parent)->exp2() == function_exp;

            expression_t * target = nullptr;
            bool is_static = false;

            if (has_receiver)
            {
                target = ((binary_expression_t *)parent)->exp1();
                if (target->this_family() == expression_family_t::name
                        && ((name_expression_t *)target)->expression_type == name_expression_type_t::type)
                {
                    is_static = true;
                    target = type_of(((name_expression_t *)target)->type);
                }
            }
            else
            {
                method_t * current = __wctx.current_method();
                if (current == nullptr || current->is_static())
                {
                    is_static = true;
                    target = type_of(type);
                }
                else
                {
                    auto * this_exp = __new_obj<system_expression_t<this_expression_t>>();
                    this_exp->set_type(__wctx.current_type());
                    target = this_exp;
                }
            }

            arguments_t * arguments = __new_obj<arguments_t>();

            argument_t * first = __new_obj<argument_t>();
            first->expression = target;
            arguments->push_back(first);

            argument_t * second = __new_obj<argument_t>();
            second->expression = __string_constant(name);
            arguments->push_back(second);

            if (function_exp->arguments() != nullptr)
            {
                for (argument_t * argument : *function_exp->arguments())
                    arguments->push_back(argument);
            }

            name_t call_name = __to_name_of(is_static? _T("CallStatic") : _T("CallMethod"));

            if (has_receiver)
            {
                auto * dyn_name = __new_obj<system_expression_t<name_expression_t>>(dyn_type);
                dyn_name->parent = parent;
                ((binary_expression_t *)parent)->exps[0] = dyn_name;
            }

            function_exp->set_arguments(arguments);
            function_exp->set_namex(__new_obj<system_expression_t<name_expression_t>>(call_name));

            __walk_method(dyn_type, call_name, function_exp);
            return true;
        }

        void __walk_method(type_t * type, name_t name, function_expression_t * function_exp)
        {
            // _PF(_T("type: %1%, name: %2%, function_exp: %3%"), type, name, function_exp);

            // Abs(x): the name is not qualified (a method of `using static` is possible).
            bool unqualified = type == nullptr;

            if (type == nullptr)
            {
                type = __wctx.current_type();
                if (type == nullptr)
                {
                    ast_log(__cctx, function_exp, __c_t::type_undetermind, function_exp);
                    ast_poison(as<code_element_t *>(function_exp));
                    return;
                }
            }

            arguments_t * arguments = function_exp->arguments();
            __walk_arguments(arguments);

            atypes_t atypes;
            __fill_atypes(__cctx, atypes, arguments);

            method_t * method;
            analyze_member_args_t am_args(
                member_type_t::method, name, &atypes, function_exp->generic_args
            );
            am_args.throw_on_not_found = true;

            try
            {
                method = (method_t *)__get_method_member(type, am_args);
            }
            catch (const method_compare_error_t & e)
            {
                auto & methods = e.related_methods;
                string_t s = al::join_str(methods.begin(), methods.end(), _T(", "));

                switch (e.error_code)
                {
                    case method_compare_error_code_t::conflict:
                        // An argument whose type is lost by an error that is told matches every method: it is not a conflict of its own.
                        if (al::any_of(atypes, [](const atype_t & a) {
                                return a.type == nullptr || a.type->this_gtype() == gtype_t::uncertain; }))
                            break;

                        ast_log(__cctx, function_exp, __c_t::method_conflict, name, type, s);
                        break;

                    case method_compare_error_code_t::not_match:
                        // The method is an extension method, if the type has none.
                        if (__walk_extension_method(name, function_exp))
                            return;

                        // Or a static method of a type of `using static`.
                        if (unqualified && __walk_static_using_method(name, function_exp))
                            return;

                        // Or a call that has a dynamic argument: it is chosen when the program runs.
                        if (__walk_dynamic_method_call(type, name, function_exp, atypes))
                            return;

                        // An argument has no type because of an error that is told: the call
                        // cannot match for that reason, and it is not an error of its own.
                        if (__cctx.compile_context.error_count() > 0
                            && al::any_of(atypes, [](const atype_t & a) { return a.type == nullptr; }))
                            return;

                        {
                            // The call that a language made has no place of its own: the place of its name tells it.
                            code_element_t * place = (function_exp->get_code_unit() == nullptr && function_exp->namex != nullptr)?
                                                            (code_element_t *)function_exp->namex : (code_element_t *)function_exp;

                            if (methods.empty())
                            {
                                ast_log_root(__cctx, place, __c_t::method_not_found, name, type);
                            }
                            else
                                ast_log(__cctx, place, __c_t::method_not_match, name, type);
                        }

                        break;

                    case method_compare_error_code_t::auto_determined_failed:
                        ast_log(__cctx, function_exp, __c_t::type_arguments_cannot_be_inferred,
                                name, type);
                        break;
                                        
                    default:
                        break;
                }

                return;
            }

            // The arguments that have names are put in the order of the params.
            arrange_arguments(arguments, method);

            // An argument of a language that writes no ref at the call (ByRef of vb) is passed by reference to a param that is ref.
            if (arguments != nullptr)
            {
                for (size_t index = 0, count = std::min((size_t)arguments->size(), (size_t)method->param_count()); index < count; index++)
                {
                    argument_t * argument = arguments->at(index);
                    if (argument->implicit_ref && argument->atype == param_type_t::__default__
                            && method->param_object_at(index)->ptype == param_type_t::ref)
                        argument->atype = param_type_t::ref;
                }
            }

            type_collection_t tc;

            // The generic arguments that are inferred: the types that the lambdas tell (the return
            // types of them) are not known yet, when the method is chosen.
            std::vector<type_t *> inferred(am_args.out_arg_types.begin(),
                                           am_args.out_arg_types.end());

            if (function_exp->generic_args == nullptr
                    && std::find(inferred.begin(), inferred.end(), nullptr) != inferred.end()
                    && !__infer_by_lambdas(method, function_exp, arguments, inferred))
            {
                ast_log(__cctx, function_exp, __c_t::type_arguments_cannot_be_inferred,
                        name, type);
                return;
            }

            if (function_exp->generic_args == nullptr)
                al::copy(inferred, std::back_inserter(tc));
            else
                fill_type_collection(tc, function_exp->generic_args);

            // A generic method whose type argument is inferred from a dynamic argument (Math.Max(d, 1)): it is bound when the program runs.
            if (function_exp->generic_args == nullptr && !tc.empty()
                    && al::any_of(tc, [](const typex_t & t) { return is_dynamic_type(t.type()); })
                    && __walk_dynamic_method_call(type, name, function_exp, atypes))
                return;

            // The lambdas that are arguments are converted to the types of the params.
            if (arguments != nullptr && tc.empty() && method->generic_params == nullptr)
            {
                for (size_t index = 0, count = std::min((size_t)arguments->size(),
                                                (size_t)method->param_count()); index < count; index++)
                {
                    bind_lambda_to_type(arguments->at(index)->expression,
                                        method->param_at(index)->get_type());
                }
            }

            if (tc.empty())
            {
                function_exp->set_method(method);
            }
            else
            {
                generic_method_t * generic_method = __XPool.new_generic_method(method, tc, type);
                function_exp->set_method(generic_method);

                // The types of the params and the return type that are made from the arguments.
                generic_method->get_type();
                for (size_t k = 0, count = generic_method->param_count(); k < count; k++)
                    generic_method->param_type_at(k);

                __wctx.commit_types();

                // The lambdas are converted to the delegates that the generic arguments tell.
                if (arguments != nullptr)
                {
                    for (size_t index = 0, count = std::min((size_t)arguments->size(),
                                (size_t)generic_method->param_count()); index < count; index++)
                    {
                        bind_lambda_to_type(arguments->at(index)->expression,
                                            generic_method->param_type_at(index).type());
                    }
                }

                // The params of the lambdas have the names of the tuples (anonymous types) that the other arguments have.
                if (arguments != nullptr)
                    __name_lambda_params(method, arguments);
            }

            // The items of a params generic parameter that are given to a parameter that takes
            // them: they are written with ...
            if (arguments != nullptr)
            {
                method_base_t * chosen = function_exp->get_method();
                for (size_t index = 0, count = std::min((size_t)arguments->size(),
                                (size_t)chosen->param_count()); index < count; index++)
                {
                    argument_t * argument = arguments->at(index);
                    type_t * param_type = chosen->param_type_at(index).type();

                    if (argument->atype != param_type_t::extends && __is_items(argument->expression)
                            && param_type != nullptr && is_generic_param(param_type)
                            && ((generic_param_t *)param_type)->param_type
                                                        == generic_param_type_t::params)
                    {
                        ast_log(__cctx, argument->expression, __c_t::items_without_dots,
                                    ((param_variable_t *)((name_expression_t *)
                                        argument->expression)->variable)->param->name);
                    }
                }
            }

            // A call without arguments of a method that takes params ReadOnlySpan<T>: the collection is empty.
            if (arguments == nullptr && function_exp->get_method() != nullptr)
            {
                method_base_t * chosen = function_exp->get_method();
                size_t chosen_count = chosen->param_count();
                param_t * chosen_last = chosen_count == 1? chosen->param_object_at(0) : nullptr;
                type_t * chosen_type = chosen_last != nullptr? chosen->param_type_at(0).type() : nullptr;

                if (chosen_last != nullptr && chosen_last->ptype == param_type_t::params && chosen_type != nullptr
                        && chosen_type->this_gtype() == gtype_t::generic)
                {
                    arguments = __new_obj<arguments_t>();
                    function_exp->set_arguments(arguments);
                }
            }

            // [Conditional("X")] with X not defined: the call is left out.
            if (function_exp->get_ftype() == function_expression_type_t::method && function_exp->get_method() != nullptr
                    && to_general(function_exp->get_method()) != nullptr
                    && to_general(function_exp->get_method())->trait == method_trait_t::normal
                    && is_void_type(function_exp->get_type())
                    && call_is_conditional_omitted(function_exp, function_exp->get_method()))
            {
                function_exp->omitted = true;
            }

            // A call without arguments of a method that has caller attributes: the arguments are made for them.
            if (arguments == nullptr && method_has_caller_params(function_exp->get_method()))
            {
                arguments = __new_obj<arguments_t>();
                function_exp->set_arguments(arguments);
            }

            // The arguments that an implicit operator converts to the types of the params.
            convert_arguments(__cctx, __wctx, arguments, function_exp->get_method(), function_exp);

            // out var value: the type is that of the param.
            if (arguments != nullptr)
            {
                method_base_t * chosen = function_exp->get_method();
                for (size_t index = 0, count = std::min((size_t)arguments->size(),
                                (size_t)chosen->param_count()); index < count; index++)
                {
                    expression_t * arg_exp = arguments->at(index)->expression;
                    if (arg_exp == nullptr || arg_exp->this_family() != expression_family_t::name)
                        continue;

                    name_expression_t * declared = (name_expression_t *)arg_exp;
                    if (declared->declare_type_name == nullptr
                            || declared->declare_type_name->type == nullptr
                            || declared->declare_type_name->type->this_gtype() != gtype_t::uncertain)
                        continue;

                    type_t * param_type = chosen->param_type_at(index).type();
                    if (param_type != nullptr)
                    {
                        declared->declare_type_name->type = param_type;
                        declared->declare_type_name->nullable = true;
                    }
                }
            }

            if (!inferred.empty() && function_exp->generic_args == nullptr)
            {
                function_exp->generic_args = __new_obj<generic_args_t>();
                for (type_t * arg_type : inferred)
                {
                    generic_arg_t * generic_arg = __new_obj<generic_arg_t>();
                    generic_arg->type_name = __new_obj<type_name_t>(arg_type);

                    function_exp->generic_args->push_back(generic_arg);
                }
            }
        }

        // Walks method expression.
        void __walk_new(new_expression_t * exp)
        {
            new_ast_node_t * with_node = dynamic_cast<new_ast_node_t *>(exp);
            if (with_node != nullptr && with_node->is_with)
            {
                __walk_with(with_node);
                return;
            }

            // new { A = 1, B = "x" }: an anonymous type, it is a tuple that has the names.
            if (with_node != nullptr && with_node->type_name == nullptr && !with_node->has_parentheses
                    && !with_node->inits.empty())
            {
                __walk_anonymous(with_node);
                return;
            }

            // new(...): the type is that of the context (List<Int32> list = new();), or it is told later.
            if (exp->type_name == nullptr)
            {
                type_t * target = pick_type_from_current_context(exp);
                new_ast_node_t * node = dynamic_cast<new_ast_node_t *>(exp);

                if (node != nullptr && target != nullptr && target->this_gtype() != gtype_t::uncertain)
                    node->retarget_type(__wctx, target);
            }
        }

        // Creates a new object.
        template<typename t, typename ... args_t>
        t * __new_obj(args_t && ... args)
        {
            return __cctx.compile_context.new_obj<t>(std::forward<args_t>(args) ...);
        }

        #undef __CheckWalk
    };

    // Walks the items of a lambda that were kept apart.
    void analyze_lambda_now(ast_walk_context_t & context, expression_t * expression)
    {
        if (expression == nullptr || expression->this_family() != expression_family_t::name)
            return;

        name_expression_t * name_exp = (name_expression_t *)expression;
        if (name_exp->expression_type != name_expression_type_t::variable
                || name_exp->variable == nullptr
                || name_exp->variable->this_type() != variable_type_t::method)
        {
            return;
        }

        method_t * method = ((method_variable_t *)name_exp->variable)->method;
        if (method != nullptr && method->is_lambda && method->lambda_pending != nullptr)
            context.run_pending((ast_walk_context_t::pending_t *)method->lambda_pending);
    }

    // Whether the type is the type of `dynamic` (System.Dynamic).
    bool is_dynamic_type(type_t * type)
    {
        return type != nullptr && type == __XPool.get_dynamic_type();
    }

    // The value of a dynamic expression: expression.Value (the object that the Dynamic holds).
    expression_t * make_dynamic_value(expression_t * expression)
    {
        auto * value = __XPool.new_obj<system_expression_t<binary_expression_t>>(
            operator_t::member_point, expression,
            __XPool.new_obj<system_expression_t<name_expression_t>>(__XPool.to_name(_T("Value")))
        );

        expression->parent = value;
        return value;
    }

    // Returns whether the type is a ref struct (ref struct S { }, it can be a generic instance of one).
    bool is_ref_struct_type(type_t * type)
    {
        if (type == nullptr)
            return false;

        if (type->this_gtype() == gtype_t::generic)
            type = ((generic_type_t *)type)->template_;

        if (type == nullptr || type->this_gtype() != gtype_t::general)
            return false;

        general_type_t * general = (general_type_t *)type;
        return general->decorate != nullptr && general->decorate->is_ref;
    }

    // Returns whether the operator is a compound assignment (+=, -=, <<=, ...): a type can declare it as an instance method (operator +=).
    bool is_compound_assign_operator(operator_t op)
    {
        switch (op)
        {
            case operator_t::add_assign: case operator_t::sub_assign: case operator_t::mul_assign:
            case operator_t::div_assign: case operator_t::mod_assign:
            case operator_t::left_shift_assign: case operator_t::right_shift_assign:
            case operator_t::bit_and_assign: case operator_t::bit_or_assign: case operator_t::bit_xor_assign:
                return true;

            default:
                return false;
        }
    }

    // Makes the test of a condition whose type has operator true (T.op_True(condition)), returns nullptr when the type has not it.
    expression_t * make_user_true_test(ast_context_t & cctx, ast_walk_context_t & wctx, expression_t * condition)
    {
        type_t * type = condition->get_type();
        if (type == nullptr || !al::in(type->this_ttype(), ttype_t::class_, ttype_t::struct_))
            return nullptr;

        atypes_t atypes;
        atypes.push_back(type);

        method_t * method = nullptr;
        try
        {
            method = find_method(type, method_trait_t::default_, __XPool.to_name(_T("op_True")), nullptr, &atypes);
        }
        catch (const method_compare_error_t &)
        {
            return nullptr;
        }

        if (method == nullptr || !method->is_static() || method->get_type() == nullptr || method->get_type()->this_vtype() != vtype_t::bool_)
            return nullptr;

        auto * function = __XPool.new_obj<system_expression_t<function_expression_t>>();
        function->set_namex(__XPool.new_obj<system_expression_t<name_expression_t>>(__XPool.to_name(_T("op_True"))));

        arguments_t * arguments = __XPool.new_obj<arguments_t>();
        argument_t * argument = __XPool.new_obj<argument_t>();
        argument->expression = condition;
        arguments->push_back(argument);
        function->set_arguments(arguments);

        auto * call = __XPool.new_obj<system_expression_t<binary_expression_t>>(
            operator_t::member_point, __XPool.new_obj<system_expression_t<name_expression_t>>(type), function
        );

        call->parent = condition->parent;
        condition->parent = call;
        walk_expression(cctx, wctx, call);

        return call;
    }

    // Walks expression.
    void walk_expression(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                expression_t * expression)
    {
        // _P(_T("walk_expression: "), expression);

        if (expression != nullptr)
            __walk_expression_t(cctx, wctx).walk(expression);
    }

    ////////// ////////// ////////// ////////// //////////
    // find_method

    // The expression in a cast that calls the implicit operator of the types, if there is one.
    expression_t * insert_user_conversion(expression_t * expression, type_t * to)
    {
        if (expression == nullptr || to == nullptr)
            return expression;

        type_t * from = expression->get_type();

        // null stays null in a type that has it (a user conversion from String? does not make a Node of it).
        if (from != nullptr && is_null(from) && can_be_null(to))
            return expression;

        // null is the delegate that has no method: Action a = null;
        if (from != nullptr && is_null(from) && is_delegate_value(to))
        {
            auto * zero = __XPool.new_obj<system_expression_t<default_value_expression_t>>(__XPool.to_type_name(to));
            zero->parent = expression->parent;
            return zero;
        }

        if (from == nullptr || is_type_compatible(from, to) || is_constant_compatible(expression, to)
                || (find_user_conversion(from, to, false, false) == nullptr && inline_array_conversion_kind(from, to) == 0))
        {
            return expression;
        }

        expression_t * parent = expression->parent;

        auto * cast = __XPool.new_obj<system_expression_t<type_cast_expression_t>>(
            __XPool.to_type_name(to), expression
        );

        cast->is_implicit = true;
        cast->parent = parent;
        return cast;
    }

    namespace
    {
        // Which caller attribute the param has: 0 CallerMemberName, 1 CallerFilePath, 2 CallerLineNumber; -1 if none.
        int __caller_kind_of(param_t * param)
        {
            if (param == nullptr || param->default_value == nullptr)
                return -1;

            for (int kind = 0; kind < 3; kind++)
            {
                general_type_t * type = __XPool.get_caller_attribute_type(kind);
                if (type != nullptr && param->get_attribute(type) != nullptr)
                    return kind;
            }

            return -1;
        }

        // The place of the call as the user wrote it: the path of the file and the line (the first is 1).
        bool __caller_place(expression_t * call, string_t & path, int32_t & line)
        {
            // The position of the call, or of the one that has it.
            const code_unit_t * cu = nullptr;
            for (expression_t * at = call; at != nullptr && cu == nullptr; at = at->parent)
            {
                code_element_t * ce = as<code_element_t *>(at);
                const code_unit_t * unit = ce != nullptr? ce->get_code_unit() : nullptr;
                if (unit != nullptr && unit->s != nullptr && unit->file != nullptr)
                    cu = unit;
            }

            if (cu == nullptr)
                return false;

            code_unit_t resolved = cu->file->resolve(*cu);
            const code_file_t * file = resolved.file != nullptr? resolved.file : cu->file;
            const char_t * source = file->get_source_code();

            path = file->get_file_path();
            line = 0;

            if (source != nullptr && resolved.s >= source)
            {
                line = 1;
                for (const char_t * p = source; p < resolved.s && *p != _T('\0'); p++)
                {
                    if (*p == _T('\n'))
                        line++;
                }
            }

            return true;
        }

    }

    // The conditions that the method has ([Conditional("DEBUG")]); a call is kept when any of them is defined for the file of the call.
    bool call_is_conditional_omitted(expression_t * call, method_base_t * method)
    {
        {
            general_type_t * conditional_type = __XPool.get_conditional_attribute_type();
            method_t * general = method != nullptr && conditional_type != nullptr? to_general(method) : nullptr;
            if (general == nullptr)
                return false;

            with_attributes_object_t::output_attributes_t attributes;
            general->get_attributes(attributes, conditional_type);

            if (attributes.empty())
                return false;

            // The file of the call.
            const code_unit_t * cu = nullptr;
            for (expression_t * at = call; at != nullptr && cu == nullptr; at = at->parent)
            {
                code_element_t * ce = as<code_element_t *>(at);
                const code_unit_t * unit = ce != nullptr? ce->get_code_unit() : nullptr;
                if (unit != nullptr && unit->s != nullptr && unit->file != nullptr)
                    cu = unit;
            }

            if (cu == nullptr)
                return false;

            code_unit_t resolved = cu->file->resolve(*cu);

            for (attribute_t * attribute : attributes)
            {
                if (attribute->arguments == nullptr || attribute->arguments->size() == 0
                        || attribute->arguments->at(0)->expression == nullptr)
                    continue;

                try
                {
                    cvalue_t value = attribute->arguments->at(0)->expression->execute();
                    if (value.value_type != cvalue_type_t::string)
                        continue;

                    string_t symbol(value.string, value.get_string_length());
                    if (is_symbol_defined(cu->file, symbol) || (resolved.file != nullptr && is_symbol_defined(resolved.file, symbol)))
                        return false;
                }
                catch (const error_t &)
                {
                }
            }

            return true;
        }
    }

    // Whether a param of the method has a caller attribute: the call needs the arguments for them.
    bool method_has_caller_params(method_base_t * method)
    {
        if (method == nullptr)
            return false;

        for (size_t index = 0, count = method->param_count(); index < count; index++)
        {
            if (__caller_kind_of(method->param_object_at(index)) >= 0)
                return true;
        }

        return false;
    }

    // The arguments that a call does not give for the params that have a caller attribute (CallerMemberName, CallerFilePath,
    // CallerLineNumber): the member that calls, the file and the line of the call. An argument that was skipped by a named argument takes
    // the value too; a value that the call gives is kept.
    static void __fill_caller_arguments(ast_walk_context_t & wctx, arguments_t * arguments,
                                            method_base_t * method, expression_t * call)
    {
        size_t param_count = method->param_count();
        int last = -1;
        std::vector<int> kinds(param_count, -1);

        for (size_t index = 0; index < param_count; index++)
        {
            kinds[index] = __caller_kind_of(method->param_object_at(index));
            if (kinds[index] >= 0)
                last = (int)index;
        }

        if (last < 0)
            return;

        auto make_argument = [&](int kind) -> argument_t * {
            expression_t * value = nullptr;

            if (kind == 0)
            {
                method_t * current = wctx.current_method();
                string_t member = current != nullptr? (string_t)current->name : string_t();

                if (current != nullptr && current->trait == method_trait_t::constructor)
                    member = _T(".ctor");
                else if (current != nullptr && current->trait == method_trait_t::static_constructor)
                    member = _T(".cctor");

                value = __XPool.new_obj<system_expression_t<cvalue_expression_t>>(
                    __XPool.new_obj<cvalue_t>(__XPool.spool.to_sid(member).c_str())
                );
            }
            else
            {
                string_t path;
                int32_t line = 0;
                __caller_place(call, path, line);

                if (kind == 1)
                    value = __XPool.new_obj<system_expression_t<cvalue_expression_t>>(
                        __XPool.new_obj<cvalue_t>(__XPool.spool.to_sid(path).c_str())
                    );
                else
                    value = __XPool.new_obj<system_expression_t<cvalue_expression_t>>(
                        __XPool.new_obj<cvalue_t>(line)
                    );
            }

            argument_t * argument = __XPool.new_obj<argument_t>();
            argument->expression = value;
            value->parent = call;
            return argument;
        };

        // A value that a named argument skipped.
        for (size_t index = 0; index < (size_t)arguments->size() && index < param_count; index++)
        {
            argument_t * argument = arguments->at(index);
            if (argument->is_default && kinds[index] >= 0)
            {
                argument_t * made = make_argument(kinds[index]);
                argument->expression = made->expression;
                argument->is_default = false;
            }
        }

        // The params after the last argument, up to the last one that has the attribute.
        for (size_t index = arguments->size(); index <= (size_t)last; index++)
        {
            if (kinds[index] >= 0)
            {
                arguments->push_back(make_argument(kinds[index]));
                continue;
            }

            param_t * param = method->param_object_at(index);
            if (param == nullptr || param->default_value == nullptr)
                return;

            argument_t * argument = __XPool.new_obj<argument_t>();
            argument->expression = param->default_value;
            argument->is_default = true;
            arguments->push_back(argument);
        }
    }

    // Converts the arguments of a call to the types of the params; a tuple literal is made for the
    // type of the param.
    void convert_arguments(ast_context_t & cctx, ast_walk_context_t & wctx,
                                        arguments_t * arguments, method_base_t * method, expression_t * call)
    {
        if (method == nullptr)
            return;

        // A call without arguments can have the arguments that the caller attributes make.
        if (arguments == nullptr)
            return;

        arrange_arguments(arguments, method);
        __fill_caller_arguments(wctx, arguments, method, call);

        // params ReadOnlySpan<T> items (a params that is not an array): the arguments after the fixed ones are the items of a
        // collection expression, that is the argument of the param, as [a, b, c] is.
        if (size_t param_count = method->param_count(); param_count > 0)
        {
            param_t * last = method->param_object_at(param_count - 1);
            type_t * last_type = method->param_type_at(param_count - 1).type();

            if (last != nullptr && last->ptype == param_type_t::params && last_type != nullptr
                    && last_type->this_gtype() == gtype_t::generic && !has_generic_params(last_type))
            {
                bool normal = false;
                if (arguments->size() == param_count)
                {
                    expression_t * only = arguments->at(param_count - 1)->expression;
                    type_t * only_type = only != nullptr? only->get_type() : nullptr;

                    normal = only != nullptr && ((only->this_family() == expression_family_t::tuple
                                                    && ((tuple_expression_t *)only)->is_collection)
                                                || (only_type != nullptr && (is_type_compatible(only_type, last_type)
                                                    || find_user_conversion(only_type, last_type, false, false) != nullptr)));
                }

                if (!normal && arguments->size() >= param_count - 1)
                {
                    auto * items = __XPool.new_obj<system_expression_t<tuple_expression_t>>();
                    items->is_collection = true;

                    expression_t * parent = arguments->size() >= param_count? arguments->at(param_count - 1)->expression->parent : call;
                    std::vector<argument_t *> all(arguments->begin(), arguments->end());
                    arguments->eobjects.clear();

                    for (size_t k = 0; k < all.size(); k++)
                    {
                        if (k < (size_t)param_count - 1)
                        {
                            arguments->push_back(all[k]);
                            continue;
                        }

                        all[k]->expression->parent = items;
                        items->append(all[k]->expression);
                    }

                    items->parent = parent;
                    items->walked = true;       // the items are walked, the collection waits for the type of the param

                    argument_t * argument = __XPool.new_obj<argument_t>();
                    argument->expression = items;
                    arguments->push_back(argument);

                    retarget_tuple(cctx, wctx, items, last_type);
                }
            }
        }

        for (size_t index = 0, count = std::min((size_t)arguments->size(), (size_t)method->param_count());
                                                                                    index < count; index++)
        {
            argument_t * argument = arguments->at(index);
            if (argument->atype != param_type_t::__default__
                    || (argument->expression->this_family() != expression_family_t::tuple
                        && argument->expression->this_family() != expression_family_t::new_
                        && argument->expression->this_family() != expression_family_t::default_value))
                continue;

            type_t * param_type = method->param_type_at(index).type();
            if (param_type != nullptr && !is_generic_param(param_type) && !has_generic_params(param_type))
                retarget_tuple(cctx, wctx, argument->expression, param_type);
        }

        convert_arguments(arguments, method);

        // The items of a params array: a dynamic value is the value that it holds, not the box of the struct (Dynamic.CallMethod(obj, "Add", d)).
        size_t param_count = method->param_count();
        param_t * last = param_count > 0? method->param_object_at(param_count - 1) : nullptr;
        if (last != nullptr && last->ptype == param_type_t::params)
        {
            type_t * array_type = method->param_type_at(param_count - 1).type();
            if (array_type != nullptr && array_type->this_gtype() == gtype_t::array
                    && !is_dynamic_type(((array_type_t *)array_type)->element_type))
            {
                for (size_t index = param_count - 1; index < arguments->size(); index++)
                {
                    argument_t * argument = arguments->at(index);
                    if (argument->atype == param_type_t::__default__ && argument->expression != nullptr
                            && is_dynamic_type(argument->expression->get_type()))
                    {
                        expression_t * owner = argument->expression->parent;
                        argument->expression = make_dynamic_value(argument->expression);
                        argument->expression->parent = owner;
                        walk_expression(cctx, wctx, argument->expression);
                    }
                }
            }
        }
    }

    // The tuple literal is made for the type: an ITuple is made in the heap, a Tuple is a struct.
    void retarget_tuple(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                    expression_t * expression, type_t * type)
    {
        __walk_expression_t(cctx, wctx).retarget(expression, type);
    }

    // ---- The names of conditions.

    condition_definition_t find_condition_definition(ast_context_t & cctx, ast_walk_context_t & wctx,
                                const std::vector<name_t> & qualifier, name_t name, size_t arity, size_t host_arity)
    {
        condition_definition_t result;

        auto add_method = [&](type_t * type) {
            if (type == nullptr)
                return;

            try
            {
                analyze_members_args_t args(member_type_t::method, name);
                type->get_members(args);

                for (member_t * member : args.out_members)
                {
                    method_t * method = (method_t *)member;
                    if (method->name == name && method->generic_param_count() == arity && method->param_count() == 0 && result.method != method)
                    {
                        result.method = method;
                        result.count++;
                    }
                }
            }
            catch (const logic_error_t<common_error_code_t> &) { }
        };

        auto ascertain = [&](const std::vector<name_t> & names) -> type_t * {
            general_type_name_t type_name;
            std::vector<name_unit_t> units;
            units.reserve(names.size());

            for (name_t n : names)
                units.emplace_back(n);

            for (name_unit_t & unit : units)
                type_name.units.push_back(&unit);

            try
            {
                return ::april::modules::compile::__ascertain_type(cctx, wctx, &type_name);
            }
            catch (const logic_error_t<ascertain_type_error_t> &) { return nullptr; }
            catch (const logic_error_t<common_error_code_t> &) { return nullptr; }
        };

        auto add_type = [&](general_type_t * t) {
            if (t->name == name && t->params_count() == arity)
            {
                result.type = t;
                result.count++;
            }
        };

        // Rules.Small<N>: a method of the type, or a type that it has.
        if (!qualifier.empty())
        {
            type_t * host = nullptr;
            if (host_arity > 0)
            {
                // Outer<A>.Rule<B>: the host is a generic type, found by its name and the count of its params (the one that is the only).
                std::vector<assembly_t *> assemblies { &wctx.assembly };
                if (wctx.current_document() != nullptr)
                {
                    for (import_t * import : wctx.current_document()->all_imports())
                    {
                        assembly_t * assembly = wctx.load_assembly(to_mname(import->package), to_mname(import->assembly));
                        if (assembly != nullptr && std::find(assemblies.begin(), assemblies.end(), assembly) == assemblies.end())
                            assemblies.push_back(assembly);
                    }
                }

                size_t found_count = 0;
                for (assembly_t * assembly : assemblies)
                {
                    assembly->types.each_general_types([&](general_type_t * t) {
                        if (t->name == qualifier.back() && t->params_count() == host_arity)
                        {
                            host = t;
                            found_count++;
                        }
                    });
                }

                if (found_count != 1)
                    return result;
            }
            else
                host = ascertain(qualifier);

            if (host == nullptr)
                return result;

            add_method(host);

            if (host->this_gtype() == gtype_t::general)
            {
                ((general_type_t *)host)->assembly->types.each_general_types([&](general_type_t * t) {
                    if (t->host_type == host)
                        add_type(t);
                });
            }

            return result;
        }

        // The types that have the code: their methods.
        for (type_t * type = wctx.current_type(); type != nullptr; type = to_general(type->host_type))
        {
            add_method(type);
            if (result.count > 0)
                return result;
        }

        document_t * document = wctx.current_document();

        // `using static`: the methods of the type.
        if (document != nullptr)
        {
            for (using_namespace_t * using_ns : document->all_using_namespaces())
            {
                if (!using_ns->is_static)
                    continue;

                const mname_t * mname = to_mname(using_ns->ns);
                if (mname == nullptr)
                    continue;

                std::vector<name_t> names;
                for (size_t k = 0; k < mname->part_count(); k++)
                    names.push_back(name_t((*mname)[k]));

                add_method(ascertain(names));
            }

            if (result.count > 0)
                return result;
        }

        // The types of the namespaces that are used (and of the assemblies that are imported).
        std::vector<const mname_t *> namespaces;
        for (const mname_t * ns = ns_to_full_name(wctx.current_namespace()); ; ns = wctx.parent_of(ns))
        {
            namespaces.push_back(ns);
            if (ns == nullptr)
                break;
        }

        std::set<string_t> used;
        for (const mname_t * ns : namespaces)
            used.insert(ns == nullptr? string_t() : (string_t)*ns);

        std::vector<assembly_t *> assemblies { &wctx.assembly };
        if (document != nullptr)
        {
            for (using_namespace_t * using_ns : document->all_using_namespaces())
            {
                if (using_ns->alias.empty() && !using_ns->is_static)
                    used.insert((string_t)*to_mname(using_ns->ns));
            }

            for (import_t * import : document->all_imports())
            {
                assembly_t * assembly = wctx.load_assembly(to_mname(import->package), to_mname(import->assembly));
                if (assembly != nullptr && std::find(assemblies.begin(), assemblies.end(), assembly) == assemblies.end())
                    assemblies.push_back(assembly);
            }
        }

        for (assembly_t * assembly : assemblies)
        {
            bool compiling = assembly == &wctx.assembly;

            assembly->types.each_general_types([&](general_type_t * t) {
                if (t->host_type != nullptr || t->name != name || t->params_count() != arity)
                    return;

                string_t type_ns = t->namespace_ == nullptr? string_t() : (string_t)*t->namespace_->full_name;
                if (!compiling)
                {
                    string_t assembly_name = (string_t)*assembly->name;
                    type_ns = type_ns.empty()? assembly_name : assembly_name + _T(".") + type_ns;
                }

                if (used.find(type_ns) != used.end())
                    add_type(t);
            });
        }

        return result;
    }

    // ---- The places of the errors that are the cause of others.

    namespace
    {
        struct __poison_range_t { const char_t * begin; const char_t * end; };

        thread_local std::vector<__poison_range_t> __poison_ranges;
        bool __all_errors = false;
        thread_local bool __poison_bypass = false;
    }

    bool & ast_all_errors() { return __all_errors; }
    bool & ast_poison_bypass() { return __poison_bypass; }

    void ast_poison_clear() { __poison_ranges.clear(); }

    void ast_poison(code_element_t * element)
    {
        const code_unit_t * cu = element == nullptr? nullptr : element->get_code_unit();
        if (cu == nullptr || cu->s == nullptr || cu->length <= 0 || __poison_ranges.size() > 4096)
            return;

        __poison_ranges.push_back({ cu->s, cu->s + cu->length });
    }

    bool ast_has_poison_inside(code_element_t * element)
    {
        if (__all_errors || __poison_ranges.empty())
            return false;

        const code_unit_t * cu = element == nullptr? nullptr : element->get_code_unit();
        if (cu == nullptr || cu->s == nullptr)
            return false;

        const char_t * end = cu->s + cu->length;
        for (const __poison_range_t & range : __poison_ranges)
        {
            if (range.begin >= cu->s && range.end <= end)
                return true;
        }

        return false;
    }

    bool ast_is_poisoned(code_element_t * element)
    {
        if (__all_errors || __poison_bypass || __poison_ranges.empty())
            return false;

        const code_unit_t * cu = element->get_code_unit();
        if (cu == nullptr || cu->s == nullptr)
            return false;

        const char_t * end = cu->s + cu->length;
        for (const __poison_range_t & range : __poison_ranges)
        {
            if (cu->s >= range.begin && end <= range.end)
                return true;
        }

        return false;
    }

    // A collection expression that no type was told for is an array of its items.
    bool settle_collection_as_array(ast_context_t & cctx, ast_walk_context_t & wctx, expression_t * expression)
    {
        if (expression == nullptr || expression->this_family() != expression_family_t::tuple)
            return false;

        tuple_expression_t * exp = (tuple_expression_t *)expression;
        if (!exp->is_collection || exp->lowered != nullptr || exp->target != nullptr)
            return false;

        // The types of the items: a value is its type, a spread is the element of its array or of its collection of one type argument.
        std::vector<type_t *> types;
        std::vector<expression_t *> values;

        for (size_t index = 0, count = exp->expression_count(); index < count; index++)
        {
            expression_t * item = exp->expression_at(index);
            if (index >= exp->item_kinds.size())
                return false;

            auto kind = exp->item_kinds[index];
            if (kind == tuple_expression_t::item_kind_t::key || kind == tuple_expression_t::item_kind_t::pair_value)
                return false;

            type_t * type = item->get_type();
            if (type == nullptr)
                return false;

            if (kind == tuple_expression_t::item_kind_t::spread)
            {
                if (type->this_gtype() == gtype_t::array)
                    type = ((array_type_t *)type)->element_type;
                else if (type->this_gtype() == gtype_t::generic && ((generic_type_t *)type)->args.size() == 1)
                    type = ((generic_type_t *)type)->args[0];
                else
                    return false;
            }

            types.push_back(type);
            values.push_back(kind == tuple_expression_t::item_kind_t::value? item : nullptr);
        }

        // The first type that all the others are converted to (a constant too: [1, 2L] is Int64).
        auto pick = [&](bool with_constants) -> type_t * {
            for (type_t * candidate : types)
            {
                if (candidate == nullptr || candidate->this_gtype() == gtype_t::null)
                    continue;

                bool all = true;
                for (size_t k = 0; k < types.size() && all; k++)
                {
                    all = is_type_compatible(types[k], candidate)
                            || (with_constants && values[k] != nullptr && is_constant_compatible(values[k], candidate));
                }

                if (all)
                    return candidate;
            }

            return nullptr;
        };

        type_t * element = pick(false);
        if (element == nullptr)
            element = pick(true);

        if (element == nullptr)
            return false;

        array_type_t * array = wctx.assembly.types.new_array_type(element, 1);
        wctx.commit_types();

        __walk_expression_t(cctx, wctx).retarget(expression, array);
        return exp->lowered != nullptr;
    }

    // The type name takes the names of the items of the tuples that the expression is, or has in its generic arguments.
    void take_item_names(ast_context_t & cctx, ast_walk_context_t & wctx, type_name_t * type_name,
                                                                        expression_t * expression)
    {
        if (type_name != nullptr)
            type_name->take_item_names(__walk_expression_t(cctx, wctx).names_of(expression));
    }

    // The type name takes the names of the items of the element that a foreach gets from the iterator.
    void take_element_item_names(ast_context_t & cctx, ast_walk_context_t & wctx, type_name_t * type_name,
                                                        expression_t * iterator, type_t * element_type)
    {
        if (type_name != nullptr)
            type_name->take_item_names(__walk_expression_t(cctx, wctx).element_names(iterator, element_type));
    }

    // The T of a System.Ref<T>, null when the type is not one.
    type_t * ref_element_type(type_t * type)
    {
        if (type == nullptr || type->this_gtype() != gtype_t::generic)
            return nullptr;

        generic_type_t * generic = (generic_type_t *)type;
        if (generic->template_ != __XPool.get_tref_type() || generic->args.size() != 1)
            return nullptr;

        return (type_t *)generic->args[0];
    }

    // The ref local variables that keep an address.
    static std::set<const variable_t *> __ref_inits;

    void set_ref_init(variable_t * variable)
    {
        __ref_inits.insert(variable);
    }

    bool is_ref_init(variable_t * variable)
    {
        return __ref_inits.count(variable) > 0;
    }

    // The return statements that return a reference.
    static std::set<const void *> __ref_returns;

    void mark_ref_return(const void * statement)
    {
        __ref_returns.insert(statement);
    }

    bool is_ref_return(const void * statement)
    {
        return __ref_returns.count(statement) > 0;
    }

    // The variables that are another name of a variable (ref locals).
    static std::map<variable_t *, variable_t *> __ref_aliases;

    void set_ref_alias(variable_t * variable, variable_t * target)
    {
        __ref_aliases[variable] = target;
    }

    // The variable that a ref local is, itself when it is not one.
    variable_t * ref_alias_of(variable_t * variable)
    {
        for (int depth = 0; depth < 16 && variable != nullptr; depth++)
        {
            auto it = __ref_aliases.find(variable);
            if (it == __ref_aliases.end())
                return variable;

            variable = it->second;
        }

        return variable;
    }

    // new T() of a generic param: the call of System.Activator.CreateInstance<T>().
    const char_t * lower_new_of_generic_param(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                        new_expression_t * exp, generic_param_t * param)
    {
        // The param can be made: it is a class that has a constructor without params, or a struct.
        bool can_new = false;
        for (generic_constraint_t * constraint : param->constraints)
        {
            if (bit_has_flag(constraint->cttype, generic_constraint_ttype_t::new_)
                    || bit_has_flag(constraint->cttype, generic_constraint_ttype_t::struct_))
            {
                can_new = true;
            }
        }

        if (!can_new)
            return _T("it does not have the new() or struct constraint");

        if (exp->arguments() != nullptr && exp->arguments()->size() > 0)
            return _T("its constructor has no arguments");

        if (!exp->inits.empty())
            return _T("an object initializer is not supported for it");

        general_type_name_t type_name;
        name_unit_t system_unit(__to_name(_T("System")), nullptr);
        name_unit_t activator_unit(__to_name(_T("Activator")), nullptr);
        type_name.units.push_back(&system_unit);
        type_name.units.push_back(&activator_unit);

        type_t * activator = __ascertain_type(cctx, wctx, &type_name);
        if (activator == nullptr)
            return _T("the type System.Activator is not defined");

        auto * type_exp = cctx.compile_context.new_obj<system_expression_t<name_expression_t>>(activator);
        auto * name_exp = cctx.compile_context.new_obj<system_expression_t<name_expression_t>>(__to_name(_T("CreateInstance")));
        auto * member = cctx.compile_context.new_obj<system_expression_t<binary_expression_t>>(
            operator_t::member_point, type_exp, name_exp
        );

        auto * call = cctx.compile_context.new_obj<system_expression_t<function_expression_t>>();
        call->set_namex(member);
        call->set_arguments(cctx.compile_context.new_obj<arguments_t>());
        call->generic_args = cctx.compile_context.new_obj<generic_args_t>();

        generic_arg_t * generic_arg = cctx.compile_context.new_obj<generic_arg_t>();
        generic_arg->type_name = cctx.compile_context.new_obj<type_name_t>((type_t *)param);
        call->generic_args->push_back(generic_arg);

        call->parent = exp;
        exp->lowered = call;

        walk_expression(cctx, wctx, call);
        return nullptr;
    }

    // new Foo(d), d is dynamic and no constructor takes it: Dynamic.CreateInstance<Foo>(d), that finds the constructor when the program runs.
    bool lower_new_with_dynamic_arguments(ast_context_t & cctx, ast_walk_context_t & wctx, new_expression_t * exp, type_t * type)
    {
        arguments_t * arguments = exp->arguments();
        if (arguments == nullptr || !exp->inits.empty() || type == nullptr)
            return false;

        type_t * dyn_type = nullptr;
        for (argument_t * argument : *arguments)
        {
            if (argument != nullptr && argument->expression != nullptr && is_dynamic_type(argument->expression->get_type()))
                dyn_type = argument->expression->get_type();
        }

        if (dyn_type == nullptr)
            return false;

        auto * type_exp = cctx.compile_context.new_obj<system_expression_t<name_expression_t>>(dyn_type);
        auto * name_exp = cctx.compile_context.new_obj<system_expression_t<name_expression_t>>(__to_name(_T("CreateInstance")));
        auto * member = cctx.compile_context.new_obj<system_expression_t<binary_expression_t>>(
            operator_t::member_point, type_exp, name_exp
        );

        auto * call = cctx.compile_context.new_obj<system_expression_t<function_expression_t>>();
        call->set_namex(member);
        call->set_arguments(arguments);
        call->generic_args = cctx.compile_context.new_obj<generic_args_t>();

        generic_arg_t * generic_arg = cctx.compile_context.new_obj<generic_arg_t>();
        generic_arg->type_name = cctx.compile_context.new_obj<type_name_t>(type);
        call->generic_args->push_back(generic_arg);

        call->parent = exp;
        exp->lowered = call;

        walk_expression(cctx, wctx, call);
        return true;
    }

    // The arguments that have names (F(b: 1, a: 5)) are put in the order of the params of the method, and the params that are skipped take
    // their default values: the code that follows reads the arguments by their positions. The names are cleared, so it is done once.
    // (The arguments are evaluated in the order of the params, not in the order that they are written.)
    void arrange_arguments(arguments_t * arguments, method_base_t * method)
    {
        if (arguments == nullptr || method == nullptr)
            return;

        auto name_of = [](argument_t * argument) {
            return argument->name_type == argument_name_type_t::param? argument->name : name_t::null;
        };

        bool named = false;
        for (argument_t * argument : *arguments)
        {
            if (name_of(argument) != name_t::null)
                named = true;
        }

        if (!named)
            return;

        std::vector<name_t> names;
        for (argument_t * argument : *arguments)
            names.push_back(name_of(argument));

        std::vector<param_t *> params;
        for (size_t index = 0, count = method->param_count(); index < count; index++)
        {
            param_t * param = method->param_object_at(index);
            if (param == nullptr)
                return;

            params.push_back(param);
        }

        std::vector<size_t> order;
        if (!arrange_named_arguments(names, params, order))
            return;

        size_t used = 0;
        for (size_t index = 0; index < order.size(); index++)
        {
            if (order[index] != (size_t)-1)
                used = index + 1;
        }

        std::vector<argument_t *> items(arguments->begin(), arguments->end());
        arguments->eobjects.clear();

        for (size_t index = 0; index < used; index++)
        {
            argument_t * argument;
            if (order[index] != (size_t)-1)
            {
                argument = items[order[index]];
            }
            else
            {
                // The value of the argument is the default value of the param: the compile of the call writes it.
                argument = __XPool.new_obj<argument_t>();
                argument->expression = params[index]->default_value;
                argument->is_default = true;
            }

            argument->name = name_t::null;
            arguments->push_back(argument);
        }
    }

    // Converts the arguments of a call to the types of the params.
    void convert_arguments(arguments_t * arguments, method_base_t * method)
    {
        if (arguments == nullptr || method == nullptr)
            return;

        arrange_arguments(arguments, method);

        for (size_t index = 0, count = std::min((size_t)arguments->size(), (size_t)method->param_count());
                                                                                    index < count; index++)
        {
            argument_t * argument = arguments->at(index);
            if (argument->atype != param_type_t::__default__)
                continue;

            type_t * param_type = method->param_type_at(index).type();
            if (param_type == nullptr || is_generic_param(param_type) || has_generic_params(param_type))
                continue;

            // A dynamic value that is the first item of a params array is an item (Dynamic.CallMethod(obj, "Add", d)), not the array.
            if (param_type->this_gtype() == gtype_t::array && argument->expression != nullptr
                    && is_dynamic_type(argument->expression->get_type()))
                continue;

            argument->expression = insert_user_conversion(argument->expression, param_type);
        }
    }

    // Gets the method of the arguments. The constants of the arguments (F(1) of F(UInt64 x)) are used only when no method fits without
    // them: with them several overloads can fit (Console.WriteLine((Small)9) of an enum).
    member_t * __get_method_member(type_t * type, analyze_member_args_t & args)
    {
        if (args.atypes != nullptr)
        {
            bool has_constant = false;
            for (atype_t & atype : *args.atypes)
            {
                if (atype.constant != nullptr)
                {
                    has_constant = true;
                    break;
                }
            }

            if (has_constant)
            {
                atypes_t plain_atypes(*args.atypes);
                for (atype_t & atype : plain_atypes)
                    atype.constant = nullptr;

                analyze_member_args_t plain_args(args);
                plain_args.atypes = &plain_atypes;
                plain_args.throw_on_not_found = false;

                member_t * member = type->get_member(plain_args, true);
                if (member != nullptr)
                {
                    args.out_arg_types = std::move(plain_args.out_arg_types);
                    return member;
                }
            }
        }

        return type->get_member(args, true);
    }

    // Finds method.
    method_t * find_method(type_t * type, method_trait_t trait, name_t name,
                        generic_args_t * generic_args, atypes_t * atypes)
    {
        _A(type != nullptr);

        analyze_member_args_t args(member_type_t::method, name, atypes, generic_args);
        args.method_trait = trait;

        return (method_t *)__get_method_member(type, args);
    }

    // Finds method.
    method_t * find_method(ast_context_t & cctx, type_t * type, method_trait_t trait, name_t name,
                        generic_args_t * generic_args, arguments_t * arguments)
    {
        atypes_t atypes;
        __fill_atypes(cctx, atypes, arguments);

        return find_method(type, trait, name, generic_args, &atypes);
    }

    // Finds a constructor.
    method_t * find_constructor(type_t * type, atypes_t * atypes)
    {
        return find_method(type, method_trait_t::constructor, name_t::null,
                                                                nullptr, atypes);
    }

    // Finds a constructor.
    method_t * find_constructor(ast_context_t & cctx, type_t * type, arguments_t * arguments)
    {
        return find_method(cctx, type, method_trait_t::constructor, name_t::null,
                                                                nullptr, arguments);
    }

    // Finds default constructor: the one that is called without arguments. (Not the one that has no condition on the
    // arguments: a type that has two constructors would conflict.)
    method_t * find_default_constructor(type_t * type)
    {
        atypes_t atypes;

        try
        {
            return find_constructor(type, &atypes);
        }
        catch (const method_compare_error_t &)
        {
            // Many constructors that can be called without arguments (all their params have default values).
            return nullptr;
        }
    }

    // Returns whether the type has default constructor.
    bool has_default_constructor(type_t * type)
    {
        return find_default_constructor(type) != nullptr;
    }

    // Returns whether the type has public default constructor.
    bool has_public_default_constructor(type_t * type)
    {
        method_t * method = find_default_constructor(type);
        return method != nullptr && method->get_access_value() == access_value_t::public_;
    }

    // Finds static constructor.
    method_t * find_static_constructor(type_t * type)
    {
        return find_method(type, method_trait_t::static_constructor, name_t::null,
                                                    nullptr, (atypes_t *)nullptr);
    }

    // Finds desctructor.
    method_t * find_destructor(type_t * type, arguments_t * arguments)
    {
        return find_method(type, method_trait_t::destructor, name_t::null,
                                                    nullptr, (atypes_t *)nullptr);
    }

    // Converts to argument types string.
    string_t to_arg_types_str(ast_context_t & cctx, arguments_t * arguments)
    {
        if (arguments == nullptr || arguments->empty())
            return empty_str;

        atypes_t atypes;
        __fill_atypes(cctx, atypes, arguments);

        return al::join_str(atypes.begin(), atypes.end(), _T(", "), [](const atype_t & atype) {
            return _str(atype);
        });
    }

    ////////// ////////// ////////// ////////// //////////

    // Defines local variable.
    local_variable_t * variable_defination_t::define_local(type_name_t * type_name,
            name_t name, bool constant, expression_t * expression, __code_element_t element)
    {
        _A(type_name != nullptr);

        if (__region == nullptr)
        {
            __log(__c_t::unexpected_variable_defination, _str(name));
            return nullptr;
        }

        try
        {
            local_variable_t * variable = __region->define_local(type_name, name, constant,
                                                                      expression, __own_slot);

            if (symbol_query_enabled() && variable != nullptr)
                symbol_query_define(static_cast<variable_t *>(variable), element.get_code_unit(), name);

            // The local variables of the method that does the work of an iterator are fields.
            method_t * method = __wctx.current_method();
            if (method != nullptr && method->iterator_info != nullptr)
                ((iterator_info_t *)method->iterator_info)->locals.push_back(variable);

            return variable;
        }
        catch (const logic_error_t<ast_error_t> & e)
        {
            __deal_error(e, name, element);
            return nullptr;
        }
    }

    // Defines param variable.
    param_variable_t * variable_defination_t::define_param(param_t * param)
    {
        _A(param != nullptr);

        if (__region == nullptr)
        {
            __log(__c_t::unexpected_param_defination, _str(param));
            return nullptr;
        }

        try
        {
            return __region->define_param(param);
        }
        catch (const logic_error_t<ast_error_t> & e)
        {
            __deal_error(e, param->name, param);
            return nullptr;
        }
    }

    // Defines field variable.
    field_variable_t * variable_defination_t::define_field(field_t * field)
    {
        _A(field != nullptr);

        if (__region == nullptr)
        {
            __log(__c_t::unexpected_field_defination, _str(field));
            return nullptr;
        }

        try
        {
            return __region->define_field(field);
        }
        catch (const logic_error_t<ast_error_t> & e)
        {
            __deal_error(e, field->name, field);
            return nullptr;
        }
    }

    // Defines property variable.
    property_variable_t * variable_defination_t::define_property(property_t * property)
    {
        _A(property != nullptr);

        if (__region == nullptr)
        {
            __log(__c_t::unexpected_property_defination, _str(property));
            return nullptr;
        }

        try
        {
            return __region->define_property(property);
        }
        catch (const logic_error_t<ast_error_t> & e)
        {
            __deal_error(e, property->name, property);
            return nullptr;
        }
    }

    // Defines event variable.
    event_variable_t * variable_defination_t::define_event(event_t * event)
    {
        _A(event != nullptr);

        if (__region == nullptr)
            return nullptr;

        try
        {
            return __region->define_event(event);
        }
        catch (const logic_error_t<ast_error_t> & e)
        {
            __deal_error(e, event->name, event);
            return nullptr;
        }
    }

    // Defines method variable.
    method_variable_t * variable_defination_t::define_method(method_t * method)
    {
        _A(method != nullptr);

        if (__region == nullptr)
        {
            __log(__c_t::unexpected_method_defination, _str(method));
            return nullptr;
        }

        try
        {
            return __region->define_method(method);
        }
        catch (const logic_error_t<ast_error_t> & e)
        {
            __deal_error(e, method->get_name(), method);
            return nullptr;
        }
    }

    // Deals defination error.
    void variable_defination_t::__deal_error(const logic_error_t<ast_error_t> & e,
                                            name_t name, __code_element_t element)
    {
        switch (e.code)
        {
            case ast_error_t::variable_duplicated:
                __log(__c_t::variable_defination_duplicate, (string_t)name, element);
                break;

            default:
                X_UNEXPECTED();
        }
    }


    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile


