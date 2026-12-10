
#ifndef __LANG_CS_AST_MAKER_H__
#define __LANG_CS_AST_MAKER_H__

#include <modules/lang_cs/ast.h>

namespace X_ROOT_NS::modules::lang_cs {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // The ast node of an embedded language that takes the place of its code: a simple expression of cs (the node of cs has the
    // value of an expression: this one has the value that the grammar of cs expects).
    class cs_single_node_t : public _single_expression_ast_node_t
    {
        typedef _single_expression_ast_node_t __super_t;

    public:
        using __super_t::__super_t;

        virtual ast_value_t value() const override
        {
            return (ast_value_t)cs_branch_type_t::_single_expression;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // The ast node of a group of members that a language makes from one declaration (the members of an extension block): the type that has it takes
    // each of its members as if they were written in the type, one by one.
    class cs_members_node_t : public asts_node_t<(element_value_t)xbranch_value_t::asts>
    {
        typedef asts_node_t<(element_value_t)xbranch_value_t::asts> __super_t;

    public:
        using __super_t::__super_t;

        virtual ast_value_t value() const override
        {
            return (ast_value_t)cs_branch_type_t::_members;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Makes the nodes of cs for the languages that are embedded in it (lq, lm): names, calls, lambdas. The nodes take the
    // position of the node that they are made for.
    class cs_node_maker_t
    {
    public:
        cs_node_maker_t(ast_context_t & context) : __context(context) { }

        // Returns a name.
        name_t to_name(const string_t & s)
        {
            return name_t(__context.compile_context.global_context.xpool.spool.to_sid(s));
        }

        // Returns the name of a token.
        name_t name_of(token_t * token)
        {
            return to_name(_str(token));
        }

        // Creates a node.
        template<typename node_t, typename ... args_t>
        node_t * new_node(args_t && ... args)
        {
            return __context.compile_context.new_obj<node_t>(
                __context, std::forward<args_t>(args) ...
            );
        }

        // Sets the position of a node.
        static void at(ast_node_t * node, ast_node_t * position)
        {
            node->code_unit = position != nullptr? position->code_unit : nullptr;
        }

        // Returns a new token of the position of a node.
        token_t * token(cs_token_value_t value, ast_node_t * position)
        {
            return __context.compile_context.new_obj<token_t>(
                (token_value_t)value, position != nullptr? position->code_unit : nullptr
            );
        }

        // An expression node that has the node.
        ast_node_t * expression(ast_node_t * node, ast_node_t * position)
        {
            auto * exp = new_node<expression_ast_node_t>();
            exp->append_expression(node);
            at(exp, position);
            exp->on_commit();

            return exp;
        }

        // The expression of a name.
        ast_node_t * name_expression(name_t name, ast_node_t * position)
        {
            auto * exp = new_node<cs_single_node_t>();
            exp->append_name(name, token(cs_token_value_t::name, position));
            at(exp, position);
            exp->on_commit();

            return exp;
        }

        // The expression of a name and its members: __t.Item1.Item2.
        ast_node_t * member_expression(name_t name, const std::vector<const char_t *> & members,
                                                                        ast_node_t * position)
        {
            auto * exp = new_node<cs_single_node_t>();
            exp->append_name(name, token(cs_token_value_t::name, position));

            for (const char_t * member : members)
            {
                exp->append_token(token(cs_token_value_t::member_point, position));
                exp->append_name(to_name(member), token(cs_token_value_t::name, position));
            }

            at(exp, position);
            exp->on_commit();

            return exp;
        }

        // A lambda: (a, b) => body.
        ast_node_t * lambda(const std::vector<name_t> & params, ast_node_t * body, ast_node_t * position)
        {
            auto * node = new_node<lambda_ast_node_t>();
            for (name_t name : params)
                node->add_param_name(name);

            node->set_child(lambda_ast_node_t::__expression__, body);
            at(node, position);
            node->on_commit();

            return expression(node, position);
        }

        // A lambda that has a block: (a, b) => { statements }. The body is a method_body node (block_of makes one).
        ast_node_t * block_lambda(const std::vector<name_t> & params, ast_node_t * body,
                                                                        ast_node_t * position)
        {
            auto * node = new_node<lambda_ast_node_t>();
            for (name_t name : params)
                node->add_param_name(name);

            node->set_child(lambda_ast_node_t::__body__, body);
            at(node, position);
            node->on_commit();

            return expression(node, position);
        }

        // The body of a lambda that has the statements.
        ast_node_t * block_of(const std::vector<ast_node_t *> & statements, ast_node_t * position)
        {
            auto * body = new_node<method_body_ast_node_t>();
            for (ast_node_t * statement : statements)
                body->append_child(method_body_ast_node_t::__statements__, statement);

            at(body, position);
            body->on_commit();

            return body;
        }

        // A lambda that converts the items to the type: (Type name) => name.
        ast_node_t * typed_lambda(ast_node_t * type_name, name_t name, ast_node_t * position)
        {
            auto * param = new_node<param_ast_node_t>();
            param->set_name(name, token(cs_token_value_t::name, position));
            param->set_child(param_ast_node_t::__type_name__, type_name);
            at(param, position);
            param->on_commit();

            auto * params = new_node<params_ast_node_t>();
            params->append_child(params_ast_node_t::__params__, param);
            at(params, position);
            params->on_commit();

            auto * node = new_node<lambda_ast_node_t>();
            node->set_child(lambda_ast_node_t::__params__, params);
            node->set_child(lambda_ast_node_t::__expression__, name_expression(name, position));
            at(node, position);
            node->on_commit();

            return expression(node, position);
        }

        // Type.method(arguments).
        ast_node_t * static_call(const char_t * type_name, const char_t * method,
                const std::vector<ast_node_t *> & arguments, ast_node_t * position)
        {
            return call(nullptr, name_expression(to_name(type_name), position), method,
                                                                        arguments, position);
        }

        // The call of a method of the receiver: receiver.method(arguments). The expression is made in the node
        // when there is one (the node that takes the place of the code).
        ast_node_t * call(cs_single_node_t * single, ast_node_t * receiver, const char_t * method,
                const std::vector<ast_node_t *> & arguments, ast_node_t * position)
        {
            auto * name_node = new_node<_function_name_expression_ast_node_t>();
            name_node->append_name(to_name(method), token(cs_token_value_t::name, position));
            at(name_node, position);
            name_node->on_commit();

            auto * arguments_node = new_node<arguments_ast_node_t>();
            for (ast_node_t * exp : arguments)
            {
                auto * argument = new_node<argument_ast_node_t>();
                argument->set_child(argument_ast_node_t::__expression__, exp);
                at(argument, position);
                argument->on_commit();

                arguments_node->append_child(arguments_ast_node_t::__arguments__, argument);
            }

            at(arguments_node, position);
            arguments_node->on_commit();

            auto * function = new_node<function_ast_node_t>();
            function->set_child(function_ast_node_t::__namex__, name_node);
            function->set_child(function_ast_node_t::__arguments__, arguments_node);
            at(function, position);
            function->on_commit();

            if (single == nullptr)
                single = new_node<cs_single_node_t>();

            single->append_expression(receiver);
            single->append_token(token(cs_token_value_t::member_point, position));
            single->append_expression(function);
            at(single, position);
            single->on_commit();

            return single;
        }

        // The member of the receiver: receiver.Name (a property).
        ast_node_t * member(cs_single_node_t * single, ast_node_t * receiver, const char_t * name,
                                                                        ast_node_t * position)
        {
            if (single == nullptr)
                single = new_node<cs_single_node_t>();

            single->append_expression(receiver);
            single->append_token(token(cs_token_value_t::member_point, position));
            single->append_name(to_name(name), token(cs_token_value_t::name, position));
            at(single, position);
            single->on_commit();

            return single;
        }

    protected:
        ast_context_t & __context;
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_AST_MAKER_H__
