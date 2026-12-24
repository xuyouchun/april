#include <compile.h>
#include "utils.h"

namespace X_ROOT_NS::modules::compile {

    using namespace core;
    using namespace xil;

    typedef statement_compile_context_t         __sctx_t;
    typedef xilx_write_context_t                __xw_context_t;
    typedef compile_error_code_t                __e_t;
    typedef expression_compile_environment_t    __environment_t;

    ////////// ////////// ////////// ////////// //////////

    // Returns xil type of the expression.
    X_INLINE xil_type_t __xil_type(expression_t * exp)
    {
        vtype_t vtype = exp->get_vtype();
        return to_xil_type(vtype);
    }

    // Returns whether a generic type is a value like a pointer (Ptr<T>), not an object.
    static bool __is_generic_ptr(type_t * type)
    {
        return type->this_gtype() == gtype_t::generic && type->this_vtype() == vtype_t::ptr_;
    }

    ////////// ////////// ////////// ////////// //////////

    // Appends jmp xil.
    jmp_xil_t * xil::append_jmp_xil(xil_pool_t & pool, xil_jmp_model_t condition)
    {
        return pool.append<x_jmp_xil_t>(condition);
    }

    // Appends label xil.
    smp_xil_t * xil::append_label_xil(xil_pool_t & pool)
    {
        return pool.append<smp_xil_t>(xil_smp_t::label);
    }

    // Appends label xil.
    smp_xil_t * xil::append_label_xil(statement_compile_context_t & ctx,
                                    xil_pool_t & pool, jmp_xil_t * jmp_xil)
    {
        local_label_t label = ctx.next_local_label();
        smp_xil_t * label_xil = xil::append_label_xil(pool);

        jmp_manager_t & jm = ctx.jmp_manager;
        jm.append_jmp(jmp_xil, label);
        jm.set_point(label, label_xil);

        return label_xil;
    }

    // Appends ret xil.
    smp_xil_t * xil::append_ret(xil_pool_t & pool)
    {
        return pool.append<smp_xil_t>(xil_smp_t::ret);
    }

    // Appends throw xil.
    smp_xil_t * xil::append_throw(xil_pool_t & pool)
    {
        return pool.append<smp_xil_t>(xil_smp_t::throw_);
    }

    // Appends rethrow xil.
    smp_xil_t * xil::append_rethrow(xil_pool_t & pool)
    {
        return pool.append<smp_xil_t>(xil_smp_t::rethrow);
    }

    // Writes end_finally xil.
    smp_xil_t * xil::append_end_block(xil_pool_t & pool)
    {
        return pool.append<smp_xil_t>(xil_smp_t::end_finally);
    }

    // Compiles xilx.
    static void __compile_expression(__xw_context_t & ctx, xil_pool_t & pool,
         expression_t * expression, const __environment_t & env = __environment_t::empty)
    {
        expression_compile_context_t exp_ctx(ctx);
        expression->compile(exp_ctx, pool, env);
    }

    ////////// ////////// ////////// ////////// //////////

    // Writes assign xil for local variable.
    void write_assign_xil(__sctx_t & ctx, xil_pool_t & pool, variable_t * var,
                                                        xil_type_t dtype, bool pick)
    {
        _A(var != nullptr);

        switch (var->this_type())
        {
            case variable_type_t::local:
                return write_assign_xil(ctx, pool, (local_variable_t *)var, dtype, pick);

            case variable_type_t::param:
                return write_assign_xil(ctx, pool, (param_variable_t *)var, dtype, pick);

            case variable_type_t::field:
                return write_assign_xil(ctx, pool, (field_variable_t *)var, dtype, pick);

            default:
                X_UNEXPECTED_F("unexpected variable type '%1%'", var->this_type());
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // local_assign_xilx_t

    // Writes assign xil for local variable.
    void xil::write_assign_xil(__sctx_t & ctx, xil_pool_t & pool, local_variable_t * local,
                                    xil_type_t dtype, bool pick)
    {
        type_t * type = to_type(local->type_name);
        if (type == nullptr)
            __Failed("expect type of local variable '%1%'", local);

        if (is_custom_struct(type))     // custom struct not supported.
            X_UNEXPECTED_F("unexpected custom struct type '%1%'", type);

        #define __Append(name, xil_type)                                                \
            pool.append<x_##name##_local_xil_t>(                                        \
                xil_type, local->identity                                               \
            )

        #define __Write(xil_type)                                                       \
            do {                                                                        \
                if (pick)                                                               \
                    __Append(pick, xil_type);                                           \
                else                                                                    \
                    __Append(pop, xil_type);                                            \
            } while (false)
            
        switch (type->this_gtype())
        {
            case gtype_t::general: {

                if (dtype == xil_type_t::empty || dtype == xil_type_t::__unknown__)
                    dtype = to_xil_type(((general_type_t *)type)->this_vtype());

                __Write(dtype);

            }   break;

            case gtype_t::array:
                __Write(xil_type_t::object);
                break;

            case gtype_t::generic_param:
                _A(pick == false);
                pool.append<x_push_local_addr_xil_t>(local->identity);
                pool.append<x_generic_copy_xil_t>(__ref_of(ctx, type));
                break;

            case gtype_t::generic:
                __Write(__is_generic_ptr(type)? xil_type_t::arch_uint : xil_type_t::object);  // TODO: struct?
                break;

            default:
                X_UNEXPECTED();
        }

        #undef __Case
        #undef __Write
        #undef __Append
    }

    // Writes assign xil for param variable.
    void xil::write_assign_xil(__sctx_t & sctx, xil_pool_t & pool, param_variable_t * param_var,
                                        xil_type_t dtype, bool pick)
    { 
        _A(param_var != nullptr);
        _A(param_var->param != nullptr);

        type_t * type = to_type(param_var->param->type_name);
        if (type == nullptr)
            __Failed("expect type of argument '%1%'", param_var);

        if (is_custom_struct(type))     // custom struct 
            X_UNEXPECTED();

        msize_t index = param_var->param->index;
        if (call_type_of_method(sctx.method, true) != xil_call_type_t::static_)
            index++;

        #define __Append(name, xil_type)                                                \
            if (__is_addr(param_var))                                                   \
                pool.append<x_##name##_argument_addr_xil_t>(xil_type_t::xil_type, index); \
            else                                                                        \
                pool.append<x_##name##_argument_xil_t>(xil_type_t::xil_type, index);

        #define __Write(xil_type)                                                       \
            if (pick)                                                                   \
                __Append(pick, xil_type)                                                \
            else                                                                        \
                __Append(pop, xil_type)

        #define __Case(type, xil_type)                                                  \
            case vtype_t::type:                                                         \
                __Write(xil_type)                                                       \
                break;

        switch (type->this_gtype())
        {
            case gtype_t::general: 
                switch (((general_type_t *)type)->vtype)
                {
                    __Case(int8_, int8)
                    __Case(uint8_, uint8)

                    __Case(int16_, int16)
                    __Case(uint16_, uint16)

                    __Case(int32_, int32)
                    __Case(uint32_, uint32)

                    __Case(int64_, int64)
                    __Case(uint64_, uint64)

                    __Case(float_, float_)
                    __Case(double_, double_)

                    __Case(bool_, int8)
                    __Case(char_, uint16)
                    
                    __Case(string_, object)
                    __Case(mobject_, object)

                    __Case(ptr_, arch_uint)
                    __Case(arch_int_, arch_int)
                    __Case(arch_uint_, arch_uint)

                    default:
                        X_UNEXPECTED();

                }   break;

            case gtype_t::array:
                __Write(object)
                break;

            case gtype_t::generic_param:
                __Write(empty);
                break;

            case gtype_t::generic:
                if (__is_generic_ptr(type)) { __Write(arch_uint) }
                else { __Write(object) }     // TODO: struct
                break;

            default:
                X_UNEXPECTED();
        }

        #undef __Case
        #undef __Write
        #undef __Append
    }

    // Writes assign xil for field variable.
    void xil::write_assign_xil(__sctx_t & ctx, xil_pool_t & pool, field_variable_t * field_var,
                                                                xil_type_t dtype, bool pick)
    {
        _A(field_var != nullptr);
        _A(field_var->field != nullptr);

        field_t * field = field_var->field;
        type_t * type = to_type(field->type_name);

        if (type == nullptr)
            __Failed("expect type of field '%1%'", field);

        if (is_custom_struct(type))     // custom struct 
            X_UNEXPECTED_F("unexpected custom struct '%1%'", type);

        #define __Append(name, xil_type)                                                \
            pool.append<x_##name##_field_xil_t>(                                        \
                xil_type_t::xil_type, __search_field_ref(ctx, field)                    \
            )

        #define __Write(xil_type)                                                       \
            if (pick)                                                                   \
                __Append(pick, xil_type);                                               \
            else                                                                        \
                __Append(pop, xil_type);

        #define __Case(type, xil_type)                                                  \
            case vtype_t::type:                                                         \
                __Write(xil_type)                                                       \
                break;

        gtype_t gtype = type->this_gtype();
        switch (gtype)
        {
            case gtype_t::general:
                switch (((general_type_t *)type)->vtype)
                {
                    __Case(int8_, int8)
                    __Case(uint8_, uint8)

                    __Case(int16_, int16)
                    __Case(uint16_, uint16)

                    __Case(int32_, int32)
                    __Case(uint32_, uint32)

                    __Case(int64_, int64)
                    __Case(uint64_, uint64)

                    __Case(float_, float_)
                    __Case(double_, double_)

                    __Case(bool_, int8)
                    __Case(char_, uint16)

                    __Case(string_, object)
                    __Case(mobject_, object)

                    __Case(ptr_, arch_uint)
                    __Case(arch_int_, arch_int)
                    __Case(arch_uint_, arch_uint)

                    default:
                        X_UNEXPECTED();

                }   break;

            case gtype_t::array:
                __Write(object)
                break;

            case gtype_t::generic_param:
                __Write(empty);
                break;

            case gtype_t::generic:
                if (__is_generic_ptr(type)) { __Write(arch_uint) }
                else { __Write(object) }     // TODO: struct
                break;

            default:
                X_UNEXPECTED_F("unexpected gtype '%1%'", gtype);
        }

        #undef __Case
        #undef __Write
        #undef __Append
    }

    // Writes assign xils for variable.
    void __write_assign_xil(__sctx_t & ctx, xil_pool_t & pool, variable_t * var,
                                            xil_type_t dtype, bool pick = false)
    {
        _A(var != nullptr);

        switch (var->this_type())
        {
            case variable_type_t::local:
                write_assign_xil(ctx, pool, (local_variable_t *)var, dtype, pick);
                break;

            case variable_type_t::param:
                write_assign_xil(ctx, pool, (param_variable_t *)var, dtype, pick);
                break;

            case variable_type_t::field:
                write_assign_xil(ctx, pool, (field_variable_t *)var, dtype, pick);
                break;

            default:
                X_UNEXPECTED();
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // Tells the debug information (when it is asked for) where the xils that a xilx writes come from: the first of them, and the code of its expression.
    namespace {
        // Where an expression is written: the one that the compiler made (a call that has no place of its own) has the place of its parts.
        const code_unit_t * __unit_of(expression_t * expression, int depth = 0)
        {
            const code_unit_t * unit = expression->get_code_unit();
            if (unit != nullptr && unit->file != nullptr)
                return unit;

            if (depth > 4)
                return nullptr;

            if (expression->this_family() == expression_family_t::function)
            {
                expression_t * name = ((function_expression_t *)expression)->namex;
                if (name != nullptr && (unit = __unit_of(name, depth + 1)) != nullptr)
                    return unit;
            }

            for (size_t k = 0, count = expression->expression_count(); k < count; k++)
            {
                expression_t * child = expression->expression_at(k);
                if (child != nullptr && (unit = __unit_of(child, depth + 1)) != nullptr)
                    return unit;
            }

            return nullptr;
        }

        struct __debug_place_t
        {
            __debug_place_t(__xw_context_t & ctx, xil_pool_t & pool, expression_t * expression, const code_unit_t * statement_unit = nullptr)
                : __ctx(ctx), __pool(pool), __expression(expression), __count(pool.size()), __statement_unit(statement_unit)
            { }

            ~__debug_place_t()
            {
                if (__ctx.debug_points == nullptr || (__expression == nullptr && __statement_unit == nullptr) || __pool.size() <= __count)
                    return;

                const code_unit_t * unit = __statement_unit != nullptr? __statement_unit : __unit_of(__expression);
                if (unit != nullptr && unit->file != nullptr)
                    __ctx.debug_points->push_back({ __pool[__count], unit });
            }

            __xw_context_t &    __ctx;
            xil_pool_t &        __pool;
            expression_t *      __expression;
            size_t              __count;
            const code_unit_t * __statement_unit;
        };
    }

    // Local define xilx.
    void local_define_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        // Empty.
    }

    ////////// ////////// ////////// ////////// //////////

    static method_variable_t * __try_fetch_method_variable(expression_t * exp)
    {
        typedef expression_family_t ef_t;
        _A(al::in(exp->this_family(), ef_t::name, ef_t::name_unit));

        name_expression_t * name_exp = (name_expression_t *)exp;
        if (name_exp->expression_type == name_expression_type_t::variable)
        {
            variable_t * variable = name_exp->variable;
            if (variable->this_type() == variable_type_t::method)
                return (method_variable_t *)variable;
        }

        return nullptr;
    }

    static method_variable_t * __try_fetch_method_variable(expression_t * exp,
                                                           expression_t ** out_instance)
    {
        expression_family_t family = exp->this_family();

        if (family == expression_family_t::name)
        {
            al::assign(out_instance, nullptr);
            return __try_fetch_method_variable(exp);
        }

        if (family == expression_family_t::binary)
        {
            typedef expression_family_t ef_t;

            binary_expression_t * binary_exp = (binary_expression_t *)exp;
            if (binary_exp->op() == operator_t::member_point &&
                al::in(binary_exp->exp2()->this_family(), ef_t::name, ef_t::name_unit))
            {
                method_variable_t * variable = __try_fetch_method_variable(binary_exp->exp2());
                al::assign(out_instance, binary_exp->exp1());

                return variable;
            }
        }

        return nullptr;
    }

    // Local assign xilx.
    void local_assign_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        __debug_place_t place(ctx, pool, expression, statement_unit);

        // null expression.
        if (expression == nullptr)
        {
            write_assign_xil(ctx, pool, local, xil_type_t::empty);
            return;
        }

        _A(local != nullptr);

        type_t * local_type = local->get_type();
        __FailedWhenNull(local_type, "expect type of local variable '%1%'", local);

        expression_compile_context_t cctx(ctx);
        compile_assign(cctx, pool, local, expression);

        /*
        variable_t * variable;
        if (is_custom_struct(local_type) && is_variable_expression(expression, &variable)
            && is_real_variable(variable))
            pool.append<x_object_copy_xil_t>(__ref_of(ctx, local_type), xil_copy_kind_t::reverse);
        */

        if (local->write_count == 1)
        {
            if (is_constant_expression(expression))
            {
                if (is_optimize(ctx, compile_optimize_code_t::auto_determine_constant_variables))
                {
                    local->constant = true;
                    local->expression = expression;

                    return;
                }
            }

            /*
            if (local->read_count == 1)
            {
                local->inline_ = true;
                local->expression = expression;
                return;
            }
            */
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Writes ret xil.
    void return_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        __debug_place_t place(ctx, pool, expression, statement_unit);

        if (expression != nullptr)
        {
            statement_compile_context_t & sctx = (statement_compile_context_t &)ctx;
            type_t * type = sctx.method->get_type();

            if (is_scoped_pointer(expression))
            {
                __Failed("the pointer '%1%' is to the memory of the method (AddressOf, StackAlloc): it is not returned, "
                         "it lives while the method runs", expression);
            }

            // return ref x; : the address of x.
            if (is_ref)
            {
                expression_compile_context_t cctx(ctx);
                compile_ref_operand(cctx, pool, expression, true);
            }
            // For custom struct type, push the address to stack top when calling new constructor.
            else if (is_custom_struct(type))
            {
                expression_compile_context_t cctx(ctx);
                __do_custom_struct_return(cctx, pool, expression, type);
            }
            else if (is_generic_param(type))
            {
                // The value of a generic param is returned in the stack.
                __compile_expression(ctx, pool, expression, __environment_t(type, false));
            }
            else
            {
                // return Value; (a T) from a method that returns Object: the object that the value is.
                expression_compile_context_t cctx(ctx);
                if (!compile_generic_as_object(cctx, pool, expression, type))
                    __compile_expression(ctx, pool, expression, type);
            }
        }

        // The finally blocks run after the value was computed.
        if (leave)
            xil::append_jmp_xil(pool, xil_jmp_model_t::leave);

        xil::append_ret(pool);
    }

    ////////// ////////// ////////// ////////// //////////

    // Writes throw xil.
    void throw_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        xil::append_throw(pool);
    }

    ////////// ////////// ////////// ////////// //////////

    // Writes rethrow xil.
    void rethrow_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        xil::append_rethrow(pool);
    }

    ////////// ////////// ////////// ////////// //////////

    // Leave ret xilx.
    void leave_ret_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        xil::append_jmp_xil(pool, xil_jmp_model_t::leave);
    }

    ////////// ////////// ////////// ////////// //////////

    // Writes end_block xil.
    void debug_mark_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        if (ctx.debug_points == nullptr || statement_unit == nullptr)
            return;

        // An empty command (a label is not a command: it has no place of its own).
        __debug_place_t place(ctx, pool, nullptr, statement_unit);
        pool.append<smp_xil_t>(xil_smp_t::empty);
    }

    void end_block_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        xil::append_end_block(pool);
    }

    ////////// ////////// ////////// ////////// //////////
    // expression_xilx_t

    // Writes xils to pool.
    void expression_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        __debug_place_t place(ctx, pool, __expression, statement_unit);
        __compile_expression(ctx, pool, __expression);
    }

    ////////// ////////// ////////// ////////// //////////
    // pop_variable_xilx_t

    // Writes xils to pool.
    void pop_variable_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        __write_assign_xil(ctx.sc_context, pool, variable, xil_type_t::empty);
    }

    ////////// ////////// ////////// ////////// //////////
    // label_xilx_t

    // Writes xils to pool.
    void global_label_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        // Do nothing.
    }

    //-------- ---------- ---------- ---------- ----------

    // Writes local label xils to pool.
    void local_label_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        xil_t * xil = append_label_xil(pool);
        ((__sctx_t &)ctx).jmp_manager.set_point(flag, xil);
    }

    ////////// ////////// ////////// ////////// //////////
    // jmp_xilx_t

    void point_jmp_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        statement_point_t * point = __region.get_point(point_type);

        // A break or a continue that is not in a loop is an error that the check of the flow tells (flow_check.cpp).
        if (point == nullptr)
            return;

        x_jmp_xil_t * xil = pool.append<x_jmp_xil_t>(jmp_model);
        ((__sctx_t &)ctx).jmp_manager.append_jmp(xil, point->to_position());
    }

    //-------- ---------- ---------- ---------- ----------

    // Writes xils to pool.
    void local_label_jmp_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        x_jmp_xil_t * xil = pool.append<x_jmp_xil_t>(jmp_model);
        ((__sctx_t &)ctx).jmp_manager.append_jmp(xil, label);
    }

    //-------- ---------- ---------- ---------- ----------

    // Writes xils to pool.
    void global_label_jmp_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        // Do nothing.
    }

    //-------- ---------- ---------- ---------- ----------

    // Writes xils to pool.
    void switch_jmp_xilx_t::write(__xw_context_t & ctx, xil_pool_t & pool)
    {
        x_switch_xil_t * xil = pool.append<x_switch_xil_t>(table->index);
        table->jmp_xil = xil;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

