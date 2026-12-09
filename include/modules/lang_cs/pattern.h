#ifndef __LANG_CS_PATTERN_H__
#define __LANG_CS_PATTERN_H__

#include <modules/lang_cs.h>

namespace X_ROOT_NS::modules::lang_cs {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // What follows `is` when a language that adds patterns (patterns: x is not null, x is > 5 and < 10) wrote it. It is not
    // compiled: the operator `is` of cs asks it to make the expressions of the system for the value that is tested (lower), and
    // they take its place.
    class cs_pattern_expression_t : public expressions_t
    {
        typedef expressions_t __super_t;

    public:
        using __super_t::__super_t;

        // Makes the expression of `object is <this pattern>`: the test of the pattern about the object. `is_token` is the token `is`.
        virtual expression_t * lower(lang_expression_build_context_t & ctx, expression_t * object, token_t * is_token) = 0;

        // It is not compiled (it is replaced when the expression is made).
        virtual void compile(expression_compile_context_t & ctx, xil_pool_t & pool,
                                            const expression_compile_environment_t & env) override;

        virtual cvalue_t execute() override;
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_PATTERN_H__
