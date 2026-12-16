#include "pat_tree.h"
#include <modules/common_ast_maker.h>
#include <modules/common_ast.h>
#include <atomic>
#include <deque>
#include <functional>

namespace X_ROOT_NS::modules::lang_patterns {

    using namespace core;
    using namespace compile;

    typedef compile::compile_error_code_t   __e_t;
    typedef common_token_value_t       __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        struct __pat_t;

        // A member of a property pattern: `A.B: p`, the path of the members, and the pattern of the value.
        struct __member_t
        {
            std::vector<name_t> path;
            __pat_t *           pattern = nullptr;
        };

        // A node of the tree of a pattern.
        struct __pat_t
        {
            enum kind_t
            {
                constant,           // x is 5, x is null:               x == 5
                relation,           // x is > 5:                        x > 5
                type,               // x is T:                          x is T
                declaration,        // x is T name:                     x is T name
                not_,               // x is not P:                      !(test of P)
                and_,               // x is P and Q
                or_,                // x is P or Q
                discard,            // x is _:                          true
                props,              // x is T { A: p } name:            x is T and (x as T).A is p, with the variable `name`
                positional,         // x is T(p, q) name:               x is T and the items of its deconstruction (Item1..., Deconstruct) match p, q
                list,               // x is [p, .., q]:                 x has the count of items, and each item (from the start, and from the end) matches
            };

            kind_t          kind;
            operator_t      op = operator_t::__unknown__;       // The operator of a relation.
            expression_t *  exp = nullptr;                      // The constant, the type, the declaration, the `true` of a discard, the type of a property pattern.
            expression_t *  object_type = nullptr;              // props that has no type: the type Object (the value is not null).
            __pat_t *       left = nullptr;
            __pat_t *       right = nullptr;
            std::vector<__member_t> members;                    // props.
            name_t          variable = name_t::null;            // props: the name after the braces.
            std::vector<__pat_t *> items;                       // positional: the pattern of each item.
            std::vector<name_t> names;                          // positional: the hidden variable of each item.
            std::vector<name_t> item_names;                     // positional: Item1, Item2...
            name_t          deconstruct = name_t::null;         // positional: Deconstruct.
            size_t          prefix = 0;                         // list: the count of the patterns before the slice (all of them when there is none).
            bool            slice = false;                      // list: it has `..`.
            __pat_t *       slice_pattern = nullptr;            // list: the pattern after `..`: [1, .. var rest].
            name_t          system_name = name_t::null;         // list: System, RangeHelper, Slice, Of: the call that makes the slice.
            name_t          helper_name = name_t::null;
            name_t          slice_name = name_t::null;
            name_t          of_name = name_t::null;
            name_t          length_name = name_t::null;         // list: Length.
            name_t          count_name = name_t::null;          // list: Count.
        };

        //-------- ---------- ---------- ---------- ----------

        // The counter of the names of the hidden variables (one for each pattern that has to keep the value that it tests).
        static std::atomic<int> __hidden_counter { 0 };

        // The context that stays (it is made in the memory of the compiler).
        static lang_expression_build_context_t * __keep_of(lang_expression_build_context_t & ctx);

        // The context that the tests of a pattern are made with: it stays while the compiler is (the late expressions of a pattern use the memory
        // of it when the type of the value is known).
        class __keep_context_t : public lang_expression_build_context_t
        {
        public:
            __keep_context_t(memory_t * memory) : lang_expression_build_context_t(memory) { }

            virtual expression_t * create_default_expression(const lang_expression_build_args_t & args) override
            {
                throw _E(__e_t::format_error, _T("unexpected expression of a pattern"));
            }
        };

        static lang_expression_build_context_t * __keep_of(lang_expression_build_context_t & ctx)
        {
            void * buffer = ctx.memory->alloc(sizeof(__keep_context_t));
            return new (buffer) __keep_context_t(ctx.memory);
        }

        // The deconstruction of the value of a positional pattern: it declares a variable for each item. A tuple has the items `Item1`...
        // (`value.Item1 is var d0 && ...`), a type that has the method Deconstruct is called (`(value.Deconstruct(out var d0, ...), true)`), and
        // which one it is told by the type of the value, that is not known before the analysis.
        class __deconstruct_late_t : public late_expression_t
        {
        public:
            typedef std::function<expression_t * ()> __value_t;

            __deconstruct_late_t(const __pat_t * pattern, __value_t value, code_unit_t * unit)
                : __names(pattern->names), __item_names(pattern->item_names), __deconstruct(pattern->deconstruct)
                , __value(std::move(value)), __unit(unit)
            {
                this->code_unit = unit;
                this->append(__value());
            }

            virtual const string_t to_string() const override { return _T("[deconstruction]"); }

            virtual expression_t * resolve(lang_expression_build_context_t & ctx, type_t * type) override
            {
                bool tuple_like = is_tuple(type) || (is_generic(type) && is_tuple(((generic_type_t *)type)->template_));

                if (tuple_like)
                {
                    if (is_generic(type))
                    {
                        size_t count = ((generic_type_t *)type)->args.size();
                        if (count != __names.size())
                        {
                            wanted_count = (int)__names.size();
                            wrong_count = (int)count;
                            return nullptr;
                        }
                    }

                    expression_t * result = nullptr;
                    for (size_t k = 0; k < __names.size(); k++)
                    {
                        auto * item = ctx.create_system_expression<name_expression_t>(__item_names[k]);
                        item->code_unit = __unit;

                        expression_t * access = __binary(ctx, operator_t::member_point, __value(), item);
                        expression_t * keep = __binary(ctx, operator_t::is, access, __declare(ctx, __names[k]));

                        result = result == nullptr? keep : __binary(ctx, operator_t::logic_and, result, keep);
                    }

                    return result;
                }

                bool user_type = type->this_gtype() != gtype_t::uncertain
                    && (type->this_ttype() == ttype_t::class_ || type->this_ttype() == ttype_t::struct_);

                if (!user_type)
                    return nullptr;

                // value.Deconstruct(out var d0, out var d1), true
                auto * function = ctx.create_system_expression<function_expression_t>();
                auto * method = ctx.create_system_expression<name_expression_t>(__deconstruct);
                method->code_unit = __unit;
                function->set_namex(method);

                auto * arguments = ctx.create_expression<arguments_t>();
                for (name_t name : __names)
                {
                    auto * argument = ctx.create_expression<argument_t>();
                    argument->atype = param_type_t::out;
                    argument->expression = __declare(ctx, name);
                    arguments->push_back(argument);
                }

                function->set_arguments(arguments);
                function->code_unit = __unit;

                auto * sequence = ctx.create_system_expression<expressions_t>();
                sequence->append(__binary(ctx, operator_t::member_point, __value(), function));

                auto * yes = ctx.create_system_expression<cvalue_expression_t>(ctx.create_expression<cvalue_t>(true));
                yes->code_unit = __unit;
                sequence->append(yes);
                sequence->code_unit = __unit;

                // A value that is a reference can be null: it does not match.
                if (type->this_ttype() == ttype_t::class_)
                {
                    auto * null_value = ctx.create_system_expression<cvalue_expression_t>(ctx.create_expression<cvalue_t>(nullptr));
                    null_value->code_unit = __unit;

                    return __binary(ctx, operator_t::logic_and,
                        __binary(ctx, operator_t::not_equal, __value(), null_value), sequence
                    );
                }

                return sequence;
            }

        private:
            std::vector<name_t> __names, __item_names;
            name_t              __deconstruct;
            __value_t           __value;
            code_unit_t *       __unit;

            expression_t * __binary(lang_expression_build_context_t & ctx, operator_t op, expression_t * left, expression_t * right)
            {
                expression_t * exp = ctx.create_system_expression<binary_expression_t>(op, left, right);
                exp->code_unit = __unit;
                return exp;
            }

            // The name that declares a variable of the type of the value: `value is var name`.
            expression_t * __declare(lang_expression_build_context_t & ctx, name_t name)
            {
                auto * declared = ctx.create_system_expression<name_expression_t>(name);
                declared->declare_type_name = ctx.create_expression<type_name_t>((type_t *)uncertain_type_t::instance());
                declared->code_unit = __unit;
                return declared;
            }
        };

        //-------- ---------- ---------- ---------- ----------

        // What a list pattern asks about the count of the items of the value: it is `Length` for an array and a type that has it, `Count` for the others, and
        // that is told by the type of the value (that is not known before the analysis). It is the count (`value.Length`), or the test of it
        // (`value != null && value.Length == 3`, `>= 2` when the pattern has a slice).
        class __count_late_t : public late_expression_t
        {
        public:
            typedef std::function<expression_t * ()> __value_t;

            // `test` tells that it is the test that the pattern makes: `count` of the items, equal (or at least when `slice`).
            __count_late_t(const __pat_t * pattern, __value_t value, code_unit_t * unit, bool test)
                : __length(pattern->length_name), __count_name(pattern->count_name), __value(std::move(value)), __unit(unit)
                , __test(test), __count(pattern->items.size()), __slice(pattern->slice)
            {
                this->code_unit = unit;
                this->append(__value());
            }

            virtual const string_t to_string() const override { return _T("[count]"); }

            virtual expression_t * resolve(lang_expression_build_context_t & ctx, type_t * type) override
            {
                if (type->this_gtype() == gtype_t::uncertain)
                    return nullptr;

                name_t member = name_t::null;
                if (is_array(type))
                    member = __length;
                else
                {
                    for (name_t name : { __length, __count_name })
                    {
                        analyze_member_args_t args(member_type_t::property, name);
                        if (type->get_member(args, true) != nullptr)
                        {
                            member = name;
                            break;
                        }
                    }
                }

                if (member == name_t::null)
                    return nullptr;

                auto * count_member = ctx.create_system_expression<name_expression_t>(member);
                count_member->code_unit = __unit;
                expression_t * count = __binary(ctx, operator_t::member_point, __value(), count_member);

                if (!__test)
                    return count;

                auto * number = ctx.create_system_expression<cvalue_expression_t>(ctx.create_expression<cvalue_t>((int)__count));
                number->code_unit = __unit;
                expression_t * compare = __binary(ctx, __slice? operator_t::greater_equal : operator_t::equal, count, number);

                // A value that is not a struct can be null: it does not match.
                if (type->this_ttype() != ttype_t::struct_)
                {
                    auto * null_value = ctx.create_system_expression<cvalue_expression_t>(ctx.create_expression<cvalue_t>(nullptr));
                    null_value->code_unit = __unit;

                    return __binary(ctx, operator_t::logic_and, __binary(ctx, operator_t::not_equal, __value(), null_value), compare);
                }

                return compare;
            }

        private:
            name_t              __length, __count_name;
            __value_t           __value;
            code_unit_t *       __unit;
            bool                __test;
            size_t              __count;
            bool                __slice;

            expression_t * __binary(lang_expression_build_context_t & ctx, operator_t op, expression_t * left, expression_t * right)
            {
                expression_t * exp = ctx.create_system_expression<binary_expression_t>(op, left, right);
                exp->code_unit = __unit;
                return exp;
            }
        };

        //-------- ---------- ---------- ---------- ----------

        // The pattern that follows `is`. The operator `is` of cs asks it for the expressions that test it (lower).
        class __pattern_expression_t : public common_pattern_expression_t
        {
        public:
            __pattern_expression_t(name_t hidden) : __hidden(hidden) { }

            // Makes a node of the tree.
            __pat_t * make(__pat_t::kind_t kind, expression_t * exp = nullptr,
                                    __pat_t * left = nullptr, __pat_t * right = nullptr)
            {
                __pool.push_back(__pat_t());
                __pat_t * p = &__pool.back();

                p->kind = kind;
                p->exp = exp;
                p->left = left;
                p->right = right;

                return p;
            }

            __pat_t * root = nullptr;

            // Makes the expression of `object is <this pattern>`.
            virtual expression_t * lower(lang_expression_build_context_t & ctx_in, expression_t * object, token_t * is_token) override
            {
                _A(root != nullptr);

                // The tests keep the context (a late expression makes its expressions with it).
                lang_expression_build_context_t & ctx = *__keep_of(ctx_in);

                code_unit_t * unit = combine_all_code_units(ctx.memory, is_token, object, (expression_t *)this);

                // The patterns of one test (a constant, a type, not of them): the object is tested as it is.
                if (__is_simple(root))
                    return __test(ctx, unit, root, [object]() { return object; });

                // The others: the value is kept in a hidden variable (`object is var __pat_1`, it is always true), and the tests are about it.
                auto * declared = ctx.create_system_expression<name_expression_t>(__hidden);
                declared->declare_type_name = ctx.create_expression<type_name_t>((type_t *)uncertain_type_t::instance());
                declared->code_unit = unit;

                expression_t * keep = __binary(ctx, unit, operator_t::is, object, declared);
                expression_t * test = __test(ctx, unit, root, [this, &ctx, unit]() -> expression_t * {
                    auto * use = ctx.create_system_expression<name_expression_t>(__hidden);
                    use->code_unit = unit;
                    return use;
                });

                return __binary(ctx, unit, operator_t::logic_and, keep, test);
            }

            virtual const string_t to_string() const override { return _T("[pattern]"); }

            // The test of the pattern about a variable (the value of a switch is kept in one).
            expression_t * test_on(lang_expression_build_context_t & ctx_in, code_unit_t * unit, name_t variable)
            {
                _A(root != nullptr);

                lang_expression_build_context_t & ctx = *__keep_of(ctx_in);
                return __test(ctx, unit, root, __use_of(ctx, unit, variable));
            }

            // The value of the variable, as it is declared (`value is var name`: it is always true).
            expression_t * declare_keep(lang_expression_build_context_t & ctx, code_unit_t * unit, expression_t * value, name_t variable)
            {
                return __binary(ctx, unit, operator_t::is, value, __declare(ctx, unit, variable));
            }

            expression_t * both(lang_expression_build_context_t & ctx, code_unit_t * unit, expression_t * left, expression_t * right)
            {
                return __binary(ctx, unit, operator_t::logic_and, left, right);
            }

            // The name that the pattern has for its hidden variable.
            name_t hidden() const { return __hidden; }

        private:
            name_t              __hidden;
            std::deque<__pat_t> __pool;

            typedef std::function<expression_t * ()> __subject_t;

            // Whether the pattern is tested as it is (`x == 5`, `x != 5`, `x is T`, `!(x is T)`, `x is T name`).
            static bool __is_simple(const __pat_t * p)
            {
                switch (p->kind)
                {
                    case __pat_t::constant:
                    case __pat_t::type:
                    case __pat_t::declaration:
                        return true;

                    case __pat_t::not_:
                        return p->left->kind == __pat_t::constant || p->left->kind == __pat_t::type;

                    default:
                        return false;
                }
            }

            // The subject after a test that is true: the type that was tested (a cast), or the variable that it declared.
            __subject_t __narrowed(lang_expression_build_context_t & ctx, code_unit_t * unit, const __pat_t * p, const __subject_t & subject)
            {
                switch (p->kind)
                {
                    case __pat_t::declaration:
                        if (auto * declared = dynamic_cast<name_expression_t *>(p->exp))
                        {
                            name_t name = declared->name;
                            return [&ctx, unit, name]() -> expression_t * {
                                auto * use = ctx.create_system_expression<name_expression_t>(name);
                                use->code_unit = unit;
                                return use;
                            };
                        }

                        return subject;

                    case __pat_t::type:
                        if (auto * type_exp = dynamic_cast<type_name_expression_t *>(p->exp))
                        {
                            type_name_t * type_name = type_exp->type_name;
                            return [&ctx, unit, type_name, subject]() -> expression_t * {
                                auto * cast = ctx.create_system_expression<type_cast_expression_t>(type_name, subject());
                                cast->code_unit = unit;
                                return cast;
                            };
                        }

                        return subject;

                    case __pat_t::and_:
                        return __narrowed(ctx, unit, p->right, __narrowed(ctx, unit, p->left, subject));

                    case __pat_t::props: {
                        __subject_t typed = subject;
                        if (auto * type_exp = dynamic_cast<type_name_expression_t *>(p->exp))
                            typed = __cast_of(ctx, unit, type_exp->type_name, subject);

                        if (p->variable != name_t::null)
                            return __use_of(ctx, unit, p->variable);

                        return typed;
                    }

                    case __pat_t::positional: {
                        __subject_t typed = subject;
                        if (auto * type_exp = dynamic_cast<type_name_expression_t *>(p->exp))
                            typed = __cast_of(ctx, unit, type_exp->type_name, subject);

                        if (p->variable != name_t::null)
                            return __use_of(ctx, unit, p->variable);

                        return typed;
                    }

                    default:
                        return subject;
                }
            }

            // The subject as a type: (T)subject.
            __subject_t __cast_of(lang_expression_build_context_t & ctx, code_unit_t * unit, type_name_t * type_name, const __subject_t & subject)
            {
                return [&ctx, unit, type_name, subject]() -> expression_t * {
                    auto * cast = ctx.create_system_expression<type_cast_expression_t>(type_name, subject());
                    cast->code_unit = unit;
                    return cast;
                };
            }

            // The subject that is a variable: its name.
            __subject_t __use_of(lang_expression_build_context_t & ctx, code_unit_t * unit, name_t name)
            {
                return [&ctx, unit, name]() -> expression_t * {
                    auto * use = ctx.create_system_expression<name_expression_t>(name);
                    use->code_unit = unit;
                    return use;
                };
            }

            // The name that declares a variable of the type of the value: `value is var name`.
            expression_t * __declare(lang_expression_build_context_t & ctx, code_unit_t * unit, name_t name)
            {
                auto * declared = ctx.create_system_expression<name_expression_t>(name);
                declared->declare_type_name = ctx.create_expression<type_name_t>((type_t *)uncertain_type_t::instance());
                declared->code_unit = unit;
                return declared;
            }

            // The member of an expression: a.b.c
            expression_t * __member_of(lang_expression_build_context_t & ctx, code_unit_t * unit, expression_t * exp, const std::vector<name_t> & path)
            {
                for (name_t name : path)
                {
                    auto * member = ctx.create_system_expression<name_expression_t>(name);
                    member->code_unit = unit;
                    exp = __binary(ctx, unit, operator_t::member_point, exp, member);
                }

                return exp;
            }

            // The test of a property pattern: the type (or not null), the variable, the members.
            expression_t * __test_props(lang_expression_build_context_t & ctx, code_unit_t * unit, const __pat_t * p, const __subject_t & subject)
            {
                std::vector<expression_t *> tests;
                __subject_t typed = subject;

                if (auto * type_exp = dynamic_cast<type_name_expression_t *>(p->exp))
                {
                    tests.push_back(__binary(ctx, unit, operator_t::is, subject(), type_exp));
                    typed = __cast_of(ctx, unit, type_exp->type_name, subject);
                }
                else
                {
                    // { } : the value is not null (it is an Object).
                    tests.push_back(__binary(ctx, unit, operator_t::is, subject(), p->object_type));
                }

                __subject_t current = typed;
                if (p->variable != name_t::null)
                {
                    tests.push_back(__binary(ctx, unit, operator_t::is, typed(), __declare(ctx, unit, p->variable)));
                    current = __use_of(ctx, unit, p->variable);
                }

                for (const __member_t & member : p->members)
                {
                    const std::vector<name_t> & path = member.path;
                    __subject_t value = [this, &ctx, unit, current, &path]() -> expression_t * {
                        return __member_of(ctx, unit, current(), path);
                    };

                    tests.push_back(__test(ctx, unit, member.pattern, value));
                }

                expression_t * result = tests[0];
                for (size_t k = 1; k < tests.size(); k++)
                    result = __binary(ctx, unit, operator_t::logic_and, result, tests[k]);

                return result;
            }

            // The test of a positional pattern: the type (when it has one), the variable, the deconstruction (late: it is made for the type that the value
            // has), the pattern of each item about its variable.
            expression_t * __test_positional(lang_expression_build_context_t & ctx, code_unit_t * unit, const __pat_t * p, const __subject_t & subject)
            {
                std::vector<expression_t *> tests;
                __subject_t typed = subject;

                if (auto * type_exp = dynamic_cast<type_name_expression_t *>(p->exp))
                {
                    tests.push_back(__binary(ctx, unit, operator_t::is, subject(), type_exp));
                    typed = __cast_of(ctx, unit, type_exp->type_name, subject);
                }

                __subject_t current = typed;
                if (p->variable != name_t::null)
                {
                    tests.push_back(__binary(ctx, unit, operator_t::is, typed(), __declare(ctx, unit, p->variable)));
                    current = __use_of(ctx, unit, p->variable);
                }

                tests.push_back(ctx.create_expression<__deconstruct_late_t>(p, current, unit));

                for (size_t k = 0; k < p->items.size(); k++)
                {
                    if (p->items[k]->kind == __pat_t::discard)
                        continue;

                    tests.push_back(__test(ctx, unit, p->items[k], __use_of(ctx, unit, p->names[k])));
                }

                expression_t * result = tests[0];
                for (size_t k = 1; k < tests.size(); k++)
                    result = __binary(ctx, unit, operator_t::logic_and, result, tests[k]);

                return result;
            }

            // The item of the value at the index: value[index].
            expression_t * __item_at(lang_expression_build_context_t & ctx, code_unit_t * unit, expression_t * value, expression_t * index)
            {
                auto * arguments = ctx.create_expression<arguments_t>();
                auto * argument = ctx.create_expression<argument_t>();
                argument->expression = index;
                arguments->push_back(argument);

                auto * element = ctx.create_system_expression<index_expression_t>();
                element->set_namex(value);
                element->set_arguments(arguments);
                element->code_unit = unit;
                return element;
            }

            expression_t * __number(lang_expression_build_context_t & ctx, code_unit_t * unit, int value)
            {
                auto * number = ctx.create_system_expression<cvalue_expression_t>(ctx.create_expression<cvalue_t>(value));
                number->code_unit = unit;
                return number;
            }

            // The test of a list pattern: the count (and not null), then each item, the ones after the slice are counted from the end (value[count - 2]).
            expression_t * __test_list(lang_expression_build_context_t & ctx, code_unit_t * unit, const __pat_t * p, const __subject_t & subject)
            {
                std::vector<expression_t *> tests;
                tests.push_back(ctx.create_expression<__count_late_t>(p, subject, unit, true));

                for (size_t k = 0; k < p->items.size(); k++)
                {
                    if (p->items[k]->kind == __pat_t::discard)
                        continue;

                    size_t index = k, from_end = p->items.size() - k;
                    bool after_slice = p->slice && k >= p->prefix;

                    __subject_t item = [this, &ctx, unit, p, subject, index, from_end, after_slice]() -> expression_t * {
                        if (!after_slice)
                            return __item_at(ctx, unit, subject(), __number(ctx, unit, (int)index));

                        expression_t * count = ctx.create_expression<__count_late_t>(p, subject, unit, false);
                        return __item_at(ctx, unit, subject(),
                            __binary(ctx, unit, operator_t::sub, count, __number(ctx, unit, (int)from_end))
                        );
                    };

                    tests.push_back(__test(ctx, unit, p->items[k], item));
                }

                if (p->slice_pattern != nullptr && p->slice_pattern->kind != __pat_t::discard)
                {
                    // System.RangeHelper.Slice(value, System.RangeHelper.Of(prefix, false, suffix, true)): the items between the ones that are tested.
                    __subject_t slice = [this, &ctx, unit, p, subject]() -> expression_t * {
                        auto call = [&](name_t type_name, name_t method, std::vector<expression_t *> values) -> expression_t * {
                            auto * system = ctx.create_system_expression<name_expression_t>(p->system_name);
                            system->code_unit = unit;
                            auto * type_member = ctx.create_system_expression<name_expression_t>(type_name);
                            type_member->code_unit = unit;

                            auto * function = ctx.create_system_expression<function_expression_t>();
                            auto * method_name = ctx.create_system_expression<name_expression_t>(method);
                            method_name->code_unit = unit;
                            function->set_namex(method_name);

                            auto * arguments = ctx.create_expression<arguments_t>();
                            for (expression_t * value : values)
                            {
                                auto * argument = ctx.create_expression<argument_t>();
                                argument->expression = value;
                                arguments->push_back(argument);
                            }

                            function->set_arguments(arguments);
                            function->code_unit = unit;

                            expression_t * type_exp = __binary(ctx, unit, operator_t::member_point, system, type_member);
                            return __binary(ctx, unit, operator_t::member_point, type_exp, function);
                        };

                        auto flag = [&](bool value) -> expression_t * {
                            auto * exp = ctx.create_system_expression<cvalue_expression_t>(ctx.create_expression<cvalue_t>(value));
                            exp->code_unit = unit;
                            return exp;
                        };

                        expression_t * range = call(p->helper_name, p->of_name, {
                            __number(ctx, unit, (int)p->prefix), flag(false),
                            __number(ctx, unit, (int)(p->items.size() - p->prefix)), flag(true)
                        });

                        return call(p->helper_name, p->slice_name, { subject(), range });
                    };

                    tests.push_back(__test(ctx, unit, p->slice_pattern, slice));
                }

                expression_t * result = tests[0];
                for (size_t k = 1; k < tests.size(); k++)
                    result = __binary(ctx, unit, operator_t::logic_and, result, tests[k]);

                return result;
            }

            expression_t * __binary(lang_expression_build_context_t & ctx, code_unit_t * unit, operator_t op,
                                                                    expression_t * left, expression_t * right)
            {
                expression_t * exp = ctx.create_system_expression<binary_expression_t>(op, left, right);
                exp->code_unit = unit;
                return exp;
            }

            // Makes the test of a pattern about the subject.
            expression_t * __test(lang_expression_build_context_t & ctx, code_unit_t * unit, const __pat_t * p, const __subject_t & subject)
            {
                switch (p->kind)
                {
                    case __pat_t::constant:
                        return __binary(ctx, unit, operator_t::equal, subject(), p->exp);

                    case __pat_t::relation:
                        return __binary(ctx, unit, p->op, subject(), p->exp);

                    case __pat_t::type:
                    case __pat_t::declaration:
                        return __binary(ctx, unit, operator_t::is, subject(), p->exp);

                    case __pat_t::not_: {

                        // not 5: x != 5.
                        if (p->left->kind == __pat_t::constant)
                            return __binary(ctx, unit, operator_t::not_equal, subject(), p->left->exp);

                        expression_t * exp = ctx.create_system_expression<unitary_expression_t>(
                            operator_t::logic_not, __test(ctx, unit, p->left, subject)
                        );

                        exp->code_unit = unit;
                        return exp;
                    }

                    case __pat_t::and_:
                        // The pattern after `and` is about the value as the one before it left it: x is int and > 5, x is int n and n > 5.
                        return __binary(ctx, unit, operator_t::logic_and,
                            __test(ctx, unit, p->left, subject), __test(ctx, unit, p->right, __narrowed(ctx, unit, p->left, subject))
                        );

                    case __pat_t::or_:
                        return __binary(ctx, unit, operator_t::logic_or,
                            __test(ctx, unit, p->left, subject), __test(ctx, unit, p->right, subject)
                        );

                    case __pat_t::discard:
                        return p->exp;

                    case __pat_t::props:
                        return __test_props(ctx, unit, p, subject);

                    case __pat_t::positional:
                        return __test_positional(ctx, unit, p, subject);

                    case __pat_t::list:
                        return __test_list(ctx, unit, p, subject);

                    default:
                        throw _E(__e_t::format_error, _T("unexpected pattern"));
                }
            }
        };

        //-------- ---------- ---------- ---------- ----------

        // The ast node of a pattern: an expression that has the expression of the pattern (the nodes of the types and of the constants
        // that it has are its children: they are walked).
        class __pattern_node_t : public common_single_node_t
        {
            typedef common_single_node_t __super_t;

        public:
            using __super_t::__super_t;

            __pattern_expression_t * expression = nullptr;

            // The test of an arm of a switch, that is made of the pattern and more (the guard): it is the expression of the node.
            expression_t * lowered = nullptr;

            virtual void on_commit() override { }

            virtual expression_t * to_eobject() override
            {
                if (lowered != nullptr)
                    return lowered;

                if (expression != nullptr && expression->code_unit == nullptr)
                    expression->code_unit = this->code_unit;

                return expression;
            }

            virtual const string_t to_string() const override { return _T("[pattern ast]"); }
        };

        //-------- ---------- ---------- ---------- ----------

        // One item of a pattern: a token or a node of the grammar.
        struct __item_t
        {
            token_t *    token;
            ast_node_t * node;
        };

        //-------- ---------- ---------- ---------- ----------

        // Reads the items of a pattern to its tree (not binds before and, and before or): the pattern of `is`, and the patterns of the arms of a switch.
        class __pattern_reader_t
        {
        public:
            __pattern_reader_t(ast_context_t & context, std::vector<__item_t> & items)
                : __context(context), __items(items)
            { }

            // The position, the end.
            size_t position() const { return __pos; }
            bool at_end() const { return __pos >= __items.size(); }

            // Starts a pattern: the node that has it (the nodes of the types and of the constants are its children).
            __pattern_expression_t * begin(__pattern_node_t * target)
            {
                common_node_maker_t maker(__context);
                int number = ++__hidden_counter;

                __target = target;
                __exp = __context.compile_context.new_obj<__pattern_expression_t>(maker.to_name(_F(_T("__pat_%1%"), number)));
                target->expression = __exp;

                return __exp;
            }

            // Reads a pattern.
            __pat_t * read()
            {
                __exp->root = __parse_or();
                return __exp->root;
            }

            // Fails.
            void __fail(const string_t & message)
            {
                throw _E(__e_t::format_error, message);
            }

            // Whether the item at the position is the token.
            // Whether the token at the position is the word of the language (switch, when, and, or, not): its value is not one of cs, it is known by its
            // characters.
            bool __is_word(const char_t * word) const
            {
                if (__pos >= __items.size() || __items[__pos].token == nullptr)
                    return false;

                const token_t * token = __items[__pos].token;
                // A word that is not a name is the one of the language; its letters can be of any case (the file has `case: insensitive`: And, Or, Not of vb).
                if (token->value == (token_value_t)__cs_token_t::name || (size_t)token->code_unit.length != string_t(word).length())
                    return false;

                for (int32_t k = 0; k < token->code_unit.length; k++)
                {
                    if (std::towlower((wint_t)token->code_unit.s[k]) != std::towlower((wint_t)word[k]))
                        return false;
                }

                return true;
            }

            // Whether the token at the position has these characters.
            bool __is_text(const char_t * text) const
            {
                return __pos < __items.size() && __items[__pos].token != nullptr
                    && string_t(__items[__pos].token->code_unit.s, __items[__pos].token->code_unit.length) == text;
            }

            bool __is(__cs_token_t value) const
            {
                return __pos < __items.size() && __items[__pos].token != nullptr
                    && __items[__pos].token->value == (token_value_t)value;
            }

            // The token at the position (null when it is a node).
            token_t * __take_token()
            {
                return __items[__pos++].token;
            }

            // Whether the item at the position is a node of the branch of cs.
            template<typename branch_t> bool __is_node(branch_t branch) const
            {
                return __pos < __items.size() && __items[__pos].node != nullptr
                    && __items[__pos].node->value() == (ast_value_t)branch;
            }

            // The node at the position.
            ast_node_t * __take_node()
            {
                return __items[__pos++].node;
            }

            size_t __pos = 0;

        private:
            ast_context_t &             __context;
            std::vector<__item_t> &     __items;
            __pattern_node_t *          __target = nullptr;
            __pattern_expression_t *    __exp = nullptr;

            // The comparison that the token at the position is, or __unknown__.
            operator_t __relation() const
            {
                if (__pos >= __items.size() || __items[__pos].token == nullptr)
                    return operator_t::__unknown__;

                switch ((__cs_token_t)__items[__pos].token->value)
                {
                    case __cs_token_t::greater:
                    case __cs_token_t::right_angle:
                        return operator_t::greater;

                    case __cs_token_t::greater_equal:
                        return operator_t::greater_equal;

                    case __cs_token_t::less:
                    case __cs_token_t::left_angle:
                        return operator_t::less;

                    case __cs_token_t::less_equal:
                        return operator_t::less_equal;

                    default:
                        return operator_t::__unknown__;
                }
            }

            // p or q
            __pat_t * __parse_or()
            {
                __pat_t * left = __parse_and();
                while (__is_word(_T("or")))
                {
                    __pos++;
                    left = __exp->make(__pat_t::or_, nullptr, left, __parse_and());
                }

                return left;
            }

            // p and q
            __pat_t * __parse_and()
            {
                __pat_t * left = __parse_not();
                while (__is_word(_T("and")))
                {
                    __pos++;
                    left = __exp->make(__pat_t::and_, nullptr, left, __parse_not());
                }

                return left;
            }

            // not p
            __pat_t * __parse_not()
            {
                if (__is_word(_T("not")))
                {
                    __pos++;
                    return __exp->make(__pat_t::not_, nullptr, __parse_not());
                }

                return __parse_primary();
            }

            // (p), > 5, 5, null, T, T name
            __pat_t * __parse_primary()
            {
                if (__pos >= __items.size())
                    __fail(_T("a pattern is expected"));

                if (__is(__cs_token_t::left_bracket))
                {
                    __pos++;
                    __pat_t * inner = __parse_or();

                    // (p, q): a positional pattern without a type.
                    if (__is(__cs_token_t::comma))
                        return __parse_positional(nullptr, inner);

                    if (!__is(__cs_token_t::right_bracket))
                        __fail(_T("')' is expected"));

                    __pos++;
                    return inner;
                }

                if (operator_t op = __relation(); op != operator_t::__unknown__)
                {
                    __pos++;
                    __pat_t * p = __exp->make(__pat_t::relation, __parse_value());
                    p->op = op;
                    return p;
                }

                if (__is(__cs_token_t::left_brace))
                    return __parse_props(nullptr);

                if (__is(__cs_token_t::left_square))
                    return __parse_list();

                if (__is_node(xbranch_value_t::type_name_exp) || __is_node(xbranch_value_t::declaration_exp))
                {
                    bool declaration = __is_node(xbranch_value_t::declaration_exp);
                    ast_node_t * node = __items[__pos++].node;

                    expression_t * exp = _M(expression_ast_t *, node)->to_eobject();

                    // _ : the pattern that has every value (the node of the type is not walked: there is no type _).
                    if (!declaration && !__is(__cs_token_t::left_brace) && _str(exp) == _T("_"))
                    {
                        __pat_t * p = __exp->make(__pat_t::discard);
                        p->exp = __true();
                        return p;
                    }

                    __target->append_expression(node);

                    // T { ... }
                    if (!declaration && __is(__cs_token_t::left_brace))
                        return __parse_props(exp);

                    // T(p, q) name
                    if (!declaration && __is(__cs_token_t::left_bracket))
                    {
                        __pos++;
                        return __parse_positional(exp, __parse_or());
                    }

                    return __exp->make(declaration? __pat_t::declaration : __pat_t::type, exp);
                }

                return __exp->make(__pat_t::constant, __parse_value());
            }

            // [p, .., q] : the patterns of the items, and the slice (it is at most one, and it has no pattern).
            __pat_t * __parse_list()
            {
                __pat_t * p = __exp->make(__pat_t::list);
                __pos++;        // [

                while (!__is(__cs_token_t::right_square))
                {
                    if (__is(__cs_token_t::dot_dot))
                    {
                        if (p->slice)
                            __fail(_T("a list pattern has one `..`"));

                        __pos++;
                        p->slice = true;
                        p->prefix = p->items.size();

                        if (!__is(__cs_token_t::comma) && !__is(__cs_token_t::right_square))
                            p->slice_pattern = __parse_or();
                    }
                    else
                        p->items.push_back(__parse_or());

                    if (__is(__cs_token_t::comma))
                        __pos++;
                    else if (!__is(__cs_token_t::right_square))
                        __fail(_T("',' or ']' is expected"));
                }

                __pos++;        // ]

                if (!p->slice)
                    p->prefix = p->items.size();

                common_node_maker_t maker(__context);
                p->length_name = maker.to_name(_T("Length"));
                p->count_name = maker.to_name(_T("Count"));
                p->system_name = maker.to_name(_T("System"));
                p->helper_name = maker.to_name(_T("RangeHelper"));
                p->slice_name = maker.to_name(_T("Slice"));
                p->of_name = maker.to_name(_T("Of"));
                return p;
            }

            // (p, q) name : the patterns of the items (after the first one, that is read); the closing bracket. `type` is the type before it. A name
            // after the bracket is a variable that has the value (only when there is a type: a group that has a name is not a pattern).
            __pat_t * __parse_positional(expression_t * type, __pat_t * first)
            {
                __pat_t * p = __exp->make(__pat_t::positional, type);
                p->items.push_back(first);

                while (__is(__cs_token_t::comma))
                {
                    __pos++;
                    p->items.push_back(__parse_or());
                }

                if (!__is(__cs_token_t::right_bracket))
                    __fail(_T("')' is expected"));

                __pos++;

                if (type != nullptr && __is(__cs_token_t::name))
                    p->variable = __name_of(__items[__pos++].token);

                common_node_maker_t maker(__context);
                int number = ++__hidden_counter;

                for (size_t k = 0; k < p->items.size(); k++)
                {
                    p->names.push_back(maker.to_name(_F(_T("__pat_p%1%_%2%"), number, k)));
                    p->item_names.push_back(maker.to_name(_F(_T("Item%1%"), k + 1)));
                }

                p->deconstruct = maker.to_name(_T("Deconstruct"));
                return p;
            }

            // { A: p, B.C: q } name : the members, the pattern of each one, and the name of a variable that has the value. `type` is the type before the braces.
            __pat_t * __parse_props(expression_t * type)
            {
                __pat_t * p = __exp->make(__pat_t::props, type);

                if (type == nullptr)
                    p->object_type = __object_type();

                __pos++;        // {

                while (!__is(__cs_token_t::right_brace))
                {
                    __member_t member;

                    while (true)
                    {
                        if (!__is(__cs_token_t::name))
                            __fail(_T("the name of a member is expected"));

                        member.path.push_back(__name_of(__items[__pos++].token));

                        if (!__is(__cs_token_t::member_point))
                            break;

                        __pos++;
                    }

                    if (!__is(__cs_token_t::base_mark))
                        __fail(_T("':' is expected"));

                    __pos++;
                    member.pattern = __parse_or();
                    p->members.push_back(std::move(member));

                    if (__is(__cs_token_t::comma))
                        __pos++;
                    else if (!__is(__cs_token_t::right_brace))
                        __fail(_T("',' or '}' is expected"));
                }

                __pos++;        // }

                if (__is(__cs_token_t::name))
                    p->variable = __name_of(__items[__pos++].token);

                return p;
            }

            // The name of a token.
            name_t __name_of(token_t * token)
            {
                common_node_maker_t maker(__context);
                return maker.name_of(token);
            }

            // The constant true (the test of `_`).
            expression_t * __true()
            {
                common_node_maker_t maker(__context);

                auto * cvalue = maker.new_node<cvalue_ast_node_t>();
                cvalue->set_value(cvalue_t(true));
                cvalue->on_commit();

                auto * exp = maker.new_node<expression_ast_node_t>();
                exp->append_cvalue(cvalue);
                exp->on_commit();

                __target->append_expression(exp);
                return exp->to_eobject();
            }

            // The type System.Object (what tells that a value is not null: `{ }`).
            expression_t * __object_type()
            {
                common_node_maker_t maker(__context);

                auto * general = maker.new_node<general_type_name_ast_node_t>();
                for (const char_t * text : { _T("System"), _T("Object") })
                {
                    auto * unit = maker.new_node<name_unit_ast_node_t>();
                    unit->name = maker.to_name(text);
                    unit->on_commit();
                    general->append_child(general_type_name_ast_node_t::__units__, unit);
                }

                general->set_global_type(global_type_t::global);
                general->on_commit();

                auto * type_name = maker.new_node<type_name_ast_node_t>();
                type_name->set_child(type_name_ast_node_t::__underlying__, general);
                type_name->on_commit();

                auto * exp = maker.new_node<type_name_exp_ast_node_t>();
                exp->set_child(type_name_exp_ast_node_t::__type_name__, type_name);
                exp->on_commit();

                __target->append_expression(exp);
                return exp->to_eobject();
            }

            // 5, -5, "a", null
            expression_t * __parse_value()
            {
                token_t * sign = nullptr;
                if (__is(__cs_token_t::minus) || __is(__cs_token_t::sub))
                    sign = __items[__pos++].token;

                if (!__is_node(common_branch_value_t::cvalue))
                    __fail(_T("a constant is expected"));

                ast_node_t * node = __items[__pos++].node;

                // The constant is an expression of its own (a sign and a value).
                common_node_maker_t maker(__context);
                auto * exp = maker.new_node<expression_ast_node_t>();

                if (sign != nullptr)
                    exp->append_token(sign);

                exp->append_cvalue(node);
                exp->on_commit();

                __target->append_expression(exp);
                return exp->to_eobject();
            }
        };

        //-------- ---------- ---------- ---------- ----------

        // Builder of a pattern: the tokens and the nodes that it has are read to the tree of the pattern.
        class __pattern_builder_t : public tast_builder_t<__pattern_node_t>
        {
            typedef tast_builder_t<__pattern_node_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                __items.push_back(__item_t { token, nullptr });
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                __items.push_back(__item_t { nullptr, node });
            }

            // Build completed.
            virtual void completed(__completed_args_t & args) override
            {
                __pattern_reader_t reader(__context, __items);
                reader.begin(__node);
                reader.read();

                if (!reader.at_end())
                    reader.__fail(_T("the pattern is not well formed"));
            }

        private:
            std::vector<__item_t> __items;
        };

        //-------- ---------- ---------- ---------- ----------

        // The context that builds the expressions of the arms (the memory is the one of the compiler).
        class __switch_context_t : public lang_expression_build_context_t
        {
        public:
            using lang_expression_build_context_t::lang_expression_build_context_t;

            virtual expression_t * create_default_expression(const lang_expression_build_args_t & args) override
            {
                throw _E(__e_t::format_error, _T("unexpected expression of a pattern"));
            }
        };

        // Builder of a switch expression: `value switch { pattern => result, pattern when condition => result, _ => result }`. It is made as the expression
        // that the C# of a person would write: the value is kept in a hidden variable, and a chain of conditions has the tests (the first one is
        // `value is var hidden && test`): `test1 ? result1 : test2 ? result2 : throw new InvalidOperationException(...)`. The variables of a pattern are the ones
        // of its test, its guard and its result.
        class __switch_builder_t : public tast_builder_t<expression_ast_node_t>
        {
            typedef tast_builder_t<expression_ast_node_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                __items.push_back(__item_t { token, nullptr });
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                __items.push_back(__item_t { nullptr, node });
            }

            virtual void completed(__completed_args_t & args) override
            {
                common_node_maker_t maker(__context);
                __switch_context_t ctx(__context.get_memory());
                __node->code_unit = args.code_unit;

                __pattern_reader_t reader(__context, __items);

                // The value: the items before `switch`.
                auto * subject = maker.new_node<expression_ast_node_t>();
                token_t * switch_token = nullptr;

                while (!reader.at_end())
                {
                    if (reader.__is_word(_T("switch")))
                    {
                        switch_token = reader.__take_token();
                        break;
                    }

                    if (token_t * token = __items[reader.__pos].token; token != nullptr)
                    {
                        reader.__take_token();
                        if (token->value == (token_value_t)__cs_token_t::name)
                            subject->append_name(maker.name_of(token), token);
                        else
                            subject->append_token(token);
                    }
                    else
                    {
                        ast_node_t * node = reader.__take_node();
                        switch (node->value())
                        {
                            case (ast_value_t)common_branch_value_t::cvalue:
                                subject->append_cvalue(node);
                                break;

                            case (ast_value_t)xbranch_value_t::name_unit:
                                subject->append_name_unit((name_unit_ast_node_t *)node);
                                break;

                            default:
                                if (is<expression_ast_t *>(node))
                                    subject->append_expression(node);

                                break;
                        }
                    }
                }

                if (switch_token == nullptr || !reader.__is(__cs_token_t::left_brace))
                    reader.__fail(_T("`switch {` is expected"));

                reader.__take_token();
                subject->on_commit();

                int number = ++__hidden_counter;
                name_t hidden = maker.to_name(_F(_T("__swx_%1%"), number));

                std::vector<__arm_t> arms;
                while (!reader.__is(__cs_token_t::right_brace))
                {
                    auto * pattern_node = maker.new_node<__pattern_node_t>();
                    __pattern_expression_t * exp = reader.begin(pattern_node);

                    __arm_t arm;
                    arm.node = pattern_node;
                    arm.pattern = exp;
                    arm.root = reader.read();

                    if (reader.__is_word(_T("when")))
                    {
                        reader.__take_token();
                        if (reader.at_end() || __items[reader.__pos].node == nullptr)
                            reader.__fail(_T("the condition of `when` is expected"));

                        arm.guard = reader.__take_node();
                    }

                    // The arrow is the symbol of the language (pat_arrow), or the one of the host.
                    if (!reader.__is(__cs_token_t::arrow) && !reader.__is_text(_T("=>")))
                        reader.__fail(_T("`=>` is expected"));

                    arm.arrow = reader.__take_token();

                    if (reader.at_end() || __items[reader.__pos].node == nullptr)
                        reader.__fail(_T("the result of the arm is expected"));

                    arm.result = reader.__take_node();
                    arms.push_back(arm);

                    if (reader.__is(__cs_token_t::comma))
                        reader.__take_token();
                    else if (!reader.__is(__cs_token_t::right_brace))
                        reader.__fail(_T("',' or '}' is expected"));
                }

                if (arms.empty())
                    reader.__fail(_T("a switch expression has arms"));

                // The last arm that has every value (`_ => x`) is the end of the chain: there is no test, and the match cannot fail.
                bool open_end = arms.size() > 1 && arms.back().guard == nullptr && arms.back().root->kind == __pat_t::discard;
                size_t tests = open_end? arms.size() - 1 : arms.size();

                for (size_t k = 0; k < arms.size(); k++)
                {
                    __arm_t & arm = arms[k];
                    code_unit_t * unit = &arm.arrow->code_unit;

                    if (k < tests)
                    {
                        expression_t * test = arm.pattern->test_on(ctx, unit, hidden);

                        if (arm.guard != nullptr)
                        {
                            arm.node->append_expression(arm.guard);
                            test = arm.pattern->both(ctx, unit, test, _M(expression_ast_t *, arm.guard)->to_eobject());
                        }

                        // The first test keeps the value.
                        if (k == 0)
                        {
                            arm.node->append_expression(subject);
                            test = arm.pattern->both(ctx, unit,
                                arm.pattern->declare_keep(ctx, unit, subject->to_eobject(), hidden), test
                            );
                        }

                        arm.node->lowered = test;
                        arm.node->code_unit = unit;
                    }

                    if (k < tests)
                    {
                        __node->append_expression(arm.node);
                        __node->append_token(maker.token(__cs_token_t::question_mark, arm.node));
                    }

                    __node->append_expression(arm.result);

                    if (k + 1 < arms.size())
                        __node->append_token(maker.token(__cs_token_t::question_colon, arm.node));
                }

                if (!open_end)
                {
                    __node->append_token(maker.token(__cs_token_t::question_colon, arms.back().node));
                    __node->append_expression(__no_match(maker, arms.back().node));
                }

                reader.__take_token();      // }
                if (!reader.at_end())
                    reader.__fail(_T("the switch expression is not well formed"));

                __node->on_commit();
            }

        private:
            struct __arm_t
            {
                __pattern_node_t *          node = nullptr;
                __pattern_expression_t *    pattern = nullptr;
                __pat_t *                   root = nullptr;
                ast_node_t *                guard = nullptr;
                token_t *                   arrow = nullptr;
                ast_node_t *                result = nullptr;
            };

            std::vector<__item_t> __items;

            // throw new System.InvalidOperationException("..."): the value is none of the patterns.
            ast_node_t * __no_match(common_node_maker_t & maker, ast_node_t * position)
            {
                auto * general = maker.new_node<general_type_name_ast_node_t>();
                for (const char_t * text : { _T("System"), _T("InvalidOperationException") })
                {
                    auto * unit = maker.new_node<name_unit_ast_node_t>();
                    unit->name = maker.to_name(text);
                    unit->on_commit();
                    general->append_child(general_type_name_ast_node_t::__units__, unit);
                }

                general->set_global_type(global_type_t::global);
                general->on_commit();

                auto * type_name = maker.new_node<type_name_ast_node_t>();
                type_name->set_child(type_name_ast_node_t::__underlying__, general);
                type_name->on_commit();

                const string_t text = _T("no pattern of the switch expression has the value");
                sid_t sid = __context.compile_context.global_context.xpool.spool.to_sid(text);
                auto * cvalue = maker.new_node<cvalue_ast_node_t>();
                cvalue->set_value(cvalue_t(sid.c_str(), text.length()));
                cvalue->on_commit();

                auto * message = maker.new_node<expression_ast_node_t>();
                message->append_cvalue(cvalue);
                message->on_commit();

                auto * argument = maker.new_node<argument_ast_node_t>();
                argument->set_child(argument_ast_node_t::__expression__, message);
                argument->on_commit();

                auto * arguments = maker.new_node<arguments_ast_node_t>();
                arguments->append_child(arguments_ast_node_t::__arguments__, argument);
                arguments->on_commit();

                auto * created = maker.new_node<new_ast_node_t>();
                created->set_child(new_ast_node_t::__type_name__, type_name);
                created->set_child(new_ast_node_t::__arguments__, arguments);
                created->has_parentheses = true;
                created->on_commit();

                auto * thrown = maker.new_node<throw_exp_ast_node_t>();
                thrown->set_child(throw_exp_ast_node_t::__expression__, maker.expression(created, position));
                thrown->on_commit();

                return thrown;
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_patterns_ast(ast_context_t & context, lang_ast_build_args_t & args, patterns_branch_t branch)
    {
        if (branch == patterns_branch_t::pat_switch)
            return __switch_builder_t(context, args).build();

        return __pattern_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_patterns
