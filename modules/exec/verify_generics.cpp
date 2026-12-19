#include <exec.h>
#include "verifier.h"

namespace X_ROOT_NS::modules::exec {

    namespace
    {
        typedef core::generic_constraint_ttype_t __f_t;

        // Returns whether a type that a row of the table refers to has generic params (it is the type of an instance that is not closed).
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

        // Whether the type is a reference type.
        bool __is_ref_arg(analyzer_env_t & env, rt_type_t * type)
        {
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

        // Whether the type has the other among its super types (the interfaces of the interfaces too), or is it.
        bool __is_compatible(analyzer_env_t & env, rt_type_t * type, rt_type_t * super, int depth = 0)
        {
            if (type == super)
                return true;

            if (depth > 12)
                return false;

            bool found = false;
            std::vector<rt_type_t *> supers;
            type->each_super_type(env, [&](rt_type_t * t) { supers.push_back(t); return true; }, nullptr);

            if (rt_type_t * base = type->get_base_type(env))
                supers.push_back(base);

            for (rt_type_t * t : supers)
            {
                if (__is_compatible(env, t, super, depth + 1))
                {
                    found = true;
                    break;
                }
            }

            return found;
        }

        std::string __name(analyzer_env_t & env, rt_type_t * type)
        {
            return string_convert<char_t, char>((string_t)type->get_full_name(env));
        }
    }

    // Verifies the instances of the generic types (the rows of the table generic_type) against the constraints of their templates: the count of
    // the arguments, class / struct, the base types and interfaces. An instance that has generic params is not closed: not checked.
    std::vector<std::string> verify_generic_instances(analyzer_env_t & env, rt_assembly_t * assembly)
    {
        std::vector<std::string> errors;

        size_t rows = assembly->get_table_rows(mt_table_index_t::generic_type);
        for (size_t k = 0; k < rows; k++)
        {
            ref_t ref((uint32_t)k, 1, (uint32_t)mt_type_extra_t::generic);
            // An open generic type (typeof(List<>)) has no arguments.
            if (assembly->mt_of_generic_type(ref)->args.count == 0)
                continue;
            if (__has_params(assembly, ref))
                continue;

            try
            {
                assembly_analyzer_t analyzer(env, assembly);
                rt_type_t * type = analyzer.get_type(ref);
                if (type == nullptr || type->get_kind() != rt_type_kind_t::generic)
                    continue;

                rt_generic_type_t * instance = (rt_generic_type_t *)type;
                rt_general_type_t * template_ = instance->template_;
                std::string text = __name(env, instance);

                ref_range_t constraints = template_->get_assembly()->range_of(template_->mt->constraints);
                if (constraints.count == 0)
                    continue;

                rt_assembly_t * tassembly = template_->get_assembly();
                assembly_analyzer_t tanalyzer(env, tassembly);
                generic_param_manager_t gp_mgr(env, instance);
                assembly_analyzer_t canalyzer(env, tassembly, &gp_mgr);

                ref_range_t params = tassembly->range_of(template_->mt->generic_params);
                for (uint32_t i = 0; i < constraints.count; i++)
                {
                    rt_mt_t<__tidx_t::generic_constraint> * c = tassembly->mt_of_generic_constraint(constraints[i]);
                    rt_sid_t name = tanalyzer.to_sid(c->param_name);

                    // The argument of the param.
                    int index = -1;
                    for (uint32_t p = 0; p < params.count; p++)
                    {
                        rt_generic_param_t * gp = tassembly->get_generic_param(params[p]);
                        if (tanalyzer.to_sid((*gp)->name) == name)
                        {
                            index = (generic_param_type_t)(*gp)->param_type == generic_param_type_t::params? -2 : (int)p;
                            break;
                        }
                    }

                    // Not found: a constraint of a param that the type does not have. A pack or a constant: not checked.
                    if (index == -1)
                    {
                        errors.push_back(text + ": the constraint is of a param that the type does not have");
                        continue;
                    }

                    if (index < 0 || index >= instance->atype_count())
                        continue;

                    rt_type_t * arg = instance->atypes[index];
                    if (arg == nullptr || arg->get_kind() == rt_type_kind_t::const_value || arg->get_kind() == rt_type_kind_t::place_holder)
                        continue;

                    std::string arg_text = __name(env, arg);
                    uint32_t flags = c->cttype;

                    if ((flags & (uint32_t)__f_t::class_) && !__is_ref_arg(env, arg))
                        errors.push_back(text + ": the argument " + arg_text + " is not a reference type (class constraint)");

                    if ((flags & (uint32_t)__f_t::struct_) && __is_ref_arg(env, arg))
                        errors.push_back(text + ": the argument " + arg_text + " is not a value type (struct constraint)");

                    // The numbers of the runtime (Int32, Double) have no super types in the metadata: the interfaces of the generic math are not listed.
                    vtype_t avtype = arg->get_vtype(env);
                    if (avtype != vtype_t::mobject_ && avtype != vtype_t::__unknown__ && avtype != vtype_t::string_)
                        continue;

                    ref_range_t types = tassembly->range_of(c->types);
                    for (uint32_t t = 0; t < types.count; t++)
                    {
                        rt_super_type_t * st = tassembly->get_super_type(types[t]);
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
            catch (const std::exception &)
            {
                // A type that cannot be resolved here is not the matter of this check.
            }
        }

        return errors;
    }

} // namespace
