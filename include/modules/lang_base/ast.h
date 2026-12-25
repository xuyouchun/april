
#include <modules/lang_base/analyze_tree.h>
#include <modules/common_ast.h>

namespace X_ROOT_NS::modules::lang_base {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    typedef code_element_t __el_t;

    #define __Ast(name)     Ast(name, base_branch_type_t::name)
    #define __EndAst(name)  EndAst(name)
    #define __AstName(name) RawAstName(name)

    ////////// ////////// ////////// ////////// //////////

    #define __SimpleAst(name)                                                           \
                                                                                        \
        __Ast(name)                                                                     \
            /* nothing */                                                               \
        __EndAst(name)

    #define __Using(name)   using __AstName(name)::__AstName(name)

    ////////// ////////// ////////// ////////// //////////

    __SimpleAst(impl_decorate_complex)

    // Decorate complex ast node
    class impl_decorate_complex_ast_node_t : public __AstName(impl_decorate_complex)
    {
        typedef __AstName(impl_decorate_complex) __super_t;

    public:
        __Using(impl_decorate_complex);

        access_value_t access_value = access_value_t::protected_or_internal;
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_attribute_group_assign

    // Attribute group assign.
    __Ast(impl_attribute_group_assign)

        // Expression.
        __expression__,

    __EndAst(impl_attribute_group_assign)

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Attribute group assign ast node.
    class impl_attribute_group_assign_ast_node_t : public __AstName(impl_attribute_group_assign)
                                             , public argument_ast_t
    {
        typedef __AstName(impl_attribute_group_assign) __super_t;

    public:
        using __super_t::__super_t;

        // Sets name.
        void set_name(name_t name, __el_t * el);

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
    // impl_attribute_group

    __Ast(impl_attribute_group)

        __items__,

    __EndAst(impl_attribute_group)

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Attribute group ast node.
    class impl_attribute_group_ast_node_t : public __AstName(impl_attribute_group)
                                      , public eobjects_ast_t<attribute_t *>
    {
        typedef __AstName(impl_attribute_group) __super_t;

    public:
        using __super_t::__super_t;

        // Commits this node.
        virtual void on_commit() override;

        // Returns eobject count.
        virtual size_t eobject_count() const override;

        // Returns eobject at specified index.
        virtual attribute_t * eobject_at(size_t index) const override;

        // Walks this node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Attribute group item ast node.
    class impl_attribute_group_item_ast_node_t : public attribute_ast_node_t
    {
        typedef attribute_ast_node_t __super_t;

    public:
        using __super_t::__super_t;

        // Walks this node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    ////////// ////////// ////////// ////////// //////////
    // impl_assembly_group_assign

    // Assembly attribute group assign.
    __Ast(impl_assembly_group_assign)

        // Expression.
        __expression__,

    __EndAst(impl_assembly_group_assign)

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Assembly attribute group assign ast node.
    class impl_assembly_group_assign_ast_node_t : public __AstName(impl_assembly_group_assign)
                                             , public argument_ast_t
    {
        typedef __AstName(impl_assembly_group_assign) __super_t;

    public:
        using __super_t::__super_t;

        // Sets name.
        void set_name(name_t name, __el_t * el);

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
    // impl_assembly_group

    __Ast(impl_assembly_group)

        __items__,

    __EndAst(impl_assembly_group)

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Assembly attribute group ast node.
    class impl_assembly_group_ast_node_t : public __AstName(impl_assembly_group)
    {
        typedef __AstName(impl_assembly_group) __super_t;

    public:
        using __super_t::__super_t;

        // Commits this node.
        virtual void on_commit() override;

        // Walks this node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Assembly attribute group item ast node.
    class impl_assembly_group_item_ast_node_t : public attribute_ast_node_t
    {
        typedef attribute_ast_node_t __super_t;

    public:
        using __super_t::__super_t;

        // Walks this node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Attribute type name ast node.
    class impl_attribute_type_name_ast_node_t
        : public type_name_ast_node_base_t<type_name_ast_node_t>
    {
        typedef type_name_ast_node_base_t<type_name_ast_node_t> __super_t;

    public:
        using __super_t::__super_t;

        // Walks this node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;

    private:

        // Walks confirm step.
        bool __walk_confirm(ast_walk_context_t & context);

        // Ascertains type.
        ascertain_type_error_t __ascertain_type(ast_walk_context_t & context,
                                                general_type_name_t * type_name);

        // Try resolve type with postfix 'Attribute'.
        bool __try_resolve_with_postfix(ast_walk_context_t & context,
                                                general_type_name_t * type_name);
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_defination_st_item

    __Ast(impl_defination_st_item)

        __type_name__,

        __expression__,

        // The length of an inline array: Byte buf[16].
        __length__,

    __EndAst(impl_defination_st_item)

    typedef eobject_ast_t<defination_statement_item_t *> defination_statement_item_ast_t;

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Defination statement item ast node.
    class impl_defination_st_item_ast_node_t : public __AstName(impl_defination_st_item)
                                         , public defination_statement_item_ast_t
    {
        typedef __AstName(impl_defination_st_item) __super_t;

    public:
        __Using(impl_defination_st_item);

        // Sets name.
        void set_name(name_t name, __el_t * el);

        // The value of the item is an item of the tuple that a variable holds.
        void set_tuple_source(name_t source, int index)
        {
            __item.tuple_source = source;
            __item.tuple_index  = index;
        }

        // The brackets have no length: Int32 buf[] = { 1, 2 }; the initializer tells it.
        void set_infer_length() { __item.infer_length = true; }

        void bracket_has_length() { __bracket_open = false; }

        // The brackets of the item: a `]` that follows a `[` has no length.
        void note_bracket(bool open)
        {
            if (!open && __bracket_open)
                __item.infer_length = true;

            __bracket_open = open;
        }

        // Commits this node.
        virtual void on_commit() override;

        // Returns this eobject.
        virtual defination_statement_item_t * to_eobject() override;

        // Walks this node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;

    private:
        defination_statement_item_t __item;
        bool __bracket_open = false;
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_enum_fields

    // Enum fields ast node.
    class impl_enum_fields_ast_node_t : public impl_fields_ast_node_t
    {
        typedef impl_fields_ast_node_t __super_t;

    public:
        using __super_t::__super_t;

        // Commits this node.
        virtual void on_commit() override;
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_enum_fields_item

    // Enum fields item ast node.
    class impl_enum_fields_item_ast_node_t : public impl_fields_item_ast_node_t
    {
        typedef impl_fields_item_ast_node_t __super_t;

    public:
        using __super_t::__super_t;
    };

    ////////// ////////// ////////// ////////// //////////
    // __default_array_lengths_ast_node_t

    // Default array lengths ast node.
    class __default_array_lengths_ast_node_t : public array_lengths_ast_node_t
    {
        typedef array_lengths_ast_node_t __super_t;

    public:

        // Constructor.
        template<typename ... args_t>
        __default_array_lengths_ast_node_t(args_t && ... args)
            : __super_t(std::forward<args_t>(args) ...)
        {
            this->append_child(__lengths__, nullptr);
        }
    };

    ////////// ////////// ////////// ////////// //////////
    // impl_operator

    __SimpleAst(impl_operator)

    // Operator ast node
    class impl_operator_ast_node_t : public __AstName(impl_operator)
    {
        typedef __AstName(impl_operator) __super_t;

    public:
        __Using(impl_operator);

        const operator_property_t * op_property = nullptr;
        const char_t * special_name = nullptr;      // operator true, operator false: the name of the method.
    };


    ////////// ////////// ////////// ////////// //////////

    #undef __Using
    #undef __Ast
    #undef __EndAst
    #undef __SimpleAst

}   // namespace X_ROOT_NS::modules::lang_base


