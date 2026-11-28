#include <rtlib.h>
#include <mm.h>
#include <cmath>
#include <cstring>

namespace X_ROOT_NS::modules::rtlib {

    ////////// ////////// ////////// ////////// //////////

    // Math arguments
    struct __math_args_t
    {
        // Empty.
    };

    #define __BeginMathFunction_1(_name)                                                \
        struct __math_##_name##_args_t : __math_args_t                                  \
        {                                                                               \
            rdouble_t   val;                                                            \
        };                                                                              \
                                                                                        \
        void math_##_name(rtlib_context_t & ctx)                                        \
        {                                                                               \
            typedef __math_##_name##_args_t args_t;                                     \
            args_t * args = ctx.args<args_t>();                                         \
            double val = *args->val;                                                    \
                                                                                        \
            ctx.return_(


    #define __BeginMathFunction_2(_name)                                                \
        struct __math_##_name##_args_t : __math_args_t                                  \
        {                                                                               \
            rdouble_t   x;                                                              \
            rdouble_t   y;                                                              \
        };                                                                              \
                                                                                        \
        void math_##_name(rtlib_context_t & ctx)                                        \
        {                                                                               \
            typedef __math_##_name##_args_t args_t;                                     \
            args_t * args = ctx.args<args_t>();                                         \
            double x = *args->x;                                                        \
            double y = *args->y;                                                        \
                                                                                        \
            ctx.return_(

    #define __EndMathFunction()                                                         \
            );                                                                          \
        }


    #define __MathFunction_1(_name)                                                     \
        __BeginMathFunction_1(_name)                                                    \
            std::_name(val)                                                             \
        __EndMathFunction()

    #define __MathFunction_2(_name)                                                     \
        __BeginMathFunction_2(_name)                                                    \
            std::_name(x, y)                                                            \
        __EndMathFunction()

    ////////// ////////// ////////// ////////// //////////

    __MathFunction_1(sqrt)
    __MathFunction_2(pow)

    __MathFunction_1(sin)
    __MathFunction_1(cos)
    __MathFunction_1(tan)

    __MathFunction_1(asin)
    __MathFunction_1(acos)
    __MathFunction_1(atan)

    __MathFunction_1(sinh)
    __MathFunction_1(cosh)
    __MathFunction_1(tanh)

    __MathFunction_1(asinh)
    __MathFunction_1(acosh)
    __MathFunction_1(atanh)

    __MathFunction_1(log)
    __MathFunction_1(log10)
    __MathFunction_1(log2)

    __MathFunction_1(exp)
    __MathFunction_1(exp2)
    __MathFunction_1(cbrt)

    __MathFunction_1(floor)
    __MathFunction_1(ceil)
    __MathFunction_1(trunc)
    __MathFunction_1(nearbyint)

    __MathFunction_2(atan2)
    __MathFunction_2(hypot)
    __MathFunction_2(fmod)
    __MathFunction_2(remainder)
    __MathFunction_2(nextafter)
    __MathFunction_2(copysign)

    // The bits of the numbers (BitConverter): a Double is given for a Single too, the bits are those of the Single then.
    struct __double_arg_t : __math_args_t
    {
        rdouble_t   val;
    };

    struct __int64_arg_t : __math_args_t
    {
        rint64_t    bits;
    };

    struct __int32_arg_t : __math_args_t
    {
        rint32_t    bits;
    };

    void math_double_to_bits(rtlib_context_t & ctx)
    {
        double value = *ctx.args<__double_arg_t>()->val;
        int64_t bits;
        std::memcpy(&bits, &value, sizeof(bits));
        ctx.return_<int64_t>(bits);
    }

    void math_double_from_bits(rtlib_context_t & ctx)
    {
        int64_t bits = *ctx.args<__int64_arg_t>()->bits;
        double value;
        std::memcpy(&value, &bits, sizeof(value));
        ctx.return_<double>(value);
    }

    void math_single_to_bits(rtlib_context_t & ctx)
    {
        float value = (float)*ctx.args<__double_arg_t>()->val;
        int32_t bits;
        std::memcpy(&bits, &value, sizeof(bits));
        ctx.return_<int32_t>(bits);
    }

    void math_single_from_bits(rtlib_context_t & ctx)
    {
        int32_t bits = *ctx.args<__int32_arg_t>()->bits;
        float value;
        std::memcpy(&value, &bits, sizeof(value));
        ctx.return_<double>((double)value);
    }

    // x * y + z with one rounding.
    struct __math_fma_args_t : __math_args_t
    {
        rdouble_t   x;
        rdouble_t   y;
        rdouble_t   z;
    };

    void math_fma(rtlib_context_t & ctx)
    {
        __math_fma_args_t * args = ctx.args<__math_fma_args_t>();
        ctx.return_(std::fma((double)*args->x, (double)*args->y, (double)*args->z));
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::rtlib

