
#include "expression_executor.h"
#include <charconv>
#include <limits>

namespace X_ROOT_NS::modules::core {

    typedef expression_execute_error_code_t __e_t;

    #define __VT(name)   vtype_t::name##_

    ////////// ////////// ////////// ////////// //////////
    // unitary_expression_t

    // Returns vtype of unitary expression.
    vtype_t unitary_expression_t::get_vtype() const
    {
        vtype_t vtype0 = __super_t::get_vtype();
        if (vtype0 != vtype_t::__unknown__)
            return vtype0;

        expression_t * e = exp();
        if (e == nullptr)
            return vtype_t::__unknown__;

        vtype_t vtype = e->get_vtype();
        if (vtype == vtype_t::__unknown__)
            return vtype_t::__unknown__;

        // x! is x.
        if (this->op() == operator_t::null_forgiving)
            return vtype;

        return get_unitary_vtype(this->op(), vtype);
    }

    #define __C(type)                                                                   \
        case (int)__VT(type):                                                           \
            *out_value = unitary_operator_t<_op, __VT(type)>()((__X_NUMERIC(type))v);            \
            return true;

    enum class __operate_region_t
    {
        none        =   0,

        default_    =   1 << 0,

        float_      =   1 << 1,

        bool_       =   1 << 2,

        char_       =   1 << 3,

        all         =   -1,
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    template<
        operator_t _op,
        __operate_region_t _flag, __operate_region_t _region
    >
    struct __unitary_execute_super_t;

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Unitary expression executor
    template<
         operator_t _op,
        __operate_region_t _region = __operate_region_t::all,

        typename __super_default_t =
            __unitary_execute_super_t<_op, __operate_region_t::default_, _region>,

        typename __super_float_t =
            __unitary_execute_super_t<_op, __operate_region_t::float_, _region>,

        typename __super_bool_t = 
            __unitary_execute_super_t<_op, __operate_region_t::bool_, _region>,

        typename __super_char_t =
            __unitary_execute_super_t<_op, __operate_region_t::char_, _region>
    >
    struct __unitary_execute_t : __super_default_t, __super_float_t, __super_bool_t
                               , __super_char_t
    {
        static bool try_execute(tvalue_t v, tvalue_t * out_value)
        {
            return __super_default_t::try_execute(v, out_value)
                || __super_float_t::try_execute(v, out_value)
                || __super_bool_t::try_execute(v, out_value)
                || __super_char_t::try_execute(v, out_value);
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Base class of unitary executor.
    template<
         operator_t _op,
        __operate_region_t _flag, __operate_region_t _region
    >
    struct __unitary_execute_super_t :
        __unitary_execute_t<
            _op,
            bit_has_flag(_region, _flag)? _flag : __operate_region_t::none
        >
    { };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Unitary executor ( For none operate region ).
    template<operator_t _op>
    struct __unitary_execute_t<_op, __operate_region_t::none>
    {
        static bool try_execute(tvalue_t v, tvalue_t * out_value)
        {
            return false;
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Unitary executor ( For default operate region ).
    template<operator_t _op>
    struct __unitary_execute_t<_op, __operate_region_t::default_>
    {
        static bool try_execute(tvalue_t v, tvalue_t * out_value)
        {
            switch ((int)v.type)
            {
                __C(int8)
                __C(uint8)
                __C(int16)
                __C(uint16)
                __C(int32)
                __C(uint32)
                __C(int64)
                __C(uint64)

                default:
                    return false;
            }
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Unitary executor ( For float types operate region .)
    template<operator_t _op>
    struct __unitary_execute_t<_op, __operate_region_t::float_>
    {
        static bool try_execute(tvalue_t v, tvalue_t * out_value)
        {
            switch ((int)v.type)
            {
                __C(float)
                __C(double)

                default:
                    return false;
            }
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Unitary executor ( For bool type operate region .)
    template<operator_t _op>
    struct __unitary_execute_t<_op, __operate_region_t::bool_>
    {
        static bool try_execute(tvalue_t v, tvalue_t * out_value)
        {
            switch ((int)v.type)
            {
                __C(bool)

                default:
                    return false;
            }
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Unitary Executor ( For char type operate region. )
    template<operator_t _op>
    struct __unitary_execute_t<_op, __operate_region_t::char_>
    {
        static bool try_execute(tvalue_t v, tvalue_t * out_value)
        {
            return false;
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    #undef __C

    // Executes unitary expression.
    template<operator_t _op, __operate_region_t _region = __operate_region_t::all>
    cvalue_t __unitary_execute(cvalue_t cv)
    {
        typedef __unitary_execute_t<_op, _region> executor_t;

        tvalue_t v;
        if (executor_t::try_execute(cv.number, &v))
            return cvalue_t(v);

        throw _ED(__e_t::invalid_unitary_operator, _op, cv.number.type);
    }

    // The expressions of NInt and NUInt: the integers of the width of the machine that runs the program (32 or 64 bits). A result is a
    // constant only when it is the same on both machines: the numbers are Int32 (NInt) or UInt32 (NUInt) constants, the calculation is made
    // with the exact numbers, and the result must be in the range that both widths have (cvalue_t::change_type), else it is made when the
    // program runs.
    static bool __arch_operand(const cvalue_t & cv, __int128 & out)
    {
        if (!is_number(cv))
            return false;

        switch (cv.number.type)
        {
            case value_type_t::bool_:
            case value_type_t::float_:
            case value_type_t::double_:
            case value_type_t::ldouble_:
                return false;

            case value_type_t::uint64_:
                out = (__int128)cv.number.get_value<uint64_t>();
                return true;

            default:
                out = (__int128)cv.number.get_value<int64_t>();
                return true;
        }
    }

    static cvalue_t __arch_result(__int128 value, vtype_t vtype)
    {
        if (value < INT64_MIN || value > INT64_MAX)
            return cvalue_t::nan;

        return cvalue_t((int64_t)value).change_type(vtype);
    }

    static bool __is_arch_vtype(vtype_t vtype)
    {
        return vtype == vtype_t::arch_int_ || vtype == vtype_t::arch_uint_;
    }

    static bool __is_arch_operator(operator_t op)
    {
        switch (op)
        {
            case operator_t::add:       case operator_t::sub:       case operator_t::mul:
            case operator_t::div:       case operator_t::mod:
            case operator_t::bit_and:   case operator_t::bit_or:    case operator_t::bit_xor:
            case operator_t::left_shift: case operator_t::right_shift: case operator_t::unsigned_right_shift:
                return true;

            default:
                return false;
        }
    }

    static cvalue_t __arch_unitary(operator_t op, const cvalue_t & cv, vtype_t vtype)
    {
        __int128 a;
        if (!__arch_operand(cv, a))
            return cvalue_t::nan;

        switch (op)
        {
            case operator_t::positive:  return __arch_result(a, vtype);
            case operator_t::minus:     return __arch_result(-a, vtype);

            // ~a of NUInt is not the same on both machines (the high bits are set).
            case operator_t::bit_not:   return vtype == vtype_t::arch_int_? __arch_result(-a - 1, vtype) : cvalue_t::nan;

            default:                    return cvalue_t::nan;
        }
    }

    static cvalue_t __arch_binary(operator_t op, const cvalue_t & cv1, const cvalue_t & cv2, vtype_t vtype)
    {
        __int128 a, b;
        if (!__arch_operand(cv1, a) || !__arch_operand(cv2, b))
            return cvalue_t::nan;

        switch (op)
        {
            case operator_t::add:       return __arch_result(a + b, vtype);
            case operator_t::sub:       return __arch_result(a - b, vtype);
            case operator_t::mul:       return __arch_result(a * b, vtype);
            case operator_t::div:       return b == 0? cvalue_t::nan : __arch_result(a / b, vtype);
            case operator_t::mod:       return b == 0? cvalue_t::nan : __arch_result(a % b, vtype);

            case operator_t::bit_and:   return __arch_result(a & b, vtype);
            case operator_t::bit_or:    return __arch_result(a | b, vtype);
            case operator_t::bit_xor:   return __arch_result(a ^ b, vtype);

            // The count of a shift is masked with the bits of the type (31 or 63): the counts that are the same on both machines.
            case operator_t::left_shift:
                return (b < 0 || b >= 32)? cvalue_t::nan : __arch_result(a * ((__int128)1 << (int)b), vtype);

            case operator_t::right_shift:
                return (b < 0 || b >= 32)? cvalue_t::nan : __arch_result(a >> (int)b, vtype);

            // >>> of a negative NInt has the bits of the width of the machine.
            case operator_t::unsigned_right_shift:
                return (b < 0 || b >= 32 || a < 0)? cvalue_t::nan : __arch_result(a >> (int)b, vtype);

            default:
                return cvalue_t::nan;
        }
    }

    // The shifts of the integers (<< >> >>>): the type of the result is the one of the left operand (at least Int32), the count is masked
    // with the bits of it (31 or 63), as the instructions do. A value that is not an integer, or a char, is not made here.
    static cvalue_t __shift_execute(operator_t op, const cvalue_t & cv1, const cvalue_t & cv2, vtype_t vtype)
    {
        auto is_integer = [](const cvalue_t & cv) {
            switch (cv.number.type)
            {
                case value_type_t::int8_:   case value_type_t::uint8_:
                case value_type_t::int16_:  case value_type_t::uint16_:
                case value_type_t::int32_:  case value_type_t::uint32_:
                case value_type_t::int64_:  case value_type_t::uint64_:
                    return true;

                default:
                    return false;
            }
        };

        if (!is_integer(cv1) || !is_integer(cv2))
            return cvalue_t::nan;

        // The result: the left operand, promoted to Int32.
        switch (vtype)
        {
            case vtype_t::int32_:   case vtype_t::uint32_:
            case vtype_t::int64_:   case vtype_t::uint64_:
                break;

            default:
                switch (cv1.number.type)
                {
                    case value_type_t::uint32_: vtype = vtype_t::uint32_;   break;
                    case value_type_t::int64_:  vtype = vtype_t::int64_;    break;
                    case value_type_t::uint64_: vtype = vtype_t::uint64_;   break;
                    default:                    vtype = vtype_t::int32_;    break;
                }
                break;
        }

        // The bits of the operands: the number of the left one is read as a signed number, except the unsigned 64 bits.
        uint64_t a = cv1.number.type == value_type_t::uint64_? cv1.number.get_value<uint64_t>()
                                                              : (uint64_t)cv1.number.get_value<int64_t>();
        int count = (int)(cv2.number.type == value_type_t::uint64_? cv2.number.get_value<uint64_t>()
                                                                   : (uint64_t)cv2.number.get_value<int64_t>());

        switch (vtype)
        {
            case vtype_t::int32_: {
                int32_t v = (int32_t)a;
                count &= 31;
                switch (op)
                {
                    case operator_t::left_shift:            return cvalue_t((int32_t)((uint32_t)v << count));
                    case operator_t::right_shift:           return cvalue_t((int32_t)(v >> count));
                    default:                                return cvalue_t((int32_t)((uint32_t)v >> count));
                }
            }

            case vtype_t::uint32_: {
                uint32_t v = (uint32_t)a;
                count &= 31;
                switch (op)
                {
                    case operator_t::left_shift:            return cvalue_t((uint32_t)(v << count));
                    default:                                return cvalue_t((uint32_t)(v >> count));
                }
            }

            case vtype_t::int64_: {
                int64_t v = (int64_t)a;
                count &= 63;
                switch (op)
                {
                    case operator_t::left_shift:            return cvalue_t((int64_t)((uint64_t)v << count));
                    case operator_t::right_shift:           return cvalue_t((int64_t)(v >> count));
                    default:                                return cvalue_t((int64_t)((uint64_t)v >> count));
                }
            }

            default: {
                count &= 63;
                switch (op)
                {
                    case operator_t::left_shift:            return cvalue_t((uint64_t)(a << count));
                    default:                                return cvalue_t((uint64_t)(a >> count));
                }
            }
        }
    }

    // Executes unitary expression.
    cvalue_t unitary_expression_t::execute()
    {
        expression_t * e = exp();
        if (e == nullptr)
            return cvalue_t::null;

        cvalue_t cv = e->execute();
        if (!is_number(cv))
            return cvalue_t::nan;

        operator_t uop = this->op();
        if (uop == operator_t::positive || uop == operator_t::minus || uop == operator_t::bit_not)
        {
            if (vtype_t arch = this->get_vtype(); __is_arch_vtype(arch))
                return __arch_unitary(uop, cv, arch);
        }

        typedef __operate_region_t g_t;
        const __operate_region_t df = bit_xor(g_t::default_, g_t::float_);

        switch (this->op())
        {
            case operator_t::minus: {
                cvalue_t r = __unitary_execute<operator_t::minus, df>(cv);

                // The minus of an unsigned number is signed (-5 is an Int32, not 4294967291): the
                // value is converted to other types by its own type.
                switch (r.number.type)
                {
                    case value_type_t::uint8_:  return r.change_type(vtype_t::int8_);
                    case value_type_t::uint16_: return r.change_type(vtype_t::int16_);
                    case value_type_t::uint32_: return r.change_type(vtype_t::int32_);
                    case value_type_t::uint64_: return r.change_type(vtype_t::int64_);
                    default:                    return r;
                }
            }

            case operator_t::positive:
                return __unitary_execute<operator_t::positive, df>(cv);

            case operator_t::left_increment:
                return __unitary_execute<operator_t::left_increment, df>(cv);

            case operator_t::left_decrement:
                return __unitary_execute<operator_t::right_increment, df>(cv);

            case operator_t::right_increment:
                return __unitary_execute<operator_t::left_decrement, df>(cv);

            case operator_t::right_decrement:
                return __unitary_execute<operator_t::right_decrement, df>(cv);

            case operator_t::bit_not:
                return __unitary_execute<operator_t::bit_not, g_t::default_>(cv);

            case operator_t::logic_not:
                return __unitary_execute<operator_t::logic_not, g_t::bool_>(cv);

            default:
                return cvalue_t::nan;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // binary_expression_t

    // Returns vtype of binary expression.
    vtype_t binary_expression_t::get_vtype() const
    {
        if (lowered != nullptr)
            return lowered->get_vtype();

        vtype_t vtype = __super_t::get_vtype();
        if (vtype != vtype_t::__unknown__)
            return vtype;

        operator_t op = this->op();
        switch (op)
        {
            case operator_t::as:
            case operator_t::assign:
            case operator_t::null_coalescing:
            case operator_t::null_coalescing_assign: {
                type_t * type = this->get_type();     // It has none when a name is not resolved.
                return type != nullptr? type->this_vtype() : vtype_t::__unknown__;
            }

            // o is T, o is T v.
            case operator_t::is:
                return vtype_t::bool_;

            // The member: its vtype, whatever the object is (a generic param has none).
            case operator_t::member_point:
                // The chain of ?. is nullable, when its member is a value.
                if (is_null_conditional_chain_top())
                {
                    if (type_t * type = this->get_type(); type != nullptr)
                        return type->this_vtype();
                }

                return exp2() != nullptr? exp2()->get_vtype() : vtype_t::__unknown__;

            default:
                break;
        }

        expression_t * e1 = exp1(), * e2 = exp2();
        if (e1 == nullptr || e2 == nullptr)
            return vtype_t::__unknown__;

        vtype_t vtype1 = e1->get_vtype(), vtype2 = e2->get_vtype();

        if (vtype1 == vtype_t::__unknown__ || vtype2 == vtype_t::__unknown__)
            return vtype_t::__unknown__;

        return get_binary_vtype(op, vtype1, vtype2);
    }

    #define __C1(type1, type2)                                                          \
        case ((int)__VT(type1) << 8) | (int)__VT(type2):                                \
            *out_value = tvalue_t(                                                      \
                binary_operator_t<_op, __VT(type1), __VT(type2)>()(                     \
                    (__X_NUMERIC(type1))v1, (__X_NUMERIC(type2))v2)                                       \
            );                                                                          \
            return true;

    #define __C2(type1, type2)                                                          \
        __C1(type1, type2)                                                              \
        __C1(type2, type1)

    //#undef __DefineBinaryOperate

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Base class of binary executor.
    template<
        operator_t _op, __operate_region_t _flag, __operate_region_t _region
    >
    struct __binary_execute_super_t;

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Binary executor.
    template<
        operator_t _op,
        __operate_region_t _region = __operate_region_t::all,

        typename __super_default_t =
            __binary_execute_super_t<_op, __operate_region_t::default_, _region>,

        typename __super_float_t =
            __binary_execute_super_t<_op, __operate_region_t::float_, _region>,

        typename __super_bool_t = 
            __binary_execute_super_t<_op, __operate_region_t::bool_, _region>,

        typename __super_char_t = 
            __binary_execute_super_t<_op, __operate_region_t::char_, _region>
    >
    struct __binary_execute_t : __super_default_t, __super_float_t, __super_bool_t
                              , __super_char_t
    {
        static bool try_execute(tvalue_t v1, tvalue_t v2, tvalue_t * out_value)
        {
            return __super_default_t::try_execute(v1, v2, out_value)
                || __super_float_t::try_execute(v1, v2, out_value)
                || __super_bool_t::try_execute(v1, v2, out_value)
                || __super_char_t::try_execute(v1, v2, out_value);
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    template<operator_t _op, __operate_region_t _flag, __operate_region_t _region>
    struct __binary_execute_super_t :
        __binary_execute_t<
            _op, bit_has_flag(_region, _flag)? _flag : __operate_region_t::none
        >
    { };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Binary expression executor. ( For none region. )
    template<operator_t _op>
    struct __binary_execute_t<_op, __operate_region_t::none>
    {
        static bool try_execute(tvalue_t v1, tvalue_t v2, tvalue_t * out_value)
        {
            return false;
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Binary expression executor. ( For float region. )
    template<operator_t _op>
    struct __binary_execute_t<_op, __operate_region_t::float_>
    {
        static bool try_execute(tvalue_t v1, tvalue_t v2, tvalue_t * out_value)
        {
            switch (((int)v1.type << 8) | (int)v2.type)
            {
                __C2(float,     int8)
                __C2(float,     uint8)
                __C2(float,     int16)
                __C2(float,     uint16)
                __C2(float,     int32)
                __C2(float,     uint32)
                __C2(float,     int64)
                __C2(float,     uint64)
                __C1(float,     float)

                __C2(double,    int8)
                __C2(double,    uint8)
                __C2(double,    int16)
                __C2(double,    uint16)
                __C2(double,    int32)
                __C2(double,    uint32)
                __C2(double,    int64)
                __C2(double,    uint64)
                __C2(double,    float)
                __C1(double,    double)

                default:
                    return false;
            }
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Binary expression executor. ( For float char. )
    template<operator_t _op>
    struct __binary_execute_t<_op, __operate_region_t::char_>
    {
        static bool try_execute(tvalue_t v1, tvalue_t v2, tvalue_t * out_value)
        {
            switch (_op)
            {
                case operator_t::sub:
                case operator_t::equal:
                case operator_t::not_equal:
                case operator_t::greater:
                case operator_t::greater_equal:
                case operator_t::less:
                case operator_t::less_equal:

                    switch (((int)v1.type << 8) | (int)v2.type)
                    {
                        __C1(char, char)
                    }

                    // continue case operator_t::add

                case operator_t::add:

                    switch (((int)v1.type << 8) | (int)v2.type)
                    {
                        __C2(char,  int8);
                        __C2(char,  uint8);
                        __C2(char,  int16);
                        __C2(char,  uint16);
                        __C2(char,  int32);
                        __C2(char,  uint32);
                        __C2(char,  int64);
                        __C2(char,  uint64);
                    }

                    return false;
                    
                default:
                    return false;
            }
        }
       
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Binary expression executor. ( For default region. )
    template<operator_t _op>
    struct __binary_execute_t<_op, __operate_region_t::default_>
    {
        static bool try_execute(tvalue_t v1, tvalue_t v2, tvalue_t * out_value)
        {
            switch (((int)v1.type << 8) | (int)v2.type)
            {
                __C1(int8,      int8)
                __C2(int8,      uint8)

                __C1(uint8,     uint8)

                __C2(int16,     int8)
                __C2(int16,     uint8)
                __C1(int16,     int16)
                __C2(int16,     uint16)

                __C2(uint16,    int8)
                __C2(uint16,    uint8)
                __C1(uint16,    uint16)

                __C2(int32,     int8)
                __C2(int32,     uint8)
                __C2(int32,     int16)
                __C2(int32,     uint16)
                __C1(int32,     int32)

                __C2(uint32,    int8)
                __C2(uint32,    uint8)
                __C2(uint32,    int16)
                __C2(uint32,    uint16)
                __C2(uint32,    int32)
                __C1(uint32,    uint32)

                __C2(int64,     int8)
                __C2(int64,     uint8)
                __C2(int64,     int16)
                __C2(int64,     uint16)
                __C2(int64,     int32)
                __C2(int64,     uint32)
                __C1(int64,     int64)

                __C2(uint64,    int8)
                __C2(uint64,    uint8)
                __C2(uint64,    int16)
                __C2(uint64,    uint16)
                __C2(uint64,    int32)
                __C2(uint64,    uint32)
                __C2(uint64,    int64)
                __C1(uint64,    uint64)

                default:
                    return false;
            }
        }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Binary expression executor. ( For bool region. )
    template<operator_t _op>
    struct __binary_execute_t<_op, __operate_region_t::bool_>
    {
        static bool try_execute(tvalue_t v1, tvalue_t v2, tvalue_t * out_value)
        {
            switch (((int)v1.type << 8) | (int)v2.type)
            {
                __C1(bool, bool)

                default:
                    return false;
            }
        }
    };

    #undef __C

    // Executes a binary expression.
    template<operator_t _op, __operate_region_t _region=__operate_region_t::all>
    cvalue_t __binary_execute(cvalue_t cv1, cvalue_t cv2)
    {
        typedef __binary_execute_t<_op, _region> executor_t;

        tvalue_t value;
        if (executor_t::try_execute(cv1.number, cv2.number, &value))
            return cvalue_t(value);

        throw _ED(__e_t::invalid_binary_operator, _op, cv1.number.type, cv2.number.type);
    }

    // The text of a floating number as ToString of it makes it: the shortest digits that read back the same value, the exponent form when the
    // exponent is below -4 or at least 15 (1E+15, 1E-05).
    static string_t __floating_text(double value, bool single)
    {
        if (value != value)
            return _T("NaN");

        if (value == std::numeric_limits<double>::infinity())
            return _T("Infinity");

        if (value == -std::numeric_limits<double>::infinity())
            return _T("-Infinity");

        char buffer[64];
        std::to_chars_result r = single? std::to_chars(buffer, buffer + sizeof(buffer), (float)value, std::chars_format::scientific)
                                       : std::to_chars(buffer, buffer + sizeof(buffer), value, std::chars_format::scientific);
        std::string text(buffer, r.ptr);

        bool negative = text[0] == '-';
        if (negative)
            text.erase(0, 1);

        size_t e = text.find('e');
        int exponent = std::atoi(text.c_str() + e + 1);
        std::string digits;
        for (size_t k = 0; k < e; k++)
        {
            if (text[k] != '.')
                digits += text[k];
        }

        std::string out;
        if (exponent >= -4 && exponent < 15)
        {
            if (exponent < 0)
                out = "0." + std::string(-exponent - 1, '0') + digits;
            else if ((size_t)exponent + 1 >= digits.size())
                out = digits + std::string(exponent + 1 - digits.size(), '0');
            else
                out = digits.substr(0, exponent + 1) + "." + digits.substr(exponent + 1);
        }
        else
        {
            out = digits.substr(0, 1);
            if (digits.size() > 1)
                out += "." + digits.substr(1);

            char sign = exponent < 0? '-' : '+';
            int abs_exponent = exponent < 0? -exponent : exponent;
            out += std::string("E") + sign + (abs_exponent < 10? "0" : "") + std::to_string(abs_exponent);
        }

        if (negative)
            out = "-" + out;

        string_t result;
        for (char c : out)
            result += (char_t)c;

        return result;
    }

    // The text that a constant has in a string that it is joined to (as ToString makes it). False when it has none.
    static bool __text_of(const cvalue_t & cv, string_t & out)
    {
        if (is_string(cv))
        {
            out = cv.get_string();
            return true;
        }

        if (cv.value_type == cvalue_type_t::null)
        {
            out = string_t();
            return true;
        }

        if (!is_number(cv))
            return false;

        switch (cv.number.type)
        {
            case value_type_t::bool_:
                out = cv.number.get_value<bool>()? _T("True") : _T("False");
                return true;

            case value_type_t::char_:
                out = string_t(1, (char_t)cv.number.get_value<rt_char_t>());
                return true;

            case value_type_t::float_:
                out = __floating_text((double)cv.number.get_value<float>(), true);
                return true;

            case value_type_t::double_:
                out = __floating_text(cv.number.get_value<double>(), false);
                return true;

            case value_type_t::int8_: case value_type_t::int16_: case value_type_t::int32_: case value_type_t::int64_:
                out = _F(_T("%1%"), cv);
                return true;

            case value_type_t::uint8_: case value_type_t::uint16_: case value_type_t::uint32_: case value_type_t::uint64_:
                out = _F(_T("%1%"), cv);
                return true;

            default:
                return false;
        }
    }

    // Executes a binary expression.
    cvalue_t binary_expression_t::execute()
    {
        expression_t * e1 = exp1(), * e2 = exp2();

        if (e1 == nullptr || e2 == nullptr)
            return cvalue_t::nan;

        cvalue_t cv1 = e1->execute(), cv2 = e2->execute();
        // "a" == "b", "a" != "b".
        if (is_string(cv1) && is_string(cv2) && (this->op() == operator_t::equal || this->op() == operator_t::not_equal))
        {
            bool same = cv1.get_string() == cv2.get_string();
            return cvalue_t(this->op() == operator_t::equal? same : !same);
        }

        if (is_string(cv1) || is_string(cv2))
        {
            // Only the add joins them: other operators are not constants (the language tells the error of the operands).
            if (this->op() != operator_t::add)
                return cvalue_t::nan;

            // A string is joined as it is (it can have the character 0).
            string_t text1, text2;
            if (!__text_of(cv1, text1) || !__text_of(cv2, text2))
                return cvalue_t::nan;

            sid_t sid = __SPool.to_sid(text1 + text2);
            return cvalue_t(sid.c_str(), sid.length());
        }

        if (!is_number(cv1) || !is_number(cv2))
            return cvalue_t::nan;

        if (__is_arch_operator(this->op()))
        {
            if (vtype_t arch = this->get_vtype(); __is_arch_vtype(arch))
                return __arch_binary(this->op(), cv1, cv2, arch);
        }

        // The division of integers by zero (and the minimum by -1) raises an exception when the program runs: it is not a constant.
        if (this->op() == operator_t::div || this->op() == operator_t::mod)
        {
            auto is_signed = [](value_type_t type) {
                return type == value_type_t::int8_ || type == value_type_t::int16_ || type == value_type_t::int32_ || type == value_type_t::int64_;
            };

            auto is_unsigned = [](value_type_t type) {
                return type == value_type_t::uint8_ || type == value_type_t::uint16_ || type == value_type_t::uint32_ || type == value_type_t::uint64_;
            };

            value_type_t t1 = cv1.number.type, t2 = cv2.number.type;
            if ((is_signed(t2) || is_unsigned(t2)) && (is_signed(t1) || is_unsigned(t1)))
            {
                if (cv2.number.get_value<int64_t>() == 0)
                    return cvalue_t::nan;

                if (is_signed(t2) && cv2.number.get_value<int64_t>() == -1 && is_signed(t1)
                        && (cv1.number.get_value<int64_t>() == INT32_MIN || cv1.number.get_value<int64_t>() == INT64_MIN))
                {
                    return cvalue_t::nan;
                }
            }
        }

        // & | ^ of booleans: both operands are made, they are not short circuit.
        if (cv1.number.type == value_type_t::bool_ && cv2.number.type == value_type_t::bool_)
        {
            bool a = cv1.number.get_value<bool>(), b = cv2.number.get_value<bool>();

            switch (this->op())
            {
                case operator_t::bit_and:   return cvalue_t(a && b);
                case operator_t::bit_or:    return cvalue_t(a || b);
                case operator_t::bit_xor:   return cvalue_t(a != b);
                default:                    break;
            }
        }

        switch (this->op())
        {
            case operator_t::left_shift:
            case operator_t::right_shift:
            case operator_t::unsigned_right_shift:
                return __shift_execute(this->op(), cv1, cv2, this->get_vtype());

            default:
                break;
        }

        typedef __operate_region_t g_t;
        const __operate_region_t d   = g_t::default_;
        const __operate_region_t df  = bit_xor(g_t::default_, g_t::float_);
        const __operate_region_t dfc = bit_xor(g_t::default_, g_t::float_, g_t::char_);

        switch (this->op())
        {
            case operator_t::add:
                return __binary_execute<operator_t::add, dfc>(cv1, cv2);

            case operator_t::sub:
                return __binary_execute<operator_t::sub, dfc>(cv1, cv2);

            case operator_t::mul:
                return __binary_execute<operator_t::mul, df>(cv1, cv2);

            case operator_t::div:
                return __binary_execute<operator_t::div, df>(cv1, cv2);

            case operator_t::mod:
                return __binary_execute<operator_t::mod, d>(cv1, cv2);

            case operator_t::bit_and:
                return __binary_execute<operator_t::bit_and, d>(cv1, cv2);

            case operator_t::bit_or:
                return __binary_execute<operator_t::bit_or, d>(cv1, cv2);

            case operator_t::bit_xor:
                return __binary_execute<operator_t::bit_xor, d>(cv1, cv2);

            case operator_t::add_assign:
                return __binary_execute<operator_t::add_assign, df>(cv1, cv2);

            case operator_t::sub_assign:
                return __binary_execute<operator_t::sub_assign, df>(cv1, cv2);

            case operator_t::mul_assign:
                return __binary_execute<operator_t::mul_assign, df>(cv1, cv2);

            case operator_t::div_assign:
                return __binary_execute<operator_t::div_assign, df>(cv1, cv2);

            case operator_t::mod_assign:
                return __binary_execute<operator_t::mod_assign, d>(cv1, cv2);

            case operator_t::bit_and_assign:
                return __binary_execute<operator_t::bit_and_assign, d>(cv1, cv2);

            case operator_t::bit_or_assign:
                return __binary_execute<operator_t::bit_or_assign, d>(cv1, cv2);

            case operator_t::bit_xor_assign:
                return __binary_execute<operator_t::bit_xor_assign, d>(cv1, cv2);

            case operator_t::greater:
                return __binary_execute<operator_t::greater, dfc>(cv1, cv2);

            case operator_t::greater_equal:
                return __binary_execute<operator_t::greater_equal, dfc>(cv1, cv2);

            case operator_t::less:
                return __binary_execute<operator_t::less, dfc>(cv1, cv2);

            case operator_t::less_equal:
                return __binary_execute<operator_t::less_equal, dfc>(cv1, cv2);

            case operator_t::equal:
                return __binary_execute<operator_t::equal>(cv1, cv2);

            case operator_t::not_equal:
                return __binary_execute<operator_t::not_equal, dfc>(cv1, cv2);

            case operator_t::logic_and:
                return __binary_execute<operator_t::logic_and, g_t::bool_>(cv1, cv2);

            case operator_t::logic_or:
                return __binary_execute<operator_t::logic_or, g_t::bool_>(cv1, cv2);

            case operator_t::member_point:
                if (is_type_expression(e1))
                    return e2->execute();
                return cvalue_t::nan;

            case operator_t::assign:
            default:
                return cvalue_t::nan;
        }

        return cvalue_t::nan;
    }

    // Executes a binary expression.
    cvalue_t type_cast_expression_t::execute()
    {
        expression_t * exp = this->expression();
        if (exp == nullptr)
            return cvalue_t::nan;

        cvalue_t v = exp->execute();
        if (v.is_nan() || type_name == nullptr)
            return v;

        vtype_t vtype = this->get_vtype();
        return v.change_type(vtype);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::core
