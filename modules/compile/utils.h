#ifndef __COMPILE_UTILS_H__
#define __COMPILE_UTILS_H__

#include <compile.h>
#include <algorithm.h>

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        using namespace core;
        typedef expression_compile_context_t __cctx_t;
        typedef statement_compile_context_t  __sctx_t;

        typedef expression_compile_environment_t    __environment_t;
    }

    #define __CompileFailed(_format, _s ...)                                            \
        _E(__e_t::compile_failed, _F(_format, ##_s))

    #define __Failed(_format, _s ...)                                                   \
        throw __CompileFailed(_T("") _format, ##_s)

    #define __FailedWhen(_condition, _format, _s ...)                                   \
        if (_condition) __Failed(_format, ##_s)

    #define __FailedWhenNull(_exp, _format, _s ...)                                     \
        __FailedWhen( ((_exp) == nullptr), _format, ##_s)

    ////////// ////////// ////////// ////////// //////////

    class code_section_builder_t
    {
    public:
        code_section_builder_t(global_context_t & global_context, code_t * code,
            lang_id_t default_lang, std::vector<code_section_t *> & sections, pool_t & pool,
            std::vector<code_section_error_t> & errors);

        void build();

    private:

        // Reads the directives `using lang xx = Full.Name;` at the head of the code: the names of the languages that the file chooses.
        void __apply_using_lang();

        global_context_t &      __global_context;
        code_t *                __code;
        const char_t * const    __source_code;
        size_t                  __length;
        const lang_id_t         __default_lang;
        std::vector<code_section_t *> & __sections;
        pool_t &                __pool;
        std::vector<code_section_error_t> & __errors;
        std::vector<lang_id_t>  __lang_stack;
        std::vector<string_t>   __lang_names;
        std::vector<size_t>     __begins;
        std::vector<size_t>     __host_starts;
        std::vector<size_t>     __section_counts;

        template<typename callback_t> void __build(callback_t callback);
        bool __find_marker(lang_id_t lang, size_t start, size_t count, size_t & position,
                                            size_t & marker_index, size_t first_marker = 0);
    };


    ////////// ////////// ////////// ////////// //////////

    enum class __char_flag_t
    {
        analyze_tree_token_end = (1 << 0),
    };

    struct char_property_t : public al::flag_property_t<char_property_t, char, __char_flag_t>
    {
        static void init(enumerator_t & e);
    };

    typedef typename char_property_t::properties_t<127> __char_properties_t;
    extern __char_properties_t __char_properties;

    X_INLINE bool __char_has_flag(char_t c, __char_flag_t flag, bool default_)
    {
        return __char_properties.overlimit(c)? default_
                : __char_properties[(char)c].has_flag(flag);
    }

    X_INLINE bool is_analyze_tree_token_end(char_t c)
    {
        return __char_has_flag(c, __char_flag_t::analyze_tree_token_end, true);
    }

    ////////// ////////// ////////// ////////// //////////

    void set_assign_parent(expression_t * exp);

    ////////// ////////// ////////// ////////// //////////

    template<mt_table_index_t tidx>
    ref_t __ref_of(__sctx_t & ctx, const typename mt_t<tidx>::entity_t & entity)
    {
        return ctx.assembly_layout().ref_of<tidx>(entity);
    }

    template<mt_table_index_t tidx>
    ref_t __ref_of(__cctx_t & ctx, const typename mt_t<tidx>::entity_t & entity)
    {
        return __ref_of<tidx>(ctx.statement_ctx, entity);
    }

    X_INLINE ref_t __ref_of(__sctx_t & ctx, type_t * type)
    {
        return ctx.mctx.layout.ref_of(type);
    }

    X_INLINE ref_t __ref_of(__cctx_t & ctx, type_t * type)
    {
        return __ref_of(ctx.statement_ctx, type);
    }

    X_INLINE bool __is_extern(__sctx_t & ctx, member_t * member)
    {
        _A(member != nullptr);
        return member->get_assembly() != ctx.get_assembly();
    }

    X_INLINE bool __is_extern(__cctx_t & ctx, member_t * member)
    {
        return __is_extern(ctx.statement_ctx, member);
    }

    ref_t __search_method_ref(__sctx_t & ctx, method_base_t * method);

    X_INLINE ref_t __search_method_ref(__cctx_t & ctx, method_base_t * method)
    {
        return __search_method_ref(ctx.statement_ctx, method);
    }

    ref_t __search_field_ref(__sctx_t & ctx, field_t * field);

    X_INLINE ref_t __search_field_ref(__cctx_t & ctx, field_t * field)
    {
        return __search_field_ref(ctx.statement_ctx, field);
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns whether it's ref or out argument.
    X_INLINE bool __is_addr(param_type_t param_type)
    {
        return is_addr_param(param_type);
    }

    X_INLINE bool __is_addr(param_variable_t * var)
    {
        _A(var != nullptr);
        return __is_addr(var->param->ptype);
    }

    X_INLINE bool __is_addr(variable_t * var)
    {
        _A(var != nullptr);
        return var->this_type() == variable_type_t::param && __is_addr((param_variable_t *)var);
    }

    // Returns whether it's a function call expression.
    bool __is_call_expression(expression_t * exp);

    // Returns whether it's a new expression.
    bool __is_new_expression(expression_t * exp);

    X_INLINE bool __need_box(type_t * type1, type_t * type2)
    {
        _A(type1 != nullptr);
        _A(type2 != nullptr);

        if (type1 == type2)
            return false;

        return is_ref_type(type1) && is_value_type(type2);
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns whether the variable is local, field, param or array item.
    bool is_real_variable(variable_t * variable);

    // Returns whether the expression is a pointer to the memory of the method: Ptr.AddressOf of an array or of a variable,
    // NativeMemory.StackAlloc, a variable that was given one, p + n, p.As<T>() of one. Such a pointer is valid while the method
    // runs, it is not stored in a field, an element or a property, and it is not returned.
    bool is_scoped_pointer(expression_t * exp);

    // Compiles assign expression.
    // Compiles the address of an expression that is a variable, a field, an element, a ref param or the result of a method that
    // returns ref T: ref x. When it is returned (return ref x;) the variable must live after the method: it is not a local
    // variable, nor a param that is not a ref.
    void compile_ref_operand(__cctx_t & ctx, xil_pool_t & pool, expression_t * exp, bool returned = false);

    // A value of a generic param taken as a reference (return Value; where the method returns Object): the object it is.
    // Returns false (and compiles nothing) when the expression and the target type are not that.
    bool compile_generic_as_object(__cctx_t & ctx, xil_pool_t & pool, expression_t * exp, type_t * target);

    void compile_assign(__cctx_t & ctx, xil_pool_t & pool, local_variable_t * var,
                                                           expression_t * exp);

    // Whether the value of the expression (a struct) is the object that a member is taken of: `(c ? a : b).X`, `(c ? a : b).M()`, the parentheses are seen through. Such
    // a value has no destination below it (the expression that makes it holds it in a local variable, and gives its address).
    bool is_struct_member_object(expression_t * exp);

    // The address of the struct that a branch of `(c ? a : b).X` is is left in the stack: the one of a variable (a local, a field, an element), or the one of a local variable that
    // the value (a call, new) is assigned to.
    // The type is the one of the whole expression (a nullable when a branch is the null).
    void compile_struct_member_object(__cctx_t & ctx, xil_pool_t & pool, expression_t * exp, type_t * type);

    // A value, or null, as a nullable: the address of the destination is on the top of the stack, and it is consumed (a branch of `c ? x : null`).
    // Returns false (and compiles nothing) when the type is not a nullable one or the expression is one already.
    bool compile_nullable_value(__cctx_t & ctx, xil_pool_t & pool, type_t * to, expression_t * exp);

    // Pre append custom struct for return.
    void __do_custom_struct_return(expression_compile_context_t & ctx, xil_pool_t & pool,
        expression_t * expression, const __environment_t & env = __environment_t::empty);

    // Push address of variable.
    void __push_variable_address(expression_compile_context_t & ctx, xil_pool_t & pool,
        variable_t * variable, expression_t * this_ = nullptr);

    // The members that `with` sets (p with { X = 1 }) may have an init accessor: the destination expression of such an assignment is
    // marked when `with` is lowered (ast_utils.cpp), and the check of init (expression.cpp) lets it pass.
    void mark_with_init_target(const expression_t * destination);
    bool is_with_init_target(const expression_t * destination);

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

#endif // __COMPILE_UTILS_H__
