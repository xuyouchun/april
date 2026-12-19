
#include <compile.h>
#include "utils.h"

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    typedef common_log_code_t __c_t;

    ////////// ////////// ////////// ////////// //////////

    // The check of the flow of a method (the checks that the compiler makes so that it does not make an assembly that the verifier refuses):
    //
    //   - a local variable is assigned on every path before it is read (a variable of a pointer type is not asked, it is unsafe code);
    //   - an out param is assigned on every path that returns;
    //   - break is in a loop or a switch, continue is in a loop;
    //   - the statements of a case do not reach the next case (a switch that is made by a language that has the fall through is not asked);
    //   - a statement that cannot be reached is a warning.
    //
    // The check is conservative: what is not understood is taken as an assignment, so that it tells no error that is not one. The errors are
    // told when the whole method has been walked, a method that is a state machine (yield, await) is not checked: its body is not what the user wrote.

    namespace
    {
        // The assigned variables.
        struct __flow_state_t
        {
            std::set<variable_t *>  assigned;
            bool                    reachable = true;
        };

        static __flow_state_t __unreachable_state()
        {
            __flow_state_t s;
            s.reachable = false;
            return s;
        }

        static __flow_state_t __join(const __flow_state_t & a, const __flow_state_t & b)
        {
            if (!a.reachable)
                return b;

            if (!b.reachable)
                return a;

            __flow_state_t r;
            for (variable_t * v : a.assigned)
            {
                if (b.assigned.count(v) > 0)
                    r.assigned.insert(v);
            }

            return r;
        }

        // Returns whether the element has a position in the source code that the user wrote.
        static bool __is_placed(const code_element_t * ce)
        {
            if (ce == nullptr)
                return false;

            const code_unit_t * unit = const_cast<code_element_t *>(ce)->get_code_unit();
            if (unit == nullptr || unit->s == nullptr || unit->file == nullptr || unit->length <= 0)
                return false;

            // The code that a language made has a position that is not in the source code of the file.
            const char_t * text = unit->file->get_source_code();
            return text != nullptr && unit->s >= text && unit->s <= text + al::strlen(text);
        }

        class __flow_checker_t
        {
        public:
            __flow_checker_t(method_t * method, logger_t & logger) : __method(method), __logger(logger) { }

            // Walks the body, tells what is wrong. Returns false when an error was told.
            bool analyze()
            {
                // The out params.
                if (__method->params != nullptr)
                {
                    for (param_t * param : *__method->params)
                    {
                        if (param != nullptr && param->ptype == param_type_t::out)
                            __out_params.push_back(param);
                    }
                }

                if (__method->body == nullptr)
                    return true;

                for (statement_t * statement : __method->body->statements)
                    __exec_in_sequence(statement);

                if (__s.reachable)
                    __check_outs(nullptr);

                if (__abort)
                    return true;

                bool ok = true;
                for (auto & item : __reports)
                {
                    if (item.text.empty())
                        ast_log(__logger, item.element, item.code);
                    else
                        ast_log(__logger, item.element, item.code, item.text);
                    ok = ok && item.warning;
                }

                return ok;
            }

        private:
            method_t *                  __method;
            logger_t &                  __logger;
            __flow_state_t              __s;
            std::set<variable_t *>      __tracked;              // The local variables that are asked to be assigned.
            std::vector<param_t *>      __out_params;
            std::vector<int>            __targets;              // 1: a loop, 2: a switch.
            bool                        __abort = false;        // A state machine: nothing is told.
            bool                        __has_goto = false;
            bool                        __unreachable_told = false;

            struct __report_t
            {
                code_element_t *    element;
                __c_t               code;
                string_t            text;
                bool                warning;
            };

            std::vector<__report_t>                 __reports;
            std::set<std::pair<void *, int>>        __logged;

            // Tells a problem: at the element, or at the closest one that has a position.
            void __report(object_t * at, __c_t code, const string_t & text, bool warning = false)
            {
                code_element_t * ce = as<code_element_t *>(at);

                if (!__is_placed(ce))
                {
                    expression_t * exp = as<expression_t *>(at);
                    while (exp != nullptr && !__is_placed(as<code_element_t *>(exp)))
                        exp = exp->parent;

                    ce = exp != nullptr? as<code_element_t *>(exp) : nullptr;
                }

                if (!__is_placed(ce))
                    return;

                if (!__logged.insert({ ce, (int)code }).second)
                    return;

                __reports.push_back({ ce, code, text, warning });
            }

            ////////// ////////// ////////// ////////// //////////

            // The variable that a name expression is.
            static variable_t * __variable_of(expression_t * exp)
            {
                if (exp == nullptr)
                    return nullptr;

                if (exp->this_family() != expression_family_t::name && exp->this_family() != expression_family_t::name_unit)
                    return nullptr;

                name_expression_t * name_exp = (name_expression_t *)exp;
                if (name_exp->expression_type != name_expression_type_t::variable)
                    return nullptr;

                return name_exp->variable;
            }

            // The variable that is at the root of a member access: v.a.b.
            static variable_t * __root_variable_of(expression_t * exp)
            {
                while (exp != nullptr && exp->this_family() == expression_family_t::binary)
                {
                    binary_expression_t * binary = (binary_expression_t *)exp;
                    if (binary->op() != operator_t::member_point)
                        return nullptr;

                    exp = binary->exp1();
                }

                return __variable_of(exp);
            }

            static param_t * __out_param_of(variable_t * variable)
            {
                if (variable == nullptr || variable->this_type() != variable_type_t::param)
                    return nullptr;

                param_variable_t * pv = (param_variable_t *)variable;
                if (pv->param == nullptr || pv->param->ptype != param_type_t::out || pv->cell_local != nullptr)
                    return nullptr;

                return pv->param;
            }

            bool __is_checked(variable_t * variable)
            {
                if (variable == nullptr)
                    return false;

                if (__tracked.count(variable) > 0)
                    return true;

                param_t * param = __out_param_of(variable);
                return param != nullptr && std::find(__out_params.begin(), __out_params.end(), param) != __out_params.end();
            }

            void __assign(variable_t * variable)
            {
                if (variable != nullptr && __s.reachable)
                    __s.assigned.insert(variable);
            }

            void __read(variable_t * variable, expression_t * at)
            {
                if (!__s.reachable || !__is_checked(variable) || __s.assigned.count(variable) > 0)
                    return;

                string_t name = _str(variable->get_name());
                if (variable->this_type() == variable_type_t::param)
                    name = _str(((param_variable_t *)variable)->param->name);

                __report((object_t *)at, __c_t::flow_unassigned_variable, name);
            }

            // An out param must be assigned when the method returns.
            void __check_outs(object_t * at)
            {
                for (param_t * param : __out_params)
                {
                    bool assigned = false;
                    for (variable_t * v : __s.assigned)
                    {
                        if (v->this_type() == variable_type_t::param && ((param_variable_t *)v)->param == param)
                            assigned = true;
                    }

                    if (!assigned)
                    {
                        // The end of the method has no position: the last statement, or the param.
                        object_t * place = at;
                        if (place == nullptr && __method->body != nullptr)
                        {
                            for (statement_t * st : __method->body->statements)
                            {
                                if (__is_placed(as<code_element_t *>(st)))
                                    place = (object_t *)st;
                            }
                        }

                        if (place == nullptr || !__is_placed(as<code_element_t *>(place)))
                            place = (object_t *)param;

                        __report(place, __c_t::flow_out_param_not_assigned, _str(param->name));
                    }
                }
            }

            ////////// ////////// ////////// ////////// //////////

            void __eval_arguments(expression_t * owner, size_t count, std::function<argument_t * (size_t)> at)
            {
                std::vector<variable_t *> outs;

                for (size_t k = 0; k < count; k++)
                {
                    argument_t * arg = at(k);
                    if (arg == nullptr || arg->expression == nullptr)
                        continue;

                    if (arg->atype == param_type_t::out)
                    {
                        variable_t * root = __root_variable_of(arg->expression);
                        if (root != nullptr)
                            outs.push_back(root);
                        else if (__variable_of(arg->expression) == nullptr)
                            __eval(arg->expression);

                        continue;
                    }

                    __eval(arg->expression);
                }

                for (variable_t * v : outs)
                    __assign(v);
            }

            // The field that an expression names, when it is a readonly one that cannot be assigned here: the constructor of the type assigns the
            // fields of the type (the static constructor, the static ones).
            void __check_readonly(expression_t * target)
            {
                if (target == nullptr || !__is_placed(as<code_element_t *>(target)))
                    return;

                expression_t * name = target;
                if (target->this_family() == expression_family_t::binary)
                {
                    binary_expression_t * binary = (binary_expression_t *)target;
                    if (binary->op() != operator_t::member_point)
                        return;

                    name = binary->exp2();
                }

                variable_t * variable = __variable_of(name);
                if (variable == nullptr || variable->this_type() != variable_type_t::field)
                    return;

                field_t * field = ((field_variable_t *)variable)->field;
                if (field == nullptr || !field->is_readonly() || field->is_const())
                    return;

                bool in_constructor = __method->trait == (field->is_static()? method_trait_t::static_constructor : method_trait_t::constructor);
                if (in_constructor && __method->host_type != nullptr && __method->host_type == field->host_type)
                    return;

                // The members of a struct that a member of a readonly field is: not followed.
                __report((object_t *)target, __c_t::flow_readonly_assigned, _str(field->get_name()));
            }

            // Evaluates an expression.
            void __eval(expression_t * exp)
            {
                if (exp == nullptr)
                    return;

                switch (exp->this_family())
                {
                    case expression_family_t::name:
                    case expression_family_t::name_unit: {
                        variable_t * variable = __variable_of(exp);
                        if (variable != nullptr)
                            __read(variable, exp);

                        return;
                    }

                    case expression_family_t::function: {
                        function_expression_t * function = (function_expression_t *)exp;

                        if (function->get_ftype() == function_expression_type_t::variable)
                            __eval(function->namex);

                        __eval_arguments(exp, function->argument_count(), [function](size_t k) { return function->argument_at(k); });
                        return;
                    }

                    case expression_family_t::index: {
                        index_expression_t * index = (index_expression_t *)exp;
                        __eval(index->namex());
                        __eval_arguments(exp, index->argument_count(), [index](size_t k) { return index->argument_at(k); });
                        return;
                    }

                    case expression_family_t::unitary: {
                        unitary_expression_t * unitary = (unitary_expression_t *)exp;

                        // The address of a variable: the variable may be assigned through it (unsafe code).
                        if (unitary->op() == operator_t::bit_and)
                        {
                            variable_t * root = __root_variable_of(unitary->exp());
                            if (root != nullptr)
                            {
                                __assign(root);
                                return;
                            }
                        }

                        if (al::in(unitary->op(), operator_t::left_increment, operator_t::left_decrement,
                                                  operator_t::right_increment, operator_t::right_decrement))
                            __check_readonly(unitary->exp());

                        __eval(unitary->exp());
                        return;
                    }

                    case expression_family_t::binary:
                        __eval_binary((binary_expression_t *)exp);
                        return;

                    default:
                        break;
                }

                // A condition: c? a : b.
                if (exp->this_family() == expression_family_t::__unknown__ && exp->expression_count() == 3)
                {
                    __flow_state_t t, f;
                    __eval_condition(exp->expression_at(0), &t, &f, false);

                    __s = t;
                    __eval(exp->expression_at(1));
                    __flow_state_t s1 = __s;

                    __s = f;
                    __eval(exp->expression_at(2));

                    __s = __join(s1, __s);
                    return;
                }

                for (size_t k = 0, count = exp->expression_count(); k < count; k++)
                    __eval(exp->expression_at(k));
            }

            void __eval_binary(binary_expression_t * binary)
            {
                expression_t * exp1 = binary->exp1(), * exp2 = binary->exp2();

                switch (binary->op())
                {
                    case operator_t::assign: {
                        __check_readonly(exp1);
                        variable_t * root = __root_variable_of(exp1);

                        // v.a = ... assigns the variable too (the fields are not followed: it is not told as an error).
                        if (__variable_of(exp1) == nullptr && root != nullptr && __is_checked(root))
                        {
                            __eval(exp2);
                            __assign(root);
                            return;
                        }

                        if (__variable_of(exp1) != nullptr)
                        {
                            __eval(exp2);
                            __assign(__variable_of(exp1));
                            return;
                        }

                        __eval(exp1);
                        __eval(exp2);
                        return;
                    }

                    case operator_t::logic_and:
                    case operator_t::logic_or: {
                        __flow_state_t t, f;
                        __eval_condition(binary, &t, &f, false);
                        __s = __join(t, f);
                        return;
                    }

                    case operator_t::null_coalescing:
                    case operator_t::null_coalescing_assign: {
                        __eval(exp1);
                        __flow_state_t saved = __s;
                        __eval(exp2);
                        __s = saved;
                        return;
                    }

                    case operator_t::member_point:
                        // The name after the point is a member, not a variable.
                        __eval(exp1);
                        if (exp2 != nullptr && exp2->this_family() == expression_family_t::function)
                            __eval(exp2);
                        else if (exp2 != nullptr && exp2->this_family() == expression_family_t::index)
                            __eval(exp2);

                        return;

                    default:
                        if (const operator_property_t * property = get_system_operator_property(binary->op()); property != nullptr && property->is_assign)
                            __check_readonly(exp1);

                        __eval(exp1);
                        __eval(exp2);
                        return;
                }
            }

            // Evaluates a condition: the states when it is true, and when it is false. `fold`: a constant tells which one is reached.
            void __eval_condition(expression_t * exp, __flow_state_t * out_true, __flow_state_t * out_false, bool fold)
            {
                if (exp != nullptr && exp->this_family() == expression_family_t::expressions && exp->expression_count() == 1)
                    return __eval_condition(exp->expression_at(0), out_true, out_false, fold);

                if (exp != nullptr && exp->this_family() == expression_family_t::unitary)
                {
                    unitary_expression_t * unitary = (unitary_expression_t *)exp;
                    if (unitary->op() == operator_t::logic_not)
                    {
                        __eval_condition(unitary->exp(), out_false, out_true, fold);
                        return;
                    }
                }

                if (exp != nullptr && exp->this_family() == expression_family_t::binary)
                {
                    binary_expression_t * binary = (binary_expression_t *)exp;
                    if (binary->op() == operator_t::logic_and || binary->op() == operator_t::logic_or)
                    {
                        bool is_and = binary->op() == operator_t::logic_and;

                        __flow_state_t t1, f1;
                        __eval_condition(binary->exp1(), &t1, &f1, fold);

                        __s = is_and? t1 : f1;
                        __flow_state_t t2, f2;
                        __eval_condition(binary->exp2(), &t2, &f2, fold);

                        if (is_and)
                        {
                            *out_true = t2;
                            *out_false = __join(f1, f2);
                        }
                        else
                        {
                            *out_true = __join(t1, t2);
                            *out_false = f2;
                        }

                        return;
                    }
                }

                if (fold && exp != nullptr && exp->this_family() == expression_family_t::cvalue)
                {
                    cvalue_t value = exp->execute();
                    if (value == true)
                    {
                        *out_true = __s;
                        *out_false = __unreachable_state();
                        return;
                    }

                    if (value == false)
                    {
                        *out_true = __unreachable_state();
                        *out_false = __s;
                        return;
                    }
                }

                __eval(exp);
                *out_true = *out_false = __s;
            }

            ////////// ////////// ////////// ////////// //////////

            static bool __is_empty_statement(statement_t * statement)
            {
                return statement == nullptr || dynamic_cast<empty_statement_t *>(statement) != nullptr
                    || dynamic_cast<type_def_statement_t *>(statement) != nullptr
                    || (dynamic_cast<statement_group_t *>(statement) != nullptr && statement->is_empty());
            }

            // A local function can be declared after the code that does not end (C# says nothing).
            static bool __declares_local_function(statement_t * statement)
            {
                auto * def = dynamic_cast<defination_statement_t *>(statement);
                if (def == nullptr)
                    return false;

                for (defination_statement_item_t * item : def->items)
                {
                    if (item->is_local_function)
                        return true;
                }

                return false;
            }

            // Executes a statement of a list: what is after a statement that does not exit is told (once for the list).
            void __exec_in_sequence(statement_t * statement)
            {
                // A break after the end of a case is written by the languages that have no fall through (vb): it is not told.
                if (!__s.reachable && !__has_goto && !__unreachable_told && !__is_empty_statement(statement)
                        && dynamic_cast<break_statement_t *>(statement) == nullptr && !__declares_local_function(statement))
                {
                    code_element_t * ce = as<code_element_t *>(statement);
                    if (__is_placed(ce))
                    {
                        __unreachable_told = true;
                        __report((object_t *)statement, __c_t::unreachable_code, string_t(), true);
                    }
                }

                if (std::getenv("APRIL_FLOW_TRACE") != nullptr && statement != nullptr)
                    fprintf(stderr, "flow: %s reachable=%d\n", typeid(*statement).name(), (int)__s.reachable);

                __exec(statement);

                if (__s.reachable)
                    __unreachable_told = false;
            }

            void __exec_loop(expression_t * condition, statement_t * body, expression_t * increase, bool do_while, bool until = false)
            {
                __flow_state_t entry = __s;
                __flow_state_t exit_state, breaks = __unreachable_state(), continues = __unreachable_state();

                __targets.push_back(1);
                __loop_states.push_back({ &breaks, &continues });

                if (do_while)
                {
                    __exec(body);
                    __s = __join(__s, continues);

                    __flow_state_t t, f;
                    if (condition != nullptr)
                        __eval_condition(condition, &t, &f, true);
                    else
                        t = f = __s;

                    exit_state = until? t : f;
                }
                else
                {
                    __flow_state_t t, f;
                    if (condition != nullptr)
                        __eval_condition(condition, &t, &f, true);
                    else
                    {
                        t = __s;
                        f = __unreachable_state();
                    }

                    exit_state = f;
                    __s = t;

                    __exec(body);
                    __s = __join(__s, continues);

                    if (increase != nullptr && __s.reachable)
                        __eval(increase);
                }

                __loop_states.pop_back();
                __targets.pop_back();

                __s = __join(exit_state, breaks);
                (void)entry;
            }

            struct __loop_states_t { __flow_state_t * breaks; __flow_state_t * continues; };
            std::vector<__loop_states_t> __loop_states;     // The loops and the switches (a switch has no continue: its own is nullptr).

            // Executes a statement.
            void __exec(statement_t * statement)
            {
                if (statement == nullptr)
                    return;

                if (auto * group = dynamic_cast<statement_group_t *>(statement))
                {
                    for (statement_t * st : *group)
                        __exec_in_sequence(st);
                }
                else if (auto * st = dynamic_cast<expression_statement_t *>(statement))
                {
                    __eval(st->expression);
                }
                else if (auto * st = dynamic_cast<defination_statement_t *>(statement))
                {
                    for (defination_statement_item_t * item : st->items)
                    {
                        if (item->expression != nullptr)
                            __eval(item->expression);

                        local_variable_t * variable = item->variable;
                        if (variable == nullptr)
                            continue;

                        if (item->expression == nullptr && item->is_local_function == false && item->length_exps.empty()
                                && !item->infer_length && item->tuple_source == name_t::null && item->cell_new == nullptr
                                && item->hoist_assign == nullptr && !variable->is_temp && !variable->constant
                                && variable->hoisted == nullptr && variable->cell_local == nullptr)
                        {
                            type_t * type = variable->get_type();
                            // A struct is made zeroed where it is declared, a generic param may be one.
                            if (type != nullptr && !is_ptr_type(type) && !is_custom_struct(type) && !is_generic_param(type))
                            {
                                __tracked.insert(variable);
                                __s.assigned.erase(variable);
                            }
                        }
                        else if (__s.reachable)
                        {
                            __s.assigned.insert(variable);
                        }
                    }
                }
                else if (auto * st = dynamic_cast<if_statement_t *>(statement))
                {
                    __flow_state_t t, f;
                    __eval_condition(st->condition, &t, &f, false);

                    __s = t;
                    __exec(st->if_body);
                    __flow_state_t s1 = __s;

                    __s = f;
                    __exec(st->else_body);

                    __s = __join(s1, __s);
                }
                else if (auto * st = dynamic_cast<while_statement_t *>(statement))
                {
                    __exec_loop(st->condition, st->body, nullptr, false);
                }
                else if (auto * st = dynamic_cast<do_while_statement_t *>(statement))
                {
                    __exec_loop(st->condition, st->body, nullptr, true);
                }
                else if (auto * st = dynamic_cast<loop_until_statement_t *>(statement))
                {
                    __exec_loop(st->condition, st->body, nullptr, true, true);
                }
                else if (auto * st = dynamic_cast<for_statement_t *>(statement))
                {
                    if (st->defination_initialize != nullptr)
                        __exec(st->defination_initialize);

                    if (st->initialize != nullptr)
                        __eval(st->initialize);

                    __exec_loop(st->condition, st->body, st->increase, false);
                }
                else if (auto * st = dynamic_cast<for_each_statement_t *>(statement))
                {
                    if (st->lowered != nullptr)
                        __exec(st->lowered);
                    else
                    {
                        __eval(st->iterator);

                        // The body may not run at all.
                        __flow_state_t before = __s;
                        __exec_loop(nullptr, st->body, nullptr, false);
                        __s = __join(__s, before);
                    }
                }
                else if (auto * st = dynamic_cast<using_statement_t *>(statement))
                {
                    if (st->lowered != nullptr)
                        __exec(st->lowered);
                    else
                    {
                        __eval(st->initializer);
                        __exec(st->body);
                    }
                }
                else if (auto * st = dynamic_cast<return_statement_t *>(statement))
                {
                    if (st->suspend)
                        __abort = true;

                    if (st->expression != nullptr)
                        __eval(st->expression);

                    if (__s.reachable)
                        __check_outs((object_t *)statement);

                    __s = __unreachable_state();
                }
                else if (auto * st = dynamic_cast<throw_statement_t *>(statement))
                {
                    __eval(st->expression);
                    __s = __unreachable_state();
                }
                else if (dynamic_cast<break_statement_t *>(statement))
                {
                    if (__targets.empty())
                        __report((object_t *)statement, __c_t::flow_break_outside, string_t());
                    else if (__s.reachable)
                        *__loop_states.back().breaks = __join(*__loop_states.back().breaks, __s);

                    __s = __unreachable_state();
                }
                else if (dynamic_cast<continue_statement_t *>(statement))
                {
                    int loop = -1;
                    for (int k = (int)__targets.size() - 1; k >= 0; k--)
                    {
                        if (__targets[k] == 1)
                        {
                            loop = k;
                            break;
                        }
                    }

                    if (loop < 0)
                        __report((object_t *)statement, __c_t::flow_continue_outside, string_t());
                    else if (__s.reachable)
                        *__loop_states[loop].continues = __join(*__loop_states[loop].continues, __s);

                    __s = __unreachable_state();
                }
                else if (dynamic_cast<goto_statement_t *>(statement))
                {
                    __has_goto = true;
                    __s = __unreachable_state();
                }
                else if (dynamic_cast<yield_statement_t *>(statement) || dynamic_cast<iterator_dispatch_statement_t *>(statement))
                {
                    __abort = true;
                }
                else if (auto * st = dynamic_cast<try_statement_t *>(statement))
                {
                    __flow_state_t entry = __s;

                    __exec(st->try_statement);
                    __flow_state_t after = __s;

                    for (catch_t * c : st->catches)
                    {
                        __s = entry;
                        if (c->filter != nullptr)
                            __eval(c->filter);

                        __exec(c->body);
                        after = __join(after, __s);
                    }

                    if (st->finally_statement != nullptr)
                    {
                        __s = entry;
                        __exec(st->finally_statement);

                        // What the finally assigns is assigned after the statement.
                        if (after.reachable)
                        {
                            if (!__s.reachable)
                                after = __unreachable_state();
                            else
                                after.assigned.insert(__s.assigned.begin(), __s.assigned.end());
                        }
                    }

                    __s = after;
                }
                else if (auto * st = dynamic_cast<switch_statement_t *>(statement))
                {
                    if (st->lowered != nullptr)
                    {
                        __exec(st->lowered);
                        return;
                    }

                    __eval(st->expression);

                    __flow_state_t entry = __s;
                    __flow_state_t after = __unreachable_state();
                    __flow_state_t breaks = __unreachable_state(), no_continues = __unreachable_state();
                    bool has_default = false;

                    __targets.push_back(2);
                    __loop_states.push_back({ &breaks, &no_continues });

                    for (size_t index = 0, count = st->cases.size(); index < count; index++)
                    {
                        case_t * c = st->cases[index];
                        if (c->contains_default())
                            has_default = true;

                        __s = entry;

                        bool empty = true;
                        statement_t * last = nullptr;

                        if (c->statements != nullptr)
                        {
                            for (statement_t * st2 : *c->statements)
                            {
                                if (!__is_empty_statement(st2))
                                    empty = false;

                                last = st2;
                                __exec_in_sequence(st2);
                            }
                        }

                        if (!empty && __s.reachable && !st->allow_fall_through && last != nullptr)
                            __report((object_t *)last, __c_t::flow_switch_fall_through, string_t());

                        after = __join(after, __s);
                    }

                    __loop_states.pop_back();
                    __targets.pop_back();

                    after = __join(after, breaks);

                    if (!has_default)
                        after = __join(after, entry);

                    __s = after;
                }
            }
        };
    }

}   // namespace X_ROOT_NS::modules::compile

namespace X_ROOT_NS::modules::core {

    // Checks the flow of a method (see flow_check.cpp). Returns false when an error was told.
    bool analyze_flow(method_t * method, logger_t & logger)
    {
        if (method == nullptr || method->body == nullptr)
            return true;

        return compile::__flow_checker_t(method, logger).analyze();
    }

}   // namespace X_ROOT_NS::modules::core
