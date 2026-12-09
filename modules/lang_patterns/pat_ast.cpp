#include "pat_tree.h"
#include <modules/lang_cs/ast_maker.h>
#include <modules/lang_cs/pattern.h>
#include <atomic>
#include <deque>
#include <functional>

namespace X_ROOT_NS::modules::lang_patterns {

    using namespace core;
    using namespace compile;

    typedef compile::compile_error_code_t   __e_t;
    typedef lang_cs::cs_token_value_t       __cs_token_t;
    typedef lang_cs::cs_branch_type_t       __cs_branch_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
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
            };

            kind_t          kind;
            operator_t      op = operator_t::__unknown__;       // The operator of a relation.
            expression_t *  exp = nullptr;                      // The constant, the type, the declaration.
            __pat_t *       left = nullptr;
            __pat_t *       right = nullptr;
        };

        //-------- ---------- ---------- ---------- ----------

        // The counter of the names of the hidden variables (one for each pattern that has to keep the value that it tests).
        static std::atomic<int> __hidden_counter { 0 };

        // The pattern that follows `is`. The operator `is` of cs asks it for the expressions that test it (lower).
        class __pattern_expression_t : public lang_cs::cs_pattern_expression_t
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
            virtual expression_t * lower(lang_expression_build_context_t & ctx, expression_t * object, token_t * is_token) override
            {
                _A(root != nullptr);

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

                    default:
                        return subject;
                }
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

                    default:
                        throw _E(__e_t::format_error, _T("unexpected pattern"));
                }
            }
        };

        //-------- ---------- ---------- ---------- ----------

        // The ast node of a pattern: an expression that has the expression of the pattern (the nodes of the types and of the constants
        // that it has are its children: they are walked).
        class __pattern_node_t : public lang_cs::cs_single_node_t
        {
            typedef lang_cs::cs_single_node_t __super_t;

        public:
            using __super_t::__super_t;

            __pattern_expression_t * expression = nullptr;

            virtual void on_commit() override { }

            virtual expression_t * to_eobject() override
            {
                if (expression != nullptr && expression->code_unit == nullptr)
                    expression->code_unit = this->code_unit;

                return expression;
            }

            virtual const string_t to_string() const override { return _T("[pattern ast]"); }
        };

        //-------- ---------- ---------- ---------- ----------

        // Builder of a pattern: the tokens and the nodes that it has are read to the tree of the pattern (not binds before and, and before or).
        class __pattern_builder_t : public tast_builder_t<__pattern_node_t>
        {
            typedef tast_builder_t<__pattern_node_t> __super_t;

        public:
            using __super_t::__super_t;

            // Applies token.
            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                __items.push_back(__item_t { token, nullptr });
            }

            // Applies ast node.
            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                __items.push_back(__item_t { nullptr, node });
            }

            // Build completed.
            virtual void completed(__completed_args_t & args) override
            {
                lang_cs::cs_node_maker_t maker(__context);
                int number = ++__hidden_counter;

                auto * expression = __new_obj<__pattern_expression_t>(maker.to_name(_F(_T("__pat_%1%"), number)));
                __node->expression = expression;
                __exp = expression;

                expression->root = __parse_or();
                if (__pos != __items.size())
                    __fail(_T("the pattern is not well formed"));
            }

        private:
            struct __item_t
            {
                token_t *    token;
                ast_node_t * node;
            };

            std::vector<__item_t>       __items;
            size_t                      __pos = 0;
            __pattern_expression_t *    __exp = nullptr;

            // Fails.
            void __fail(const string_t & message)
            {
                throw _E(__e_t::format_error, message);
            }

            // Whether the item at the position is the token.
            bool __is(__cs_token_t value) const
            {
                return __pos < __items.size() && __items[__pos].token != nullptr
                    && __items[__pos].token->value == (token_value_t)value;
            }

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

            // Whether the item at the position is a node of the branch of cs.
            bool __is_node(__cs_branch_t branch) const
            {
                return __pos < __items.size() && __items[__pos].node != nullptr
                    && __items[__pos].node->value() == (ast_value_t)branch;
            }

            // p or q
            __pat_t * __parse_or()
            {
                __pat_t * left = __parse_and();
                while (__is(__cs_token_t::k_or))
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
                while (__is(__cs_token_t::k_and))
                {
                    __pos++;
                    left = __exp->make(__pat_t::and_, nullptr, left, __parse_not());
                }

                return left;
            }

            // not p
            __pat_t * __parse_not()
            {
                if (__is(__cs_token_t::k_not))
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

                if (__is_node(__cs_branch_t::type_name_exp) || __is_node(__cs_branch_t::declaration_exp))
                {
                    bool declaration = __is_node(__cs_branch_t::declaration_exp);
                    ast_node_t * node = __items[__pos++].node;

                    __node->append_expression(node);
                    return __exp->make(declaration? __pat_t::declaration : __pat_t::type, _M(expression_ast_t *, node)->to_eobject());
                }

                return __exp->make(__pat_t::constant, __parse_value());
            }

            // 5, -5, "a", null
            expression_t * __parse_value()
            {
                token_t * sign = nullptr;
                if (__is(__cs_token_t::minus) || __is(__cs_token_t::sub))
                    sign = __items[__pos++].token;

                if (!__is_node(__cs_branch_t::cvalue))
                    __fail(_T("a constant is expected"));

                ast_node_t * node = __items[__pos++].node;

                // The constant is an expression of its own (a sign and a value).
                lang_cs::cs_node_maker_t maker(__context);
                auto * exp = maker.new_node<expression_ast_node_t>();

                if (sign != nullptr)
                    exp->append_token(sign);

                exp->append_cvalue(node);
                exp->on_commit();

                __node->append_expression(exp);
                return exp->to_eobject();
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_patterns_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        return __pattern_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_patterns
