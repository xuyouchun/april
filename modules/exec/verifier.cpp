#include "verifier.h"
#include "parser.h"
#include <cstdlib>
#include <cstring>
#include <array>
#include <iostream>
#include <map>

namespace X_ROOT_NS::modules::exec {

    using namespace core;

    namespace {
        const uint8_t __any = 0xFF;
        const uint8_t __nothing = 0xFE;      // A method that returns no value on the stack.

        uint8_t __type_byte(xil_type_t type)
        {
            return type == xil_type_t::empty? __any : (uint8_t)type;
        }
    }

    namespace {

        // The xil type of a value of a type (a struct that is written to an address, a generic param: not known).
        uint8_t __xil_of(analyzer_env_t & env, rt_type_t * type)
        {
            if (type == nullptr || type->get_kind() == rt_type_kind_t::place_holder || is_custom_struct(env, type))
                return __any;

            return __type_byte(to_xil_type(type->get_vtype(env)));
        }

    }

    verify_ref_check_t make_ref_check(assembly_analyzer_t & analyzer)
    {
        return [&analyzer](const xil_base_t * xil) -> std::string {
            rt_assembly_t * assembly = analyzer.current;

            auto rows_of = [&](mt_table_index_t table, ref_t ref, const char * what) -> std::string {
                size_t rows = assembly->get_table_rows(table);
                if (rows != (size_t)-1 && (size_t)ref.index >= rows)
                    return std::string("the ") + what + " " + std::to_string(ref.index) + " is out of the " + std::to_string(rows) + " rows";

                return std::string();
            };

            // The ref of a type: its `extra` tells the table.
            auto check_type = [&](ref_t ref) -> std::string {
                switch ((mt_type_extra_t)ref.extra)
                {
                    case mt_type_extra_t::general:          return rows_of(mt_table_index_t::type, ref, "type");
                    case mt_type_extra_t::type_ref:         return rows_of(mt_table_index_t::type_ref, ref, "type ref");
                    case mt_type_extra_t::generic:          return rows_of(mt_table_index_t::generic_type, ref, "generic type");
                    case mt_type_extra_t::array:            return rows_of(mt_table_index_t::array_type, ref, "array type");
                    case mt_type_extra_t::generic_param:    return rows_of(mt_table_index_t::generic_param, ref, "generic param");
                    case mt_type_extra_t::type_def_param:   return rows_of(mt_table_index_t::type_def_param, ref, "typedef param");
                    case mt_type_extra_t::const_value:      return rows_of(mt_table_index_t::const_value_type, ref, "constant type");
                    case mt_type_extra_t::generic_param_index:
                        return std::string();

                    default:
                        return "the type ref has the kind " + std::to_string((int)ref.extra);
                }
            };

            auto check_method = [&](ref_t ref) -> std::string {
                switch ((mt_member_extra_t)ref.extra)
                {
                    case mt_member_extra_t::internal:   return rows_of(mt_table_index_t::method, ref, "method");
                    case mt_member_extra_t::import:     return rows_of(mt_table_index_t::method_ref, ref, "method ref");
                    case mt_member_extra_t::generic:    return rows_of(mt_table_index_t::generic_method, ref, "generic method");
                    default:                            return "the method ref has the kind " + std::to_string((int)ref.extra);
                }
            };

            auto check_field = [&](ref_t ref) -> std::string {
                switch ((mt_member_extra_t)ref.extra)
                {
                    case mt_member_extra_t::internal:   return rows_of(mt_table_index_t::field, ref, "field");
                    case mt_member_extra_t::import:     return rows_of(mt_table_index_t::field_ref, ref, "field ref");
                    case mt_member_extra_t::generic:    return rows_of(mt_table_index_t::generic_field, ref, "generic field");
                    case mt_member_extra_t::position:   return rows_of(mt_table_index_t::position_field, ref, "position field");
                    default:                            return "the field ref has the kind " + std::to_string((int)ref.extra);
                }
            };

            switch (xil->command())
            {
                case xil_command_t::call: {
                    const call_xil_t * call = (const call_xil_t *)xil;
                    switch (call->call_type())
                    {
                        case xil_call_type_t::static_:
                        case xil_call_type_t::instance:
                        case xil_call_type_t::virtual_:
                            if (call->method_ref().empty())
                                return "the method that is called is not given";

                            return check_method(call->method_ref());

                        default:
                            return std::string();
                    }
                }

                case xil_command_t::new_:       return check_type(((const new_xil_t *)xil)->type_ref());
                case xil_command_t::cast:       return check_type(((const cast_xil_t *)xil)->type_ref());

                case xil_command_t::push: {
                    const push_xil_t * push = (const push_xil_t *)xil;
                    switch (push->stype())
                    {
                        case xil_storage_type_t::field:
                        case xil_storage_type_t::field_addr:
                            return check_field(push->get_ref());

                        case xil_storage_type_t::array_element:
                        case xil_storage_type_t::array_element_addr:
                        case xil_storage_type_t::box:
                            return check_type(push->get_ref());

                        default:
                            return std::string();
                    }
                }

                case xil_command_t::pop: {
                    const pop_xil_t * pop = (const pop_xil_t *)xil;
                    switch (pop->stype())
                    {
                        case xil_storage_type_t::field:
                            return check_field(pop->get_ref());

                        case xil_storage_type_t::array_element:
                            return check_type(pop->get_ref());

                        default:
                            return std::string();
                    }
                }

                default:
                    return std::string();
            }
        };
    }

    namespace {

        // Why a call has no known effect (APRIL_VERIFY_STATS=1 prints the counts when the program ends).
        bool __why(int reason)
        {
            static const char * names[] = {
                "array item: the type is not an array", "new: the type is unknown or a struct", "new array: the type is not an array",
                "call: not a static, instance or virtual call", "call: the method is not found", "call: a generic method or a method of a generic type",
                "call: the host is not a general type", "call: no method", "call: params or extends", "call: returns a struct or a generic param",
                "call: the constructor of a struct" };

            struct counter_t
            {
                std::map<int, size_t> counts;
                bool on = std::getenv("APRIL_VERIFY_STATS") != nullptr;
                ~counter_t()
                {
                    for (auto & item : counts)
                        std::cerr << "  no effect: " << item.second << "  " << (item.first < 11? names[item.first] : "?") << "\n";
                }
            };

            static counter_t counter;
            if (counter.on)
                counter.counts[reason]++;

            return false;
        }

    }

    uint8_t verify_return_type(analyzer_env_t & env, rt_method_base_t * method)
    {
        if (method == nullptr)
            return __any;

        rt_type_t * ret = method->get_return_type(env);
        if (ret != nullptr && (ret->get_vtype(env) == vtype_t::void_ || (ret->get_kind() != rt_type_kind_t::place_holder && is_custom_struct(env, ret))))
            return __nothing;

        return __xil_of(env, ret);
    }


    namespace {

        // What a type ref is for the stack, without the arguments of the generics: nothing (void), a value, a struct (written at an address), or not known.
        enum class __ret_kind_t { unknown, nothing, value, custom_struct };

        __ret_kind_t __ret_kind(analyzer_env_t & env, assembly_analyzer_t & analyzer, ref_t ref)
        {
            if (ref.empty() && ref.index == 0)
                return __ret_kind_t::nothing;

            auto of_type = [&](rt_type_t * type) -> __ret_kind_t {
                if (type == nullptr || type->get_kind() == rt_type_kind_t::place_holder)
                    return __ret_kind_t::unknown;

                if (type->get_vtype(env) == vtype_t::void_)
                    return __ret_kind_t::nothing;

                return is_custom_struct(env, type)? __ret_kind_t::custom_struct : __ret_kind_t::value;
            };

            switch ((mt_type_extra_t)ref.extra)
            {
                case mt_type_extra_t::general:
                case mt_type_extra_t::type_ref:
                    return of_type(analyzer.get_type(ref));

                case mt_type_extra_t::array:
                    return __ret_kind_t::value;

                case mt_type_extra_t::generic: {        // List<T>: what the template is (a struct is a struct for each argument).
                    ref_t template_;
                    if (!analyzer.current->get_generic_type_template(ref, &template_))
                        return __ret_kind_t::unknown;

                    if ((mt_type_extra_t)template_.extra != mt_type_extra_t::general && (mt_type_extra_t)template_.extra != mt_type_extra_t::type_ref)
                        return __ret_kind_t::unknown;

                    return of_type(analyzer.get_type(template_));
                }

                default:        // A generic param: a struct or not.
                    return __ret_kind_t::unknown;
            }
        }

    }

    namespace {

        // The xil type of a value of the type that a ref is (not known for a generic param or a struct).
        uint8_t __value_type_byte(analyzer_env_t & env, assembly_analyzer_t & analyzer, ref_t ref)
        {
            if (__ret_kind(env, analyzer, ref) != __ret_kind_t::value)
                return __any;

            switch ((mt_type_extra_t)ref.extra)
            {
                case mt_type_extra_t::general:
                case mt_type_extra_t::type_ref:
                    return __xil_of(env, analyzer.get_type(ref));

                case mt_type_extra_t::generic: {        // Ptr<T> is a pointer, List<T> an object: what the template is.
                    ref_t template_;
                    if (!analyzer.current->get_generic_type_template(ref, &template_))
                        return __any;

                    return __xil_of(env, analyzer.get_type(template_));
                }

                default:        // An array.
                    return (uint8_t)xil_type_t::object;
            }
        }

    }

    // The effect of the xils in the body of a generic method, or of a method of a generic type: the arguments of the generics are not known, so
    // the types are not resolved; the counts come from the metadata of the method that is called.
    verify_call_effect_t make_generic_call_effect(analyzer_env_t & env, assembly_analyzer_t & analyzer)
    {
        return [&env, &analyzer](const xil_base_t * xil, int & pops, int & pushes, std::vector<uint8_t> & expect, uint8_t & result) -> bool {
            rt_assembly_t * assembly = analyzer.current;

            if (xil->command() == xil_command_t::push || xil->command() == xil_command_t::pop)
            {
                bool push = xil->command() == xil_command_t::push;
                ref_t ref = push? ((const push_xil_t *)xil)->get_ref() : ((const pop_xil_t *)xil)->get_ref();
                if ((mt_type_extra_t)ref.extra != mt_type_extra_t::array)
                    return false;

                int rank = assembly->get_array_dimension(ref);
                if (rank < 0)
                    return false;

                pops = push? rank + 1 : rank + 2;
                pushes = push? 1 : 0;
                return true;
            }

            if (xil->command() == xil_command_t::new_)
            {
                ref_t ref = ((const new_xil_t *)xil)->type_ref();

                if (((const new_xil_t *)xil)->new_type() == xil_new_type_t::array)
                {
                    if ((mt_type_extra_t)ref.extra != mt_type_extra_t::array)
                        return false;

                    int rank = assembly->get_array_dimension(ref);
                    if (rank < 0)
                        return false;

                    pops = rank;
                    pushes = 1;
                    return true;
                }

                // The new of a class (what the new of a struct, or of a generic param, does is another matter).
                if (((const new_xil_t *)xil)->new_type() != xil_new_type_t::default_ || __ret_kind(env, analyzer, ref) != __ret_kind_t::value)
                    return false;

                pops = 0;
                pushes = 1;
                return true;
            }

            if (xil->command() != xil_command_t::call)
                return false;

            const call_xil_t * call = (const call_xil_t *)xil;
            bool has_this;

            switch (call->call_type())
            {
                case xil_call_type_t::static_:      has_this = false; break;
                case xil_call_type_t::instance:
                case xil_call_type_t::virtual_:     has_this = true; break;
                default:                            return false;
            }

            rt_assembly_t::method_shape_t shape = assembly->get_method_shape(call->method_ref());
            if (!shape.ok)
                return false;

            __ret_kind_t kind = __ret_kind(env, analyzer, shape.ret_type);
            if (kind == __ret_kind_t::unknown || (kind == __ret_kind_t::custom_struct && shape.generic_instance))
                return false;

            pops = shape.param_count + (has_this? 1 : 0) + (kind == __ret_kind_t::custom_struct? 1 : 0);
            pushes = kind == __ret_kind_t::value? 1 : 0;

            // The types of the arguments, from the top (the params of a generic method are those of its arguments: they are not asked).
            if (!shape.generic_instance && (int)shape.param_types.size() == shape.param_count)
            {
                for (int k = shape.param_count - 1; k >= 0; k--)
                {
                    if (shape.param_ptypes[k] == param_type_t::params || shape.param_ptypes[k] == param_type_t::extends)
                    {
                        expect.clear();
                        break;
                    }

                    expect.push_back(is_addr_param(shape.param_ptypes[k])? (uint8_t)xil_type_t::arch_uint
                                                                         : __value_type_byte(env, analyzer, shape.param_types[k]));
                }
            }

            if (kind == __ret_kind_t::value && !shape.generic_instance)
                result = __value_type_byte(env, analyzer, shape.ret_type);

            return true;
        };
    }

    uint8_t verify_generic_return_type(analyzer_env_t & env, assembly_analyzer_t & analyzer, rt_method_base_t * method)
    {
        if (method == nullptr || method->this_type() != rt_member_type_t::general)
            return __any;

        ref_t ref = (*(rt_method_t *)method)->type;

        switch (__ret_kind(env, analyzer, ref))
        {
            case __ret_kind_t::nothing:
            case __ret_kind_t::custom_struct:
                return __nothing;

            case __ret_kind_t::value:
                switch ((mt_type_extra_t)ref.extra)
                {
                    case mt_type_extra_t::general:
                    case mt_type_extra_t::type_ref:
                        return __xil_of(env, analyzer.get_type(ref));

                    case mt_type_extra_t::generic: {        // Ptr<T> is a pointer, List<T> an object: what the template is.
                        ref_t template_;
                        if (!analyzer.current->get_generic_type_template(ref, &template_))
                            return __any;

                        return __xil_of(env, analyzer.get_type(template_));
                    }

                    default:        // An array.
                        return (uint8_t)xil_type_t::object;
                }

            default:
                return __any;
        }
    }

    verify_call_effect_t make_call_effect(analyzer_env_t & env, assembly_analyzer_t & analyzer)
    {
        return [&env, &analyzer](const xil_base_t * xil, int & pops, int & pushes, std::vector<uint8_t> & expect, uint8_t & result) -> bool {
            // An item of an array: an index for each dimension.
            if (xil->command() == xil_command_t::push || xil->command() == xil_command_t::pop)
            {
                bool push = xil->command() == xil_command_t::push;
                ref_t ref = push? ((const push_xil_t *)xil)->get_ref() : ((const pop_xil_t *)xil)->get_ref();

                rt_type_t * type = analyzer.get_type(ref);
                if (type == nullptr || type->get_kind() != rt_type_kind_t::array)
                    return __why(0);

                int rank = (int)((rt_array_type_t *)type)->dimension;
                pops = push? rank + 1 : rank + 2;
                pushes = push? 1 : 0;
                return true;
            }

            // The new of a class takes nothing, and puts the object.
            if (xil->command() == xil_command_t::new_ && ((const new_xil_t *)xil)->new_type() == xil_new_type_t::default_)
            {
                rt_type_t * type = analyzer.get_type(((const new_xil_t *)xil)->type_ref());
                if (type == nullptr || is_custom_struct(env, type))
                    return __why(1);

                pops = 0;
                pushes = 1;
                return true;
            }

            // A new array: a length for each dimension.
            if (xil->command() == xil_command_t::new_)
            {
                rt_type_t * type = analyzer.get_type(((const new_xil_t *)xil)->type_ref());
                if (type == nullptr || type->get_kind() != rt_type_kind_t::array)
                    return __why(2);

                pops = (int)((rt_array_type_t *)type)->dimension;
                pushes = 1;
                return true;
            }

            const call_xil_t * call = (const call_xil_t *)xil;

            switch (call->call_type())
            {
                case xil_call_type_t::static_:
                case xil_call_type_t::instance:
                case xil_call_type_t::virtual_:
                case xil_call_type_t::internal:
                    break;

                default:
                    return __why(3);
            }

            rt_method_base_t * base = analyzer.get_method(call->method_ref());
            if (base == nullptr)
                return __why(4);

            rt_method_t * method = nullptr;
            bool instance_of_generic = false;
            switch (base->this_type())
            {
                case rt_member_type_t::general:
                    method = (rt_method_t *)base;
                    break;

                case rt_member_type_t::generic:     // A generic method, or a method of a generic type: the count of the params is the template's.
                    method = ((rt_generic_method_t *)base)->template_;
                    instance_of_generic = true;
                    break;

                default:
                    return __why(5);
            }

            if (method == nullptr)
                return __why(7);

            rt_type_t * host = method->get_host_type();
            if (!instance_of_generic && (host == nullptr || host->get_kind() != rt_type_kind_t::general))
                return __why(6);

            if (method == nullptr)
                return __why(7);

            int count = 0;
            bool simple = true;
            assembly_analyzer_t callee(env, method->get_assembly());
            std::vector<uint8_t> types;
            bool typed = !instance_of_generic && method->generic_param_count() == 0;     // The types of a generic method are those of its arguments.
            method->get_assembly()->each_params((*method)->params, [&](int, mt_param_t & param) {
                count++;
                if (!typed)
                    types.push_back(__any);
                else
                    types.push_back(is_addr_param(param.param_type)? (uint8_t)xil_type_t::arch_uint : __xil_of(env, callee.get_type(param.type)));
                if (param.param_type == param_type_t::extends)
                    simple = false;

                return true;
            });

            if (!simple)
                return __why(8);

            // The type that the method returns: nothing, or a value of one place. A custom struct is written to an address that the caller gives;
            // a generic param is what its argument is.
            rt_type_t * ret = base->get_return_type(env);
            bool has_value = false, struct_ret = false;
            if (ret != nullptr && ret->get_vtype(env) != vtype_t::void_)
            {
                if (ret->get_kind() == rt_type_kind_t::place_holder)
                    return __why(9);

                // A struct is written at the address that the caller gives (the region that stack_alloc made): the address is one more argument.
                if (is_custom_struct(env, ret))
                {
                    // (The instance of a generic method does not write it so: the value is left at the stack.)
                    if (instance_of_generic)
                        return __why(9);

                    struct_ret = true;
                }
                else
                    has_value = true;
            }

            bool is_static = ((decorate_value_t)(*method)->decorate).is_static;
            pops = count + (is_static? 0 : 1) + (struct_ret? 1 : 0);
            pushes = has_value? 1 : 0;

            // The arguments from the top (the object, when there is one, is not asked).
            expect.assign(types.rbegin(), types.rend());
            result = has_value && typed? __xil_of(env, ret) : __any;

            // The constructor of a struct leaves the struct when its place was made by stack_alloc, and does not when the place is an address (a
            // variable): the xil does not tell.
            return true;
        };
    }


    std::string verify_method_body(const byte_t * bytes, size_t length, memory_t * memory, verify_stats_t * stats,
                                   const verify_call_effect_t & call_effect, uint8_t return_type,
                                   const verify_ref_check_t & ref_check)
    {
        verify_body_t body;
        body.ref_check = ref_check;
        body.call_effect = call_effect;
        body.return_type = return_type;

        try
        {
            method_reader_t reader(bytes, length, memory);

            reader.each_variable([&body](local_variable_defination_t & def) { body.variables.push_back(def); });

            reader.each_switch_table([&body](exec_switch_table_t * table) {
                std::vector<std::pair<int32_t, int32_t>> rows;
                for (int k = 0; k < table->row_count; k++)
                    rows.push_back({ table->rows[k].value, table->rows[k].step });

                body.tables.push_back(std::move(rows));
                body.table_defaults.push_back(table->default_step);
            });

            reader.each_xil_block([&body](method_xil_block_t & block) { body.blocks.push_back(block); });

            // The xils are checked one by one (a wrong command has no size).
            reader.each_xil_checked([&body](const xil_base_t * xil) { body.xils.push_back(xil); });
        }
        catch (...)
        {
            return "the body is cut short";
        }

        return verify_method(body, stats);
    }

}
