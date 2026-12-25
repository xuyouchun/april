#ifndef __LANG_BASE_EXPRESSIONS_H__
#define __LANG_BASE_EXPRESSIONS_H__

#include <modules/lang_base/services.h>
#include <modules/common_ast.h>

namespace X_ROOT_NS::modules::lang_base {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    typedef expression_compile_context_t        __cctx_t;
    typedef expression_compile_environment_t    __environment_t;

    ////////// ////////// ////////// ////////// //////////

    class base_condition_expression_t : public texpression_t<3>
    {
        typedef texpression_t<3> __super_t;

    public:
        using __super_t::__super_t;

        virtual expression_family_t this_family() const override
        {
            return expression_family_t::__unknown__;
        }

        virtual bool is_condition() const override { return true; }

        virtual vtype_t get_vtype() const override;
        virtual type_t * get_type() const override;

        virtual void compile(__cctx_t & ctx, xil_pool_t & pool, const __environment_t & env)
                                                                        override;
        virtual cvalue_t execute() override;

        expression_t * condition() const { return exps[0]; }
        expression_t * value1()    const { return exps[1]; }
        expression_t * value2()    const { return exps[2]; }

        virtual const string_t to_string() const override
        {
            return _F(_T("(%1%? %2% : %3%)"), condition(), value1(), value2());
        }
    };

    ////////// ////////// ////////// ////////// //////////

    class base_expressions_t : public expressions_t
    {
        typedef expressions_t __super_t;

    public:
        using __super_t::__super_t;

        virtual void compile(__cctx_t & ctx, xil_pool_t & pool, const __environment_t & env)
                                                                        override;
        virtual cvalue_t execute() override;
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_base

#endif // __LANG_BASE_EXPRESSIONS_H__
