#include <exec.h>
#include "verifier.h"
#include <memory>

namespace X_ROOT_NS::modules::exec {

    ////////// ////////// ////////// ////////// //////////
    // The check of the generic instances against the constraints of their templates (types and methods): the count and the kinds of the
    // arguments, the values of the params that are constants and their condition, class / struct / new() / unmanaged, the base types and the
    // interfaces (variance too).

    namespace
    {
        typedef core::generic_constraint_ttype_t __f_t;

        // Returns whether a type that a row of the table refers to has generic params (the instance is not closed).
        bool __has_params(rt_assembly_t * assembly, ref_t ref, int depth = 0)
        {
            if (ref == ref_t::null || depth > 16)
                return false;

            switch ((mt_type_extra_t)ref.extra)
            {
                case mt_type_extra_t::generic_param:
                case mt_type_extra_t::generic_param_index:
                case mt_type_extra_t::type_def_param:
                    return true;

                case mt_type_extra_t::array:
                    return __has_params(assembly, assembly->mt_of_array(ref)->element_type, depth + 1);

                case mt_type_extra_t::generic: {
                    rt_mt_t<__tidx_t::generic_type> * mt = assembly->mt_of_generic_type(ref);
                    if (__has_params(assembly, mt->host, depth + 1))
                        return true;

                    for (ref_t ga_ref : mt->args)
                    {
                        rt_generic_argument_t * ga = assembly->get_generic_argument(ga_ref);
                        if (__has_params(assembly, (*ga)->type, depth + 1))
                            return true;
                    }
                    return false;
                }

                case mt_type_extra_t::const_value:
                    return assembly->mt_of_const_value_type(ref)->expr_nodes != ref_t::null;

                default:
                    return false;
            }
        }

        std::string __name(analyzer_env_t & env, rt_type_t * type)
        {
            return string_convert<char_t, char>((string_t)type->get_full_name(env));
        }

        // Whether the type is a reference type.
        bool __is_ref_arg(analyzer_env_t & env, rt_type_t * type)
        {
            if (type->get_kind() == rt_type_kind_t::array)
                return true;

            if (type->get_vtype(env) == vtype_t::string_)
                return true;

            switch (type->get_ttype(env))
            {
                case ttype_t::class_:
                case ttype_t::interface_:
                    return true;
                default:
                    return false;
            }
        }

        // The general type (the metadata) of a type: of a generic instance, its template.
        rt_general_type_t * __general_of(rt_type_t * type)
        {
            switch (type->get_kind())
            {
                case rt_type_kind_t::general:   return (rt_general_type_t *)type;
                case rt_type_kind_t::generic:   return ((rt_generic_type_t *)type)->template_;
                default:                        return nullptr;
            }
        }

        // Whether the type can be created with new T(): a value type, or a class that is not abstract and has a public constructor without params.
        bool __has_public_default_ctor(analyzer_env_t & env, rt_type_t * type)
        {
            rt_general_type_t * general = __general_of(type);
            if (general == nullptr)
                return false;

            ttype_t ttype = type->get_ttype(env);
            if (ttype == ttype_t::struct_ || ttype == ttype_t::enum_)
                return true;

            if (ttype != ttype_t::class_)
                return false;

            rt_assembly_t * assembly = general->get_assembly();
            if (((decorate_value_t)general->mt->decorate).is_abstract || ((decorate_value_t)general->mt->decorate).is_static)
                return false;

            ref_range_t methods = assembly->range_of(general->mt->methods);
            for (uint32_t i = 0; i < methods.count; i++)
            {
                rt_method_t * method = assembly->get_method(methods[i]);
                if (method == nullptr)
                    continue;

                auto * mt = method->mt;
                decorate_value_t decorate = (decorate_value_t)mt->decorate;
                if (mt->trait == method_trait_t::constructor && !decorate.is_static
                        && decorate.access == access_value_t::public_ && assembly->range_of(mt->params).count == 0)
                    return true;
            }

            return false;
        }

        // Whether a type is unmanaged: no references in it (the numbers, bool, char, enums, pointers, the structs of them).
        bool __is_unmanaged(analyzer_env_t & env, rt_type_t * type, int depth = 0)
        {
            if (type == nullptr || depth > 16)
                return false;

            if (type->get_kind() == rt_type_kind_t::array)
                return false;

            ttype_t ttype = type->get_ttype(env);
            if (ttype == ttype_t::enum_)
                return true;

            if (ttype != ttype_t::struct_)
                return false;

            switch (type->get_vtype(env))
            {
                case vtype_t::mobject_:
                    break;

                case vtype_t::string_:
                case vtype_t::void_:
                case vtype_t::__unknown__:
                    return false;

                default:                // The numbers, bool, char, pointers.
                    return true;
            }

            rt_general_type_t * general = __general_of(type);
            if (general == nullptr)
                return false;

            rt_assembly_t * assembly = general->get_assembly();
            rt_generic_type_t * owner = type->get_kind() == rt_type_kind_t::generic? (rt_generic_type_t *)type : nullptr;

            std::unique_ptr<generic_param_manager_t> gp_mgr;
            if (owner != nullptr)
                gp_mgr.reset(new generic_param_manager_t(env, owner));

            assembly_analyzer_t analyzer(env, assembly, gp_mgr.get());

            ref_range_t fields = assembly->range_of(general->mt->fields);
            for (uint32_t i = 0; i < fields.count; i++)
            {
                rt_field_t * field = assembly->get_field(fields[i]);
                if (field == nullptr || ((decorate_value_t)field->mt->decorate).is_static)
                    continue;

                if (!__is_unmanaged(env, field->get_field_type(analyzer, owner), depth + 1))
                    return false;
            }

            return true;
        }

        // Whether the type is the super type, or has it among its super types (the interfaces of the interfaces too), or can be used as it by the
        // variance of its generic params.
        bool __is_compatible(analyzer_env_t & env, rt_type_t * type, rt_type_t * super, int depth = 0)
        {
            if (type == super)
                return true;

            if (depth > 12)
                return false;

            if (type->get_kind() == rt_type_kind_t::generic && ((rt_generic_type_t *)type)->is_variant_of(env, super))
                return true;

            std::vector<rt_type_t *> supers;
            type->each_super_type(env, [&](rt_type_t * t) { supers.push_back(t); return true; }, nullptr);

            if (rt_type_t * base = type->get_base_type(env))
                supers.push_back(base);

            for (rt_type_t * t : supers)
            {
                if (__is_compatible(env, t, super, depth + 1))
                    return true;
            }

            return false;
        }

        // The range of a number that fits a vtype.
        bool __fits(vtype_t vtype, int64_t value)
        {
            switch (vtype)
            {
                case vtype_t::int8_:    return value >= INT8_MIN && value <= INT8_MAX;
                case vtype_t::uint8_:   return value >= 0 && value <= UINT8_MAX;
                case vtype_t::int16_:   return value >= INT16_MIN && value <= INT16_MAX;
                case vtype_t::uint16_:  return value >= 0 && value <= UINT16_MAX;
                case vtype_t::int32_:   return value >= INT32_MIN && value <= INT32_MAX;
                case vtype_t::uint32_:  return value >= 0 && value <= UINT32_MAX;
                case vtype_t::bool_:    return value == 0 || value == 1;
                case vtype_t::char_:    return value >= 0 && value <= UINT16_MAX;
                default:                return true;
            }
        }

        // What a generic declaration (a type or a method) has for the check: its metadata.
        struct __decl_t
        {
            rt_assembly_t * assembly;
            ref_t           generic_params;
            ref_t           constraints;
            ref_t           value_constraint;
            res_t           value_constraint_text;
        };

        // Checks the arguments of an instance against a declaration. `gp_mgr` maps the params to the arguments.
        void __check_args(analyzer_env_t & env, const __decl_t & decl, rt_type_t ** atypes, int atype_count,
                          const generic_param_manager_t * gp_mgr, const std::string & text, std::vector<std::string> & errors)
        {
            rt_assembly_t * assembly = decl.assembly;
            assembly_analyzer_t analyzer(env, assembly);
            assembly_analyzer_t canalyzer(env, assembly, gp_mgr);

            ref_range_t params = assembly->range_of(decl.generic_params);

            // The values of the params that are constants, by the indexes of the params.
            std::vector<int64_t> values((size_t)atype_count, 0);
            bool values_known = true;
            bool has_pack = false;

            for (uint32_t p = 0; p < params.count; p++)
            {
                rt_generic_param_t * gp = assembly->get_generic_param(params[p]);
                if ((generic_param_type_t)(*gp)->param_type == generic_param_type_t::params)
                {
                    has_pack = true;
                    break;
                }

                if ((int)p >= atype_count)
                    break;

                rt_type_t * arg = atypes[p];
                if (arg == nullptr)
                {
                    values_known = false;
                    continue;
                }

                bool is_const_param = (*gp)->value_type != ref_t::null;
                bool is_const_arg = arg->get_kind() == rt_type_kind_t::const_value;

                if (arg->get_kind() == rt_type_kind_t::place_holder)
                {
                    values_known = false;
                    continue;
                }

                std::string param_text = string_convert<char_t, char>((string_t)assembly->to_sid((*gp)->name));

                if (is_const_param && !is_const_arg)
                {
                    errors.push_back(text + ": the param " + param_text + " is a constant, the argument " + __name(env, arg) + " is a type");
                    values_known = false;
                }
                else if (!is_const_param && is_const_arg)
                {
                    errors.push_back(text + ": the param " + param_text + " is a type, the argument is the constant "
                                     + std::to_string(((rt_const_value_type_t *)arg)->value));
                    values_known = false;
                }
                else if (is_const_param)
                {
                    rt_const_value_type_t * cv = (rt_const_value_type_t *)arg;
                    values[p] = cv->value;

                    rt_type_t * value_type = canalyzer.get_type((*gp)->value_type);
                    vtype_t vtype = value_type == nullptr? vtype_t::__unknown__ : value_type->get_vtype(env);
                    if (!__fits(vtype, cv->value))
                    {
                        errors.push_back(text + ": the value " + std::to_string(cv->value) + " of the param " + param_text
                                         + " does not fit its type " + __name(env, value_type));
                        values_known = false;
                    }
                }
            }

            // The count of the arguments.
            if (!has_pack && atype_count != (int)params.count)
            {
                errors.push_back(text + ": it has " + std::to_string(atype_count) + " arguments, the template has " + std::to_string(params.count) + " params");
                return;
            }

            // The condition on the values of the params (where N > 0 && N % 2 == 0).
            if (values_known && decl.value_constraint != ref_t::null)
            {
                value_constraint_t condition;
                ref_range_t node_refs = assembly->range_of(decl.value_constraint);
                for (uint32_t n = 0; n < node_refs.count; n++)
                {
                    rt_mt_t<__tidx_t::generic_constraint_node> * node_mt = assembly->mt_of_constraint_node(node_refs[n]);

                    value_constraint_node_t node;
                    node.kind  = (value_constraint_node_t::kind_t)node_mt->kind;
                    node.op    = (operator_t)node_mt->op;
                    node.value = node_mt->value;
                    node.param = node_mt->param;
                    node.left  = node_mt->left;
                    node.right = node_mt->right;
                    condition.nodes.push_back(node);
                }

                if (!condition.empty() && !condition.is_satisfied(values))
                {
                    std::string cond_text = string_convert<char_t, char>((string_t)assembly->to_sid(decl.value_constraint_text));
                    errors.push_back(text + ": the values of the arguments do not satisfy the condition " + cond_text);
                }
            }

            // The constraints on the types.
            ref_range_t constraints = assembly->range_of(decl.constraints);
            for (uint32_t i = 0; i < constraints.count; i++)
            {
                rt_mt_t<__tidx_t::generic_constraint> * c = assembly->mt_of_generic_constraint(constraints[i]);
                rt_sid_t name = analyzer.to_sid(c->param_name);

                int index = -1;
                for (uint32_t p = 0; p < params.count; p++)
                {
                    rt_generic_param_t * gp = assembly->get_generic_param(params[p]);
                    if (analyzer.to_sid((*gp)->name) == name)
                    {
                        index = (generic_param_type_t)(*gp)->param_type == generic_param_type_t::params? -2 : (int)p;
                        break;
                    }
                }

                if (index == -1)
                {
                    errors.push_back(text + ": the constraint is of a param that is not declared");
                    continue;
                }

                if (index < 0 || index >= atype_count)
                    continue;

                rt_type_t * arg = atypes[index];
                if (arg == nullptr || arg->get_kind() == rt_type_kind_t::const_value || arg->get_kind() == rt_type_kind_t::place_holder)
                    continue;

                std::string arg_text = __name(env, arg);
                uint32_t flags = c->cttype;

                if ((flags & (uint32_t)__f_t::class_) && !__is_ref_arg(env, arg))
                    errors.push_back(text + ": the argument " + arg_text + " is not a reference type (class constraint)");

                if ((flags & (uint32_t)__f_t::struct_) && __is_ref_arg(env, arg))
                    errors.push_back(text + ": the argument " + arg_text + " is not a value type (struct constraint)");

                if ((flags & (uint32_t)__f_t::new_) && !__has_public_default_ctor(env, arg))
                    errors.push_back(text + ": the argument " + arg_text + " has no public constructor without params (new() constraint)");

                if ((flags & (uint32_t)__f_t::unmanaged_) && !__is_unmanaged(env, arg))
                    errors.push_back(text + ": the argument " + arg_text + " is not an unmanaged type (unmanaged constraint)");

                // The numbers of the runtime (Int32, Double) have no super types in the metadata: the interfaces of the generic math are not listed.
                vtype_t avtype = arg->get_vtype(env);
                if (avtype != vtype_t::mobject_ && avtype != vtype_t::__unknown__ && avtype != vtype_t::string_)
                    continue;

                ref_range_t types = assembly->range_of(c->types);
                for (uint32_t t = 0; t < types.count; t++)
                {
                    rt_super_type_t * st = assembly->get_super_type(types[t]);
                    rt_type_t * super = canalyzer.get_type((*st)->type);
                    if (super == nullptr)
                        continue;

                    std::string super_text = __name(env, super);
                    if (super_text == "System.Object" || super_text == "System.Enum")
                        continue;

                    if (!__is_compatible(env, arg, super))
                        errors.push_back(text + ": the argument " + arg_text + " is not compatible with " + super_text);
                }
            }
        }
    }

    // Verifies the instances of the generic types and methods (the rows of the tables generic_type and generic_method) against the constraints of
    // their templates. An instance that has generic params is not closed: not checked.
    std::vector<std::string> verify_generic_instances(analyzer_env_t & env, rt_assembly_t * assembly)
    {
        std::vector<std::string> errors;

        // The types.
        size_t rows = assembly->get_table_rows(mt_table_index_t::generic_type);
        for (size_t k = 0; k < rows; k++)
        {
            ref_t ref((uint32_t)k, 1, (uint32_t)mt_type_extra_t::generic);
            if (__has_params(assembly, ref))
                continue;

            try
            {
                rt_mt_t<__tidx_t::generic_type> * mt = assembly->mt_of_generic_type(ref);

                // An open generic type (typeof(List<>)) has no arguments.
                if (mt->args.count == 0)
                    continue;

                assembly_analyzer_t analyzer(env, assembly);

                // The count of the arguments is checked before the type is made (it asserts).
                rt_general_type_t * template_ = _M(rt_general_type_t *, analyzer.get_type(mt->template_));
                rt_assembly_t * tassembly = template_->get_assembly();
                ref_range_t params = tassembly->range_of(template_->mt->generic_params);
                bool has_pack = false;
                for (uint32_t p = 0; p < params.count; p++)
                    has_pack = has_pack || (generic_param_type_t)(*tassembly->get_generic_param(params[p]))->param_type == generic_param_type_t::params;

                if (!has_pack && params.count != mt->args.count)
                {
                    errors.push_back(string_convert<char_t, char>((string_t)template_->get_full_name(env)) + ": an instance has "
                                     + std::to_string(mt->args.count) + " arguments, the template has " + std::to_string(params.count) + " params");
                    continue;
                }

                rt_type_t * type = analyzer.get_type(ref);
                if (type == nullptr || type->get_kind() != rt_type_kind_t::generic)
                    continue;

                rt_generic_type_t * instance = (rt_generic_type_t *)type;

                generic_param_manager_t gp_mgr(env, instance);
                __decl_t decl { tassembly, template_->mt->generic_params, template_->mt->constraints,
                                template_->mt->value_constraint, template_->mt->value_constraint_text };
                __check_args(env, decl, instance->atypes, instance->atype_count(), &gp_mgr, __name(env, instance), errors);
            }
            catch (const std::exception &)
            {
                // A type that cannot be resolved here is not the matter of this check.
            }
        }

        // The methods.
        rows = assembly->get_table_rows(mt_table_index_t::generic_method);
        for (size_t k = 0; k < rows; k++)
        {
            ref_t ref((uint32_t)k, 1, (uint32_t)mt_member_extra_t::generic);

            try
            {
                rt_mt_t<__tidx_t::generic_method> * mt = assembly->mt_of_generic_method(ref);
                if (mt->args.count == 0 || __has_params(assembly, mt->host))
                    continue;

                bool open = false;
                for (ref_t ga_ref : mt->args)
                    open = open || __has_params(assembly, (*assembly->get_generic_argument(ga_ref))->type);
                if (open)
                    continue;

                rt_generic_method_t * method = assembly->get_generic_method(ref, nullptr);
                if (method == nullptr || method->template_ == nullptr)
                    continue;

                rt_method_t * template_ = method->template_;
                rt_assembly_t * tassembly = template_->get_assembly();

                // The params of the host type are those of the arguments of the host.
                std::unique_ptr<generic_param_manager_t> host_mgr;
                if (method->host_type != nullptr && method->host_type->get_kind() == rt_type_kind_t::generic)
                    host_mgr.reset(new generic_param_manager_t(env, (rt_generic_type_t *)method->host_type));

                generic_param_manager_t gp_mgr(env, method, host_mgr.get());

                __decl_t decl { tassembly, template_->mt->generic_params, template_->mt->constraints,
                                template_->mt->value_constraint, template_->mt->value_constraint_text };
                __check_args(env, decl, method->atypes, method->atype_count(), &gp_mgr, "method " + (method->host_type == nullptr? std::string() : __name(env, method->host_type) + ".")
                                + string_convert<char_t, char>((string_t)template_->get_name()), errors);
            }
            catch (const std::exception &)
            {
            }
        }

        return errors;
    }

} // namespace
