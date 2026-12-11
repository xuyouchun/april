#ifndef __CORE_XIL_H__
#define __CORE_XIL_H__

namespace X_ROOT_NS::modules::core {

    #define __Enum(name)    X_ENUM_(name, sizeof(byte_t))
    #define __EnumEnd       X_ENUM_END
    #define __E(value)      ((int8_t)(value))

    #define CORE_TRACE_XIL_READ      0
    #define CORE_TRACE_XIL_WRITE     X_DEBUG

    ////////// ////////// ////////// ////////// //////////
    // xil_t

    // Xil commands
    __Enum(xil_command_t)

        // Empty xil.
        empty           = 0,

        // Pushes a value to stack.
        push            = 1,

        // Pops a value from stack and remove it.
        pop             = 2,

        // Picks a value to stack and don't remove it.
        pick            = 3,

        // Calls a function.
        call            = 4,

        // Jmps to a specified position.
        jmp             = 5,

        // Simple commands: e.g. return.
        smp             = 6,

        // Algorithm: + - * / etc.
        al              = 7,

        // Compare: > < == etc.
        cmp             = 8,

        // Logic: && || !
        logic           = 9,

        // Bit: & | ~
        bit             = 10,

        // Cast: is as
        cast            = 11,

        // Creates a object or a array.
        new_            = 12,

        // Extern flag.
        external        = 15,

        // Copy block.
        copy            = 15,

        // Initialize objects.
        init            = 16,

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // Algorithm command.
    __Enum(xil_al_command_t)

        empty           = 0,

        add             = 1,        // +
    
        sub             = 2,        // -

        mul             = 3,        // *

        div             = 4,        // /

        mod             = 5,        // %

        minus           = 6,        // -

        positive        = 7,        // +

        // The arithmetic that raises OverflowException when the result does not fit its
        // type: checked(expression), checked { ... } .
        checked_add     = 8,        // +

        checked_sub     = 9,        // -

        checked_mul     = 10,       // *

        checked_minus   = 11,       // -

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // Bit command.
    __Enum(xil_bit_command_t)

        empty           = 0,

        bit_and         = 1,        // &

        bit_or          = 2,        // |

        bit_not         = 3,        // ~

        bit_xor         = 4,        // ^

        left_shift      = 5,        // <<

        right_shift     = 6,        // >>

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // Compare command.
    __Enum(xil_cmp_command_t)

        empty           = 0,

        greater         = 1,        // >

        greater_equal   = 2,        // >=

        less            = 3,        // <

        less_equal      = 4,        // <=

        equal           = 5,        // ==

        not_equal       = 6,        // !=

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // Logic command.
    __Enum(xil_logic_command_t)

        empty           = 0,

        and_            = 1,        // &&

        or_             = 2,        // ||

        not_            = 3,        // !

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // Xil cast command.
    X_ENUM(xil_cast_command_t)

        empty           = 0,

        default_        = 1,        // Throws InvalidCastException when cast failed.

        as              = 2,        // Returns null when cast failed.

        is              = 3,        // Test whether a cast is valid.

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Xil types
    __Enum(xil_type_t)

        empty           = 0,

        int8            = 1,

        uint8           = 2,

        int16           = 3,

        uint16          = 4,

        int32           = 5,

        uint32          = 6,

        int64           = 7,

        uint64          = 8,

        float_          = 9,

        double_         = 10,

        // (A Boolean is an int8, 0 or 1: it has no xil type of its own.)

        // (A Char is an uint16: it has no xil type of its own. The compiler knows from the vtype that a value is a Char.)

        // The integers of the width of the machine that runs the program (32 or 64 bits): signed (NInt), and unsigned (NUInt, and the
        // pointers: Ptr, Ptr<T>). The program is made once, so the size is not a constant of the compiler.
        arch_int        = 11,

        arch_uint       = 12,

        object          = 13,

    __EnumEnd

    // Converts a vtype to xil_type.
    xil_type_t to_xil_type(vtype_t vtype) _NE;

    // Converts a type_t * to xil_type
    xil_type_t to_xil_type(type_t * type);

    // Returns whether it maybe a ref type.
    X_INLINE bool maybe_ref_type(xil_type_t type) _NE
    {
        return type == xil_type_t::object;
    }

    // Returns whether it maybe a value type.
    X_INLINE bool maybe_value_type(xil_type_t type) _NE
    {
        return type >= xil_type_t::int8 || type <= xil_type_t::arch_uint;
    }

    //-------- ---------- ---------- ---------- ----------

    // Method calling type.
    __Enum(xil_call_type_t)

        empty           = 0,

        virtual_        = 1,        // Virtual call

        instance        = 2,        // Instance call

        static_         = 3,        // Static call

        internal        = 4,        // Internal call, defined in core library.

        command         = 5,        // Execute a command

        constrained     = 6,        // Instance call of a member of a generic param, the type that
                                    //   is the host of the method is known when the program runs.

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // Call commands.
    __Enum(xil_call_command_t)

        none = __default__,

        delegate_init,              // Delegate init

        delegate_init_with_call_type,   // Delegate init with call type

        delegate_invoke,            // Delegate invoke

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    __Enum(xil_smp_t)

        empty           = 0,

        label           = 1,        // Label

        ret             = 2,        // Return

        throw_          = 3,        // Throw exceptions.

        rethrow         = 4,        // Rethrow exceptions.

        end_finally     = 5,        // At the end of finally blocks.

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // Jmp distance.
    __Enum(xil_jmp_distance_t)

        near        = 0,            // Near jmp.

        far         = 1,            // Far jmp.

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // Jmp models.
    __Enum(xil_jmp_model_t)

        none    = __default__,      // Jmp

        true_   = 1,                // Jmp when true.

        false_  = 2,                // Jmp when false.

        switch_ = 3,                // Switch...case.

        leave   = 4,                // Leaves from protected codes. ( try block )

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    __Enum(xil_storage_type_t)

        empty           = 0,

        local           = 1,        // Local variable.

        argument        = 2,        // Argument.

        field           = 3,        // Field

        array_element   = 4,        // Array element

        local_addr      = 5,        // Local address

        argument_addr   = 6,        // Argument address

        field_addr      = 7,        // Field address

        array_element_addr = 8,     // Array element address

        __pop_end__     = 8,        // The follow types is only for push commands.

        constant        = 9,        // Constant

        local_content   = 10,       // Content of address storage in local variable.

        argument_content = 11,      // Content of address storage in argument variable.

        field_content   = 12,       // Content of address storage in field.

        array_element_content = 13, // Content of address storage in array element.

        ptr_content     = 14,       // Content of the address that is at the top of the stack (a pointer): push reads
                                    // the value of the type dtype (the address is popped), pop writes the value that
                                    // is at the top to the address that is below it.

        __external__    = 15,       // External commands.

        object          = 16,       // Push object.

        params          = 17,       // Push params arguments (address of 1st argument).

        duplicate       = 18,       // Push the same object at the top.

        convert         = 19,       // Converts the object at the top to another type.

        box             = 20,       // Creates a value object on heap.

        unbox           = 21,       // Converts an ref object to value object.

        checked_convert = 22,       // Like convert, raises OverflowException when the value does
                                    // not fit the type: (int)longValue in checked.

        params_values   = 23,       // Push the values of params arguments, one for each item of
                                    // the params generic parameter: f(args) with TArgs ... args.

        tuple_values    = 24,       // Pops a tuple (the type is the ref) and pushes its items, one
                                    // for each: the arguments of a call, f(tuple ...).

        type_size       = 25,       // Pushes the size of the type (the ref), an int64: sizeof(T), the type of
                                    // a generic param is that of the instance.

        string          = 27,       // Pushes a string constant (the res of the characters): the value is a reference (dtype is object).

        type_value      = 26,       // Pushes the value (an int64) of a type that is a constant (the ref): N of InlineArray<T, N>, the type of a
                                    // generic param is that of the instance.

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    __Enum(xil_new_type_t)

        default_        = __default__,  // Creates a new object.

        array           = 1,            // Creates a new array.

        generic         = 2,            // Creates a new object of generic types.

        stack_alloc     = 3,            // Allocate object from stack.

        stack_allocs    = 4,            // Allocate objects from stack.

        generic_stack_alloc = 5,        // Allocate an object from stack, if the generic param is
                                        //   a custom struct, else nothing: the destination of
                                        //   the value that a call returns.

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    __Enum(xil_copy_type_t)

        object_copy     = 1,            // Copy object.

        generic_copy    = 2,            // Copy generic object.

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    __Enum(xil_copy_kind_t)

        default_        = __default__,  // Default copy kind.

        reverse         = 1,            // Default is dst address at the top, reverse is oppsite.

        zero            = 2,            // Set object memory to zero.

        ret             = 3,            // Loads the object at the address on the top into the
                                        //   stack as a value, e.g. a generic param returned.

        receiver        = 5,            // The object of a call, a generic param: a reference is loaded
                                        //   into the stack, a struct is its address (nothing).

        box             = 6,            // The object at the address on the top is made an object: a
                                        //   reference is loaded into the stack, a value (a struct,
                                        //   a number, a string) is boxed. A generic param is an
                                        //   Object.

        call_ret        = 4,            // Returns the value that a call returned: if the generic
                                        //   param is a custom struct, the object at the address on
                                        //   the top is copied to the destination of the caller;
                                        //   else the value is in the stack, nothing is done.

        store           = 7,            // Stores the value that a call returned: the destination is
                                        //   below the value in the stack; if the generic param is a
                                        //   custom struct, the call has written it, nothing is done.

        unbox           = 8,            // The object on the top is made the value of the generic param
                                        //   (T)obj: a reference is kept, a number, an enum and a string are
                                        //   loaded, a custom struct is copied to the destination below.

    __EnumEnd

    //-------- ---------- ---------- ---------- ----------

    // init_xil_t

    __Enum(xil_init_type_t)

        array_begin     = __default__,  // Begin init array

        array_element   = 1,            // Init array element

        array_end       = 2,            // End init array

    __EnumEnd

    ////////// ////////// ////////// ////////// //////////

    class method_base_t;
    xil_call_type_t call_type_of_method(method_base_t * method, bool runtime = false);

    // Trace write xil, for debug.
    template<typename _xil_t>
    void __trace_write_xil(const _xil_t & xil)
    {
        //_P(_str(xil));
    }

    ////////// ////////// ////////// ////////// //////////
    // struct ref_t

    // The bits of the count of a ref.
    #define X_REF_COUNT_BITS        9

    // The bits of the index of a ref, and the greatest index.
    #define X_REF_INDEX_BITS        20
    #define X_REF_MAX_INDEX         ((1 << X_REF_INDEX_BITS) - 1)

    // The count that marks an indirect range: the ref does not hold the count of a range that has X_REF_INDIRECT or more items; its index is the row of the table `range`
    // (mt_range_t) that has the index and the count of the range, in 32 bits each. A direct range has X_REF_INDIRECT - 1 items at most.
    #define X_REF_INDIRECT          ((1 << X_REF_COUNT_BITS) - 1)

    // Object reference.
    struct ref_iterator_t;
    struct ref_t : compare_operators_t<ref_t, uint32_t>
    {
        typedef ref_t                                   __self_t;
        typedef compare_operators_t<ref_t, uint32_t>    __super_t;

        typedef ref_t           value_type;
        typedef ref_iterator_t  iterator;

        // Constructors.
        ref_t() = default;
        constexpr explicit ref_t(uint32_t index, uint32_t count = 1, int32_t extra = 0)
            : index(index), extra(extra), count(count)
        { }

        uint32_t    index   : X_REF_INDEX_BITS;
        uint32_t    extra   : 3;
        uint32_t    count   : X_REF_COUNT_BITS;

        // Returns whether the ref is an indirect range: its index is a row of the table `range`, resolve it (mt_manager_base_t::resolve) before the use of the items.
        bool is_indirect() const { return count == X_REF_INDIRECT; }

        // Converts to a string.
        operator string_t() const;

        // Converts to a uint32 alue.
        operator uint32_t() const { return *(uint32_t *)this; }

        // Returns ref_t of specified offset.
        ref_t operator [] (size_t offset) const
        {
            return ref_t(index + offset, 1, extra);
        }

        // Returns ref_t of specified position.
        ref_t at(size_t index) const
        {
            return ref_t(index, 1, extra);
        }

        // Returns difference of two refs.
        int operator - (ref_t f) const { return index - f.index; }

        // Returns a new ref with specified offset.
        ref_t operator + (int offset) const { return ref_t(index + offset, 1, extra); }

        // Moves to next ref_t.
        ref_t & operator ++ () { index++; return *this; }

        // Moves to next ref_t.
        ref_t   operator ++ (int) { ref_t f = *this; index++; return f; }

        // Returns whether two refs are equals.
        bool operator == (ref_t f) const
        {
            return __super_t::operator == (f) || (count == 0 && f.count == 0);
        }

        // Returns whether two refs are not equals.
        bool operator != (ref_t f) const
        {
            return ! operator == (f);
        }

        // Returns size of a ref.
        size_t size() const { return count; }

        // Returns whether the ref is empty.
        bool empty() const { return count == 0; }

        // Returns the begin iterator.
        ref_iterator_t begin() const;

        // Returns the end iterator.
        ref_iterator_t end()   const;

        static const ref_t null;
    };

    // A range of refs that is resolved: the count has not the limit of the bits of ref_t (see X_REF_INDIRECT).
    struct ref_range_t
    {
        ref_range_t() = default;
        ref_range_t(uint32_t index, uint32_t count, uint32_t extra) : index(index), count(count), extra(extra) { }

        // A direct ref is a range of the same items.
        ref_range_t(ref_t ref) : index(ref.index), count(ref.count), extra(ref.extra) { }

        uint32_t    index   = 0;
        uint32_t    count   = 0;
        uint32_t    extra   = 0;

        // The item at specified offset (a ref of one item).
        ref_t operator [] (size_t offset) const { return ref_t(index + (uint32_t)offset, 1, extra); }

        size_t size()  const { return count; }
        bool   empty() const { return count == 0; }

        // The iterator over the items (refs of one item).
        struct iterator
        {
            iterator(const ref_range_t * range, uint32_t offset) : range(range), offset(offset) { }

            ref_t operator * () const { return (*range)[offset]; }
            iterator & operator ++ () { offset++; return *this; }
            bool operator != (const iterator & it) const { return offset != it.offset; }
            bool operator == (const iterator & it) const { return offset == it.offset; }

            const ref_range_t * range;
            uint32_t offset;
        };

        iterator begin() const { return iterator(this, 0); }
        iterator end()   const { return iterator(this, count); }
    };

    // Returns reference iterator.
    struct ref_iterator_t : iterator_base_t<ref_iterator_t>
    {
        typedef ref_iterator_t __self_t;
        ref_iterator_t(const ref_t & ref) : __ref(ref) { }

        // Returns ref.
        ref_t operator * () const { return __ref; }

        // Move to a position by offset.
        void increase(int inc)
        {
            __ref.index += inc;
        }

        // Returns whether two iterators are equals.
        bool equals(const __self_t & it) const
        {
            return __ref == it.__ref;
        }

        ref_t __ref;
    };

    // Writes a ref to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, ref_t r)
    {
        static_assert(sizeof(ref_t) == sizeof(uint32_t), "sizeof(ref_t) must equals 32");
        stream << *(uint32_t *)&r;
    }

    // Reads ref from a stream.
    template<typename stream_t>
    stream_t & operator >> (stream_t & stream, ref_t & r)
    {
        static_assert(sizeof(ref_t) == sizeof(uint32_t), "sizeof(ref_t) must equals 32");
        stream >> *(uint32_t *)&r;
    }

    ////////// ////////// ////////// ////////// //////////
    // struct res_t

    // Ref of resource.
    struct res_t : compare_operators_t<res_t, uint32_t>
    {
        res_t() = default;
        constexpr explicit res_t(uint32_t pos) : pos(pos) { }

        uint32_t    pos;

        // Converts to a string.
        operator string_t() const;

        // Returns whether a res is empty.
        bool empty() const { return pos == 0; }

        // The empty res reference.
        static const res_t null;

        // Converts to a uint32 value.
        operator uint32_t() const { return *(uint32_t *)this; }
    };

    // Writes a res to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, res_t r)
    {
        static_assert(sizeof(res_t) == sizeof(uint32_t), "sizeof(res_t) must equals 32");
        stream << *(uint32_t *)&r;
    }

    // Reads a res from a stream.
    template<typename stream_t>
    stream_t & operator >> (stream_t & stream, res_t & r)
    {
        static_assert(sizeof(res_t) == sizeof(uint32_t), "sizeof(res_t) must equals 32");
        stream >> *(uint32_t *)&r;
    }

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // Byte array.
        template<size_t size> struct __array_t
        {
            byte_t data[size];
        };

        // Descripts a object as a byte array.
        template<typename _obj_t>
        struct __array_object_t : __array_t<sizeof(_obj_t)>
        {
            typedef __array_t<sizeof(_obj_t)> __super_t;
            typedef __array_object_t<_obj_t>  __self_t;
            typedef _obj_t obj_t;

            using __super_t::__super_t;

            // Constructor
            __array_object_t(const _obj_t & obj)
            {
                *(_obj_t *)__super_t::data = obj;
            }

            // Returns the object.
            operator _obj_t & () const
            {
                return *(_obj_t *)__super_t::data;
            }

            // Assigns a object.
            __self_t & operator = (const _obj_t & obj)
            {
                *(_obj_t *)__super_t::data = obj;
                return *this;
            }
        };

        typedef __array_object_t<ref_t> __ref_t;    // Object reference.
        typedef __array_object_t<res_t> __res_t;    // Resource reference.
    }

    template<typename _obj_t> using array_object_t = __array_object_t<_obj_t>;

    ////////// ////////// ////////// ////////// //////////

    // Xil header.
    struct xil_header_t
    {
        // Constructor.
        template<typename cmd2_t>
        xil_header_t(xil_command_t cmd1, cmd2_t cmd2)
            : __cmd1((byte_t)cmd1), __cmd2((byte_t)cmd2)
        {
            _A((byte_t)cmd1 < (byte_t)xil_command_t::external);
        }

        // Constructor.
        xil_header_t(xil_command_t cmd1)
            : __cmd1((byte_t)cmd1 >= (byte_t)xil_command_t::external?
                            (byte_t)xil_command_t::external : (byte_t)cmd1)
            , __cmd2((byte_t)cmd1 >= (byte_t)xil_command_t::external?
                            (byte_t)cmd1 - (byte_t)xil_command_t::external : 0)
        { }

        // Returns command.
        xil_command_t command() const
        {
            if ((xil_command_t)__cmd1 == xil_command_t::external)
                return (xil_command_t)(__cmd2 + ((byte_t)xil_command_t::external));

            return (xil_command_t)__cmd1;
        }

        // Data, used by sub classes.
        byte_t hdata() const { return __cmd2; }

        // Set data, used by sub classes.
        void set_hdata(byte_t d) { __cmd2 = d; }

    private:
        byte_t __cmd1    : 4;
        byte_t __cmd2    : 4;
    };

    //-------- ---------- ---------- ---------- ----------

    // Base class of xils.
    struct xil_base_t : xil_header_t, xil_t
    {
        template<typename ... cmds_t>
        xil_base_t(cmds_t ... cmds) : xil_header_t(cmds ...) { }
    };

    ////////// ////////// ////////// ////////// //////////

    // Defines size of entity.
    #define __XilSize(entity_t)  ((size_t)&((entity_t *)nullptr)->____end)

    // Begins a xil structure.
    #define __BeginXil(name)                                                            \
        struct name##_xil_t : xil_base_t                                                \
        {                                                                               \
            typedef name##_xil_t __self_t;                                              \
            typedef xil_base_t   __super_t;                                             \
            name##_xil_t() = default;

    //   ...

    // Ends a xil structure.
    #define __EndXil                                                                    \
        };

    ////////// ////////// ////////// ////////// //////////

    template<typename _xil_t> struct __max_size_of_t { };

    // Defines max size of a type.
    #define __DefineMaxSize(_type_t, _max)                                              \
        template<> struct __max_size_of_t<_type_t>                                      \
    {                                                                                   \
        static constexpr size_t value()                                                 \
        {                                                                               \
            return _max;                                                                \
        }                                                                               \
    };

    // Defines max size of a type.
    #define __MaxSizeOf(_type_t)                                                        \
        (__max_size_of_t<_type_t>::value())

    // Returns size of a xil type.
    constexpr size_t size_of(xil_type_t type)
    {
        switch (type)
        {
            case xil_type_t::int8:
            case xil_type_t::uint8:
                return 1;

            case xil_type_t::int16:
            case xil_type_t::uint16:
                return 2;

            case xil_type_t::int32:
            case xil_type_t::uint32:
            case xil_type_t::float_:
                return 4;

            case xil_type_t::int64:
            case xil_type_t::uint64:
            case xil_type_t::double_:
                return 8;

            case xil_type_t::object:
            case xil_type_t::arch_uint:
                return sizeof(__ref_t);

            default:
                return 0;
        }
    }

    // Defines max size of xil type.
    __DefineMaxSize(xil_type_t, 8)

    ////////// ////////// ////////// ////////// //////////

    /* push_xil_t:
        xil_command_t::push     : 4;
        xil_storage_type_t      : 4;
        xil_type_t dtype        : 4;
        uint8_t index           : 4;
    */

    __Enum(xil_storage_object_type_t)

        type_info,

        method_info,

        // The object that holds the static fields of a type (the type ref is the xil ref).
        static_data,

        // The object that holds the static fields of a type that each thread has its own copy of ([ThreadStatic]).
        thread_static_data,

    __EnumEnd

    #define XIL_CALLING_BOTTOM_IDENTITY        65535U

    __Enum(xil_box_type_t)

        pop         = __default__,

        pick,

    __EnumEnd

    // Push xil.
    __BeginXil(push)

        typedef xil_storage_object_type_t __object_type_t;
        static const xil_storage_type_t __external = xil_storage_type_t::__external__;

        // Constructor.
        push_xil_t(xil_storage_type_t stype, xil_type_t dtype = xil_type_t::empty) _NE
            : __super_t(xil_command_t::push, stype >= __external? __external : stype)
            , __dtype((byte_t)dtype)
        {
            external_type = stype > __external? (byte_t)stype - (byte_t)__external : 0;
        }

        union
        {
            struct
            {
                byte_t __dtype          : 4;        // xil_type_t
                byte_t identity         : 4;        // argument identity
            };

            struct                                  // for external type.
            {
                byte_t __data           : 4;        // same as __dtype.
                byte_t external_type    : 4;        // external type.
            };
        };

        byte_t __extra[0];

        // Returns storage type.
        xil_storage_type_t stype() const _NE
        {
            xil_storage_type_t type = (xil_storage_type_t)hdata();

            return type != __external? type :
                (xil_storage_type_t)((byte_t)__external + external_type);
        }

        // Returns data type.
        xil_type_t dtype() const _NE { return (xil_type_t)__dtype; }

        // Sets data type.
        void set_dtype(xil_type_t dtype) _NE { __dtype = (byte_t)dtype; }

        // Returns identity for local / param variables.
        uint16_t get_identity() const _NE
        {
            return identity < 15? identity : get_extra<uint16_t>();
        }

        // Sets identity for local / param variables.
        void set_identity(uint16_t identity) _NE
        {
            if (identity < 15)
            {
                this->identity = identity;
            }
            else
            {
                this->identity = 15;
                *(uint16_t *)__extra = identity;
            }
        }

        // Returns ref.
        ref_t get_ref() const _NE { return *(ref_t *)__extra; }

        // Sets ref.
        void set_ref(ref_t ref) _NE { *(ref_t *)__extra = ref; }

        // Returns the second type. used for push convert.
        xil_type_t dtype2() const _NE { return (xil_type_t)*(byte_t *)__extra; }

        // Sets the second type. used for push convert.
        void set_dtype2(xil_type_t dtype2) _NE { *(byte_t *)__extra = (byte_t)dtype2; }

        // Gets object type. (for external command: push object)
        __object_type_t get_object_type() const _NE { return (__object_type_t)__data; }

        // Sets object type. (for external command: push object)
        void set_object_type(__object_type_t object_type) { __data = (byte_t)object_type; }

        // What a push type_value asks (see rt_inline_query): 0 the value of the type, 1 the rank of an inline array, 2 the number of all its items,
        // 3 + k the length of its dimension k.
        byte_t get_value_query() const _NE { return __data; }
        void set_value_query(byte_t query) _NE { __data = query; }

        // Gets box type.
        xil_box_type_t get_box_type() const _NE { return (xil_box_type_t)__data; }

        // Sets box type.
        void set_box_type(xil_box_type_t type) _NE { __data = (byte_t)type; };

        // Returns extra data.
        template<typename t> const t & get_extra() const _NE
        {
            return *(t *)__extra;
        }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    //-------- ---------- ---------- ---------- ----------

    // Returns size of push_xil_t.
    constexpr size_t size_of(const push_xil_t & xil)
    {
        size_t size = 0;
        switch (xil.stype())
        {
            case xil_storage_type_t::local:
            case xil_storage_type_t::local_addr:
            case xil_storage_type_t::argument:
            case xil_storage_type_t::argument_addr:
                if (xil.identity == 15)
                    size += sizeof(uint16_t);
                break;

            case xil_storage_type_t::field:
            case xil_storage_type_t::field_addr:
            case xil_storage_type_t::array_element:
            case xil_storage_type_t::array_element_addr:
            case xil_storage_type_t::object:
                size += sizeof(__ref_t);
                break;

            case xil_storage_type_t::constant:
                if (xil.dtype() == xil_type_t::empty)   // generic
                    size += sizeof(__ref_t);            // generic type ref
                else
                    size += size_of(xil.dtype());
                break;

            case xil_storage_type_t::string:
                size += sizeof(__res_t);                // the resource of the characters
                break;

            case xil_storage_type_t::duplicate:
            case xil_storage_type_t::params:
            case xil_storage_type_t::params_values:
                break;

            case xil_storage_type_t::convert:
            case xil_storage_type_t::checked_convert:
                size += 1;                              // xil_type_t
                break;

            case xil_storage_type_t::box:
            case xil_storage_type_t::unbox:
            case xil_storage_type_t::tuple_values:
            case xil_storage_type_t::type_size:
            case xil_storage_type_t::type_value:
                size += sizeof(__ref_t);                // type_ref
                break;

            default:
                break;
        }

        return size + sizeof(push_xil_t);
    }

    // Defines max size of push_xil_t.
    __DefineMaxSize(push_xil_t,
        sizeof(push_xil_t) + max(__MaxSizeOf(xil_type_t), sizeof(uint16_t), sizeof(__ref_t))
    )

    // Writes a push_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const push_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* pop_xil_t:
        xil_command_t::pop      : 4;
        xil_storage_type_t      : 4;
        xil_type_t dtype        : 4;
        uint8_t index           : 4;
    */

    // Pop xil.
    __BeginXil(pop)

        // Constructors.
        pop_xil_t(xil_storage_type_t stype, xil_type_t dtype)
            : __super_t(xil_command_t::pop, stype), __dtype((byte_t)dtype), identity(0)
        {
            _A(stype <= xil_storage_type_t::__pop_end__ || stype == xil_storage_type_t::ptr_content);
        }

        // Constructors.
        pop_xil_t(ref_t struct_type_ref)
            : __super_t(xil_command_t::pop, xil_storage_type_t::empty)
            , __dtype((byte_t)xil_type_t::empty), identity(0)
        {
            set_ref(struct_type_ref);
        }

        // Constructors: pops the result of a call that is not used, the type of it is a generic
        // param (the callee that returns a custom struct takes the address of the result, the
        // callee that does not return it leaves it, and the address is left too).
        pop_xil_t(ref_t generic_type_ref, bool call_result)
            : __super_t(xil_command_t::pop, xil_storage_type_t::empty)
            , __dtype((byte_t)xil_type_t::empty), identity(call_result? 1 : 0)
        {
            set_ref(generic_type_ref);
        }

        byte_t  __dtype      : 4;
        byte_t  identity     : 4;

        byte_t  __extra[0];

        // Returns storage type. local / param.
        xil_storage_type_t stype() const { return (xil_storage_type_t)hdata(); }

        // Returns data type.
        xil_type_t dtype() const { return (xil_type_t)__dtype; }

        // Returns whether it pops the result of a call that has a generic param as its type.
        bool is_call_result() const
        {
            return stype() == xil_storage_type_t::empty && dtype() == xil_type_t::empty && identity == 1;
        }

        // Returns identity for local / param variables.
        uint16_t get_identity() const
        {
            return identity < 15? identity : get_extra<uint16_t>();
        }

        // Sets identity form local / param variables.
        void set_identity(uint16_t identity)
        {
            if (identity < 15)
            {
                this->identity = identity;
            }
            else
            {
                this->identity = 15;
                *(uint16_t *)__extra = identity;
            }
        }

        // Returns ref.
        ref_t get_ref() const { return *(ref_t *)__extra; }

        // Sets ref.
        void set_ref(ref_t ref) { *(ref_t *)__extra = ref; }

        // Returns extra data.
        template<typename t> const t & get_extra() const
        {
            return *(t *)__extra;
        }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of a pop_xil_t.
    constexpr size_t size_of(const pop_xil_t & xil)
    {
        size_t size = 0;
        switch (xil.stype())
        {
            case xil_storage_type_t::empty:
                if (xil.dtype() == xil_type_t::empty)
                    size += sizeof(ref_t);
                break;

            case xil_storage_type_t::local:
            case xil_storage_type_t::argument:
                if (xil.identity == 15)
                    size += sizeof(uint16_t);
                break;

            case xil_storage_type_t::field:
            case xil_storage_type_t::array_element:
                size += sizeof(__ref_t);
                break;

            default:
                break;
        }

        return size + sizeof(pop_xil_t);
    }

    // Defines max size of pop_xil_t.
    __DefineMaxSize(pop_xil_t,
        sizeof(pop_xil_t) + max(__MaxSizeOf(xil_type_t), sizeof(uint16_t), sizeof(__ref_t))
    )

    // Writes a pop_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const pop_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* pick_xil_t:
        xil_command_t::pop      : 4;
        xil_storage_type_t      : 4;
        xil_type_t dtype        : 4;
        uint8_t index           : 4;
    */

    // Pick xil.
    __BeginXil(pick)

        // Constructor.
        pick_xil_t(xil_storage_type_t stype, xil_type_t dtype)
            : __super_t(xil_command_t::pick, stype), __dtype((byte_t)dtype), identity(0)
        {
            _A(stype <= xil_storage_type_t::__pop_end__);
        }

        byte_t  __dtype      : 4;
        byte_t  identity     : 4;

        byte_t __extra[0];

        // Returns storage type.
        xil_storage_type_t stype() const { return (xil_storage_type_t)hdata(); }

        // Returns data type.
        xil_type_t dtype() const { return (xil_type_t)__dtype; }

        // Returns identity for local / param variables.
        uint16_t get_identity() const
        {
            return identity < 15? identity : get_extra<uint16_t>();
        }

        // Sets identity for local / param variables.
        void set_identity(uint16_t identity)
        {
            if (identity < 15)
            {
                this->identity = identity;
            }
            else
            {
                this->identity = 15;
                *(uint16_t *)__extra = identity;
            }
        }

        // Returns ref.
        ref_t get_ref() const { return *(ref_t *)__extra; }

        // Sets ref.
        void set_ref(ref_t ref) { *(ref_t *)__extra = ref; }

        // Returns extra data.
        template<typename t> const t & get_extra() const
        {
            return *(t *)__extra;
        }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of pick_xil_t.
    constexpr size_t size_of(const pick_xil_t & xil)
    {
        size_t size = 0;
        switch (xil.stype())
        {
            case xil_storage_type_t::local:
            case xil_storage_type_t::argument:
                if (xil.identity == 15)
                    size += sizeof(uint16_t);
                break;

            case xil_storage_type_t::field:
            case xil_storage_type_t::array_element:
                size += sizeof(__ref_t);
                break;

            default:
                break;
        }

        return size + sizeof(pick_xil_t);
    }

    // Defines max size of pick_xil_t.
    __DefineMaxSize(pick_xil_t,
        sizeof(pick_xil_t) + max(__MaxSizeOf(xil_type_t), sizeof(uint16_t), sizeof(__ref_t))
    )

    // Writes pick_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const pick_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* al_xil_t:
        xil_command_t::al   : 4;
        xil_al_command_t    : 4;
        xil_type_t dtype1   : 4;
        xil_type_t dtype2   : 4;
    */

    // Algorithm command.
    __BeginXil(al)

        // Constructor.
        al_xil_t(xil_al_command_t cmd, xil_type_t dtype1,
                                       xil_type_t dtype2 = xil_type_t::__default__)
            : __super_t(xil_command_t::al, cmd)
            , __dtype1((byte_t)dtype1), __dtype2((byte_t)dtype2) { }

        byte_t  __dtype1 : 4;
        byte_t  __dtype2 : 4;

        // First data type.
        xil_type_t dtype1() const { return (xil_type_t)__dtype1; }

        // Second data type.
        xil_type_t dtype2() const { return (xil_type_t)__dtype2; }

        // Algorithm command.
        xil_al_command_t cmd() const { return (xil_al_command_t)this->hdata(); }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of al_xil_t.
    constexpr size_t size_of(const al_xil_t & xil)
    {
        return sizeof(al_xil_t);
    }

    // Returns max size of al_xil_t.
    __DefineMaxSize(al_xil_t, sizeof(al_xil_t));

    // Writes a al_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const al_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* bit:
        xil_command_t::bit      : 4;
        xil_bit_command_t       : 4;
    */

    // Bit xil.
    __BeginXil(bit)

        // Constructor.
        bit_xil_t(xil_bit_command_t cmd, xil_type_t dtype1,
                                         xil_type_t dtype2 = xil_type_t::__default__)
            : __super_t(xil_command_t::bit, cmd)
            , __dtype1((byte_t)dtype1), __dtype2((byte_t)dtype2) { }

        byte_t  __dtype1 : 4;
        byte_t  __dtype2 : 4;

        // The first data type.
        xil_type_t dtype1() const { return (xil_type_t)__dtype1; }

        // The second data type.
        xil_type_t dtype2() const { return (xil_type_t)__dtype2; }

        // Algorighm cmmand.
        xil_bit_command_t cmd() const { return (xil_bit_command_t)this->hdata(); }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns sizeof a bit_xil_t.
    constexpr size_t size_of(const bit_xil_t & xil)
    {
        return sizeof(bit_xil_t);
    }

    // Defines max size of bit_xil_t.
    __DefineMaxSize(bit_xil_t, sizeof(bit_xil_t));

    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const bit_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* logic:
        xil_command_t:logic     : 4;
        xil_logic_command_t     : 4;
    */

    // Logic xil.
    __BeginXil(logic)

        // Constructor.
        logic_xil_t(xil_logic_command_t cmd)
            : __super_t(xil_command_t::logic, cmd) { }

        // Logic command.
        xil_logic_command_t cmd() const { return (xil_logic_command_t)this->hdata(); }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of a logic xil.
    constexpr size_t size_of(const logic_xil_t & xil)
    {
        return sizeof(logic_xil_t);
    }

    // Returns max size of logic xil.
    __DefineMaxSize(logic_xil_t, sizeof(logic_xil_t));

    // Writes a logic_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const logic_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* cmp:
        xil_command_t::cmp  : 4;
        xil_cmp_command_t   : 4;
        xil_type_t dtype1   : 4;
        xil_type_t dtype2   : 4;
    */

    // Compare xil.
    __BeginXil(cmp)

        // Constructor.
        cmp_xil_t(xil_cmp_command_t cmd, xil_type_t dtype1, xil_type_t dtype2)
            : __super_t(xil_command_t::cmp, cmd)
            , __dtype1((byte_t)dtype1), __dtype2((byte_t)dtype2) { }

        byte_t  __dtype1 : 4;
        byte_t  __dtype2 : 4;

        // The first data type.
        xil_type_t dtype1() const { return (xil_type_t)__dtype1; }

        // The second data type.
        xil_type_t dtype2() const { return (xil_type_t)__dtype2; }

        // Command.
        xil_cmp_command_t cmd() const { return (xil_cmp_command_t)this->hdata(); }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of a cmp_xil_t.
    constexpr size_t size_of(const cmp_xil_t & xil)
    {
        return sizeof(cmp_xil_t);
    }

    // Defines max size of cmp_xil_t.
    __DefineMaxSize(cmp_xil_t, sizeof(cmp_xil_t));

    // Writes a cmp_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const cmp_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* cast:
        xil_command_t::cast  : 4;
        xil_cast_command_t   : 4;
        ref_t type_ref;
    */

    // Compare xil.
    __BeginXil(cast)

        // Constructor.
        cast_xil_t(xil_cast_command_t cmd, ref_t type_ref)
            : __super_t(xil_command_t::cast, cmd)
        {
            set_type_ref(type_ref);
        }

        __ref_t     __type_ref;

        // Returns type_ref.
        ref_t type_ref() const _NE { return *(ref_t *)&__type_ref; }

        // Sets type_ref.
        void set_type_ref(ref_t ref) _NE { *(ref_t *)&__type_ref = ref; }

        // Command.
        xil_cast_command_t cmd() const { return (xil_cast_command_t)this->hdata(); }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of a cast_xil_t.
    constexpr size_t size_of(const cast_xil_t & xil)
    {
        return sizeof(cast_xil_t);
    }

    // Defines max size of cast_xil_t.
    __DefineMaxSize(cast_xil_t, sizeof(cast_xil_t));

    // Writes a cmp_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const cast_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* call:
        xil_command_t::call     : 4;
        xil_call_type_t         : 4;
        ref_t method            : 32;
    */

    // Method call xil.
    __BeginXil(call)

        // Constructor.
        call_xil_t(xil_call_type_t call_type, ref_t method)
            : __super_t(xil_command_t::call, call_type), method(method) { }

        // Constructor, for command call.
        call_xil_t(xil_call_command_t command)
            : __super_t(xil_command_t::call, xil_call_type_t::command)
            , method(ref_t::null)
        {
            // The command is a byte, the other bytes of the union are written to the file.
            this->command = command;
        }

        union
        {
            // Call method ref.
            __ref_t method;

            // Command.
            xil_call_command_t command;
        };

        // Call type.
        xil_call_type_t call_type() const { return (xil_call_type_t)hdata(); }

        // Method ref.
        ref_t method_ref() const { return *(ref_t *)&method; }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of a call_xil_t.
    constexpr size_t size_of(const call_xil_t & xil)
    {
        return sizeof(call_xil_t);
    }

    // Returns max size of call_xil_t.
    __DefineMaxSize(call_xil_t, sizeof(call_xil_t));

    // Writes a call_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const call_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* simple
        xil_command_t::smp      : 4;
        xil_smp_t               : 4;
    */

    // Simple xil.
    __BeginXil(smp)

        // Constructor.
        smp_xil_t(xil_smp_t smp)
            : __super_t(xil_command_t::smp, smp) { }

        // Command.
        xil_smp_t smp() const { return (xil_smp_t)hdata(); }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of smp_xil_t.
    constexpr size_t size_of(const smp_xil_t & xil)
    {
        return sizeof(smp_xil_t);
    }

    // Defines max size of xil_smp_t.
    __DefineMaxSize(xil_smp_t, 1)

    ////////// ////////// ////////// ////////// //////////

    /* jmp
        xil_command_t::jmp      : 4;
        xil_jmp_direction_t     : 1;
        xil_jmp_model_t         : 3;
    */

    typedef int32_t xil_jmp_step_t;

    // Jmp xil.
    __BeginXil(jmp)

        // Constructor.
        jmp_xil_t(xil_jmp_model_t model, xil_jmp_step_t step = 0)
            : __super_t(xil_command_t::jmp, 0)
        {
            set_model(model);
            set_step(step);
        }

        // Returns jmp distance.
        xil_jmp_distance_t distance() const
        {
            return (xil_jmp_distance_t)((byte_t)hdata() >> 3);
        }

        // Sets jmp distance.
        void set_distance(xil_jmp_distance_t distance)
        {
            set_hdata((((byte_t)hdata() & 0x07) | ((byte_t)distance << 3)));
        }

        // Returns jmp model.
        xil_jmp_model_t model() const
        {
            return (xil_jmp_model_t)((byte_t)hdata() & 0x07);
        }

        // Sets jmp model.
        void set_model(xil_jmp_model_t model)
        {
            set_hdata((((byte_t)hdata() & 0x08) | (byte_t)model));
        }

        byte_t  __extra[0];

        // Sets step.
        void set_step(xil_jmp_step_t step);

        // Returns step.
        xil_jmp_step_t step() const;

        // Sets switch-case table index.
        void set_tbl(int32_t index);

        // Returns switch-case table index.
        int32_t tbl() const;

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns jmp xil step size.
    constexpr X_INLINE size_t jmp_xil_step_size(const jmp_xil_t & x)
    {
        if (x.model() == xil_jmp_model_t::switch_)
            return 1;

        if (x.distance() == xil_jmp_distance_t::far)
            return sizeof(xil_jmp_step_t) - 1;

        return 1;
    }

    // Jmp xil step size.
    struct __jmp_xil_step_size_t
    {
        static size_t size_of(jmp_xil_t & x)
        {
            return jmp_xil_step_size(x);
        }
    };

    // Returns size of jmp xil.
    constexpr size_t size_of(const jmp_xil_t & xil)
    {
        return sizeof(jmp_xil_t) + jmp_xil_step_size(xil);
    }

    // Defines jmp_xil_t.
    __DefineMaxSize(jmp_xil_t, 4)

    // Writes a jmp_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const jmp_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    /* new
       xil_command_t::new_          : 4;
       xil_new_type_t               : 4;
       ref_t                        : 4;
    */

    // New xil.
    __BeginXil(new)

        // Constructor.
        new_xil_t(xil_new_type_t new_type = xil_new_type_t::default_)
            : __super_t(xil_command_t::new_, new_type)
        { }

        __ref_t __type_ref;
        byte_t __extra[0];

        // Returns type_ref.
        ref_t type_ref() const _NE { return *(ref_t *)&__type_ref; }

        // Returns object count, used when xil_new_type_t::stack_allocs
        uint32_t count() const _NE { return *(uint32_t *)__extra; }

        // Sets type_ref.
        void set_type_ref(ref_t ref) _NE { *(ref_t *)&__type_ref = ref; }

        // Sets count.
        void set_count(uint32_t count) _NE { *(uint32_t *)__extra = count; }

        // New type type.
        xil_new_type_t new_type() const _NE { return (xil_new_type_t)this->hdata(); }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Return size of a new_xil_t.
    constexpr size_t size_of(const new_xil_t & xil)
    {
        int size = sizeof(new_xil_t);

        xil_new_type_t type = xil.new_type();

        switch (type)
        {
            case xil_new_type_t::stack_allocs:
                size += sizeof(uint32_t);   // the size of __extra.
                break;

            default:
                break;
        }

        return size;
    }

    // Defines max size of new_xil_t.
    __DefineMaxSize(new_xil_t, sizeof(new_xil_t) + sizeof(uint32_t));

    // Writes new_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const new_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////
    // copy_xil_t

    // Copy xil.
    __BeginXil(copy)

        // Constructors.
        copy_xil_t(xil_copy_type_t copy_type) : __super_t(xil_command_t::copy)
            , __copy_type((byte_t)copy_type), __data(0)
        { }

        // Returns copy type.
        xil_copy_type_t copy_type() const _NE { return (xil_copy_type_t)__copy_type; }

        byte_t  __copy_type : 4;
        byte_t  __data      : 4;

        byte_t __extra[0];

        // Returns res. (For block_copy)
        res_t res() const _NE { return *(res_t *)__extra; }

        // Sets res.    (For block_copy)
        void set_res(res_t res) _NE { *(res_t *)__extra = res; }

        // Returns type_ref.    (For object_copy)
        ref_t type_ref() const _NE { return *(ref_t *)__extra; }

        // Sets type_ref.       (For object_copy)
        void set_type_ref(ref_t type_ref) _NE { *(ref_t *)__extra = type_ref; }

        // Copy kind.           (For object_copy)
        xil_copy_kind_t copy_kind() const _NE { return (xil_copy_kind_t)__data; }

        // Set copy kind.       (For object_copy)
        void set_copy_kind(xil_copy_kind_t kind) _NE { __data = (byte_t)kind; }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of copy_xil_t.
    constexpr size_t size_of(const copy_xil_t & xil)
    {
        size_t size = sizeof(copy_xil_t);

        switch (xil.copy_type())
        {
            case xil_copy_type_t::object_copy:
            case xil_copy_type_t::generic_copy:
                size += sizeof(ref_t);
                break;

            default:
                break;
        }

        return size;
    }

    // Defines max size of copy_xil_t.
    __DefineMaxSize(copy_xil_t, sizeof(copy_xil_t) + sizeof(ref_t))

    // Writes copy_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const copy_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    // Init xil.
    __BeginXil(init)

        // Constructors.
        init_xil_t(xil_init_type_t init_type, xil_type_t dtype)
            : __super_t(xil_command_t::init)
            , __init_type((byte_t)init_type), __dtype((byte_t)dtype)
        { }

        // Returns init type.
        xil_init_type_t init_type() const { return (xil_init_type_t)__init_type; }

        // Returns data type.
        xil_type_t dtype() const { return (xil_type_t)__dtype; }

        byte_t  __init_type : 4;
        byte_t  __dtype     : 4;

        byte_t __extra[0];

        // Returns type ref.
        ref_t type_ref() const { return *(ref_t *)__extra; }

        // Sets type ref.
        void set_type_ref(ref_t ref) { *(ref_t *)__extra = ref; }

        // Converts to a string.
        operator string_t() const;

    __EndXil

    // Returns size of init_xil_t.
    constexpr size_t size_of(const init_xil_t & xil)
    {
        size_t size = sizeof(init_xil_t);

        if (xil.dtype() == xil_type_t::empty)
            size += sizeof(ref_t);

        return size;
    }

    // Defines max size of init_xil_t.
    __DefineMaxSize(init_xil_t, sizeof(init_xil_t) + sizeof(ref_t))

    // Writes init_xil_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const init_xil_t & xil)
    {
        __trace_write_xil(xil);
        return stream.write((const byte_t *)&xil, size_of(xil)), stream;
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns max size of a type.
    template<typename _type_t>
    constexpr size_t max_size_of()
    {
        return __MaxSizeOf(_type_t);
    }

    ////////// ////////// ////////// ////////// //////////

    // Xil extra.
    template<typename _xil_t>
    struct xil_extra_t : _xil_t
    {
        using _xil_t::_xil_t;
        byte_t extra[max_size_of<_xil_t>() - sizeof(_xil_t)];

        template<typename t> void set_extra(const t & value)
        {
            static_assert(sizeof(value) <= sizeof(extra), "value size too large");

            *(t *)extra = value;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Xil reader.
    class xil_reader_t : public object_t
    {
    public:

        // Constructor.
        xil_reader_t(const byte_t * bytes, size_t length)
            : __bytes(bytes), __bytes_end(bytes + length)
        {
            _A(bytes != nullptr);
        }

        // Constructor.
        xil_reader_t(const byte_t * bytes, const byte_t * bytes_end)
            : __bytes(bytes), __bytes_end(bytes_end)
        {
            _A(bytes != nullptr);
            _A(bytes_end != nullptr);
        }

        // Read next xil.
        bool read(const xil_base_t ** out_xil);

        X_TO_STRING_IMPL(_T("xil_reader_t"))

    private:
        const byte_t * __bytes, * __bytes_end;
    };

    ////////// ////////// ////////// ////////// //////////

    class xil_pool_t;
    class xil_buffer_t;

    // Xil buffer writer.
    class xil_buffer_writer_t : public object_t
    {
    public:

        // Constructor.
        xil_buffer_writer_t(xil_buffer_t & buffer, method_t * method);

        // Writes to buffer.
        size_t write(xil_pool_t & pool);

        // Returns total size.
        size_t size() const { return __size; }

        // Returns whether it's empty.
        bool empty() const { return __size == 0; }

        X_TO_STRING_IMPL(_T("xil_buffer_writer_t"))

    private:
        xil_buffer_t &  __buffer;
        method_t *      __method;
        size_t          __size = 0;

        #if CORE_TRACE_XIL_WRITE

        enum class __trace_type_t { unknown, trace, no_trace };
        __trace_type_t __trace_type = __trace_type_t::unknown;

        bool __traced_method = false;

        // Prints trace message.
        void __trace_method();

        // Returns trace type.
        __trace_type_t __get_trace_type();

        #endif
    };

    // Returns command of a xil.
    X_INLINE xil_command_t command_of(const xil_t * xil)
    {
        return (xil_command_t)((const xil_base_t *)xil)->command();
    }

    // Returns sub command of a xil.
    template<typename _cmd_t>
    X_INLINE _cmd_t sub_command_of(const xil_t * xil)
    {
        return (_cmd_t)((const xil_base_t *)xil)->hdata();
    }

    // Returns whether the xil is a label.
    X_INLINE bool is_label(const xil_t * xil)
    {
        return command_of(xil) == xil_command_t::smp
            && sub_command_of<xil_smp_t>(xil) == xil_smp_t::label;
    }

    ////////// ////////// ////////// ////////// //////////


    #undef __Cmd
    #undef __XilSize

    #undef __BeginXil
    #undef __EndXil

    #undef __Enum
    #undef __EnumEnd
    #undef __E

    #undef __DefineMaxSize
    #undef __MaxSizeOf

}   //  namespace X_ROOT_NS::modules::core

#endif  // __CORE_XIL_H__


