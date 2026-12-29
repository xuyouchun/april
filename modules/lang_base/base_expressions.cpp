
#include <modules/lang_base/services.h>
#include <modules/lang_base.h>
#include "base_expressions.h"
#include <modules/compile/utils.h>

namespace X_ROOT_NS::modules::lang_base {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // The numeric type that both branches of a condition expression convert to,
    // nullptr when the branches are not numbers of different types.
    static type_t * __numeric_result_type(expression_t * value1, expression_t * value2)
    {
        vtype_t vtype1 = value1->get_vtype(), vtype2 = value2->get_vtype();
        if (vtype1 == vtype2 || !is_numberic_vtype(vtype1) || !is_numberic_vtype(vtype2))
            return nullptr;

        vtype_t vtype = get_binary_vtype(operator_t::add, vtype1, vtype2);
        if (vtype == vtype_t::__unknown__ || vtype == vtype_t::__default__)
            return nullptr;

        return __XPool.get_internal_type(vtype);
    }

    // Returns whether the type is a number (an integer, a Single, a Double).
    static bool __is_number_type(type_t * type)
    {
        if (type == nullptr)
            return false;

        vtype_t vtype = type->this_vtype();
        return vtype >= vtype_t::int8_ && vtype <= vtype_t::double_;
    }

    // Returns whether the value of the branch is the null (its type is the type of the null).
    static bool __is_null_branch(expression_t * value)
    {
        type_t * type = value->get_type();
        return type != nullptr && type->this_gtype() == gtype_t::null;
    }

    // The nullable type (Int32?) that a condition expression has when one of its branches is the null and the other is a value (`c ? 5 : null`), or when one is a
    // nullable and the other its value or the null; null when it has no such type.
    static type_t * __nullable_result_type(expression_t * value1, expression_t * value2)
    {
        type_t * type1 = value1->get_type(), * type2 = value2->get_type();
        if (type1 == nullptr || type2 == nullptr)
            return nullptr;

        bool nullable1 = get_nullable_underlying(type1) != nullptr, nullable2 = get_nullable_underlying(type2) != nullptr;
        if (nullable1 && !nullable2)
            return type1;

        if (nullable2 && !nullable1)
            return type2;

        // the null and a value of a struct or of a number: the value that may be missing
        if (nullable1 || nullable2)
            return nullptr;

        bool null1 = type1->this_gtype() == gtype_t::null, null2 = type2->this_gtype() == gtype_t::null;
        if (null1 == null2)
            return nullptr;

        type_t * value = null1 ? type2 : type1;
        if (value->this_gtype() != gtype_t::general || is_enum(value) || is_generic_param(value) || is_ref_type(value)
                || !(is_system_value_type(value->this_vtype()) || is_custom_struct(value)))
            return nullptr;

        type_collection_t types = { typex_t(value) };
        xtype_collection_t xtypes(types);
        return __XPool.new_generic_type(__XPool.get_nullable_type(), xtypes, nullptr);
    }

    // Returns vtype of cs_condition_expression.
    vtype_t base_condition_expression_t::get_vtype() const
    {
        if (type_t * nullable = __nullable_result_type(value1(), value2()); nullable != nullptr)
            return nullable->this_vtype();

        if (type_t * type = __numeric_result_type(value1(), value2()); type != nullptr)
            return type->this_vtype();

        // `c == null ? null : value`: the type is the one of the branch that is not the null.
        if (__is_null_branch(value1()) && !__is_null_branch(value2()))
            return value2()->get_vtype();

        return value1()->get_vtype();
    }

    // Returns type of cs_condigion_expression.
    type_t * base_condition_expression_t::get_type() const
    {
        if (type_t * nullable = __nullable_result_type(value1(), value2()); nullable != nullptr)
            return nullable;
        if (type_t * type = __numeric_result_type(value1(), value2()); type != nullptr)
            return type;

        if (__is_null_branch(value1()) && !__is_null_branch(value2()))
            return value2()->get_type();

        return value1()->get_type();
    }

    // Compiles this expression.
    void base_condition_expression_t::compile(__cctx_t & ctx, xil_pool_t & pool,
                                                const __environment_t & env)
    {
        //_PF(_T("__compile: %1%"), this);

        statement_compile_context_t & sctx = ctx.statement_ctx;

        bool value1_effective = is_effective(ctx, value1());
        bool value2_effective = is_effective(ctx, value2());

        cvalue_t condition_value = execute_expression(this->condition());

        // Numbers of different types: both branches are converted to the type of the
        // whole expression.
        type_t * result_type = __numeric_result_type(value1(), value2());

        // The value is used as a number of another type (Double d = flag ? a : b of Int32): each branch is converted to it, as the
        // branches of numbers of different types are, there is no conversion after the join of the branches.
        bool branches_converted = false;
        if (env.type != nullptr && env.type != this->get_type() && __is_number_type(env.type) && __is_number_type(this->get_type()))
        {
            result_type = env.type;
            branches_converted = true;
        }
        // A generic param: the value of each branch is in the stack (a variable is loaded, a call returns it, default(T) is
        // read), like the value that a method returns.
        type_t * generic_type = this->get_type();
        bool generic_value = generic_type != nullptr && is_generic_param(generic_type);

        __environment_t branch_env = generic_value? __environment_t(generic_type, false)
                                   : result_type != nullptr? __environment_t(result_type) : env;

        // A nullable struct (R?): the destination is below, each branch writes its value there; the null, and a value that is not nullable, are written as a nullable.
        type_t * nullable_type = this->get_type();
        if (nullable_type != nullptr && get_nullable_underlying(nullable_type) == nullptr)
            nullable_type = nullptr;

        // The value is taken as an Object (return c ? true : null; in a method that returns Object): each branch is an object (a value is boxed,
        // the null is the null), there is no nullable.
        if (nullable_type != nullptr && env.type != nullptr && env.dtype == xil_type_t::object && !is_value_type(env.type) && !is_enum(env.type))
            nullable_type = nullptr;

        auto compile_branch = [&](expression_t * branch) {
            if (nullable_type != nullptr && get_nullable_underlying(branch->get_type()) == nullptr
                                                   && compile_nullable_value(ctx, pool, nullable_type, branch))
                return;

            branch->compile(ctx, pool, branch_env);
        };

        // A struct that a member is taken of ((c ? a : b).X): each branch is assigned to a local variable, and its address is the object of the member.
        if ((value1_effective || value2_effective) && is_struct_member_object(this))
        {
            if (condition_value == true)
                compile_struct_member_object(ctx, pool, value1(), this->get_type());
            else if (condition_value == false)
                compile_struct_member_object(ctx, pool, value2(), this->get_type());
            else
            {
                condition()->compile(ctx, pool);
                jmp_xil_t * false_jmp_xil = xil::append_jmp_xil(pool, xil_jmp_model_t::false_);

                compile_struct_member_object(ctx, pool, value1(), this->get_type());
                jmp_xil_t * finally_jmp_xil = xil::append_jmp_xil(pool, xil_jmp_model_t::none);

                if (false_jmp_xil != nullptr)
                    xil::append_label_xil(sctx, pool, false_jmp_xil);

                compile_struct_member_object(ctx, pool, value2(), this->get_type());
                xil::append_label_xil(sctx, pool, finally_jmp_xil);
            }

            return;
        }

        if (value1_effective || value2_effective)
        {
            if (condition_value == true)
            {
                compile_branch(value1());
            }
            else if (condition_value == false)
            {
                compile_branch(value2());
            }
            else
            {
                condition()->compile(ctx, pool);
                jmp_xil_t * false_jmp_xil = xil::append_jmp_xil(pool, xil_jmp_model_t::false_);

                compile_branch(value1());
                jmp_xil_t * finally_jmp_xil = xil::append_jmp_xil(pool, xil_jmp_model_t::none);

                if (false_jmp_xil != nullptr)
                    xil::append_label_xil(sctx, pool, false_jmp_xil);

                compile_branch(value2());

                xil::append_label_xil(sctx, pool, finally_jmp_xil);
            }

            // The value is used as a number of another type.
            type_t * type = this->get_type();
            if (!branches_converted && env.dtype != xil_type_t::empty && type != nullptr && is_value_type(type)
                && env.type != nullptr && is_value_type(env.type))
            {
                xil_type_t dtype = to_xil_type(type);
                if (dtype != xil_type_t::empty && dtype != env.dtype)
                    pool.append<x_push_convert_xil_t>(dtype, env.dtype);
            }
        }
    }

    // Executes this expression.
    cvalue_t base_condition_expression_t::execute()
    {
        cvalue_t condition_value = execute_expression(this->condition());

        if (condition_value == true)
            return execute_expression(this->value1());

        if (condition_value == false)
            return execute_expression(this->value2());

        return cvalue_t::nan;
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles single expression.
    static void __compile_single_expression(__cctx_t & ctx, xil_pool_t & pool, expression_t * exp)
    {
        if (exp != nullptr)
        {
            expression_t * parent_exp = exp->parent;
            exp->parent = nullptr;

            exp->compile(ctx, pool);

            exp->parent = parent_exp;
        }
    }

    // Compiles this expression.
    void base_expressions_t::compile(__cctx_t & ctx, xil_pool_t & pool, const __environment_t & env)
    {
        _A(this->expression_count() > 0);

        for (auto it = this->begin(), it_end = this->end() - 1; it < it_end; it++)
        {
            __compile_single_expression(ctx, pool, *it);
        }

        // last expression
        expression_t * last_exp = *(this->end() - 1);
        last_exp->compile(ctx, pool);
    }

    // Executes this expression.
    cvalue_t base_expressions_t::execute()
    {
        return cvalue_t::nan;
    }

    ////////// ////////// ////////// ////////// //////////

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_base
