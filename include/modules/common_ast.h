#ifndef __COMMON_AST_H__
#define __COMMON_AST_H__

#include <compile.h>
#include <modules/common_token.h>

// The ast nodes that the languages share: the nodes of the simple expressions, of the fields, of the initializers of the objects, and the node that a language makes in
// place of its code. They are built on the classes of the compiler (expression_ast_node_t, method_ast_node_t, fields_ast_t ...): a language that makes them
// names this header and no other language. The values of their branches are the ones of xbranch_value_t.

namespace X_ROOT_NS::modules::compile {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////
    ////////// ////////// ////////// ////////// //////////
    // impl_single_expression

    // Simple expression ast node.
    class impl_single_expression_ast_node_t : public expression_ast_node_t
    {
        typedef expression_ast_node_t __super_t;

    public:
        using __super_t::__super_t;
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_function_name_expression

    // Function name expression ast node.
    class impl_function_name_expression_ast_node_t : public expression_ast_node_t
    {
        typedef expression_ast_node_t __super_t;

    public:
        using __super_t::__super_t;

        ast_node_t * generic_args_node = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////
    // new_assign: Name = value of an object initializer.

    Ast(new_assign, xbranch_value_t::new_assign)

        // Expression.
        __expression__,

        // The other values of { a, b } (an element that has many values: Add(a, b)).
        __more__,

    EndAst(new_assign)

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    class new_assign_ast_node_t : public RawAstName(new_assign)
                                , public argument_ast_t
    {
        typedef RawAstName(new_assign) __super_t;

    public:
        using __super_t::__super_t;

        // Sets name.
        void set_name(name_t name, code_element_t * el);

        // The element has braces: { a, b }.
        bool braced = false;

        // Appends the value of an element.
        void append_value(ast_node_t * node);

        // Commit this node.
        virtual void on_commit() override;

        // Returns this eobject.
        virtual argument_t * to_eobject() override;

        // Walks this node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;

    private:
        argument_t __argument;
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_fake_method

    // Fake method ast node.
    class impl_fake_method_ast_node_t : public method_ast_node_t
    {
        typedef method_ast_node_t __super_t;

    public:
        using method_ast_node_t::method_ast_node_t;

        common_token_value_t token_value = common_token_value_t::__unknown__;
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_fields

    Ast(impl_fields, xbranch_value_t::impl_fields)

        __type_name__,

        __decorate__,

        __attributes__,

        __items__,

    EndAst(impl_fields)

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Fields ast node.
    class impl_fields_ast_node_t : public RawAstName(impl_fields)
                             , public fields_ast_t
    {
        typedef RawAstName(impl_fields) __super_t;

    public:
        using __super_t::__super_t;

        // Commits this node.
        virtual void on_commit() override;

        // Returns eobject count.
        virtual size_t eobject_count() const override;

        // Returns eobject at specified index.
        virtual field_t * eobject_at(size_t index) const override;

        // Walks this node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_fields_item

    typedef field_ast_node_t impl_fields_item_ast_node_t;

    ////////// ////////// ////////// ////////// //////////

    // The ast node of an embedded language that takes the place of its code: a simple expression of cs (the node of cs has the
    // value of an expression: this one has the value that the grammar of cs expects).
    class common_single_node_t : public impl_single_expression_ast_node_t
    {
        typedef impl_single_expression_ast_node_t __super_t;

    public:
        using __super_t::__super_t;

        virtual ast_value_t value() const override
        {
            return (ast_value_t)xbranch_value_t::impl_single_expression;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // The ast node of a group of members that a language makes from one declaration (the members of an extension block): the type that has it takes
    // each of its members as if they were written in the type, one by one.
    class common_members_node_t : public asts_node_t<(element_value_t)xbranch_value_t::asts>
    {
        typedef asts_node_t<(element_value_t)xbranch_value_t::asts> __super_t;

    public:
        using __super_t::__super_t;

        virtual ast_value_t value() const override
        {
            return (ast_value_t)xbranch_value_t::impl_members;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // What follows `is` when a language that adds patterns (patterns: x is not null, x is > 5 and < 10) wrote it. It is not
    // compiled: the operator `is` of cs asks it to make the expressions of the system for the value that is tested (lower), and
    // they take its place.
    class common_pattern_expression_t : public pattern_expression_t
    {
        typedef pattern_expression_t __super_t;

    public:
        using __super_t::__super_t;

        // It is not compiled (it is replaced when the expression is made).
        virtual void compile(expression_compile_context_t & ctx, xil_pool_t & pool,
                                            const expression_compile_environment_t & env) override
        {
            _A(false);
        }

        virtual cvalue_t execute() override { return cvalue_t::nan; }
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

#endif  // __COMMON_AST_H__
