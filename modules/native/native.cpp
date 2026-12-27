
#include <fstream>
#include <cstdlib>
#include <native.h>
#include <os_library.h>
#include <exec.h>
#include <rtlib.h>

#include "../exec/parser.h"
#include "ll_builder.h"
#include "native_abi.h"

#include <deque>
#include <map>
#include <memory>
#include <chrono>
#include <set>

namespace X_ROOT_NS::modules::core {

    // Defined in core/xil.cpp: the text of a xil.
    string_t __to_string(const xil_t * xil) _NE;

}   // namespace X_ROOT_NS::modules::core

namespace X_ROOT_NS::modules::native {

    using namespace core;
    using namespace rt;
    using namespace exec;

    typedef native_error_code_t __e_t;

    ////////// ////////// ////////// ////////// //////////

    X_ENUM_INFO(native_error_code_t)

        // The xil is not supported yet.
        X_D(unsupported_xil,        _T("native: unsupported xil: %1%"))

        // The type is not supported yet.
        X_D(unsupported_type,       _T("native: unsupported type: %1%"))

        // The method is not supported yet.
        X_D(unsupported_method,     _T("native: unsupported method '%1%': %2%"))

        // The program has no entry point.
        X_D(no_entry_point,         _T("native: assembly '%1%' has no entry point"))

        // The runtime library function is not available to native programs.
        X_D(unsupported_libfunc,    _T("native: runtime library function '%1%' %2%"))

        // Internal error: the evaluation stack is inconsistent.
        X_D(bad_stack,              _T("native: inconsistent evaluation stack in '%1%': %2%"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        namespace llb = ll;

        // Runtime library functions that need the metadata of the program (an assembly
        // analyzer), which native programs do not have yet.
        const char * const __metadata_libfuncs[] = {
        };

        // Converts to a narrow string.
        std::string __narrow(const char_t * s)
        {
            return string_convert<char_t, char>(s);
        }

        // Converts a string of the virtual machine (UTF-16) to a narrow string.
        std::string __narrow(const rt_char_t * s)
        {
            return string_convert<char_t, char>(to_host_string(s));
        }

        // The code units of a string of the virtual machine: a string constant of the program has them
        // as they are (16 bits each).
        std::u32string __units_of(const rt_char_t * s)
        {
            std::u32string units;
            if (s != nullptr)
            {
                for (; *s != 0; s++)
                    units += (char32_t)(uint32_t)*s;
            }

            return units;
        }

        // The code units of a string of the program (a String value, it has its length: the character 0 can be in it).
        std::u32string __units_of_string(const rt_char_t * s)
        {
            std::u32string units;
            for (int32_t k = 0, length = rt_string_length(s); k < length; k++)
                units += (char32_t)(uint32_t)s[k];

            return units;
        }

        // Converts a narrow string (llvm names) to string_t, for messages.
        string_t __wide(const std::string & s)
        {
            return string_convert<char, char_t>(s);
        }

        //-------- ---------- ---------- ---------- ----------
        // Arithmetic helpers: the operand types of the xil commands (xil_type_t) and the
        // result types follow the tables of core/__vtype_traits.h.

        // Properties of a numeric xil type.
        struct __num_t
        {
            bool        valid = false;
            bool        is_float = false;
            bool        is_signed = false;
            int         bits = 0;
            const char *ll = "";
        };

        // The integers of the width of the machine (NInt, NUInt, and a pointer when it is used as a number) have the width of the pointer of the
        // machine that runs the program.
        constexpr int           __host_bits = (int)sizeof(void *) * 8;
        constexpr const char *  __host_ll   = __host_bits == 64? "i64" : "i32";

        __num_t __num_of(xil_type_t xt)
        {
            __num_t n;
            n.valid = true;

            switch (xt)
            {
                case xil_type_t::int8:    n.is_signed = true;  n.bits = 8;  n.ll = "i8";  break;
                case xil_type_t::uint8:                        n.bits = 8;  n.ll = "i8";  break;
                case xil_type_t::int16:   n.is_signed = true;  n.bits = 16; n.ll = "i16"; break;
                case xil_type_t::uint16:                       n.bits = 16; n.ll = "i16"; break;
                case xil_type_t::int32:   n.is_signed = true;  n.bits = 32; n.ll = "i32"; break;
                case xil_type_t::uint32:                       n.bits = 32; n.ll = "i32"; break;
                case xil_type_t::int64:   n.is_signed = true;  n.bits = 64; n.ll = "i64"; break;
                case xil_type_t::uint64:                       n.bits = 64; n.ll = "i64"; break;

                case xil_type_t::arch_int:  n.is_signed = true;  n.bits = __host_bits; n.ll = __host_ll; break;
                case xil_type_t::arch_uint:                      n.bits = __host_bits; n.ll = __host_ll; break;

                case xil_type_t::float_:
                    n.is_float = true; n.is_signed = true; n.bits = 32; n.ll = "float";
                    break;

                case xil_type_t::double_:
                    n.is_float = true; n.is_signed = true; n.bits = 64; n.ll = "double";
                    break;

                default:
                    n.valid = false;
                    break;
            }

            return n;
        }

        // The type of a binary arithmetic / bit operation of two numeric types.
        xil_type_t __common_type(xil_type_t t1, xil_type_t t2)
        {
            __num_t n1 = __num_of(t1), n2 = __num_of(t2);
            if (!n1.valid || !n2.valid)
                return xil_type_t::empty;

            if (t1 == xil_type_t::double_ || t2 == xil_type_t::double_)
                return xil_type_t::double_;

            if (t1 == xil_type_t::float_ || t2 == xil_type_t::float_)
                return xil_type_t::float_;

            if (t1 == xil_type_t::uint64 || t2 == xil_type_t::uint64)
                return xil_type_t::uint64;

            if (t1 == xil_type_t::int64 || t2 == xil_type_t::int64)
                return xil_type_t::int64;

            // The integers of the width of the machine (see the tables of core/__vtype_traits.h): NUInt with the smaller integers is NUInt, NInt with
            // them is NInt, but with a UInt32 it is an Int64.
            if (t1 == xil_type_t::arch_uint || t2 == xil_type_t::arch_uint)
                return xil_type_t::arch_uint;

            if (t1 == xil_type_t::arch_int || t2 == xil_type_t::arch_int)
            {
                xil_type_t other = t1 == xil_type_t::arch_int? t2 : t1;
                return other == xil_type_t::uint32? xil_type_t::int64 : xil_type_t::arch_int;
            }

            if (t1 == xil_type_t::uint32 || t2 == xil_type_t::uint32)
            {
                xil_type_t other = t1 == xil_type_t::uint32? t2 : t1;
                return (other == xil_type_t::int8 || other == xil_type_t::int16
                        || other == xil_type_t::int32)? xil_type_t::int64 : xil_type_t::uint32;
            }

            return xil_type_t::int32;
        }

        // The type of a unitary operation.
        xil_type_t __unitary_type(xil_al_command_t cmd, xil_type_t t)
        {
            if (!__num_of(t).valid)
                return xil_type_t::empty;

            switch (t)
            {
                case xil_type_t::uint32:
                    return cmd == xil_al_command_t::minus? xil_type_t::int64 : xil_type_t::uint32;

                case xil_type_t::int64:
                case xil_type_t::uint64:
                case xil_type_t::arch_int:
                case xil_type_t::arch_uint:
                case xil_type_t::float_:
                case xil_type_t::double_:
                    return t;

                default:
                    return xil_type_t::int32;
            }
        }

        // A pointer and an integer of the width of the pointer are the same value (a Ptr and a NUInt are the same xil type): the value is given where
        // the other kind is taken.
        llb::value_t __fit_to(llb::function_t & f, const llb::value_t & v, const std::string & ll)
        {
            if (v.type == ll)
                return v;

            if (v.type == "ptr" && ll == __host_ll)
                return f.cast("ptrtoint", v, ll);

            if (v.type == __host_ll && ll == "ptr")
                return f.cast("inttoptr", v, ll);

            return v;
        }

        // Converts a numeric value from a xil type to another one.
        llb::value_t __convert(llb::function_t & f, const llb::value_t & v,
                                                    xil_type_t from, xil_type_t to)
        {
            __num_t nf = __num_of(from), nt = __num_of(to);

            if (nf.is_float)
            {
                if (nt.bits == nf.bits)
                    return v;

                return f.cast(nt.bits > nf.bits? "fpext" : "fptrunc", v, nt.ll);
            }

            if (nt.is_float)
                return f.cast(nf.is_signed? "sitofp" : "uitofp", v, nt.ll);

            if (nt.bits == nf.bits)
                return v;

            return f.cast(nt.bits > nf.bits? (nf.is_signed? "sext" : "zext") : "trunc",
                          v, nt.ll);
        }

        // Numeric properties for conversions (a Char is an uint16 for the virtual machine).
        __num_t __conv_num_of(xil_type_t xt)
        {
            return __num_of(xt);
        }

        // Converts between numeric types (like static_cast), also char.
        // Returns an invalid value if the types are not supported.
        llb::value_t __convert_any(llb::function_t & f, const llb::value_t & v,
                                                        xil_type_t from, xil_type_t to)
        {
            __num_t nf = __conv_num_of(from), nt = __conv_num_of(to);
            if (!nf.valid || !nt.valid)
                return llb::value_t { };

            if (v.type != nf.ll)
                return llb::value_t { };

            if (from == to)
                return v;

            if (nf.is_float)
            {
                if (nt.is_float)
                    return nt.bits == nf.bits? v
                        : f.cast(nt.bits > nf.bits? "fpext" : "fptrunc", v, nt.ll);

                return f.cast(nt.is_signed? "fptosi" : "fptoui", v, nt.ll);
            }

            if (nt.is_float)
                return f.cast(nf.is_signed? "sitofp" : "uitofp", v, nt.ll);

            if (nt.bits == nf.bits)
                return v;

            return f.cast(nt.bits > nf.bits? (nf.is_signed? "sext" : "zext") : "trunc",
                          v, nt.ll);
        }

        // The LLVM type of a xil type that is a value of an unmanaged type (the content of a pointer), empty if it is not.
        std::string __ll_of_content(xil_type_t xt)
        {
            if (xt == xil_type_t::arch_uint)
                return "ptr";

            __num_t n = __conv_num_of(xt);
            return n.valid? n.ll : std::string();
        }

        // Makes an identifier part: [A-Za-z0-9_] only.
        std::string __ident(const std::string & s)
        {
            std::string r;
            for (char c : s)
                r += (std::isalnum((unsigned char)c) || c == '_')? c : '_';

            return r;
        }

        //-------- ---------- ---------- ---------- ----------

        // The generator.
        // The type that is the template of the current generic type (Box<T>), or a class that is nested
        // in it (the state of an iterator), is the one of the instance that runs.
        // The value of an integer type that is wider than the type that it is stored to, cut to it; the others are as they are.
        static llb::value_t __narrow_integer(llb::function_t & f, llb::value_t v, const std::string & target)
        {
            auto bits = [](const std::string & type) -> int {
                if (type == "i64") return 64;
                if (type == "i32") return 32;
                if (type == "i16") return 16;
                if (type == "i8")  return 8;
                return 0;
            };

            int from = bits(v.type), to = bits(target);
            if (from > to && to > 0)
                return f.cast("trunc", v, target);

            return v;
        }

        static rt_type_t * __current_instance_of(rt_type_t * type, rt_type_t * host_type,
                                                 assembly_analyzer_t & analyzer)
        {
            if (type == nullptr || host_type->get_kind() != rt_type_kind_t::generic
                    || !is_general(type) || !((rt_general_type_t *)type)->is_generic_template())
                return type;

            rt_generic_type_t * host = (rt_generic_type_t *)host_type;
            if (!is_host_type_template(type, host->template_))
                return type;

            if (type == (rt_type_t *)host->template_)
                return host_type;

            return analyzer.to_generic_type((rt_general_type_t *)type);
        }

        class __generator_t
        {
        public:

            // Constructor.
            // `denied` has the methods that only Method.Invoke needs and that could not be generated
            // by a former try (see generate_ir): they have a body that traps, and no invoker.
            __generator_t(rt_context_t & ctx, const std::set<string_t> & denied, unit_options_t * unit = nullptr, trim_options_t * trim = nullptr)
                : __env(ctx.memory, ctx.rpool, ctx.assemblies), __module("april"), __denied(denied), __unit(unit), __trim(trim)
            { }

            // Thrown when a method that only Method.Invoke needs could not be generated: the module is
            // made again without it.
            struct retry_t { string_t method; };

            // Generates the module text.
            // Makes the module; the text is __module.str() (or its buckets).
            void generate();
            llb::module_t & module() { return __module; }
            bool reflects_by_name() const { return __reflects_by_name; }

        private:

            // A method to generate.
            struct __fn_t
            {
                // The method: a general method, or a generic method (a method of a generic
                // type, or a generic method), which is generated for its type arguments.
                rt_method_base_t *          base;
                rt_method_t *               method;         // The method (the template).
                std::unique_ptr<generic_param_manager_t> gp_mgr;    // Of a generic method.

                std::string                 name;           // Function name in IR.
                string_t                    display;        // For messages.

                std::vector<std::string>    param_types;    // LLVM types.
                std::vector<rt_type_t *>    param_rt_types;
                std::string                 ret_type;       // LLVM type, "void" for none.

                // A struct result is written to an address that the caller passes as the
                // first (hidden) parameter: ret_type is void then.
                bool                        returns_struct = false;

                // The arguments of a pack (T ... items) are the params from pack_start.
                int                         pack_start = -1;
                int                         pack_count = 0;

                bool                        queued = false;

                // Only Method.Invoke needs the function: the method that made it needed (itself for
                // the first of them), null for the functions that the program calls.
                __fn_t *                    origin = nullptr;

                // The function is not generated: it traps (a former try failed).
                bool                        denied = false;
            };

            executor_env_t          __env;
            llb::module_t           __module;
            std::set<string_t>      __denied;
            trim_options_t *        __trim = nullptr;           // What is not trimmed, and the answer about the reflection by name (null: all is trimmed).
            bool                    __reflects_by_name = false; // Method.Invoke, GetMethod ... : what the program uses by name must be there.
            unit_options_t *        __unit = nullptr;           // A precompiled unit that is made or used (null: none).
            bool                    __invoke_phase = false;     // The functions of Invoke are made.
            bool                    __uses_trap = false;        // llvm.trap

            std::map<rt_method_base_t *, std::unique_ptr<__fn_t>>   __fns;
            std::deque<__fn_t *>    __queue;
            std::set<std::string>   __used_libfuncs;
            size_t                  __fn_index = 0;

            // The names that were given by __stable_name: name -> identity.
            std::map<std::string, std::string>  __stable_names;
            std::map<rt_type_t *, std::string>  __iface_names;

            // Returns the name of a thing of the program: `prefix` + the hash of what it is (the same thing has the same name
            // in every build, whatever else the program has) + `.suffix`. A hash that is the one of another thing takes the
            // next name; the same thing is given the same name again only when `share`.
            std::string __stable_name(const std::string & prefix, const std::string & identity, const std::string & suffix = std::string(), bool share = false)
            {
                std::string base = prefix + llb::stable_hash(identity);

                for (int k = 0;; k++)
                {
                    std::string name = (k == 0? base : base + "_" + std::to_string(k)) + (suffix.empty()? "" : "." + suffix);
                    auto it = __stable_names.emplace(name, identity);

                    if (it.second || (share && it.first->second == identity))
                        return name;
                }
            }
            bool                    __uses_memcpy = false;
            bool                    __uses_memset = false;

            // The intrinsics of the arithmetic that raises on overflow, with their integer types:
            // llvm.sadd.with.overflow.i32 -> i32 .
            std::map<std::string, std::string> __overflow_intrinsics;
            bool                    __uses_trunc = false;       // llvm.trunc.f64
            bool                    __uses_invoke_free = false; // april_native_invoke_free

            // The functions of the numbers that are called without the runtime (see __emit_math_call): the name of the function that
            // the program declares and calls, and the count of its params (all of them are Double).
            std::map<std::string, int>  __math_symbols;
            bool                    __uses_new_object = false;

            // The objects that hold the static fields of types: a global of each, which is
            // a root and is allocated before the entry point.
            struct __static_data_t { std::string global, desc; int64_t size; };
            std::map<rt_type_t *, __static_data_t> __static_data_map;

            // The delegates of virtual methods are bound to the implementation of the
            // instance: the virtual offset of the method that a method info stands for.
            std::map<std::string, int>  __virtual_delegate_offsets;

            // Virtual calls. The classes that are instantiated get a type descriptor
            // (see native_abi.h); the functions it holds are found once all call sites
            // are known: the offsets of the virtual methods and the interface methods
            // that are called.
            struct __class_t
            {
                rt_type_t *             type;
                std::string             name;           // The descriptor in IR.
                std::map<int, __fn_t *> vfunctions;     // virtual offset -> function
                std::map<std::pair<size_t, int>, __fn_t *> ifunctions;  // (interface, offset)
                std::map<size_t, __fn_t *> gfunctions;  // generic site -> function

                // The class is only the Type that the reflection of a type refers to: it has no
                // objects, its descriptor has the names and the tables of reflection, but no
                // functions.
                bool                    meta_only = false;

                // The class is the type of an array (Int32[], Int32[,]): it has the functions of the
                // class of Array<T> (they are the same), the name, and the key of its own.
                __class_t *             alias = nullptr;
            };

            // A virtual call of a generic method (or a call by an interface): the function that
            // runs is the method of the object with the generic arguments of the call, it is
            // generated for them. The functions are rows of the interface table of the class, their key is the one of the site
            // (so that the descriptors do not depend on the number of the sites of the program).
            struct __generic_site_t
            {
                rt_type_t *                 declared;       // The type of the method called.
                int                         offset;         // The virtual offset, or of the interface.
                bool                        is_interface;
                size_t                      interface_index;
                std::vector<rt_type_t *>    atypes;
                std::string                 symbol;         // The key of the site, a global: the tables find the function by it.
            };

            std::vector<__generic_site_t>              __generic_sites;

            std::vector<std::unique_ptr<__class_t>>    __classes;
            rt_reflection_t                            __reflection { __env };
            bool                                       __uses_reflection = false;
            bool                                       __uses_field_access = false;
            bool                                       __uses_new_array = false;       // Reflection_NewArray: any array type may be made.
            bool                                       __uses_enum_number = false;

            // The search of the members by name: the runtime functions that use the indexes.
            bool                                       __uses_find_member = false;
            size_t                                     __made_count = 0;    // functions made (for the progress)
            std::map<std::string, std::vector<rt_type_t *>> __assembly_types;   // A unit: the types that its assemblies list (Assembly.GetTypes).
            bool                                       __uses_thread_static = false;
            bool                                       __uses_poll = false;        // The jumps that go back are safepoints.
            bool                                       __uses_thread_start = false;
            __fn_t *                                   __callback_fn = nullptr;

            // Method.Invoke: the methods of the types of the program are generated, with the
            // functions that call them (one for each shape of signature).
            bool                                       __uses_invoke = false;

            // The attributes: the tables of the attributes of the members, and the constructors
            // that make them.
            bool                                       __uses_attributes = false;
            std::set<void *>                           __attributes_done;
            std::map<void *, std::string>              __attribute_tables;
            std::string __attributes_of(void * key, const std::string & owner);
            rt_reflect_member_t * __named_member_of(rt_type_t * type, const rt_char_t * name);
            void __encode_attribute_value(const cvalue_t & value, rt_type_t * type,
                        int64_t value_kind, int64_t size, uint64_t * bits, std::string * text);

            // What an argument is, when the parameter is not a number or a string (Object, Type).
            struct __attribute_extra_t
            {
                int64_t     kind = 0;
                int64_t     size = 0;
                std::string type = "null";
            };

            bool __encode_attribute_argument(rt_assembly_t * assembly, assembly_analyzer_t & analyzer,
                    rt_attribute_argument_t * argument, rt_type_t * param_type, int64_t value_kind,
                    int64_t size, uint64_t * bits, std::string * text, __attribute_extra_t * extra);
            rt_reflect_member_t * __constructor_member_of(rt_method_base_t * constructor);
            std::string __text_global_of(const rt_char_t * s, bool as_object = false);
            std::set<rt_method_base_t *>               __invoke_tried;
            std::map<std::string, std::string>         __shape_thunks;
            __fn_t * __invoker_fn_of(rt_reflect_member_t * member);
            std::string __shape_thunk_of(__fn_t & fn);
            std::string __interface_key_of(rt_type_t * type);
            bool __is_interface_member(rt_reflect_member_t * m);

            // The class of a number that a method returns is boxed by the runtime: it is a class of
            // the program, with its functions.
            void __promote_result_class(rt_reflect_member_t * m)
            {
                rt_type_t * type = (rt_type_t *)m->type;
                if (m->value_kind != (int64_t)rt_reflect_value_kind_t::value || type == nullptr
                        || (type->get_kind() != rt_type_kind_t::general
                            && type->get_kind() != rt_type_kind_t::generic))
                    return;

                try
                {
                    type->pre_new(__env);
                    __descriptor_of(type);
                }
                catch (const error_t &)
                {
                }
            }
            bool __queue_invokable();
            void __give_up(__fn_t * failed);
            bool __is_delegate_invoke(__fn_t & fn);
            void __emit_delegate_invoke(__fn_t & fn);
            std::map<rt_reflect_member_t *, std::string> __reflect_members;
            std::set<std::string>                      __array_block_names;
            std::string __meta_descriptor_of(rt_type_t * type);
            std::string __static_data_global_of(rt_type_t * type);
            std::string __reflect_member_of(rt_reflect_member_t * member, const std::string & path = std::string());
            std::string __member_identity(rt_reflect_member_t * member);
            std::map<rt_reflect_member_t *, std::string>    __member_identities;
            std::set<std::string>                           __reflect_emitted;
            std::string __reflect_meta_of(__class_t & c);
            std::map<rt_type_t *, __class_t *>         __class_of;
            std::set<std::pair<rt_type_t *, int>>      __virtual_sites;     // (declaring type, offset)
            std::vector<rt_type_t *>                   __interfaces;
            std::set<std::pair<size_t, int>>           __interface_sites;   // (interface, offset)
            bool                                       __uses_find_interface = false;
            bool                                       __uses_cast = false;
            bool                                       __uses_arrays = false;

            // The functions that delegates call, with the signature (instance, arguments...):
            // a static method gets a thunk that ignores the instance.
            std::map<__fn_t *, std::string>            __thunks;

            // The functions of the virtual tables of the primitive types (Int32.ToString): the
            // object that is boxed is the reference, the function takes the value as `this`.
            std::map<__fn_t *, std::string>            __unbox_thunks;

            // Functions ----------

            // Returns the function of a method, queues it for generation.
            __fn_t * __function_of(rt_method_base_t * method);

            // A trimmed program whose code (not the one of System) calls what finds members by name (Type.GetMethod, Method.Invoke ...): it may not have what it
            // looks for. The display is `Result Class.Member(parameters)`.
            void __note_reflection(const __fn_t & caller, const __fn_t & callee)
            {
                if (__trim == nullptr || __trim->all_roots || __reflects_by_name)
                    return;

                if (__narrow(caller.method->get_assembly()->get_name().c_str()) == "System")
                    return;

                std::string text = __narrow(callee.display.c_str());
                size_t open = text.find('(');
                size_t space = text.rfind(' ', open == std::string::npos? text.size() : open);
                size_t from = space == std::string::npos? 0 : space + 1;
                std::string name = text.substr(from, open == std::string::npos? std::string::npos : open - from);
                size_t dot = name.find('.');
                if (dot == std::string::npos)
                    return;

                std::string host = name.substr(0, dot), member = name.substr(dot + 1);
                bool reflection = host == "Type" || host == "Method" || host == "Field" || host == "Property" || host == "Event" || host == "Assembly" || host == "Activator";
                bool by_name = member.compare(0, 3, "Get") == 0 || member == "Invoke" || member == "SetValue" || member == "Load" || member == "CreateInstance";
                if (member == "GetAttributes" || member == "GetName" || member == "GetHashCode" || member == "GetType" || member == "GetEnumerator")
                    by_name = false;

                if (reflection && by_name)
                    __reflects_by_name = true;
            }

            // The analyzer of the body of a function: it resolves the generic parameters.
            assembly_analyzer_t __analyzer_of(__fn_t & fn);

            // Computes the signature of a method.
            void __read_signature(__fn_t & fn);

            // Maps a runtime type to an LLVM type, or throws.
            std::string __ll_type_of(rt_type_t * type);
            static std::string __block_type_of(size_t size);

            // Maps a runtime type to a xil type.
            xil_type_t __xil_type_of(rt_type_t * type);

            // Generates the body of a function.
            void __emit(__fn_t & fn);

            // Emits the call of a runtime library function.
            // The call of a function of a dynamic library of C ([DllImport]): the descriptor is a global of the program, the call goes to the runtime
            // (see april_native_dllimport); the error (0 none) is in `error`.
            llb::value_t __emit_dllimport_call(llb::function_t & f, __fn_t & callee, const rtlib::native_call_description_t & description,
                                               const std::vector<llb::value_t> & args, llb::value_t * error);
            std::map<std::string, std::string>         __dllimports;
            bool                                       __exc_message_declared = false;
            bool                                       __dllimport_declared = false;
            llb::value_t __emit_libfunc_call(llb::function_t & f, __fn_t & caller,
                                    __fn_t & callee, const std::vector<llb::value_t> & args);

            // Whether a function of the runtime is declared [Internal(ParallelSafe = true)]: the threads call it at the same time, without
            // the lock of the runtime.
            bool __is_parallel_safe(rt_method_t * method);

            // The functions of the numbers (Math_Sin, Math_Sqrt, Math_DoubleToBits ...) are not calls of the runtime: they are the
            // instructions of the processor, or the functions of the C library. A call of the runtime takes the lock of the runtime
            // (one thread at a time): the threads that call Math.Sin in a loop would wait for each other. Returns whether the
            // function is one of them.
            bool __emit_math_call(llb::function_t & f, const std::string & name,
                                  const std::vector<llb::value_t> & args, llb::value_t & result);

            // Returns the type descriptor of a class (generated at the end).
            const std::string & __descriptor_of(rt_type_t * type);

            // Returns the name of the function a delegate to the method calls.
            std::string __delegate_target_of(rt_method_base_t * method);

            // Returns the index of an interface in __interfaces.
            size_t __interface_index(rt_type_t * interface_type);

            // What a type is, for the names that are made of it: its assembly and its full name (the arguments of a generic type are in it).
        std::string __type_identity(rt_type_t * type)
        {
            std::string kind = std::to_string((int)type->get_kind());
            rt_assembly_t * assembly = nullptr;

            try
            {
                assembly = type->get_assembly();
            }
            catch (...)
            {
            }

            return kind + "|" + (assembly != nullptr? __narrow(assembly->get_name().c_str()) : std::string()) + "|"
                 + __narrow(type->get_full_name(__env).c_str());
        }

        // The symbol of the key of an interface.
        std::string __iface_symbol(size_t index)
        {
            rt_type_t * type = __interfaces.at(index);

            auto it = __iface_names.find(type);
            if (it == __iface_names.end())
            {
                std::string identity = __type_identity(type);
                it = __iface_names.emplace(type, "@" + __stable_name("april.iface.", identity)).first;
            }

            return it->second;
        }

        // The group of the definitions of a type (see llb::module_t::set_group).
        std::string __group_of_type(rt_type_t * type)
        {
            return "t" + llb::stable_hash(__type_identity(type));
        }

        // Finds the functions of the descriptors; returns whether something was added.
            bool __resolve_virtuals();

            // Emits the type descriptors.
            void __emit_descriptors();
            std::string __reflection_class_symbol(const char_t * class_name);
            bool __is_reflection_class(rt_type_t * type);
            bool __reflection_classes_added = false;

            // The classes that have a destructor: the function that runs the destructors of an object (its class, then its base
            // classes) is given to the runtime when the object is made. The functions are defined with the descriptors.
            struct __finalizer_t
            {
                std::string             name;
                std::vector<__fn_t *>   functions;
            };

            std::map<rt_type_t *, __finalizer_t>       __finalizers;
            bool                                       __uses_finalizers = false;

            // Returns the name of the function that runs the destructors of the objects of a class, or "" when it has none.
            std::string __finalizer_of(rt_type_t * type);

            // Returns the symbol of a function in the virtual table of a class: the function, or the
            // function that takes the value from the boxed object when `this` is a value.
            std::string __virtual_symbol_of(__fn_t * fn);

            // Emits `main` and the initializer of the library functions.
            void __emit_main(__fn_t & entry);

            std::vector<__fn_t *>                      __static_constructors;      // Of the libraries, run before the entry point.

            // The name of the global that holds a library function pointer.
            static std::string __libfunc_global(const std::string & name)
            {
                return "lf." + __ident(name);
            }
        };

        //-------- ---------- ---------- ---------- ----------

        // Maps a runtime type to an LLVM type, or throws.
        std::string __generator_t::__ll_type_of(rt_type_t * type)
        {
            if (type == nullptr)
                return "void";

            switch (type->get_vtype(__env))
            {
                case vtype_t::int8_:
                case vtype_t::uint8_:   return "i8";
                case vtype_t::int16_:
                case vtype_t::uint16_:  return "i16";
                case vtype_t::int32_:
                case vtype_t::uint32_:  return "i32";
                case vtype_t::int64_:
                case vtype_t::uint64_:  return "i64";
                case vtype_t::float_:   return "float";
                case vtype_t::double_:  return "double";
                case vtype_t::bool_:    return "i8";
                case vtype_t::char_:    return "i16";
                case vtype_t::arch_int_:
                case vtype_t::arch_uint_:   return __host_ll;
                case vtype_t::ptr_:
                case vtype_t::string_:  return "ptr";       // A string is a const char_t *.
                case vtype_t::void_:    return "void";

                case vtype_t::mobject_:
                    // Class instances are references; a struct is a block of bytes with
                    // the layout of the interpreter.
                    if (is_ref_type(type->get_ttype(__env)))
                        return "ptr";

                    if (type->get_ttype(__env) == ttype_t::struct_)
                        return __block_type_of(type->get_size(__env));

                    break;

                default:
                    break;
            }

            throw _ED(__e_t::unsupported_type, type->get_name(__env));
        }

        // The type of a block of bytes that holds a struct. A pointer in it must stay a word when the
        // block is passed by value: LLVM splits an array to its elements, the bytes of a pointer
        // would be apart, and the collector (that looks for words) would not find the object.
        std::string __generator_t::__block_type_of(size_t size)
        {
            if (size > 0 && size % sizeof(void *) == 0)
                return "[" + std::to_string(size / sizeof(void *)) + " x i64]";

            return "[" + std::to_string(size) + " x i8]";
        }

        // Maps a runtime type to a xil type.
        xil_type_t __generator_t::__xil_type_of(rt_type_t * type)
        {
            // Instances of classes (also of generic ones) are references.
            if (is_ref_type(type->get_ttype(__env)))
                return xil_type_t::object;

            switch (type->get_vtype(__env))
            {
                case vtype_t::int8_:    return xil_type_t::int8;
                case vtype_t::uint8_:   return xil_type_t::uint8;
                case vtype_t::int16_:   return xil_type_t::int16;
                case vtype_t::uint16_:  return xil_type_t::uint16;
                case vtype_t::int32_:   return xil_type_t::int32;
                case vtype_t::uint32_:  return xil_type_t::uint32;
                case vtype_t::int64_:   return xil_type_t::int64;
                case vtype_t::uint64_:  return xil_type_t::uint64;
                case vtype_t::float_:   return xil_type_t::float_;
                case vtype_t::double_:  return xil_type_t::double_;
                case vtype_t::bool_:    return xil_type_t::int8;
                case vtype_t::char_:    return xil_type_t::uint16;
                case vtype_t::arch_int_:    return xil_type_t::arch_int;
                case vtype_t::arch_uint_:   return xil_type_t::arch_uint;
                case vtype_t::ptr_:     return xil_type_t::arch_uint;
                case vtype_t::string_:  return xil_type_t::object;
                case vtype_t::mobject_: return xil_type_t::object;
                default:                return xil_type_t::empty;
            }
        }

        // Computes the signature of a method.
        void __generator_t::__read_signature(__fn_t & fn)
        {
            rt_method_t * method = fn.method;
            rt_type_t * host_type = fn.base->get_host_type();

            assembly_analyzer_t analyzer = __analyzer_of(fn);

            // `this` is the first argument of an instance method.
            if (!((decorate_value_t)(*method)->decorate).is_static)
            {
                // The address of a struct, the value of a primitive type (e.g. Boolean).
                std::string this_type = __ll_type_of(host_type);

                fn.param_rt_types.push_back(host_type);
                fn.param_types.push_back(this_type[0] == '['? "ptr" : this_type);
            }

            method->get_assembly()->each_params((*method)->params,
                [&](int index, mt_param_t & mt_param) {

                    // A ref / out argument is the address of a variable.
                    bool is_addr = is_addr_param(mt_param.param_type);

                    // A pack (T ... items) is the arguments of its types, one by one.
                    if (mt_param.param_type == param_type_t::extends)
                    {
                        fn.pack_start = (int)fn.param_types.size();

                        analyzer.each_extend_params((*method)->params.at(index), [&](rt_type_t * type) {
                            fn.param_rt_types.push_back(type);
                            fn.param_types.push_back(__ll_type_of(type));
                            fn.pack_count++;
                            return true;
                        });

                        return true;
                    }

                    if (mt_param.param_type != param_type_t::default_ && !is_addr
                            && mt_param.param_type != param_type_t::params)
                    {
                        throw _ED(__e_t::unsupported_method, fn.display,
                                  _T("ref / out / params / extends arguments"));
                    }

                    rt_type_t * type = analyzer.get_type(mt_param.type);
                    if (type == nullptr)
                        throw _ED(__e_t::unsupported_type, _T("(unresolved argument type)"));

                    fn.param_rt_types.push_back(type);
                    fn.param_types.push_back(is_addr? "ptr" : __ll_type_of(type));

                    return true;
                }
            );

            fn.ret_type = __ll_type_of(fn.base->get_return_type(__env));
            if (fn.ret_type[0] == '[')
            {
                fn.returns_struct = true;
                fn.ret_type = "void";
            }
        }

        // Returns the function of a method, queues it for generation.
        __generator_t::__fn_t * __generator_t::__function_of(rt_method_base_t * base)
        {
            auto it = __fns.find(base);
            if (it != __fns.end())
                return it->second.get();

            std::unique_ptr<__fn_t> fn(new __fn_t());
            fn->base = base;

            switch (base->this_type())
            {
                case rt_member_type_t::general:
                    fn->method = static_cast<rt_method_t *>(base);
                    break;

                case rt_member_type_t::generic: {
                    rt_generic_method_t * generic = static_cast<rt_generic_method_t *>(base);
                    fn->method = generic->template_;

                    assembly_analyzer_t analyzer = to_analyzer(__env, fn->method->get_host_type());
                    fn->gp_mgr.reset(new generic_param_manager_t(analyzer, generic));
                }   break;

                default:
                    throw _ED(__e_t::unsupported_method, base->to_string(__env, true),
                              _T("a dynamic method"));
            }

            fn->display = base->to_string(__env, true);

            fn->denied  = __denied.count(fn->display) > 0;
            fn->name    = __stable_name("april.m", __narrow(fn->method->get_assembly()->get_name().c_str()) + "|" + __narrow(fn->display.c_str()),
                                        __ident(__narrow(base->get_name().c_str())));

            // APRIL_IR_MAP=file: the index of every function and the assembly of its method are written (to see which
            // assembly makes the IR big).
            if (const char * map = std::getenv("APRIL_IR_MAP"))
            {
                static std::ofstream out(map, std::ios::binary);
                out << fn->name << " " << __narrow(fn->method->get_assembly()->get_name().c_str()) << "\n";
            }

            __read_signature(*fn);

            __fn_t * p = fn.get();
            __fns[base] = std::move(fn);

            return p;
        }

        // The analyzer of the body of a function: it resolves the generic parameters.
        assembly_analyzer_t __generator_t::__analyzer_of(__fn_t & fn)
        {
            rt_type_t * host_type = fn.base->get_host_type();
            return to_analyzer(__env, host_type, fn.gp_mgr.get());
        }

        //-------- ---------- ---------- ---------- ----------

        // Emits the call of a function of a dynamic library of C.
        llb::value_t __generator_t::__emit_dllimport_call(llb::function_t & f, __fn_t & callee,
                const rtlib::native_call_description_t & description, const std::vector<llb::value_t> & args, llb::value_t * error)
        {
            if (!__dllimport_declared)
            {
                __module.declare(APRIL_NATIVE_SYM_DLLIMPORT, "i32", { "ptr", "ptr" });
                __dllimport_declared = true;
            }

            std::string key = description.library + "|" + description.entry + "|" + description.signature + "|" + (description.utf16? "w" : "n");

            auto found = __dllimports.find(key);
            if (found == __dllimports.end())
            {
                std::string symbol = "@" + __stable_name("april.dllimport.", key);

                llb::value_t library = __module.add_cstring(description.library);
                llb::value_t entry = __module.add_cstring(description.entry);
                llb::value_t signature = __module.add_cstring(description.signature);

                __module.add_global_line(symbol + " = global { ptr, ptr, i64, ptr, ptr } { ptr " + library.text + ", ptr " + entry.text
                                         + ", i64 " + (description.utf16? "1" : "0") + ", ptr " + signature.text + ", ptr null }");

                found = __dllimports.insert({ key, symbol }).first;
            }

            size_t units = std::max<size_t>(1, args.size());
            llb::value_t block = f.alloca_entry(llb::types::array(units, llb::types::i64), "args");

            for (size_t k = 0; k < args.size(); k++)
                f.store(args[k], f.gep_bytes(block, (int64_t)(k * sizeof(uint64_t))));

            *error = f.call("i32", APRIL_NATIVE_SYM_DLLIMPORT, { llb::value_t { llb::types::ptr, found->second }, block });

            if (callee.ret_type == "void")
                return llb::value_t { };

            return f.load(callee.ret_type, block);      // The result is in the first unit.
        }

        // Emits the call of a runtime library function: the arguments go to a block of
        // 8 byte units, with the layout of the interpreter's stack (see native_abi.h).
        bool __generator_t::__emit_math_call(llb::function_t & f, const std::string & name,
                                             const std::vector<llb::value_t> & args, llb::value_t & result)
        {
            // The bits of the numbers: the same bytes, seen as another type. A Single is given as a Double (see rtlib/math.cpp).
            if (name == "Math_DoubleToBits")
            {
                result = f.cast("bitcast", args.at(0), "i64");
                return true;
            }

            if (name == "Math_DoubleFromBits")
            {
                result = f.cast("bitcast", args.at(0), "double");
                return true;
            }

            if (name == "Math_SingleToBits")
            {
                result = f.cast("bitcast", f.cast("fptrunc", args.at(0), "float"), "i32");
                return true;
            }

            if (name == "Math_SingleFromBits")
            {
                result = f.cast("fpext", f.cast("bitcast", args.at(0), "float"), "double");
                return true;
            }

            // The functions that are an instruction of the processor (or are made by few of them): the intrinsics of LLVM (their results are
            // exact: the same whatever the code that makes them is); the others are made by the functions that the runtime calls (std::sin: the
            // library of C that the runtime is made with: the results of the interpreter and of the programs are the same), without its lock.
            static const struct { const char * name; const char * symbol; int params; } functions[] = {
                { "Math_Sqrt",      "llvm.sqrt.f64",        1 },
                { "Math_Floor",     "llvm.floor.f64",       1 },
                { "Math_Ceiling",   "llvm.ceil.f64",        1 },
                { "Math_Truncate",  "llvm.trunc.f64",       1 },
                { "Math_Round",     "llvm.nearbyint.f64",   1 },
                { "Math_CopySign",  "llvm.copysign.f64",    2 },
                { "Math_Fma",       "llvm.fma.f64",         3 },

                { "Math_Pow",       APRIL_NATIVE_MATH_PREFIX "pow",         2 },
                { "Math_Sin",       APRIL_NATIVE_MATH_PREFIX "sin",         1 },
                { "Math_Cos",       APRIL_NATIVE_MATH_PREFIX "cos",         1 },
                { "Math_Tan",       APRIL_NATIVE_MATH_PREFIX "tan",         1 },
                { "Math_Sinh",      APRIL_NATIVE_MATH_PREFIX "sinh",        1 },
                { "Math_Cosh",      APRIL_NATIVE_MATH_PREFIX "cosh",        1 },
                { "Math_Tanh",      APRIL_NATIVE_MATH_PREFIX "tanh",        1 },
                { "Math_Asin",      APRIL_NATIVE_MATH_PREFIX "asin",        1 },
                { "Math_Acos",      APRIL_NATIVE_MATH_PREFIX "acos",        1 },
                { "Math_Atan",      APRIL_NATIVE_MATH_PREFIX "atan",        1 },
                { "Math_Asinh",     APRIL_NATIVE_MATH_PREFIX "asinh",       1 },
                { "Math_Acosh",     APRIL_NATIVE_MATH_PREFIX "acosh",       1 },
                { "Math_Atanh",     APRIL_NATIVE_MATH_PREFIX "atanh",       1 },
                { "Math_Log",       APRIL_NATIVE_MATH_PREFIX "log",         1 },
                { "Math_Log10",     APRIL_NATIVE_MATH_PREFIX "log10",       1 },
                { "Math_Log2",      APRIL_NATIVE_MATH_PREFIX "log2",        1 },
                { "Math_Exp",       APRIL_NATIVE_MATH_PREFIX "exp",         1 },
                { "Math_Exp2",      APRIL_NATIVE_MATH_PREFIX "exp2",        1 },
                { "Math_Cbrt",      APRIL_NATIVE_MATH_PREFIX "cbrt",        1 },
                { "Math_Atan2",     APRIL_NATIVE_MATH_PREFIX "atan2",       2 },
                { "Math_Hypot",     APRIL_NATIVE_MATH_PREFIX "hypot",       2 },
                { "Math_Fmod",      APRIL_NATIVE_MATH_PREFIX "fmod",        2 },
                { "Math_Remainder", APRIL_NATIVE_MATH_PREFIX "remainder",   2 },
                { "Math_NextAfter", APRIL_NATIVE_MATH_PREFIX "nextafter",   2 },
            };

            for (const auto & function : functions)
            {
                if (name != function.name)
                    continue;

                _A((int)args.size() == function.params);

                std::string symbol = function.symbol;
                if (symbol == "llvm.trunc.f64")
                    __uses_trunc = true;
                else
                    __math_symbols[symbol] = function.params;

                result = f.call("double", symbol, args);
                return true;
            }

            return false;
        }

        bool __generator_t::__is_parallel_safe(rt_method_t * method)
        {
            ref_t refs = (*method)->attributes;
            if (refs == ref_t::null)
                return false;

            rt_assembly_t * assembly = method->get_assembly();
            assembly_analyzer_t analyzer(__env, assembly);

            for (ref_t ref : refs)
            {
                rt_attribute_t * attribute = assembly->get_attribute(ref);
                rt_method_base_t * constructor = analyzer.get_method((*attribute)->constructor);
                if (constructor == nullptr || string_t(constructor->get_host_type()->get_name(__env)) != _T("InternalAttribute"))
                    continue;

                for (ref_t arg_ref : (*attribute)->arguments)
                {
                    rt_attribute_argument_t * argument = assembly->get_attribute_argument(arg_ref);
                    if ((*argument)->name_type != argument_name_type_t::field
                            || std::basic_string<rt_char_t>(analyzer.to_cstr((*argument)->name)) != u"ParallelSafe"
                            || (*argument)->value == ref_t::null)
                        continue;

                    cvalue_t value = assembly->get_constant((*argument)->value);
                    if (value.value_type == cvalue_type_t::number)
                        return value.change_type(vtype_t::bool_).number.get_value<bool>();
                }
            }

            return false;
        }

        llb::value_t __generator_t::__emit_libfunc_call(llb::function_t & f, __fn_t & caller,
                            __fn_t & callee, const std::vector<llb::value_t> & args)
        {
            std::string name = __narrow(callee.method->get_name().c_str());

            {
                llb::value_t math;
                if (name.compare(0, 5, "Math_") == 0 && __emit_math_call(f, name, args, math))
                    return math;
            }

            // Assembly.Load: the host loads the code; what the program does with the types is by name.
            if (name.compare(0, 19, "Reflection_Assembly") == 0)
            {
                __uses_reflection = true;
                __uses_find_member = true;
                __uses_invoke = true;
                __reflects_by_name = true;
            }

            // The type of an object is its descriptor, that holds the name of the type after
            // the virtual functions: the number of them is the same for all the classes.
            if (name == "Reflection_GetType")
                return f.load("ptr", f.gep_bytes(args.at(0), -8));

            // The same object: the same reference; the hash code is made by the address (the
            // objects do not move).
            if (name == "Object_ReferenceEquals")
            {
                llb::value_t same = f.icmp("eq", args.at(0), args.at(1));
                return f.cast("zext", same, "i8");
            }

            if (name == "Object_GetHashCode")
            {
                llb::value_t address = f.cast("ptrtoint", args.at(0), "i64");
                llb::value_t shifted = f.binop("lshr", address, llb::const_int("i64", 4));
                llb::value_t hash = f.cast("trunc", shifted, "i32");

                return f.binop("and", hash, llb::const_int("i32", 0x7fffffff));
            }

            // The names follow the virtual functions: the name, then the full name, then the
            // tables of reflection (see native_abi.h).
            if (name == "Reflection_GetTypeName" || name == "Reflection_GetTypeFullName")
            {
                return f.load("ptr", f.gep_bytes(args.at(0), name == "Reflection_GetTypeName"? 32 : 40));
            }

            // The number of a box of an enum: the table of reflection of its type holds the type of the number (the
            // table is after the names, see native_abi.h).
            // A thread runs System.Threading.Thread.__Entry of the program: its function is given to the runtime.
            // A callback runs System.Runtime.InteropServices.Callbacks.Dispatch of the program: its function is given to the runtime.
            if (name == "Callback_Create" && __callback_fn == nullptr)
            {
                rt_general_type_t * callbacks_type = __env.get_core_type(_T("Runtime.InteropServices"), _T("Callbacks"), 0);

                rt_method_base_t * dispatch_method = nullptr;
                callbacks_type->each_method(__env, [&](ref_t, rt_method_base_t * method) {
                    if (string_t(method->get_name()) == _T("Dispatch"))
                    {
                        dispatch_method = method;
                        return false;
                    }

                    return true;
                });

                if (dispatch_method == nullptr)
                    throw _ED(__e_t::unsupported_method, caller.display, _T("Callbacks.Dispatch"));

                __callback_fn = __function_of(dispatch_method);
                if (!__callback_fn->queued)
                {
                    __callback_fn->queued = true;
                    __queue.push_back(__callback_fn);
                }
            }

            if (name == "Thread_Start")
            {
                rt_general_type_t * thread_type = __env.get_core_type(_T("Threading"), _T("Thread"), 0);

                rt_method_base_t * entry_method = nullptr;
                thread_type->each_method(__env, [&](ref_t, rt_method_base_t * method) {
                    if (string_t(method->get_name()) == _T("__Entry"))
                    {
                        entry_method = method;
                        return false;
                    }

                    return true;
                });

                if (entry_method == nullptr)
                    throw _ED(__e_t::unsupported_method, caller.display, _T("Thread.__Entry"));

                __fn_t * entry_fn = __function_of(entry_method);
                if (!entry_fn->queued)
                {
                    entry_fn->queued = true;
                    __queue.push_back(entry_fn);
                }

                __uses_thread_start = true;
                __uses_poll = true;

                return f.call("i64", APRIL_NATIVE_SYM_THREAD_START, {
                    llb::value_t { llb::types::ptr, "@" + entry_fn->name }, args.at(0), args.at(1)
                });
            }

            // The operations of Interlocked are atomic instructions (the threads run in parallel).
            if (name == "Interlocked_Add32" || name == "Interlocked_Add64")
            {
                llb::value_t old = f.atomic_rmw("add", args.at(0), args.at(1));
                return f.binop("add", old, args.at(1));
            }

            if (name == "Interlocked_Exchange32" || name == "Interlocked_Exchange64")
                return f.atomic_rmw("xchg", args.at(0), args.at(1));

            if (name == "Interlocked_CompareExchange32" || name == "Interlocked_CompareExchange64")
                return f.atomic_cmpxchg(args.at(0), args.at(2), args.at(1));

            if (name == "Enum_GetNumber" || name == "Enum_ToString" || name == "Enum_Parse")
            {
                __uses_reflection = true;
                __uses_enum_number = true;

                // The type of the enum: the descriptor of the box, or the Type that is the argument.
                llb::value_t desc = name == "Enum_Parse"? args.at(0) : f.load("ptr", f.gep_bytes(args.at(0), -8));

                llb::value_t table = f.load("ptr", f.gep_bytes(desc, 48));

                if (name == "Enum_ToString")
                    return f.call("ptr", APRIL_NATIVE_SYM_ENUM_TO_STRING, { table, args.at(0) });

                if (name == "Enum_Parse")
                    return f.call("ptr", APRIL_NATIVE_SYM_ENUM_PARSE, { desc, table, args.at(1), args.at(2) });

                return f.call("i64", APRIL_NATIVE_SYM_ENUM_NUMBER, { table, args.at(0) });
            }

            // The arrays that a serializer makes by their types: the table of an array type has the type of its items (+136), whether they have
            // references (+144), and a member that reads and writes an item at the address of it (+152); the size of an item is the size (+104).
            if (name == "Reflection_GetElementType" || name == "Reflection_NewArray" || name == "Reflection_GetArrayLength"
                    || name == "Reflection_GetArrayItem" || name == "Reflection_SetArrayItem")
            {
                __uses_reflection = true;
                __uses_arrays = true;
                __uses_field_access = true;
                __uses_new_array = __uses_new_array || name == "Reflection_NewArray";

                auto meta_at = [&](llb::value_t type) {
                    return f.load("ptr", f.gep_bytes(type, 48));
                };

                if (name == "Reflection_GetElementType")
                    return f.load("ptr", f.gep_bytes(meta_at(args.at(0)), 136));

                if (name == "Reflection_GetArrayLength")
                    return f.call("i32", APRIL_NATIVE_SYM_ARRAY_LENGTH, { args.at(0) });

                if (name == "Reflection_NewArray")
                {
                    llb::value_t meta = meta_at(args.at(0));
                    llb::value_t lengths = f.alloca_entry("[1 x i32]", "lens");
                    f.store(args.at(1), f.gep_bytes(lengths, 0));

                    llb::value_t size = f.load("i64", f.gep_bytes(meta, 104));
                    llb::value_t has_refs = f.cast("trunc", f.load("i64", f.gep_bytes(meta, 144)), "i32");

                    return f.call("ptr", APRIL_NATIVE_SYM_NEW_ARRAY, {
                        size, llb::const_int("i32", 1), lengths, args.at(0), has_refs
                    });
                }

                // The type of an array is the descriptor that is before it (Reflection_GetType).
                llb::value_t array_type = f.load("ptr", f.gep_bytes(args.at(0), -8));
                llb::value_t meta = meta_at(array_type);
                llb::value_t member = f.load("ptr", f.gep_bytes(meta, 152));
                llb::value_t size = f.load("i64", f.gep_bytes(meta, 104));
                llb::value_t at = f.binop("mul", f.cast("sext", args.at(1), "i64"), size);
                llb::value_t address = f.gep(llb::types::i8, args.at(0), at);

                if (name == "Reflection_GetArrayItem")
                    return f.call("ptr", APRIL_NATIVE_SYM_REFLECT_GET, { member, address });

                f.call("void", APRIL_NATIVE_SYM_REFLECT_SET, { member, address, args.at(2) });
                return llb::value_t { };
            }

            // The access to the fields is made by the runtime: it reads the table of the field.
            if (name == "Reflection_CheckFieldAccess")
            {
                __uses_reflection = true;
                __uses_field_access = true;
                return f.call("i32", APRIL_NATIVE_SYM_REFLECT_CHECK,
                              { args.at(0), args.at(1), args.at(2), args.at(3) });
            }

            if (name == "Reflection_CheckInvoke")
            {
                __uses_reflection = true;
                __uses_invoke = true;
                __reflects_by_name = true;
                return f.call("i32", APRIL_NATIVE_SYM_REFLECT_CHECK_INVOKE,
                              { args.at(0), args.at(1), args.at(2) });
            }

            if (name == "Reflection_FindMemberCount" || name == "Reflection_FindMember"
                    || name == "Reflection_FindDefaultConstructor")
            {
                __uses_reflection = true;
                __uses_find_member = true;
                __reflects_by_name = true;

                // The table of the type: at +48 of the descriptor.
                llb::value_t table = f.load("ptr", f.gep_bytes(args.at(0), 48));

                if (name == "Reflection_FindDefaultConstructor")
                    return f.call("ptr", APRIL_NATIVE_SYM_REFLECT_FIND_CTOR, { table });

                if (name == "Reflection_FindMemberCount")
                    return f.call("i32", APRIL_NATIVE_SYM_REFLECT_FIND_COUNT, { table, args.at(1), args.at(2) });

                return f.call("ptr", APRIL_NATIVE_SYM_REFLECT_FIND, { table, args.at(1), args.at(2), args.at(3) });
            }

            if (name == "Reflection_CheckMethod")
            {
                __uses_reflection = true;
                __uses_invoke = true;
                __reflects_by_name = true;
                return f.call("i32", APRIL_NATIVE_SYM_REFLECT_CHECK_METHOD,
                              { args.at(0), args.at(1) });
            }

            if (name == "Reflection_Invoke")
            {
                __uses_reflection = true;
                __uses_invoke = true;
                __reflects_by_name = true;
                return f.call("ptr", APRIL_NATIVE_SYM_REFLECT_INVOKE,
                              { args.at(0), args.at(1), args.at(2) });
            }

            if (name == "Reflection_GetFieldValue")
            {
                __uses_reflection = true;
                __uses_field_access = true;
                return f.call("ptr", APRIL_NATIVE_SYM_REFLECT_GET, { args.at(0), args.at(1) });
            }

            if (name == "Reflection_SetFieldValue")
            {
                __uses_reflection = true;
                __uses_field_access = true;
                f.call("void", APRIL_NATIVE_SYM_REFLECT_SET, { args.at(0), args.at(1), args.at(2) });
                return llb::value_t { };
            }

            // A table of a member has the bit reflect_flag_member in its flags (+24): a type does not.
            if (name == "Reflection_IsMember")
            {
                __uses_reflection = true;
                llb::value_t flags = f.load("i64", f.gep_bytes(args.at(0), 24));
                llb::value_t bit = f.binop("and", f.binop("lshr", flags, llb::const_int("i64", 62)),
                                           llb::const_int("i64", 1));

                return f.cast("trunc", bit, "i32");
            }

            // The attributes: the tables of a member have them (+136), those of a type too (+112); the
            // runtime makes the boxes of the arguments. The objects are made with the size of the
            // class (+104 of the table of the type).
            bool is_attribute = name.compare(0, 23, "Reflection_GetAttribute") == 0;
            bool is_type_attribute = name.compare(0, 27, "Reflection_GetTypeAttribute") == 0;

            if (is_attribute || is_type_attribute || name == "Reflection_NewObject")
            {
                __uses_reflection = true;
                __uses_attributes = true;
                __uses_invoke = true;

                auto meta_of = [&](llb::value_t type) {
                    return f.load("ptr", f.gep_bytes(type, 48));
                };

                if (name == "Reflection_NewObject")
                {
                    __uses_new_object = true;
                    llb::value_t size = f.load("i64", f.gep_bytes(meta_of(args.at(0)), 104));

                    return f.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, { size, args.at(0) });
                }

                llb::value_t attributes = is_type_attribute?
                    f.load("ptr", f.gep_bytes(meta_of(args.at(0)), 112))
                  : f.load("ptr", f.gep_bytes(args.at(0), 136));

                std::string what = name.substr(is_type_attribute? 27 : 23);

                if (what == "Count")
                    return f.call("i32", APRIL_NATIVE_SYM_ATTR_COUNT, { attributes });

                if (what == "Constructor")
                    return f.call("ptr", APRIL_NATIVE_SYM_ATTR_CTOR, { attributes, args.at(1) });

                if (what == "ArgumentCount")
                    return f.call("i32", APRIL_NATIVE_SYM_ATTR_ARG_COUNT, { attributes, args.at(1) });

                if (what == "Argument")
                    return f.call("ptr", APRIL_NATIVE_SYM_ATTR_ARG, { attributes, args.at(1), args.at(2) });

                if (what == "NamedCount")
                    return f.call("i32", APRIL_NATIVE_SYM_ATTR_NAMED_COUNT, { attributes, args.at(1) });

                if (what == "NamedName")
                    return f.call("ptr", APRIL_NATIVE_SYM_ATTR_NAMED_NAME, { attributes, args.at(1), args.at(2) });

                if (what == "NamedValue")
                    return f.call("ptr", APRIL_NATIVE_SYM_ATTR_NAMED_VALUE, { attributes, args.at(1), args.at(2) });
            }

            // The reflection reads the tables (rt_reflect_type_t, rt_reflect_member_t): the
            // functions are loads of their fields.
            if (name.compare(0, 14, "Reflection_Get") == 0)
            {
                auto load_at = [&](const char * ll, llb::value_t base, int64_t offset) {
                    return f.load(ll, f.gep_bytes(base, offset));
                };

                // The table of a type is after the descriptor of it.
                auto meta_of = [&](llb::value_t type) {
                    return f.load("ptr", f.gep_bytes(type, 48));
                };

                // The item of an index in a list of members.
                auto item_at = [&](llb::value_t items, llb::value_t index) {
                    llb::value_t at = f.binop("mul", f.cast("sext", index, "i64"), llb::const_int("i64", 8));
                    return f.load("ptr", f.gep(llb::types::i8, items, at));
                };

                auto list_of = [&](llb::value_t type, int kind) {
                    return load_at("ptr", meta_of(type), 32 + 16 * kind);
                };

                std::string what = name.substr(14);
                __uses_reflection = true;

                if (what == "TypeBase")
                    return load_at("ptr", meta_of(args.at(0)), 0);

                if (what == "TypeFlags")
                    return load_at("i64", meta_of(args.at(0)), 8);

                if (what == "TypeAssembly")
                    return load_at("ptr", meta_of(args.at(0)), 16);

                // The nest types: after the others in the table of a type.
                if (what == "NestedTypeCount")
                    return f.cast("trunc", load_at("i64", meta_of(args.at(0)), 120), "i32");

                if (what == "NestedType")
                    return item_at(load_at("ptr", meta_of(args.at(0)), 128), args.at(1));

                if (what == "MemberCount")
                {
                    llb::value_t at = f.binop("add", f.binop("mul", f.cast("sext", args.at(1), "i64"),
                                                             llb::const_int("i64", 16)),
                                                     llb::const_int("i64", 24));
                    llb::value_t count = f.load("i64", f.gep(llb::types::i8, meta_of(args.at(0)), at));
                    return f.cast("trunc", count, "i32");
                }

                if (what == "Field")                return item_at(list_of(args.at(0), 0), args.at(1));
                if (what == "Method")               return item_at(list_of(args.at(0), 1), args.at(1));
                if (what == "Property")             return item_at(list_of(args.at(0), 2), args.at(1));
                if (what == "Event")                return item_at(list_of(args.at(0), 3), args.at(1));
                if (what == "TypeGenericParameter") return item_at(list_of(args.at(0), 4), args.at(1));

                if (what == "InfoName")             return f.gep_bytes(load_at("ptr", args.at(0), 0), -(int64_t)(rt_string_object_head_size - sizeof(void *)));
                if (what == "InfoDeclaringType")    return load_at("ptr", args.at(0), 8);
                if (what == "InfoType")             return load_at("ptr", args.at(0), 16);
                if (what == "InfoFlags")            return load_at("i64", args.at(0), 24);

                if (what == "PropertyGetter" || what == "EventAdder")
                    return load_at("ptr", args.at(0), 32);

                if (what == "PropertySetter" || what == "EventRemover")
                    return load_at("ptr", args.at(0), 40);

                if (what == "EventRaiser")
                    return load_at("ptr", args.at(0), 80);

                if (what == "ParameterCount")
                    return f.cast("trunc", load_at("i64", args.at(0), 48), "i32");

                if (what == "Parameter")
                    return item_at(load_at("ptr", args.at(0), 56), args.at(1));

                if (what == "GenericParameterCount")
                    return f.cast("trunc", load_at("i64", args.at(0), 64), "i32");

                if (what == "GenericParameter")
                    return item_at(load_at("ptr", args.at(0), 72), args.at(1));
            }

            // The arrays of native programs have their own layout (see native_abi.h):
            // the library functions that read it are replaced.
            if (name.compare(0, 6, "Array_") == 0)
            {
                __uses_arrays = true;

                if (name == "Array_GetLength")
                    return f.call("i32", APRIL_NATIVE_SYM_ARRAY_LENGTH, { args.at(0) });

                if (name == "Array_GetRank")
                    return f.call("i32", APRIL_NATIVE_SYM_ARRAY_RANK, { args.at(0) });

                if (name == "Array_GetLengthOfDimension")
                {
                    return f.call("i32", APRIL_NATIVE_SYM_ARRAY_LENGTH_OF,
                                  { args.at(0), args.at(1) });
                }

                if (name == "Array_GetValue" || name == "Array_SetValue")
                {
                    // Array_GetValue<T>(index, array), Array_SetValue<T>(value, index, array).
                    if (callee.base->this_type() != rt_member_type_t::generic)
                        throw _ED(__e_t::unsupported_libfunc, __wide(name), _T("is not generic"));

                    rt_type_t * element_type = static_cast<rt_generic_method_t *>(callee.base)->atypes[0];
                    std::string ll = __ll_type_of(element_type);
                    if (ll[0] == '[')
                        throw _ED(__e_t::unsupported_type, element_type->get_name(__env));

                    bool get = name == "Array_GetValue";
                    const llb::value_t & index = args.at(get? 0 : 1);
                    const llb::value_t & array = args.at(get? 1 : 2);

                    // The index is among all the elements, whatever the dimension.
                    llb::value_t addr = f.call("ptr", APRIL_NATIVE_SYM_ARRAY_LINEAR, {
                        array, index,
                        llb::const_int("i64", (int64_t)element_type->get_variable_size(__env))
                    });

                    if (get)
                        return f.load(ll, addr);

                    f.store(args.at(0), addr);
                    return llb::value_t { };
                }
            }

            for (const char * unsupported : __metadata_libfuncs)
            {
                if (name == unsupported)
                {
                    throw _ED(__e_t::unsupported_libfunc, string_convert<char, char_t>(name),
                              _T("is not available to native programs yet"));
                }
            }

            if (rtlib::get_libfunc(string_convert<char, char_t>(name)) == nullptr)
                throw _ED(__e_t::unsupported_libfunc, string_convert<char, char_t>(name), _T("does not exist"));

            __used_libfuncs.insert(name);

            size_t units = std::max<size_t>(1, args.size());
            llb::value_t block = f.alloca_entry(llb::types::array(units, llb::types::i64), "args");

            for (size_t k = 0; k < args.size(); k++)
                f.store(args[k], f.gep_bytes(block, (int64_t)(k * sizeof(uint64_t))));

            llb::value_t fp = f.load(llb::types::ptr,
                llb::value_t { llb::types::ptr, "@" + __libfunc_global(name) });

            // The functions that do not use the data of the runtime run without its lock (the threads call them in parallel): they are
            // declared [Internal(ParallelSafe = true)].
            bool lock_free = __is_parallel_safe(callee.method);
            if (lock_free)
                __uses_invoke_free = true;

            f.call("void", lock_free? APRIL_NATIVE_SYM_INVOKE_FREE : APRIL_NATIVE_SYM_INVOKE, { fp, block });

            if (callee.ret_type == "void")
                return llb::value_t { };

            return f.load(callee.ret_type, block);      // The result is in the first unit.
        }

        //-------- ---------- ---------- ---------- ----------

        // Generates the body of a function.
        void __generator_t::__emit(__fn_t & fn)
        {
            // The group of a function: its type; the instances of a generic method (Sort<T> of a static class) are groups of their own.
            {
                std::string group = __group_of_type(fn.base->get_host_type());

                if (fn.base->this_type() == rt_member_type_t::generic)
                {
                    rt_generic_method_t * generic = static_cast<rt_generic_method_t *>(fn.base);
                    std::string identity = group;

                    for (int k = 0; k < generic->atype_count(); k++)
                        identity += "|" + __type_identity(generic->atypes[k]);

                    group = "g" + llb::stable_hash(identity);
                }

                __module.set_group(group);
            }

            // A function that the unit defines: only the signature (the module writes its declaration), the body is not
            // made, so the functions and classes that only it needs are not reached from here either.
            if (__module.is_external(fn.name))
            {
                std::vector<std::pair<std::string, std::string>> unit_params;
                if (fn.returns_struct)
                    unit_params.push_back({ "ptr", "retaddr" });

                for (size_t k = 0; k < fn.param_types.size(); k++)
                    unit_params.push_back({ fn.param_types[k], "p" + std::to_string(k) });

                __module.define(fn.name, fn.ret_type, unit_params);
                return;
            }

            // A function that a former try could not make: only the signature, the body traps.
            if (fn.denied)
            {
                std::vector<std::pair<std::string, std::string>> stub_params;
                if (fn.returns_struct)
                    stub_params.push_back({ "ptr", "retaddr" });

                for (size_t k = 0; k < fn.param_types.size(); k++)
                    stub_params.push_back({ fn.param_types[k], "p" + std::to_string(k) });

                llb::function_t & stub = __module.define(fn.name, fn.ret_type, stub_params);

                __uses_trap = true;
                stub.call("void", "llvm.trap", { });
                stub.unreachable();
                return;
            }

            // Invoke of a delegate has no body that can be made: its calls are expanded inline. The
            // function (Method.Invoke calls it) is made here: it calls the method of the delegate.
            if (__is_delegate_invoke(fn))
            {
                __emit_delegate_invoke(fn);
                return;
            }

            rt_method_t * method = fn.method;
            rt_assembly_t * assembly = method->get_assembly();
            rt_type_t * host_type = fn.base->get_host_type();

            assembly_analyzer_t analyzer = __analyzer_of(fn);

            rt_bytes_t body = assembly->get_method_body(method);
            if (body.bytes == nullptr)
                throw _ED(__e_t::unsupported_method, fn.display, _T("no body (extern / abstract)"));

            method_reader_t reader(body.bytes, body.length, __env.memory);

            // The declarations of local variables, in the order of their identities.
            std::vector<rt_type_t *> local_rt_types;
            reader.each_variable([&](local_variable_defination_t & def) {
                rt_type_t * type = analyzer.get_type(def.type);
                if (type == nullptr)
                    throw _ED(__e_t::unsupported_type, _F(
                        _T("(unresolved local variable type %1% in %2%)"), (int)def.type.extra, fn.display
                    ));

                local_rt_types.push_back(type);
            });

            // Switch tables; protected blocks (try / catch) are not supported yet.
            struct __switch_table_t
            {
                int32_t default_step;
                std::vector<std::pair<int32_t, int32_t>> rows;     // (value, step)
            };

            std::vector<__switch_table_t> switch_tables;
            reader.each_switch_table([&](exec_switch_table_t * table) {
                __switch_table_t t;
                t.default_step = table->default_step;

                for (int k = 0; k < table->row_count; k++)
                    t.rows.push_back({ table->rows[k].value, table->rows[k].step });

                switch_tables.push_back(std::move(t));
            });

            std::vector<method_xil_block_t> xil_blocks;
            reader.each_xil_block([&](method_xil_block_t & block) {
                xil_blocks.push_back(block);
            });

            // The function.
            std::vector<std::pair<std::string, std::string>> params;
            if (fn.returns_struct)
                params.push_back({ "ptr", "retaddr" });

            const size_t hidden = fn.returns_struct? 1 : 0;
            for (size_t k = 0; k < fn.param_types.size(); k++)
                params.push_back({ fn.param_types[k], "p" + std::to_string(k) });

            llb::function_t & f = __module.define(fn.name, fn.ret_type, params);

            // Arguments and locals live in allocas (mem2reg promotes them later).
            struct __slot_t { llb::value_t ptr; std::string type; };
            std::vector<__slot_t> args, locals;
            std::map<std::string, rt_type_t *> marker_types;    // The tuple types of the type infos, by their descriptor.

            for (size_t k = 0; k < fn.param_types.size(); k++)
            {
                llb::value_t slot = f.alloca_entry(fn.param_types[k], "arg");
                f.store(f.param(k + hidden), slot);
                args.push_back({ slot, fn.param_types[k] });
            }

            for (rt_type_t * type : local_rt_types)
            {
                // A local of a generic param that is Void (the place of the result of a call
                // that returns it) has no value: it takes a byte.
                std::string ll_type = __ll_type_of(type);
                if (ll_type == "void")
                    ll_type = "i8";

                locals.push_back({ f.alloca_entry(ll_type, "local"), ll_type });
            }

            // The evaluation stack, symbolically.
            std::vector<llb::value_t> stack;
            bool in_dead_code = false;

            // Checks that a stack value has the LLVM type of a numeric xil type.
            auto expect = [&](llb::value_t v, xil_type_t xt) {
                // A pointer is a 64 bits integer for the arithmetic and the compares of the pointers.
                if (v.type == "ptr" && (xt == xil_type_t::int64 || xt == xil_type_t::uint64
                                        || xt == xil_type_t::arch_int || xt == xil_type_t::arch_uint))
                    v = f.cast("ptrtoint", v, "i64");

                if (__num_of(xt).valid && v.type != __num_of(xt).ll)
                {
                    // A constant of a number type that is narrower is given to a wider operation
                    // (an Int32 literal with an Int64: n % 10000): the interpreter reads it as a
                    // unit of the stack, it is widened here.
                    auto bits = [](const std::string & ll) -> int {
                        return ll == "i8"? 8 : ll == "i16"? 16 : ll == "i32"? 32 : ll == "i64"? 64 : 0;
                    };

                    int from = bits(v.type), to = bits(__num_of(xt).ll);
                    if (from > 0 && to > from && !__num_of(xt).is_float)
                    {
                        return f.cast(__num_of(xt).is_signed? "sext" : "zext", v, __num_of(xt).ll);
                    }
                }

                if (!__num_of(xt).valid || v.type != __num_of(xt).ll)
                {
                    throw _ED(__e_t::bad_stack, fn.display, _F(
                        _T("operand is %1%, not %2%"), __wide(v.type), xt
                    ));
                }

                return v;
            };

            // The offset and the type of a field.
            struct __field_info_t { msize_t offset; rt_type_t * type; xil_type_t xtype; };
            auto field_of = [&](ref_t ref) {
                __field_info_t info;

                // Like the interpreter: the offset and the type depend on the way the
                // field is referenced.
                switch ((mt_member_extra_t)ref.extra)
                {
                    case mt_member_extra_t::internal:
                    case mt_member_extra_t::import: {
                        rt_type_t * field_host = nullptr;
                        rt_field_base_t * field = analyzer.get_field(ref, &field_host);
                        if (field == nullptr || field_host == nullptr || !is_general(field_host))
                            throw _ED(__e_t::unsupported_xil, _T("unresolved field"));

                        rt_general_type_t * general = (rt_general_type_t *)field_host;
                        rt_type_t * owner = general->is_generic_template()?
                                                analyzer.to_generic_type(general) : field_host;

                        // A field of a type of another assembly: the offset is by the ref that the type has, and its type is a ref of that assembly.
                        info.offset = owner->get_field_offset(__env, analyzer.own_field_ref(ref, field_host));

                        assembly_analyzer_t field_analyzer(__env, field_host->get_assembly(), analyzer.gp_manager);
                        rt_type_t * type = field->get_field_type(field_analyzer,
                                                dynamic_cast<rt_generic_type_t *>(host_type));
                        if (type != nullptr && is_general(type)
                                && ((rt_general_type_t *)type)->is_generic_template())
                        {
                            type = analyzer.to_generic_type((rt_general_type_t *)type);
                        }

                        info.type = type;
                    }   break;

                    case mt_member_extra_t::position: {
                        rt_type_t * type = analyzer.get_host_type_by_field_ref(ref);
                        mt_position_field_t * mt = analyzer.current->mt_of_position_field(ref);
                        if (type == nullptr || mt == nullptr
                                || type->get_kind() != rt_type_kind_t::generic)
                        {
                            throw _ED(__e_t::unsupported_xil, _T("unresolved field"));
                        }

                        info.offset = type->get_field_offset(__env, mt->position);
                        info.type = ((rt_generic_type_t *)type)->atypes[mt->position];
                    }   break;

                    case mt_member_extra_t::generic: {
                        rt_type_t * type = analyzer.get_host_type_by_field_ref(ref);
                        mt_generic_field_t * mt = analyzer.current->mt_of_generic_field(ref);
                        if (type == nullptr || mt == nullptr)
                            throw _ED(__e_t::unsupported_xil, _T("unresolved field"));

                        info.offset = type->get_field_offset(__env, mt->template_);

                        rt_type_t * field_host = nullptr;
                        rt_field_base_t * field = analyzer.get_field(ref, &field_host);
                        if (field == nullptr || field_host == nullptr
                                || field_host->get_kind() != rt_type_kind_t::generic)
                        {
                            throw _ED(__e_t::unsupported_xil, _T("unresolved field"));
                        }

                        info.type = field->get_field_type(analyzer, (rt_generic_type_t *)field_host);
                    }   break;

                    default:
                        throw _ED(__e_t::unsupported_xil, _T("field reference"));
                }

                if (info.type == nullptr)
                    throw _ED(__e_t::unsupported_xil, _T("unresolved field type"));

                info.xtype = __xil_type_of(info.type);
                return info;
            };

            // All xils: jumps need to know the position of their targets.
            std::vector<const xil_base_t *> xils;
            reader.each_xil([&](const xil_base_t * xil) { xils.push_back(xil); });

            // APRIL_NATIVE_TRACE=1: prints the xils of every method (for debugging).
            if (std::getenv("APRIL_NATIVE_TRACE") != nullptr)
            {
                std::wcerr << _T("== ") << fn.display << std::endl;
                for (method_xil_block_t & b : xil_blocks)
                    std::wcerr << _T("  block ") << (string_t)b << std::endl;

                for (size_t k = 0; k < xils.size(); k++)
                {
                    std::wcerr << _T("  ") << k << _T(": ")
                               << core::__to_string((const xil_t *)xils[k]) << std::endl;
                }
            }

            // The basic blocks start at jump targets and after jumps. A jump moves
            // `step` xils (labels count) from itself.
            std::map<size_t, std::string> block_labels;
            auto jump_target = [&](size_t index, const jmp_xil_t * jmp) -> size_t {
                int64_t target = (int64_t)index + (int64_t)jmp->step();

                // The end of the method is a place that a jump can go to: the loop that is the last statement (while (true) { .. return x; }) is
                // left by the jump of its condition, that is never taken.
                if (target < 0 || target > (int64_t)xils.size())
                {
                    throw _ED(__e_t::bad_stack, fn.display, _T("jump out of the method"));
                }

                return (size_t)target;
            };

            auto switch_target = [&](size_t index, int32_t step) -> size_t {
                int64_t target = (int64_t)index + (int64_t)step;
                if (target < 0 || target >= (int64_t)xils.size())
                    throw _ED(__e_t::bad_stack, fn.display, _T("switch target out of the method"));

                return (size_t)target;
            };

            for (size_t k = 0; k < xils.size(); k++)
            {
                if (xils[k]->command() != xil_command_t::jmp)
                    continue;

                const jmp_xil_t * jmp = static_cast<const jmp_xil_t *>(xils[k]);
                switch (jmp->model())
                {
                    case xil_jmp_model_t::none:
                    case xil_jmp_model_t::true_:
                    case xil_jmp_model_t::false_:
                        break;

                    case xil_jmp_model_t::switch_:
                        break;

                    case xil_jmp_model_t::leave:
                        // Leaves a protected block: step 0 is a return.
                        if (jmp->step() != 0)
                            block_labels[jump_target(k, jmp)];

                        if (k + 1 < xils.size())
                            block_labels[k + 1];

                        continue;

                    default:
                        throw _ED(__e_t::unsupported_xil, _T("jmp model"));
                }

                if (jmp->model() == xil_jmp_model_t::switch_)
                {
                    if (jmp->tbl() < 0 || jmp->tbl() >= (int32_t)switch_tables.size())
                        throw _ED(__e_t::bad_stack, fn.display, _T("switch table out of range"));

                    const __switch_table_t & t = switch_tables[jmp->tbl()];
                    block_labels[switch_target(k, t.default_step)];
                    for (auto & row : t.rows)
                        block_labels[switch_target(k, row.second)];

                    continue;
                }

                block_labels[jump_target(k, jmp)];
                if (k + 1 < xils.size())
                    block_labels[k + 1];
                else if (jmp->model() != xil_jmp_model_t::none)
                    throw _ED(__e_t::bad_stack, fn.display, _T("a conditional jump ends the method"));
            }

            // The handlers of the blocks are entered from the dispatch of exceptions.
            for (const method_xil_block_t & b : xil_blocks)
            {
                if (b.entry_point >= xils.size())
                    throw _ED(__e_t::bad_stack, fn.display, _T("block entry out of the method"));

                block_labels[b.entry_point];
            }

            for (auto & it : block_labels)
                it.second = f.new_block("bb");

            size_t xil_index = 0;

            auto pop_value = [&](const char * what) {
                if (stack.empty())
                    throw _ED(__e_t::bad_stack, fn.display, what);

                llb::value_t v = stack.back();
                stack.pop_back();
                return v;
            };

            // ---- Exceptions. A thrown exception is stored in a global, and every call
            // checks it on return. The blocks (try / catch / finally) are compiled to
            // ordinary control flow: `dispatch` blocks look for the handler of the pending
            // exception, a finally block returns to the place it was entered from through
            // a selector (see `cont`).
            const size_t block_count = xil_blocks.size();

            // The enclosing block of each block: the first later block that includes it.
            std::vector<int> parent_of(block_count, -1);
            for (size_t p = 0; p < block_count; p++)
            {
                for (size_t q = p + 1; q < block_count; q++)
                {
                    if (xil_blocks[q].xil_start <= xil_blocks[p].xil_start
                            && xil_blocks[q].xil_end >= xil_blocks[p].xil_end)
                    {
                        parent_of[p] = (int)q;
                        break;
                    }
                }
            }

            // The innermost block that contains a xil, -1 for none.
            auto inner_block = [&](size_t index) -> int {
                for (size_t b = 0; b < block_count; b++)
                {
                    if (index >= xil_blocks[b].xil_start && index < xil_blocks[b].xil_end)
                        return (int)b;
                }

                return -1;
            };

            auto entry_label_of = [&](int b) -> std::string {
                return block_labels.at(xil_blocks[b].entry_point);
            };

            // The variable of the pending exception: a program that starts threads has one for each thread, the function
            // `april.exc_slot` (made at the end) tells it; for the others it is a constant that is inlined.
            llb::value_t exception_global = f.call("ptr", "april.exc_slot", { });

            // Finally blocks: the selector of where to go at their end, and the blocks of
            // the `end finally`.
            std::vector<llb::value_t> cont_slots(block_count);
            std::vector<std::vector<std::string>> cont_targets(block_count);     // id - 1
            std::map<size_t, int> end_finally_of;           // xil index -> block

            {
                std::vector<int> open;
                for (size_t k = 0; k < xils.size(); k++)
                {
                    for (size_t b = 0; b < block_count; b++)
                    {
                        if (xil_blocks[b].type == method_xil_block_type_t::finally_
                                && xil_blocks[b].entry_point == k)
                        {
                            open.push_back((int)b);
                        }
                    }

                    if (xils[k]->command() == xil_command_t::smp
                            && static_cast<const smp_xil_t *>(xils[k])->smp() == xil_smp_t::end_finally)
                    {
                        if (open.empty())
                            throw _ED(__e_t::bad_stack, fn.display, _T("end finally outside a finally block"));

                        end_finally_of[k] = open.back();
                        open.pop_back();
                    }
                }
            }

            // The exception that a finally block was entered with: it is not pending while the
            // block runs (the calls in it would check it), and is raised again at the end.
            std::vector<llb::value_t> saved_exception_slots(block_count);

            for (size_t b = 0; b < block_count; b++)
            {
                if (xil_blocks[b].type == method_xil_block_type_t::finally_)
                {
                    cont_slots[b] = f.alloca_entry("i32", "selector");
                    saved_exception_slots[b] = f.alloca_entry("ptr", "saved_exc");
                }
            }

            auto cont_id = [&](int b, const std::string & label) -> int {
                std::vector<std::string> & targets = cont_targets[b];
                for (size_t k = 0; k < targets.size(); k++)
                {
                    if (targets[k] == label)
                        return (int)k + 1;
                }

                targets.push_back(label);
                return (int)targets.size();
            };

            // The dispatch block of a block (-1: the method).
            std::map<int, std::string> dispatch_labels;
            auto dispatch_label = [&](int b) -> std::string {
                auto it = dispatch_labels.find(b);
                if (it == dispatch_labels.end())
                    it = dispatch_labels.emplace(b, f.new_block("dispatch")).first;

                return it->second;
            };

            llb::value_t current_exception;         // The exception of the catch handlers.
            auto current_exception_slot = [&]() {
                if (!current_exception.valid())
                    current_exception = f.alloca_entry("ptr", "exc");

                return current_exception;
            };

            // Where `ret` goes when it passes finally blocks.
            llb::value_t return_slot;
            std::string return_label;

            // Branches to a label running the finally blocks that the jump leaves.
            // `target` is the xil index jumped to, or -1 for a return.
            auto jump_through_finally = [&](size_t index, int64_t target, const std::string & dest) {
                std::vector<int> chain;
                for (int b = inner_block(index); b != -1; b = parent_of[b])
                {
                    const method_xil_block_t & blk = xil_blocks[b];
                    if (blk.type != method_xil_block_type_t::finally_)
                        continue;

                    if (target >= 0 && (uint32_t)target >= blk.xil_start && (uint32_t)target < blk.xil_end)
                        continue;       // The jump stays inside.

                    chain.push_back(b);
                }

                if (chain.empty())
                {
                    f.br(dest);
                    return;
                }

                for (size_t k = 0; k < chain.size(); k++)
                {
                    const std::string & next = k + 1 < chain.size()? entry_label_of(chain[k + 1]) : dest;
                    f.store(llb::const_int("i32", cont_id(chain[k], next)), cont_slots[chain[k]]);
                }

                f.br(entry_label_of(chain[0]));
            };

            // Raises the exception: goes to the handlers of the current position.
            auto raise = [&](const llb::value_t & exception) {
                f.store(exception, exception_global);
                f.br(dispatch_label(inner_block(xil_index)));
            };

            // The values left on the stack by a branch live in slots, one per depth and type:
            // they are stored before the branch and loaded at the start of the target.
            std::map<std::string, std::vector<std::string>> entry_types;
            std::map<std::pair<size_t, std::string>, llb::value_t> stack_slots;

            auto stack_slot = [&](size_t depth, const std::string & type) {
                auto key = std::make_pair(depth, type);
                auto it = stack_slots.find(key);
                if (it == stack_slots.end())
                    it = stack_slots.emplace(key, f.alloca_entry(type, "stk")).first;

                return it->second;
            };

            auto spill = [&](const std::string & label) {
                // A struct that is a value in the stack is an address ("&..."): the address is kept (a struct that is made for the call
                // that follows, before the branch of the argument), the type tells it with a & before it.
                std::vector<std::string> types;
                for (const llb::value_t & v : stack)
                    types.push_back((!v.text.empty() && v.text[0] == '&')? "&" + v.type : v.type);

                auto it = entry_types.find(label);
                if (it == entry_types.end())
                    entry_types[label] = types;
                else if (it->second != types)
                {
                    string_t first, second;
                    for (const std::string & t : it->second) first += __wide(t) + _T(" ");
                    for (const std::string & t : types) second += __wide(t) + _T(" ");

                    throw _ED(__e_t::bad_stack, fn.display, _F(_T("stacks differ at a branch (xil %1%): [%2%] and [%3%]"),
                                                                 xil_index, first, second));
                }

                for (size_t k = 0; k < stack.size(); k++)
                {
                    if (stack[k].text[0] == '&')
                    {
                        f.store(llb::value_t { llb::types::ptr, stack[k].text.substr(1) }, stack_slot(k, "ptr"));
                        continue;
                    }

                    f.store(stack[k], stack_slot(k, stack[k].type));
                }
            };

            // The end of the finally blocks are made at the end.
            std::vector<std::pair<int, std::string>> finally_ends;

            // A `leave.ret` was seen: the return that follows is made in a protected block, and runs the finally blocks. The
            // return of a suspension (an iterator that waits for the next call) has not one: it does not run them.
            bool leave_ret_seen = false;

            // Returns, running the finally blocks that contain the return first.
            auto emit_return = [&]() {
                bool unwinds = leave_ret_seen;
                leave_ret_seen = false;

                llb::value_t v;
                if (fn.ret_type != "void")
                {
                    v = pop_value("return value");
                    v = __fit_to(f, v, fn.ret_type);
                    if (v.type != fn.ret_type)
                    {
                        throw _ED(__e_t::bad_stack, fn.display, _F(
                            _T("return type mismatch: %1% / %2%"), __wide(v.type), __wide(fn.ret_type)
                        ));
                    }
                }

                bool through_finally = false;
                for (int b = inner_block(xil_index); unwinds && b != -1; b = parent_of[b])
                    through_finally = through_finally
                                    || xil_blocks[b].type == method_xil_block_type_t::finally_;

                if (!through_finally)
                {
                    if (fn.ret_type == "void")
                        f.ret();
                    else
                        f.ret(v);

                    return;
                }

                if (fn.ret_type != "void")
                {
                    if (!return_slot.valid())
                        return_slot = f.alloca_entry(fn.ret_type, "retval");

                    f.store(v, return_slot);
                }

                if (return_label.empty())
                    return_label = f.new_block("return");

                jump_through_finally(xil_index, -1, return_label);
            };

            // A catch handler starts with the exception on the stack.
            for (size_t b = 0; b < block_count; b++)
            {
                if (xil_blocks[b].type == method_xil_block_type_t::catch_)
                    entry_types[entry_label_of((int)b)] = { "ptr" };
            }

            // After a call: goes to the handlers when an exception is pending.
            auto check_exception = [&]() {
                llb::value_t pending = f.load("ptr", exception_global);
                llb::value_t c = f.icmp("ne", pending, llb::const_null());
                std::string go_on = f.new_block("aftercall");

                f.cond_br(c, dispatch_label(inner_block(xil_index)), go_on);
                f.set_block(go_on);
            };

            auto zero_of = [&](const std::string & type) -> llb::value_t {
                if (type == "float")
                    return llb::const_float(0.0f);

                if (type == "double")
                    return llb::const_double(0.0);

                if (type == "ptr")
                    return llb::const_null();

                return llb::const_int(type, 0);
            };

            // A cast that fails raises InvalidCastException, like the interpreter does.
            // (raise_runtime is defined below: the cast is made by the lambda after it.)
            // The exceptions that the runtime raises, like the interpreter does: an object of
            // a type of the core library, made without constructor. Leaves the current block.
            auto raise_runtime = [&](const char_t * type_name, const char_t * type_namespace = _T(""), bool with_message = false) {
                rt_type_t * exception_type = __env.get_core_type(type_namespace, type_name, 0);
                if (exception_type == nullptr)
                    throw _ED(__e_t::unsupported_type, string_t(type_name));

                exception_type->pre_new(__env);
                __uses_new_object = true;

                llb::value_t exception = f.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, {
                    llb::const_int("i64", (int64_t)exception_type->get_size(__env)),
                    llb::value_t { llb::types::ptr, "@" + __descriptor_of(exception_type) }
                });

                // The message of the error of a call of C (see april_native_dllimport).
                if (with_message)
                {
                    if (!__exc_message_declared)
                    {
                        __module.declare(APRIL_NATIVE_SYM_EXC_MESSAGE, "void", { "ptr" });
                        __exc_message_declared = true;
                    }

                    f.call("void", APRIL_NATIVE_SYM_EXC_MESSAGE, { exception });
                }

                f.store(exception, exception_global);
                f.br(dispatch_label(inner_block(xil_index)));
            };

            // Continues after a check: `fail` is the condition of the exception.
            auto raise_if = [&](const llb::value_t & fail, const char_t * type_name, const char_t * type_namespace = _T(""), bool with_message = false) {
                std::string raise_block = f.new_block("raise"), go_on = f.new_block("checked");
                f.cond_br(fail, raise_block, go_on);

                f.set_block(raise_block);
                raise_runtime(type_name, type_namespace, with_message);

                f.set_block(go_on);
            };

            auto raise_if_null = [&](const llb::value_t & obj) {
                raise_if(f.icmp("eq", obj, llb::const_null()), CoreType_NullReferenceException);
            };

            // A safepoint, at the jumps that go back: another thread that waits for its turn asks it by a flag.
            auto poll = [&]() {
                __uses_poll = true;

                llb::value_t flag = f.load("ptr", llb::value_t { llb::types::ptr, "@april.yield" });
                llb::value_t requested = f.load_volatile("i8", flag);

                std::string give = f.new_block("safepoint"), go_on = f.new_block("running");
                f.cond_br(f.icmp("ne", requested, llb::const_int("i8", 0)), give, go_on);

                f.set_block(give);
                f.call("void", APRIL_NATIVE_SYM_SAFEPOINT, { });
                f.br(go_on);

                f.set_block(go_on);
            };

            // The address of an element of an array: the array is on the top of the stack,
            // the indices below it (the last dimension first).
            struct __element_t { llb::value_t address; rt_type_t * type; };
            auto element_of = [&](ref_t ref) {
                rt_type_t * type = analyzer.get_type(ref);
                if (type == nullptr || type->get_kind() != rt_type_kind_t::array)
                    throw _ED(__e_t::unsupported_type, _T("(unresolved array type)"));

                rt_array_type_t * array_type = (rt_array_type_t *)type;
                int dimension = array_type->dimension;

                llb::value_t array = pop_value("array");
                if (array.type != "ptr")
                    throw _ED(__e_t::bad_stack, fn.display, _T("array is not a reference"));

                raise_if_null(array);

                llb::value_t indices = f.alloca_entry("[" + std::to_string(dimension) + " x i32]", "idx");
                for (int k = dimension - 1; k >= 0; k--)
                {
                    llb::value_t index = __narrow_integer(f, pop_value("array index"), "i32");
                    if (index.type != "i32")
                        throw _ED(__e_t::bad_stack, fn.display, _T("array index is not int32"));

                    f.store(index, f.gep_bytes(indices, 4 * k));
                }

                __uses_arrays = true;

                __element_t e;
                e.type = array_type->element_type;
                e.address = f.call("ptr", APRIL_NATIVE_SYM_ARRAY_TRY, {
                    array, indices, llb::const_int("i32", dimension),
                    llb::const_int("i64", (int64_t)e.type->get_variable_size(__env))
                });

                // Out of range: the exception of the interpreter.
                raise_if(f.icmp("eq", e.address, llb::const_null()), CoreType_OutOfRangeException);

                return e;
            };


            auto checked_cast = [&](const llb::value_t & obj, const llb::value_t & key) {
                llb::value_t is = f.call("i8", APRIL_NATIVE_SYM_IS_INSTANCE, { obj, key });
                llb::value_t is_instance = f.icmp("ne", is, llb::const_int("i8", 0));
                llb::value_t is_null = f.icmp("eq", obj, llb::const_null());
                llb::value_t ok = f.binop("or", is_instance, is_null);

                raise_if(f.binop("xor", ok, llb::const_bool(true)), CoreType_InvalidCastException);
            };

            auto emit_xil = [&](const xil_base_t * xil) {

                // A basic block starts here.
                auto block_it = block_labels.find(xil_index);
                if (block_it != block_labels.end())
                {
                    if (!f.terminated() && in_dead_code)
                        f.unreachable();        // The dead block that a label after a terminator made: nothing comes from it.
                    else if (!f.terminated())
                    {
                        spill(block_it->second);
                        f.br(block_it->second);
                    }

                    f.set_block(block_it->second);
                    stack.clear();
                    in_dead_code = false;

                    auto types_it = entry_types.find(block_it->second);
                    if (types_it != entry_types.end())
                    {
                        for (size_t k = 0; k < types_it->second.size(); k++)
                        {
                            const std::string & type = types_it->second[k];
                            if (!type.empty() && type[0] == '&')
                            {
                                llb::value_t address = f.load("ptr", stack_slot(k, "ptr"));
                                stack.push_back(llb::value_t { type.substr(1), "&" + address.text });
                                continue;
                            }

                            stack.push_back(f.load(type, stack_slot(k, type)));
                        }
                    }
                }

                // Code after a terminator (e.g. a second `ret`) goes to a dead block.
                if (f.terminated())
                {
                    f.set_block(f.new_block("dead"));
                    in_dead_code = true;
                }

                switch (xil->command())
                {
                    case xil_command_t::push: {
                        const push_xil_t * push = static_cast<const push_xil_t *>(xil);

                        switch (push->stype())
                        {
                            case xil_storage_type_t::constant: {

                                switch (push->dtype())
                                {
                                    #define __Const(_xt, _t, _make)                             \
                                        case xil_type_t::_xt: {                                 \
                                            _t v = push->get_extra<_t>();                       \
                                            stack.push_back(_make);                             \
                                        }   break;

                                    __Const(int8,   int8_t,   llb::const_int("i8",  v))
                                    __Const(uint8,  uint8_t,  llb::const_int("i8",  (int8_t)v))
                                    __Const(int16,  int16_t,  llb::const_int("i16", v))
                                    __Const(uint16, uint16_t, llb::const_int("i16", (int16_t)v))
                                    __Const(int32,  int32_t,  llb::const_int("i32", v))
                                    __Const(uint32, uint32_t, llb::const_int("i32", (int32_t)v))
                                    __Const(int64,  int64_t,  llb::const_int("i64", v))
                                    __Const(uint64, uint64_t, llb::const_int("i64", (int64_t)v))
                                    __Const(float_, float,    llb::const_float(v))
                                    __Const(double_,double,   llb::const_double(v))

                                    #undef __Const

                                    case xil_type_t::object:        // The null constant.
                                        stack.push_back(llb::const_null());
                                        break;

                                    default:
                                        throw _ED(__e_t::unsupported_xil, _F(
                                            _T("push constant %1%"), push->dtype()
                                        ));
                                }
                            }   break;

                            case xil_storage_type_t::argument:
                            case xil_storage_type_t::local: {
                                bool is_arg = push->stype() == xil_storage_type_t::argument;
                                std::vector<__slot_t> & slots = is_arg? args : locals;

                                size_t id = push->get_identity();

                                // The address of the result of a function that returns a struct.
                                if (is_arg && id == XIL_CALLING_BOTTOM_IDENTITY)
                                {
                                    if (!fn.returns_struct)
                                        throw _ED(__e_t::bad_stack, fn.display, _T("no return address"));

                                    stack.push_back(f.param(0));
                                    break;
                                }

                                if (id >= slots.size())
                                {
                                    throw _ED(__e_t::bad_stack, fn.display,
                                              _T("variable identity out of range"));
                                }

                                stack.push_back(f.load(slots[id].type, slots[id].ptr));
                            }   break;

                            case xil_storage_type_t::argument_content: {
                                // The content of a ref / out argument: loads through the address.
                                size_t id = push->get_identity();
                                if (id >= args.size() || args[id].type != "ptr")
                                    throw _ED(__e_t::bad_stack, fn.display, _T("not an address argument"));

                                rt_type_t * content_type = fn.param_rt_types[id];
                                std::string ll = __ll_type_of(content_type);
                                xil_type_t xt = __xil_type_of(content_type);
                                if (ll[0] == '[' || xt == xil_type_t::empty)
                                    throw _ED(__e_t::unsupported_type, content_type->get_name(__env));

                                llb::value_t addr = f.load("ptr", args[id].ptr);
                                llb::value_t v = f.load(ll, addr);

                                if (push->dtype() != xt && __conv_num_of(xt).valid
                                                        && __conv_num_of(push->dtype()).valid)
                                {
                                    v = __convert_any(f, v, xt, push->dtype());
                                }

                                stack.push_back(v);
                            }   break;

                            case xil_storage_type_t::type_value: {
                                // The value of a type that is a constant (N of InlineArray<T, N>): the type of the param is that of the instance.
                                rt_type_t * constant_type = analyzer.get_type(push->get_ref());
                                if (constant_type == nullptr)
                                    throw _ED(__e_t::unsupported_type, _T("(the type of the value is not found)"));

                                stack.push_back(llb::const_int("i64", rt_inline_query(constant_type, push->get_value_query())));
                            }   break;

                            case xil_storage_type_t::string: {
                                std::u32string chars = __units_of_string(analyzer.to_cstr(
                                    push->get_extra<res_t>()
                                ));

                                stack.push_back(__module.add_wstring(chars, 16, true));
                            }   break;

                            case xil_storage_type_t::type_size: {
                                // sizeof(T): the size of the type, of the instance when it is a generic param.
                                rt_type_t * sized = analyzer.get_type(push->get_ref());
                                if (sized == nullptr)
                                    throw _ED(__e_t::unsupported_type, _T("(unresolved type of sizeof)"));

                                sized = __current_instance_of(sized, host_type, analyzer);
                                stack.push_back(llb::const_int("i64", (int64_t)sized->get_variable_size(__env)));
                            }   break;

                            case xil_storage_type_t::ptr_content: {
                                // *p: the address is at the top; it is not checked (it is what the program says).
                                llb::value_t addr = pop_value("content of an empty stack");
                                if (addr.type != "ptr")
                                    addr = f.cast("inttoptr", addr, "ptr");

                                std::string ll = __ll_of_content(push->dtype());
                                if (ll.empty())
                                    throw _ED(__e_t::unsupported_xil, _F(_T("push ptr_content %1%"), push->dtype()));

                                stack.push_back(f.load_unaligned(ll, addr));
                            }   break;

                            case xil_storage_type_t::field:
                            case xil_storage_type_t::field_addr: {
                                __field_info_t info = field_of(push->get_ref());

                                llb::value_t obj = pop_value("field of an empty stack");
                                if (obj.type != "ptr")
                                    throw _ED(__e_t::bad_stack, fn.display, _T("field of a non reference"));

                                raise_if_null(obj);

                                llb::value_t addr = f.gep_bytes(obj, (int64_t)info.offset);

                                if (push->stype() == xil_storage_type_t::field_addr)
                                {
                                    stack.push_back(addr);
                                    break;
                                }

                                std::string ll = __ll_type_of(info.type);
                                if (info.xtype == xil_type_t::empty || ll[0] == '[')
                                    throw _ED(__e_t::unsupported_type, info.type->get_name(__env));

                                llb::value_t v = f.load(ll, addr);

                                // Converts to the type the xil asks for, like the interpreter.
                                if (push->dtype() != info.xtype && __conv_num_of(info.xtype).valid
                                                    && __conv_num_of(push->dtype()).valid)
                                {
                                    v = __convert_any(f, v, info.xtype, push->dtype());
                                }

                                stack.push_back(v);
                            }   break;

                            case xil_storage_type_t::argument_addr:
                            case xil_storage_type_t::local_addr: {
                                bool is_arg = push->stype() == xil_storage_type_t::argument_addr;
                                std::vector<__slot_t> & slots = is_arg? args : locals;

                                size_t id = push->get_identity();
                                if (id >= slots.size())
                                {
                                    throw _ED(__e_t::bad_stack, fn.display,
                                              _T("variable identity out of range"));
                                }

                                stack.push_back(slots[id].ptr);     // The address of the slot.
                            }   break;

                            case xil_storage_type_t::object: {
                                if (push->get_object_type() == xil_storage_object_type_t::static_data)
                                {
                                    rt_type_t * data_type = analyzer.get_type(push->get_ref());
                                    if (data_type == nullptr)
                                        throw _ED(__e_t::unsupported_type, _T("(static data type)"));

                                    // The static fields of a generic type are those of its instance.
                                    data_type = __current_instance_of(data_type, host_type, analyzer);

                                    auto sit = __static_data_map.find(data_type);
                                    if (sit == __static_data_map.end())
                                    {
                                        data_type->pre_new(__env);

                                        __static_data_t sd {
                                            __stable_name("april.static.", __type_identity(data_type)),
                                            __descriptor_of(data_type),
                                            (int64_t)data_type->get_size(__env)
                                        };

                                        __module.add_global_line("@" + sd.global + " = global ptr null");
                                        sit = __static_data_map.emplace(data_type, sd).first;
                                    }

                                    stack.push_back(f.load("ptr",
                                        llb::value_t { llb::types::ptr, "@" + sit->second.global }));
                                    break;
                                }

                                // The static data of a thread: the runtime keeps the objects of the threads.
                                if (push->get_object_type() == xil_storage_object_type_t::thread_static_data)
                                {
                                    rt_type_t * data_type = analyzer.get_type(push->get_ref());
                                    if (data_type == nullptr)
                                        throw _ED(__e_t::unsupported_type, _T("(thread static data type)"));

                                    data_type = __current_instance_of(data_type, host_type, analyzer);
                                    data_type->pre_new(__env);

                                    __uses_thread_static = true;

                                    stack.push_back(f.call("ptr", APRIL_NATIVE_SYM_THREAD_STATIC, {
                                        llb::const_int("i64", (int64_t)data_type->get_size(__env)),
                                        llb::value_t { llb::types::ptr, "@" + __descriptor_of(data_type) }
                                    }));
                                    break;
                                }

                                // A type info is only used by the functions of the tuples: it is
                                // known when the program is compiled.
                                if (push->get_object_type() == xil_storage_object_type_t::type_info)
                                {
                                    rt_type_t * info_type = analyzer.get_type(push->get_ref());
                                    if (info_type == nullptr)
                                        throw _ED(__e_t::unsupported_xil, string_t(_T("push object (type info) in ")) + fn.display);

                                    // The type of an object is its descriptor: typeof is the
                                    // descriptor of the type.
                                    if (!is_tuple_type(info_type))
                                    {
                                        // (A Type is an object of Reflection.Type: the descriptors have its tables.)
                                        __uses_reflection = true;

                                        // The type of an array: it is only its type that is wanted.
                                        if (info_type->get_kind() == rt_type_kind_t::array)
                                        {
                                            stack.push_back(llb::value_t { llb::types::ptr,
                                                "@" + __meta_descriptor_of(info_type) });
                                            break;
                                        }

                                        if (info_type->get_kind() != rt_type_kind_t::general
                                                && info_type->get_kind() != rt_type_kind_t::generic)
                                            throw _ED(__e_t::unsupported_xil, string_t(_T("push object (type info) in ")) + fn.display);

                                        stack.push_back(llb::value_t { llb::types::ptr,
                                            "@" + __descriptor_of(info_type) });
                                        break;
                                    }

                                    // The value is the descriptor, so that it is also a Type when it is kept
                                    // (typeof(T) of a generic method); the tuple functions find its type by it.
                                    std::string tuple_desc = "@" + __descriptor_of(info_type);
                                    marker_types[tuple_desc] = info_type;
                                    stack.push_back(llb::value_t { llb::types::ptr, tuple_desc });
                                    break;
                                }

                                if (push->get_object_type() != xil_storage_object_type_t::method_info)
                                    throw _ED(__e_t::unsupported_xil, string_t(_T("push object (type info) in ")) + fn.display);

                                // A method info is the function a delegate calls.
                                rt_method_base_t * method = analyzer.get_method(push->get_ref());
                                if (method != nullptr && method->this_type() == rt_member_type_t::general)
                                {
                                    rt_type_t * method_host = method->get_host_type();
                                    rt_type_t * instance = __current_instance_of(method_host, host_type, analyzer);

                                    if (instance != method_host)
                                    {
                                        method = analyzer.to_generic_method(
                                            static_cast<rt_method_t *>(method), instance
                                        );
                                    }
                                }

                                if (method == nullptr || method->this_type() == rt_member_type_t::dynamic)
                                    throw _ED(__e_t::unsupported_xil, _T("method info of a dynamic method"));

                                llb::value_t method_info {
                                    llb::types::ptr, "@" + __delegate_target_of(method)
                                };

                                if (method->this_type() == rt_member_type_t::general
                                        && method->get_host_type()->get_kind() != rt_type_kind_t::generic
                                        && method->get_host_type()->get_ttype(__env) != ttype_t::interface_)
                                {
                                    decorate_t decorate = (decorate_t)(*(rt_method_t *)method)->decorate;
                                    if (decorate.is_virtual || decorate.is_override || decorate.is_abstract)
                                    {
                                        int voffset = analyzer.get_virtual_method_offset(push->get_ref());

                                        __virtual_sites.insert({ method->get_host_type(), voffset });
                                        __virtual_delegate_offsets[method_info.text] = voffset;
                                    }
                                }

                                stack.push_back(method_info);
                            }   break;

                            case xil_storage_type_t::array_element:
                            case xil_storage_type_t::array_element_addr: {
                                __element_t e = element_of(push->get_ref());

                                if (push->stype() == xil_storage_type_t::array_element_addr)
                                {
                                    stack.push_back(e.address);
                                    break;
                                }

                                std::string ll = __ll_type_of(e.type);
                                xil_type_t xt = __xil_type_of(e.type);
                                if (ll[0] == '[' || xt == xil_type_t::empty)
                                    throw _ED(__e_t::unsupported_type, e.type->get_name(__env));

                                llb::value_t v = f.load(ll, e.address);
                                if (push->dtype() != xt && __conv_num_of(xt).valid
                                                        && __conv_num_of(push->dtype()).valid)
                                {
                                    v = __convert_any(f, v, xt, push->dtype());
                                }

                                stack.push_back(v);
                            }   break;

                            case xil_storage_type_t::params:
                                // The items of the pack: only the functions of the tuples use them.
                                stack.push_back(llb::value_t { llb::types::ptr, "params:" });
                                break;

                            case xil_storage_type_t::params_values: {
                                // The items of the pack are the arguments of a call: the values
                                // of the arguments of the function from the pack, one by one. A
                                // struct is the region of its argument (see the call).
                                if (fn.pack_start < 0)
                                    throw _ED(__e_t::bad_stack, fn.display, _T("no pack argument"));

                                for (int k = 0; k < fn.pack_count; k++)
                                {
                                    __slot_t & slot = args.at((size_t)(fn.pack_start + k));

                                    if (slot.type[0] == '[')
                                        stack.push_back(llb::value_t { slot.type, "&" + slot.ptr.text });
                                    else
                                        stack.push_back(f.load(slot.type, slot.ptr));
                                }
                            }   break;

                            case xil_storage_type_t::tuple_values: {
                                // The items of a tuple are the arguments of a call: the tuple is
                                // popped, the values of its items are pushed, one by one.
                                rt_type_t * type = analyzer.get_type(push->get_ref());
                                if (type == nullptr || !is_tuple_type(type))
                                    throw _ED(__e_t::unsupported_type, _T("(the items of a type that is not a tuple)"));

                                if (stack.empty())
                                    throw _ED(__e_t::bad_stack, fn.display, _T("the items of an empty stack"));

                                llb::value_t object = stack.back();
                                stack.pop_back();

                                rt_generic_type_t * tuple = (rt_generic_type_t *)type;
                                tuple->pre_new(__env);

                                for (int k = 0, count = tuple->atype_count(); k < count; k++)
                                {
                                    std::string ll = __ll_type_of(tuple->atypes[k]);
                                    msize_t offset = tuple->get_field_offset(__env, k);
                                    llb::value_t address = f.gep_bytes(object, (int64_t)offset);

                                    // A struct is the region of its item (see the arguments of a call).
                                    if (ll[0] == '[')
                                        stack.push_back(llb::value_t { ll, "&" + address.text });
                                    else
                                        stack.push_back(f.load(ll, address));
                                }
                            }   break;

                            case xil_storage_type_t::box: {
                                // Boxes the value (or the struct at the address) on the top.
                                rt_type_t * type = analyzer.get_type(push->get_ref());
                                if (type == nullptr)
                                    throw _ED(__e_t::unsupported_type, _T("(unresolved boxed type)"));

                                std::string ll = __ll_type_of(type);
                                bool is_block = ll[0] == '[';

                                bool pick = push->get_box_type() == xil_box_type_t::pick;
                                if (stack.empty())
                                    throw _ED(__e_t::bad_stack, fn.display, _T("box of an empty stack"));

                                llb::value_t value = stack.back();
                                if (!pick)
                                    stack.pop_back();

                                if (value.type != (is_block? "ptr" : ll))
                                {
                                    throw _ED(__e_t::bad_stack, fn.display, _F(
                                        _T("box of %1%, not %2%"), __wide(value.type), __wide(ll)
                                    ));
                                }

                                type->pre_new(__env);
                                __uses_new_object = true;

                                llb::value_t obj = f.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, {
                                    llb::const_int("i64", (int64_t)type->get_size(__env)),
                                    llb::value_t { llb::types::ptr, "@" + __descriptor_of(type) }
                                });

                                if (is_block)
                                {
                                    __uses_memcpy = true;
                                    f.call("void", "llvm.memcpy.p0.p0.i64", { obj, value,
                                        llb::const_int("i64", (int64_t)type->get_size(__env)),
                                        llb::const_bool(false) });
                                }
                                else
                                {
                                    f.store(value, obj);
                                }

                                stack.push_back(obj);
                            }   break;

                            case xil_storage_type_t::unbox: {
                                // Unboxes: the value, or a copy into the struct at the address
                                // below the object.
                                rt_type_t * type = analyzer.get_type(push->get_ref());
                                if (type == nullptr)
                                    throw _ED(__e_t::unsupported_type, _T("(unresolved unboxed type)"));

                                std::string ll = __ll_type_of(type);
                                bool is_block = ll[0] == '[';

                                bool pick = push->get_box_type() == xil_box_type_t::pick;
                                if (stack.empty())
                                    throw _ED(__e_t::bad_stack, fn.display, _T("unbox of an empty stack"));

                                llb::value_t obj = stack.back();
                                if (!pick)
                                    stack.pop_back();

                                if (obj.type != "ptr")
                                    throw _ED(__e_t::bad_stack, fn.display, _T("unbox of a non reference"));

                                // Fails unless the object was boxed from this type.
                                llb::value_t key { llb::types::ptr,
                                    __iface_symbol(__interface_index(type)) };
                                __uses_cast = true;
                                raise_if_null(obj);
                                checked_cast(obj, key);

                                if (is_block)
                                {
                                    llb::value_t dst = pop_value("unbox destination");
                                    __uses_memcpy = true;
                                    f.call("void", "llvm.memcpy.p0.p0.i64", { dst, obj,
                                        llb::const_int("i64", (int64_t)type->get_size(__env)),
                                        llb::const_bool(false) });
                                }
                                else
                                {
                                    stack.push_back(f.load(ll, obj));
                                }
                            }   break;

                            case xil_storage_type_t::duplicate:
                                if (stack.empty())
                                    throw _ED(__e_t::bad_stack, fn.display, _T("dup of an empty stack"));

                                stack.push_back(stack.back());
                                break;

                            case xil_storage_type_t::convert:
                            case xil_storage_type_t::checked_convert: {
                                llb::value_t v = pop_value("convert");

                                // A pointer and an integer of 64 bits: the same bits.
                                auto is_wide = [](xil_type_t t) {
                                    return t == xil_type_t::int64 || t == xil_type_t::uint64 || t == xil_type_t::arch_uint;
                                };

                                if (__host_bits == 64
                                    && (push->dtype() == xil_type_t::arch_uint || push->dtype2() == xil_type_t::arch_uint)
                                    && is_wide(push->dtype()) && is_wide(push->dtype2()))
                                {
                                    // checked: the sign of the number is the only thing that changes (Int64 <-> NUInt, UInt64).
                                    if (push->stype() == xil_storage_type_t::checked_convert
                                        && (push->dtype() == xil_type_t::int64) != (push->dtype2() == xil_type_t::int64))
                                    {
                                        llb::value_t iv = v.type == "ptr"? f.cast("ptrtoint", v, "i64") : v;
                                        raise_if(f.icmp("slt", iv, llb::const_int("i64", 0)), CoreType_OverflowException);
                                    }

                                    if (push->dtype2() == xil_type_t::arch_uint)
                                    {
                                        if (v.type != "ptr")
                                            v = f.cast("inttoptr", v, "ptr");
                                    }
                                    else if (v.type == "ptr")
                                    {
                                        v = f.cast("ptrtoint", v, "i64");
                                    }

                                    stack.push_back(v);
                                    break;
                                }

                                // A pointer that is a NInt, a NUInt: its number.
                                if (v.type == "ptr" && (push->dtype() == xil_type_t::arch_int || push->dtype() == xil_type_t::arch_uint))
                                    v = f.cast("ptrtoint", v, __host_ll);

                                // The interpreter reads the top of the stack as the source
                                // type, whatever was pushed (e.g. an int64 constant followed
                                // by a convert from int32): do the same for integers.
                                __num_t from_num = __conv_num_of(push->dtype());
                                if (from_num.valid && !from_num.is_float && v.type != from_num.ll
                                    && (v.type == "i8" || v.type == "i16" || v.type == "i32"
                                                                         || v.type == "i64"))
                                {
                                    int bits = std::stoi(v.type.substr(1));
                                    v = f.cast(bits > from_num.bits? "trunc" : "zext", v, from_num.ll);
                                }

                                // checked: the value must fit the type.
                                __num_t cf = __conv_num_of(push->dtype());
                                __num_t ct = __conv_num_of(push->dtype2());

                                if (push->stype() == xil_storage_type_t::checked_convert
                                    && cf.valid && ct.valid && v.type == cf.ll
                                    && push->dtype() != push->dtype2() && !ct.is_float)
                                {
                                    llb::value_t fail;

                                    if (cf.is_float)
                                    {
                                        // The value is truncated, and it must be in the range.
                                        llb::value_t d = cf.bits == 32? f.cast("fpext", v, "double") : v;
                                        __uses_trunc = true;
                                        d = f.call("double", "llvm.trunc.f64", { d });

                                        double lo = ct.is_signed? -std::ldexp(1.0, ct.bits - 1) : 0.0;
                                        double hi = std::ldexp(1.0, ct.is_signed? ct.bits - 1 : ct.bits);

                                        // The unordered conditions are also true for NaN.
                                        fail = f.binop("or",
                                            f.fcmp("ult", d, llb::const_double(lo)),
                                            f.fcmp("uge", d, llb::const_double(hi))
                                        );
                                    }
                                    else
                                    {
                                        llb::value_t n = v;
                                        if (ct.bits > cf.bits)
                                            n = f.cast(cf.is_signed? "sext" : "zext", v, ct.ll);
                                        else if (ct.bits < cf.bits)
                                            n = f.cast("trunc", v, ct.ll);

                                        fail = llb::const_int("i1", 0);

                                        // Narrower: the value changes when it is converted back.
                                        if (ct.bits < cf.bits)
                                        {
                                            llb::value_t back = f.cast(ct.is_signed? "sext" : "zext", n, cf.ll);
                                            fail = f.icmp("ne", back, v);
                                        }

                                        // A negative number is not an unsigned number, and an
                                        // unsigned number that is too large is negative.
                                        if (cf.is_signed && !ct.is_signed)
                                        {
                                            fail = f.binop("or", fail,
                                                f.icmp("slt", v, llb::const_int(cf.ll, 0)));
                                        }

                                        if (!cf.is_signed && ct.is_signed)
                                        {
                                            fail = f.binop("or", fail,
                                                f.icmp("slt", n, llb::const_int(ct.ll, 0)));
                                        }
                                    }

                                    raise_if(fail, CoreType_OverflowException);
                                }

                                llb::value_t r = __convert_any(f, v, push->dtype(), push->dtype2());
                                if (!r.valid())
                                {
                                    throw _ED(__e_t::unsupported_xil, _F(
                                        _T("push convert %1% => %2% (the value is %3%)"), push->dtype(), push->dtype2(),
                                        __wide(v.type)
                                    ));
                                }

                                stack.push_back(r);
                            }   break;

                            default:
                                throw _ED(__e_t::unsupported_xil, _F(
                                    _T("push %1%"), push->stype()
                                ));
                        }
                    }   break;

                    case xil_command_t::pick:
                    case xil_command_t::pop: {
                        // A pick has the layout of a pop: the value stays in the stack, it is
                        // copied below the operands of the destination.
                        const pop_xil_t * pop = reinterpret_cast<const pop_xil_t *>(xil);

                        if (xil->command() == xil_command_t::pick)
                        {
                            size_t operands = 0;
                            if (pop->stype() == xil_storage_type_t::field)
                            {
                                operands = 1;
                            }
                            else if (pop->stype() == xil_storage_type_t::array_element)
                            {
                                rt_type_t * array_type = analyzer.get_type(pop->get_ref());
                                if (array_type == nullptr || array_type->get_kind() != rt_type_kind_t::array)
                                    throw _ED(__e_t::unsupported_type, _T("(unresolved array type)"));

                                operands = 1 + ((rt_array_type_t *)array_type)->dimension;
                            }
                            else if (pop->stype() != xil_storage_type_t::local
                                        && pop->stype() != xil_storage_type_t::argument
                                        && pop->stype() != xil_storage_type_t::argument_addr)
                            {
                                throw _ED(__e_t::unsupported_xil, _F(_T("pick %1%"), pop->stype()));
                            }

                            std::vector<llb::value_t> held;
                            for (size_t k = 0; k < operands; k++)
                                held.push_back(pop_value("operand of a pick"));

                            llb::value_t kept = pop_value("value of a pick");
                            stack.push_back(kept);
                            stack.push_back(kept);

                            for (size_t k = operands; k > 0; k--)
                                stack.push_back(held[k - 1]);
                        }

                        switch (pop->stype())
                        {
                            case xil_storage_type_t::empty:         // Discards the top.
                                // The result of a call whose type is a generic param, that is
                                // not used: nothing is left when the type is a custom struct
                                // (the callee writes it at the address that was pushed), else the
                                // value (nothing for Void) and the address that was pushed.
                                if (pop->is_call_result())
                                {
                                    rt_type_t * result_type = analyzer.get_type(pop->get_ref());
                                    if (result_type == nullptr)
                                        throw _ED(__e_t::unsupported_type, _T("(unresolved result type)"));

                                    if (is_custom_struct(__env, result_type))
                                        break;

                                    if (result_type->get_vtype(__env) != vtype_t::void_)
                                        pop_value("result of a call");

                                    pop_value("place of the result of a call");
                                    break;
                                }

                                pop_value("pop of an empty stack");
                                break;

                            case xil_storage_type_t::argument:
                            case xil_storage_type_t::local: {
                                bool is_arg = pop->stype() == xil_storage_type_t::argument;
                                std::vector<__slot_t> & slots = is_arg? args : locals;

                                size_t id = pop->get_identity();
                                if (id >= slots.size())
                                {
                                    throw _ED(__e_t::bad_stack, fn.display,
                                              _T("variable identity out of range"));
                                }

                                llb::value_t v = pop_value("pop to a variable");

                                // x += y, x++ of a UInt32: the number was made as an Int64, the variable keeps its low bits (as the
                                // interpreter does).
                                v = __narrow_integer(f, v, slots[id].type);
                                v = __fit_to(f, v, slots[id].type);

                                if (v.type != slots[id].type)
                                {
                                    throw _ED(__e_t::bad_stack, fn.display, _F(
                                        _T("type mismatch storing to a variable: %1% / %2%"),
                                        __wide(v.type), __wide(slots[id].type)
                                    ));
                                }

                                f.store(v, slots[id].ptr);
                            }   break;

                            case xil_storage_type_t::array_element: {
                                __element_t e = element_of(pop->get_ref());

                                std::string ll = __ll_type_of(e.type);
                                xil_type_t xt = __xil_type_of(e.type);

                                // A struct that is the value of a generic param (it is in a region of the stack): its bytes are copied.
                                if (ll[0] == '[')
                                {
                                    llb::value_t region = pop_value("pop to an array element");
                                    if (region.type != ll || region.text[0] != '&')
                                        throw _ED(__e_t::unsupported_type, e.type->get_name(__env));

                                    __uses_memcpy = true;
                                    f.call("void", "llvm.memcpy.p0.p0.i64", { e.address,
                                        llb::value_t { llb::types::ptr, region.text.substr(1) },
                                        llb::const_int("i64", (int64_t)e.type->get_size(__env)), llb::const_bool(false) });
                                    break;
                                }

                                if (xt == xil_type_t::empty)
                                    throw _ED(__e_t::unsupported_type, e.type->get_name(__env));

                                llb::value_t v = pop_value("pop to an array element");

                                // The value of a generic param was copied to a place of the stack (a region): it is read.
                                if (v.type[0] == '[' && v.text[0] == '&')
                                    v = f.load(ll, llb::value_t { llb::types::ptr, v.text.substr(1) });
                                if (pop->dtype() != xt && __conv_num_of(xt).valid
                                                        && __conv_num_of(pop->dtype()).valid)
                                {
                                    v = __convert_any(f, v, pop->dtype(), xt);
                                }

                                v = __fit_to(f, v, ll);
                                if (v.type != ll)
                                {
                                    throw _ED(__e_t::bad_stack, fn.display, _F(
                                        _T("type mismatch storing to an element: %1% / %2%"),
                                        __wide(v.type), __wide(ll)
                                    ));
                                }

                                f.store(v, e.address);
                            }   break;

                            case xil_storage_type_t::argument_addr: {
                                // A ref / out argument: stores through the address.
                                size_t id = pop->get_identity();
                                if (id >= args.size() || args[id].type != "ptr")
                                    throw _ED(__e_t::bad_stack, fn.display, _T("not an address argument"));

                                rt_type_t * content_type = fn.param_rt_types[id];
                                std::string ll = __ll_type_of(content_type);
                                xil_type_t xt = __xil_type_of(content_type);
                                if (ll[0] == '[' || xt == xil_type_t::empty)
                                    throw _ED(__e_t::unsupported_type, content_type->get_name(__env));

                                llb::value_t v = pop_value("pop to an address argument");
                                if (pop->dtype() != xt && __conv_num_of(xt).valid
                                                        && __conv_num_of(pop->dtype()).valid)
                                {
                                    v = __convert_any(f, v, pop->dtype(), xt);
                                }

                                v = __fit_to(f, v, ll);
                                if (v.type != ll)
                                {
                                    throw _ED(__e_t::bad_stack, fn.display, _F(
                                        _T("type mismatch storing to an argument: %1% / %2%"),
                                        __wide(v.type), __wide(ll)
                                    ));
                                }

                                f.store(v, f.load("ptr", args[id].ptr));
                            }   break;

                            case xil_storage_type_t::ptr_content: {
                                // *p = value: the value is at the top, the address is below it.
                                llb::value_t v = pop_value("pop to a pointer");
                                llb::value_t addr = pop_value("address of a pointer");
                                if (addr.type != "ptr")
                                    addr = f.cast("inttoptr", addr, "ptr");

                                std::string ll = __ll_of_content(pop->dtype());
                                if (ll.empty())
                                    throw _ED(__e_t::unsupported_xil, _F(_T("pop ptr_content %1%"), pop->dtype()));

                                v = __fit_to(f, v, ll);

                                if (v.type != ll)
                                {
                                    throw _ED(__e_t::bad_stack, fn.display, _F(
                                        _T("type mismatch storing to a pointer: %1% / %2%"),
                                        __wide(v.type), __wide(ll)
                                    ));
                                }

                                f.store_unaligned(v, addr);
                            }   break;

                            case xil_storage_type_t::field: {
                                __field_info_t info = field_of(pop->get_ref());

                                llb::value_t obj = pop_value("field of an empty stack");
                                llb::value_t v = pop_value("pop to a field");
                                if (obj.type != "ptr")
                                    throw _ED(__e_t::bad_stack, fn.display, _T("field of a non reference"));

                                raise_if_null(obj);

                                // The value is of the xil type, the field of its own type.
                                if (info.xtype != pop->dtype() && __conv_num_of(info.xtype).valid
                                                    && __conv_num_of(pop->dtype()).valid)
                                {
                                    v = __convert_any(f, v, pop->dtype(), info.xtype);
                                }

                                v = __narrow_integer(f, v, __ll_type_of(info.type));
                                v = __fit_to(f, v, __ll_type_of(info.type));

                                if (v.type != __ll_type_of(info.type))
                                {
                                    throw _ED(__e_t::bad_stack, fn.display, _F(
                                        _T("type mismatch storing to a field: %1% / %2%"),
                                        __wide(v.type), __wide(__ll_type_of(info.type))
                                    ));
                                }

                                f.store(v, f.gep_bytes(obj, (int64_t)info.offset));
                            }   break;

                            default:
                                throw _ED(__e_t::unsupported_xil, _F(
                                    _T("pop %1%"), pop->stype()
                                ));
                        }
                    }   break;

                    case xil_command_t::call: {
                        const call_xil_t * call = static_cast<const call_xil_t *>(xil);
                        xil_call_type_t call_type = call->call_type();
                        rtlib::native_call_description_t dllimport;

                        if (call_type != xil_call_type_t::static_
                                && call_type != xil_call_type_t::instance
                                && call_type != xil_call_type_t::virtual_
                                && call_type != xil_call_type_t::internal
                                && call_type != xil_call_type_t::constrained)
                        {
                            throw _ED(__e_t::unsupported_xil, _F(_T("call %1%"), call_type));
                        }

                        rt_method_base_t * base = analyzer.get_method(call->method_ref());
                        if (base != nullptr && base->this_type() == rt_member_type_t::dynamic)
                        {
                            // The getter of an item of a tuple: reads the field of its struct.
                            rt_type_t * tuple = base->get_host_type();
                            std::string name = __narrow(base->get_name().c_str());
                            const char * prefix = "get_Item";

                            if (tuple->get_kind() != rt_type_kind_t::generic
                                    || name.compare(0, 8, prefix) != 0)
                            {
                                throw _ED(__e_t::unsupported_xil, _T("call of a dynamic method"));
                            }

                            int position = std::stoi(name.substr(8)) - 1;
                            rt_generic_type_t * tuple_type = (rt_generic_type_t *)tuple;
                            rt_type_t * item_type = tuple_type->atypes[position];

                            std::string item_ll = __ll_type_of(item_type);

                            llb::value_t object = pop_value("tuple");
                            raise_if_null(object);

                            msize_t offset = tuple_type->get_field_offset(__env, position);
                            if (item_ll[0] == '[')
                            {
                                // A struct is written at the address that is below the tuple.
                                llb::value_t dst = pop_value("address of a struct result");
                                __uses_memcpy = true;
                                f.call("void", "llvm.memcpy.p0.p0.i64", { dst,
                                    f.gep_bytes(object, (int64_t)offset),
                                    llb::const_int("i64", (int64_t)item_type->get_size(__env)),
                                    llb::const_bool(false) });
                                break;
                            }

                            stack.push_back(f.load(item_ll, f.gep_bytes(object, (int64_t)offset)));
                            break;
                        }

                        if (base == nullptr)
                            throw _ED(__e_t::unsupported_xil, _T("call of a dynamic method"));

                        // A member of a generic param: the method of the type that the param is
                        // (the argument is a concrete type here).
                        int constrained_offset = -1;
                        bool generic_virtual_site = false;
                        if (base->this_type() == rt_member_type_t::generic)
                        {
                            rt_generic_method_t * generic_method = static_cast<rt_generic_method_t *>(base);

                            // The method that implements it is found by the object, with the
                            // generic arguments of the call (see __generic_site_t).
                            if (call_type == xil_call_type_t::virtual_
                                    && generic_method->template_->generic_param_count() > 0)
                            {
                                generic_virtual_site = true;
                            }

                            if (call_type == xil_call_type_t::constrained)
                            {
                                rt::constrained_target_t t =
                                    rt::resolve_constrained_instance(__env, generic_method);

                                base = t.target;
                                call_type = xil_call_type_t::instance;

                                if (t.is_virtual)
                                {
                                    constrained_offset = t.virtual_offset;
                                    call_type = xil_call_type_t::virtual_;
                                }
                            }
                            else if (call_type == xil_call_type_t::static_)
                            {
                                if (rt_method_base_t * target =
                                        rt::resolve_constrained_static(__env, generic_method))
                                {
                                    base = target;
                                }
                            }
                        }

                        // A call to a method of the template of the current generic type:
                        // it is the method of the current instance.
                        if (base->this_type() == rt_member_type_t::general)
                        {
                            rt_type_t * base_host = base->get_host_type();
                            rt_type_t * instance = __current_instance_of(base_host, host_type, analyzer);

                            if (instance != base_host)
                            {
                                base = analyzer.to_generic_method(
                                    static_cast<rt_method_t *>(base), instance
                                );
                            }
                        }

                        // Delegates: the constructor and Invoke are expanded inline.
                        if (base->this_type() == rt_member_type_t::generic
                                && call_type == xil_call_type_t::instance
                                && base->get_host_type()->get_kind() == rt_type_kind_t::generic)
                        {
                            rt_generic_type_t * dtype = (rt_generic_type_t *)base->get_host_type();
                            std::string tname = __narrow(dtype->template_->get_name(__env).c_str());

                            // Only the constructors and Invoke are expanded; the other methods of a
                            // delegate (Equals) are called.
                            bool is_delegate_ctor =
                                static_cast<rt_generic_method_t *>(base)->template_ != nullptr
                                && (*static_cast<rt_generic_method_t *>(base)->template_)->trait
                                        == method_trait_t::constructor;
                            bool is_invoke = __narrow(base->get_name().c_str()) == "Invoke";

                            if ((tname.compare(0, 9, "Delegate<") == 0 || tname.find(".Delegate<") != std::string::npos)
                                    && (is_delegate_ctor || is_invoke))
                            {
                                bool invoke = is_invoke;

                                // The fields are __instance and __method, in this order.
                                std::vector<msize_t> field_offsets;
                                dtype->each_field(__env, [&](ref_t ref, rt_field_base_t *) {
                                    field_offsets.push_back(dtype->get_field_offset(__env, ref));
                                    return true;
                                });

                                if (field_offsets.size() != 2)
                                    throw _ED(__e_t::unsupported_type, dtype->get_name(__env));

                                msize_t instance_offset = field_offsets[0];
                                msize_t method_offset   = field_offsets[1];

                                if (!invoke)
                                {
                                    // Delegate(instance, method): stores the two.
                                    int param_count = 0;
                                    static_cast<rt_generic_method_t *>(base)->template_->get_assembly()
                                        ->each_params((*static_cast<rt_generic_method_t *>(base)
                                            ->template_)->params,
                                            [&](int, mt_param_t &) { param_count++; return true; });

                                    if (param_count != 2)
                                        throw _ED(__e_t::unsupported_xil, _T("delegate with a call type"));

                                    llb::value_t method_ptr = pop_value("delegate method");
                                    llb::value_t instance = pop_value("delegate instance");
                                    llb::value_t self = pop_value("delegate");

                                    // A virtual method: the implementation of the instance.
                                    auto vit = __virtual_delegate_offsets.find(method_ptr.text);
                                    if (vit != __virtual_delegate_offsets.end())
                                    {
                                        raise_if_null(instance);

                                        llb::value_t desc = f.load("ptr", f.gep_bytes(instance, -8));
                                        method_ptr = f.load("ptr", f.gep_bytes(
                                            desc, APRIL_NATIVE_VTABLE_OFFSET + 8 * (int64_t)vit->second));
                                    }

                                    f.store(instance, f.gep_bytes(self, (int64_t)instance_offset));
                                    f.store(method_ptr, f.gep_bytes(self, (int64_t)method_offset));
                                    break;
                                }

                                // Invoke(args...): TReturn is the first type argument.
                                int count = dtype->atype_count() - 1;
                                rt_type_t * ret_rt = dtype->atypes[0];
                                std::string ret_ll = __ll_type_of(ret_rt);
                                bool returns_struct = ret_ll[0] == '[';
                                if (returns_struct)
                                    ret_ll = "void";

                                if ((int)stack.size() < count + 1)
                                    throw _ED(__e_t::bad_stack, fn.display, _T("not enough arguments"));

                                std::vector<llb::value_t> args(stack.end() - count, stack.end());
                                stack.resize(stack.size() - count);

                                for (int k = 0; k < count; k++)
                                {
                                    if (args[k].type[0] == '[' && args[k].text[0] == '&')
                                    {
                                        args[k] = f.load(__ll_type_of(dtype->atypes[1 + k]),
                                            llb::value_t { llb::types::ptr, args[k].text.substr(1) });
                                    }
                                }

                                llb::value_t self = pop_value("delegate");

                                llb::value_t instance = f.load("ptr", f.gep_bytes(self, (int64_t)instance_offset));
                                llb::value_t target = f.load("ptr", f.gep_bytes(self, (int64_t)method_offset));

                                std::vector<llb::value_t> call_args;
                                if (returns_struct)
                                    call_args.push_back(pop_value("address of a struct result"));

                                call_args.push_back(instance);
                                call_args.insert(call_args.end(), args.begin(), args.end());

                                llb::value_t r = f.call_indirect(ret_ll, target, call_args);
                                check_exception();
                                if (ret_ll != "void")
                                    stack.push_back(r);

                                break;
                            }
                        }

                        // The functions of the tuples are made inline: their type is known here.
                        std::string internal_name = call_type == xil_call_type_t::internal?
                                                __narrow(base->get_name().c_str()) : std::string();

                        if (internal_name == "Tuple_Create" || internal_name == "Tuple_SetRange"
                                || internal_name == "Tuple_Get" || internal_name == "Tuple_GetCount")
                        {
                            auto marker_type = [&](const llb::value_t & v) -> rt_generic_type_t * {
                                auto found = marker_types.find(v.text);
                                if (found == marker_types.end())
                                    throw _ED(__e_t::unsupported_xil, _T("tuple type is not known"));

                                return (rt_generic_type_t *)found->second;
                            };

                            // Reads the argument of the position of the pack.
                            auto pack_arg = [&](int k) -> __slot_t & {
                                if (fn.pack_start < 0 || k >= fn.pack_count)
                                    throw _ED(__e_t::bad_stack, fn.display, _T("no pack argument"));

                                return args.at((size_t)(fn.pack_start + k));
                            };

                            // Writes the items of the pack to the tuple.
                            auto store_items = [&](rt_generic_type_t * tuple, llb::value_t object) {
                                int count = tuple->atype_count();
                                for (int k = 0; k < count; k++)
                                {
                                    std::string ll = __ll_type_of(tuple->atypes[k]);

                                    __slot_t & slot = pack_arg(k);
                                    msize_t offset = tuple->get_field_offset(__env, k);
                                    if (ll[0] == '[')
                                    {
                                        __uses_memcpy = true;
                                        f.call("void", "llvm.memcpy.p0.p0.i64", {
                                            f.gep_bytes(object, (int64_t)offset), slot.ptr,
                                            llb::const_int("i64", (int64_t)tuple->atypes[k]->get_size(__env)),
                                            llb::const_bool(false) });
                                        continue;
                                    }

                                    f.store(f.load(slot.type, slot.ptr), f.gep_bytes(object, (int64_t)offset));
                                }
                            };

                            if (internal_name == "Tuple_Create" || internal_name == "Tuple_SetRange")
                            {
                                llb::value_t data = pop_value("tuple items");
                                llb::value_t type_value = pop_value("tuple type");
                                rt_generic_type_t * tuple = marker_type(type_value);

                                if (data.text != "params:")
                                    throw _ED(__e_t::unsupported_xil, _T("tuple items"));

                                if (internal_name == "Tuple_Create")
                                {
                                    tuple->pre_new(__env);
                                    __uses_new_object = true;

                                    llb::value_t obj = f.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, {
                                        llb::const_int("i64", (int64_t)tuple->get_size(__env)),
                                        llb::value_t { llb::types::ptr, "@" + __descriptor_of(tuple) }
                                    });

                                    store_items(tuple, obj);
                                    stack.push_back(obj);
                                }
                                else
                                {
                                    // The tuple is the this of the constructor that calls it.
                                    store_items(tuple, f.load("ptr", args.at(0).ptr));
                                }

                                break;
                            }

                            if (internal_name == "Tuple_GetCount")
                            {
                                rt_generic_type_t * tuple = marker_type(pop_value("tuple type"));
                                stack.push_back(llb::const_int("i32", (int64_t)tuple->atype_count()));
                                break;
                            }

                            // Tuple_Get: the item is a reference, or an object that is made of it.
                            llb::value_t index = pop_value("tuple index");
                            rt_generic_type_t * tuple = marker_type(pop_value("tuple type"));
                            llb::value_t object = f.load("ptr", args.at(0).ptr);

                            llb::value_t result = llb::const_null();
                            int count = tuple->atype_count();

                            for (int k = 0; k < count; k++)
                            {
                                rt_type_t * item_type = tuple->atypes[k];
                                std::string ll = __ll_type_of(item_type);
                                bool is_block = ll[0] == '[';

                                msize_t offset = tuple->get_field_offset(__env, k);
                                llb::value_t address = f.gep_bytes(object, (int64_t)offset);
                                llb::value_t value = is_block? address : f.load(ll, address);

                                llb::value_t item;
                                bool is_string = false;     // A String is a reference: it is not boxed.

                                if (is_ref_type(item_type->get_ttype(__env)) && !is_string)
                                {
                                    item = value;
                                }
                                else
                                {
                                    item_type->pre_new(__env);
                                    __uses_new_object = true;

                                    item = f.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, {
                                        llb::const_int("i64", (int64_t)item_type->get_size(__env)),
                                        llb::value_t { llb::types::ptr, "@" + __descriptor_of(item_type) }
                                    });

                                    if (is_block)
                                    {
                                        __uses_memcpy = true;
                                        f.call("void", "llvm.memcpy.p0.p0.i64", { item, value,
                                            llb::const_int("i64", (int64_t)item_type->get_size(__env)),
                                            llb::const_bool(false) });
                                    }
                                    else
                                    {
                                        f.store(value, item);
                                    }

                                    // A string that is null is a null object.
                                    if (is_string)
                                    {
                                        item = f.select(f.icmp("eq", value, llb::const_null()),
                                                        llb::const_null(), item);
                                    }
                                }

                                result = f.select(
                                    f.icmp("eq", index, llb::const_int("i32", (int64_t)k)), item, result
                                );
                            }

                            stack.push_back(result);
                            break;
                        }

                        __fn_t * callee = __function_of(base);
                        __note_reflection(fn, *callee);

                        // Takes the arguments (the last one is on the top).
                        size_t count = callee->param_types.size();
                        if (stack.size() < count)
                            throw _ED(__e_t::bad_stack, fn.display, _T("not enough arguments"));

                        std::vector<llb::value_t> call_args(stack.end() - count, stack.end());
                        stack.resize(stack.size() - count);

                        // A struct argument: loads the value of the region, as the type the
                        // function takes (a struct, or e.g. a pointer for a generic param).
                        for (size_t k = 0; k < call_args.size(); k++)
                        {
                            llb::value_t & arg = call_args[k];
                            if (arg.type[0] == '[' && arg.text[0] == '&')
                            {
                                arg = f.load(callee->param_types[k], llb::value_t {
                                    llb::types::ptr, arg.text.substr(1)
                                });
                            }
                        }

                        for (size_t k = 0; k < count; k++)
                        {
                            // A Char (16 bits, unsigned) is given where a number of 32 or 64 bits is taken.
                            if (call_args[k].type == "i16" && (callee->param_types[k] == "i32"
                                                              || callee->param_types[k] == "i64"))
                            {
                                call_args[k] = f.cast("zext", call_args[k], callee->param_types[k]);
                            }

                            // (Char)bytes[k]: a byte that is a Char has the 16 bits of it.
                            if (call_args[k].type == "i8" && callee->param_types[k] == "i16")
                                call_args[k] = f.cast("zext", call_args[k], "i16");

                            call_args[k] = __fit_to(f, call_args[k], callee->param_types[k]);

                            if (call_args[k].type != callee->param_types[k])
                            {
                                throw _ED(__e_t::bad_stack, fn.display, _F(
                                    _T("argument %1% of %2%: %3% instead of %4%"), k,
                                    callee->display, __wide(call_args[k].type), __wide(callee->param_types[k])
                                ));
                            }
                        }

                        llb::value_t result;
                        bool hidden_dst = callee->returns_struct;
                        if (hidden_dst)
                        {
                            // The address of the result is below the arguments.
                            llb::value_t dst = pop_value("address of a struct result");
                            call_args.insert(call_args.begin(), dst);
                        }

                        if (call_type == xil_call_type_t::virtual_)
                        {
                            // Through the type descriptor of the object (see native_abi.h).
                            rt_method_base_t * declared = base;
                            ref_t method_ref = call->method_ref();
                            int offset = constrained_offset >= 0? constrained_offset
                                            : analyzer.get_virtual_method_offset(method_ref,
                                                                    base->get_host_type());

                            llb::value_t object = call_args[hidden_dst? 1 : 0];
                            raise_if_null(object);

                            llb::value_t desc = f.load("ptr", f.gep_bytes(object, -8));
                            llb::value_t target;

                            if (generic_virtual_site)
                            {
                                rt_generic_method_t * gm = static_cast<rt_generic_method_t *>(declared);

                                __generic_site_t site;
                                site.declared = declared->get_host_type();
                                site.offset = offset;
                                site.is_interface = site.declared->get_ttype(__env) == ttype_t::interface_;
                                site.interface_index = site.is_interface?
                                                __interface_index(site.declared) : 0;

                                for (int k = 0; k < gm->atype_count(); k++)
                                    site.atypes.push_back(gm->atypes[k]);

                                std::string identity = std::to_string(site.offset) + "|" + __type_identity(site.declared);
                                for (rt_type_t * a : site.atypes)
                                    identity += "|" + __type_identity(a);

                                site.symbol = "@" + __stable_name("april.gsite.", identity, "", true);

                                size_t g = 0;
                                for (; g < __generic_sites.size(); g++)
                                {
                                    if (__generic_sites[g].symbol == site.symbol)
                                        break;
                                }

                                if (g == __generic_sites.size())
                                    __generic_sites.push_back(site);

                                __uses_find_interface = true;
                                target = f.call("ptr", APRIL_NATIVE_SYM_FIND_IFACE, {
                                    desc,
                                    llb::value_t { llb::types::ptr, site.symbol },
                                    llb::const_int("i64", 0)
                                });
                            }
                            else if (declared->get_host_type()->get_ttype(__env) == ttype_t::interface_)
                            {
                                size_t index = __interface_index(declared->get_host_type());
                                __interface_sites.insert({ index, offset });
                                __uses_find_interface = true;

                                target = f.call("ptr", APRIL_NATIVE_SYM_FIND_IFACE, {
                                    desc,
                                    llb::value_t { llb::types::ptr, __iface_symbol(index) },
                                    llb::const_int("i64", offset)
                                });
                            }
                            else
                            {
                                // The type that declares the method is the instance when the class is
                                // nested in a generic type: the tables have the instances.
                                rt_type_t * site_host = declared->get_host_type();
                                if (is_general(site_host)
                                        && ((rt_general_type_t *)site_host)->is_generic_template())
                                {
                                    site_host = analyzer.to_generic_type((rt_general_type_t *)site_host);
                                }

                                __virtual_sites.insert({ site_host, offset });

                                target = f.load("ptr", f.gep_bytes(desc, APRIL_NATIVE_VTABLE_OFFSET + 8 * (int64_t)offset));
                            }

                            result = f.call_indirect(callee->ret_type, target, call_args);
                            check_exception();
                        }
                        else if (call_type == xil_call_type_t::internal && callee->method != nullptr
                                    && rtlib::get_libfunc((string_t)callee->method->get_name()) == nullptr
                                    && rtlib::describe_native_call(__env, callee->method, &dllimport))
                        {
                            // A function of a dynamic library of C: [DllImport].
                            llb::value_t error;
                            result = __emit_dllimport_call(f, *callee, dllimport, call_args, &error);

                            raise_if(f.icmp("eq", error, llb::const_int("i32", 1)), _T("DllNotFoundException"), _T("Runtime.InteropServices"), true);
                            raise_if(f.icmp("eq", error, llb::const_int("i32", 2)), _T("EntryPointNotFoundException"), _T("Runtime.InteropServices"), true);
                            raise_if(f.icmp("eq", error, llb::const_int("i32", 3)), _T("NotSupportedException"), _T(""), true);
                        }
                        else if (call_type == xil_call_type_t::internal)
                        {
                            // The array functions that read an array: it is not null.
                            if (callee->name.find("Array_Get") != std::string::npos
                                    && !call_args.empty() && call_args[0].type == "ptr")
                            {
                                raise_if_null(call_args[0]);
                            }

                            result = __emit_libfunc_call(f, fn, *callee, call_args);

                            // The method that Reflection_Invoke calls can raise.
                            if (__narrow(callee->method->get_name().c_str()) == "Reflection_Invoke")
                                check_exception();
                        }
                        else
                        {
                            // The object of an instance method is not null (the methods of a string too: a null string has none).
                            size_t this_index = hidden_dst? 1 : 0;
                            rt_type_t * host_type = callee->base != nullptr? callee->base->get_host_type() : nullptr;

                            // The this of a pointer (Ptr, Ptr<T>) is the address, that can be 0.
                            bool pointer_host = host_type != nullptr && host_type->get_vtype(__env) == vtype_t::ptr_;

                            if (call_type == xil_call_type_t::instance && this_index < call_args.size()
                                    && call_args[this_index].type == "ptr" && !pointer_host)
                            {
                                raise_if_null(call_args[this_index]);
                            }

                            result = f.call(callee->ret_type, callee->name, call_args);
                            check_exception();

                            if (!callee->queued)
                            {
                                callee->queued = true;
                                __queue.push_back(callee);
                            }
                        }

                        if (callee->ret_type != "void")
                            stack.push_back(result);
                    }   break;

                    case xil_command_t::smp: {
                        const smp_xil_t * smp = static_cast<const smp_xil_t *>(xil);

                        if (smp->smp() == xil_smp_t::label || smp->smp() == xil_smp_t::empty)
                            break;      // Only a position (the blocks were made above), or nothing (a place of the debugger).

                        if (smp->smp() == xil_smp_t::throw_)
                        {
                            llb::value_t exception = pop_value("exception");
                            if (exception.type != "ptr")
                                throw _ED(__e_t::bad_stack, fn.display, _T("throw of a non reference"));

                            // Throwing null raises a NullReferenceException.
                            raise_if_null(exception);

                            f.store(exception, exception_global);
                            f.br(dispatch_label(inner_block(xil_index)));
                            break;
                        }

                        if (smp->smp() == xil_smp_t::rethrow)
                        {
                            // The exception of the catch handler.
                            f.store(f.load("ptr", current_exception_slot()), exception_global);
                            f.br(dispatch_label(inner_block(xil_index)));
                            break;
                        }

                        if (smp->smp() == xil_smp_t::end_finally)
                        {
                            // Continues where the finally block was entered from: see the end.
                            std::string end_label = f.new_block("finallyend");
                            f.br(end_label);
                            finally_ends.push_back({ end_finally_of.at(xil_index), end_label });
                            break;
                        }

                        if (smp->smp() != xil_smp_t::ret)
                            throw _ED(__e_t::unsupported_xil, _F(_T("smp %1%"), smp->smp()));

                        emit_return();
                    }   break;

                    case xil_command_t::new_: {
                        const new_xil_t * nw = static_cast<const new_xil_t *>(xil);

                        if (nw->new_type() == xil_new_type_t::default_)
                        {
                            // An instance of a class, on the heap.
                            rt_type_t * type = analyzer.get_type(nw->type_ref());
                            if (type == nullptr)
                                throw _ED(__e_t::unsupported_type, _T("(unresolved allocated type)"));

                            // The template of the current generic type is the current instance, and
                            // a class that is nested in it is one of the instance too.
                            type = __current_instance_of(type, host_type, analyzer);

                            // An instance of a class, or a boxed struct.
                            std::string new_ll = __ll_type_of(type);
                            if (new_ll != "ptr" && new_ll[0] != '[')
                                throw _ED(__e_t::unsupported_type, type->get_name(__env));

                            // Computes the size and builds the virtual table, like the
                            // interpreter does before the first object of a type.
                            type->pre_new(__env);

                            __uses_new_object = true;
                            llb::value_t desc { llb::types::ptr, "@" + __descriptor_of(type) };

                            // A class that has a destructor: the runtime has the function that runs it.
                            std::string finalizer = __finalizer_of(type);
                            if (!finalizer.empty())
                            {
                                __uses_finalizers = true;
                                stack.push_back(f.call("ptr", APRIL_NATIVE_SYM_NEW_FINALIZABLE, {
                                    llb::const_int("i64", (int64_t)type->get_size(__env)), desc,
                                    llb::value_t { llb::types::ptr, "@" + finalizer }
                                }));
                                break;
                            }

                            stack.push_back(f.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, {
                                llb::const_int("i64", (int64_t)type->get_size(__env)), desc
                            }));
                            break;
                        }

                        if (nw->new_type() == xil_new_type_t::array)
                        {
                            rt_type_t * type = analyzer.get_type(nw->type_ref());
                            if (type == nullptr || type->get_kind() != rt_type_kind_t::array)
                                throw _ED(__e_t::unsupported_type, _T("(unresolved array type)"));

                            rt_array_type_t * array_type = (rt_array_type_t *)type;
                            int dimension = array_type->dimension;

                            // The length of the last dimension is on the top.
                            llb::value_t lengths = f.alloca_entry(
                                "[" + std::to_string(dimension) + " x i32]", "lens");

                            for (int k = dimension - 1; k >= 0; k--)
                            {
                                llb::value_t len = pop_value("array length");
                                if (len.type != "i32")
                                    throw _ED(__e_t::bad_stack, fn.display, _T("array length is not int32"));

                                f.store(len, f.gep_bytes(lengths, 4 * k));
                            }

                            __uses_arrays = true;
                            // Arrays of numbers hold no addresses: the collector skips them.
                            std::string element_ll = __ll_type_of(array_type->element_type);
                            bool has_refs = element_ll == "ptr" || element_ll[0] == '[';

                            // The class of an array has the methods of the interfaces that an array
                            // implements (IReadOnlyList<T>), they are those of Array<T>.
                            llb::value_t desc { llb::types::ptr, "@" + __descriptor_of(array_type) };

                            llb::value_t new_array = f.call("ptr", APRIL_NATIVE_SYM_NEW_ARRAY, {
                                llb::const_int("i64", (int64_t)array_type->element_type->get_variable_size(__env)),
                                llb::const_int("i32", dimension), lengths, desc,
                                llb::const_int("i32", has_refs? 1 : 0)
                            });

                            // A negative or too large length.
                            raise_if(f.icmp("eq", new_array, llb::const_null()),
                                     CoreType_OutOfRangeException);

                            stack.push_back(new_array);
                            break;
                        }

                        if (nw->new_type() != xil_new_type_t::stack_alloc
                                && nw->new_type() != xil_new_type_t::generic_stack_alloc)
                        {
                            throw _ED(__e_t::unsupported_xil, _F(_T("new %1%"), nw->new_type()));
                        }

                        // A temporary struct: a slot of the function, its address is pushed.
                        rt_type_t * type = analyzer.get_type(nw->type_ref());
                        if (type == nullptr)
                            throw _ED(__e_t::unsupported_type, _T("(unresolved allocated type)"));

                        // The destination of a value that a call returns: the argument of the
                        // generic param is a custom struct, or there is nothing to allocate.
                        if (nw->new_type() == xil_new_type_t::generic_stack_alloc
                                && __ll_type_of(type)[0] != '[')
                        {
                            break;
                        }

                        // A struct, or a value of the (concrete) type of a generic param.
                        msize_t size = type->get_ttype(__env) == ttype_t::struct_?
                                            type->get_size(__env) : type->get_variable_size(__env);
                        std::string ll = __block_type_of(size);

                        // The interpreter reserves the units on its stack and pushes their
                        // address: the region stays below, as the value of a struct argument.
                        // Here the region is a slot, and a marker of its value goes below
                        // the address; the value is loaded when it is used (see below).
                        llb::value_t slot = f.alloca_entry(ll, "tmp");
                        stack.push_back(llb::value_t { ll, "&" + slot.text });
                        stack.push_back(slot);
                    }   break;

                    case xil_command_t::cast: {
                        const cast_xil_t * ct = static_cast<const cast_xil_t *>(xil);

                        rt_type_t * target = analyzer.get_type(ct->type_ref());
                        if (target == nullptr)
                            throw _ED(__e_t::unsupported_type, _T("(unresolved cast type)"));

                        // A class that is nested in a generic type is the one of the instance.
                        if (is_general(target)
                                && ((rt_general_type_t *)target)->is_generic_template())
                        {
                            target = analyzer.to_generic_type((rt_general_type_t *)target);
                        }

                        // The classes, the interfaces, and the values that are boxed (o is int, o is
                        // String).
                        ttype_t target_ttype = target->get_ttype(__env);
                        bool target_is_value = target_ttype == ttype_t::struct_ || target_ttype == ttype_t::enum_;

                        if ((target->get_kind() != rt_type_kind_t::general && target->get_kind() != rt_type_kind_t::generic
                                    && target->get_kind() != rt_type_kind_t::array)
                                || (target_ttype != ttype_t::interface_ && target_ttype != ttype_t::class_
                                    && !target_is_value))
                        {
                            throw _ED(__e_t::unsupported_type, target->get_name(__env));
                        }

                        llb::value_t obj = pop_value("cast of an empty stack");
                        if (obj.type != "ptr")
                            throw _ED(__e_t::bad_stack, fn.display, _T("cast of a non reference"));

                        llb::value_t key { llb::types::ptr,
                            __iface_symbol(__interface_index(target)) };
                        __uses_cast = true;

                        switch (ct->cmd())
                        {
                            case xil_cast_command_t::default_:
                                checked_cast(obj, key);
                                stack.push_back(obj);
                                break;

                            case xil_cast_command_t::is:
                                stack.push_back(f.call("i8", APRIL_NATIVE_SYM_IS_INSTANCE, { obj, key }));
                                break;

                            case xil_cast_command_t::as: {
                                llb::value_t is = f.call("i8", APRIL_NATIVE_SYM_IS_INSTANCE, { obj, key });
                                llb::value_t c = f.icmp("ne", is, llb::const_int("i8", 0));
                                stack.push_back(f.select(c, obj, llb::const_null()));
                            }   break;

                            default:
                                throw _ED(__e_t::unsupported_xil, _F(_T("cast %1%"), ct->cmd()));
                        }
                    }   break;

                    case xil_command_t::init: {
                        const init_xil_t * init = static_cast<const init_xil_t *>(xil);

                        switch (init->init_type())
                        {
                            case xil_init_type_t::array_begin: {
                                // The array stays below: a cursor to its elements is pushed.
                                if (stack.empty() || stack.back().type != "ptr")
                                    throw _ED(__e_t::bad_stack, fn.display, _T("init of a non array"));

                                stack.push_back(stack.back());
                            }   break;

                            case xil_init_type_t::array_element: {
                                if (init->dtype() == xil_type_t::empty)
                                    throw _ED(__e_t::unsupported_xil, _T("init of a struct element"));

                                llb::value_t v = pop_value("array element");
                                if (stack.empty() || stack.back().type != "ptr")
                                    throw _ED(__e_t::bad_stack, fn.display, _T("init without a cursor"));

                                llb::value_t cursor = stack.back();
                                f.store(v, cursor);
                                // The element is as large as the value stored: a reference is an address.
                                int64_t element_size = v.type == "ptr"? 8
                                    : (init->dtype() == xil_type_t::arch_int || init->dtype() == xil_type_t::arch_uint)? (int64_t)(__host_bits / 8)
                                    : (int64_t)size_of(init->dtype());
                                stack.back() = f.gep_bytes(cursor, element_size);
                            }   break;

                            case xil_init_type_t::array_end:
                                pop_value("array cursor");
                                break;

                            default:
                                throw _ED(__e_t::unsupported_xil, _F(_T("init %1%"), init->init_type()));
                        }
                    }   break;

                    case xil_command_t::copy: {
                        const copy_xil_t * copy = static_cast<const copy_xil_t *>(xil);

                        rt_type_t * type = analyzer.get_type(copy->type_ref());
                        if (type == nullptr)
                            throw _ED(__e_t::unsupported_type, _T("(unresolved copied type)"));

                        // The template of the current generic type is the current instance.
                        if (type->get_kind() == rt_type_kind_t::general
                                && host_type->get_kind() == rt_type_kind_t::generic
                                && is_host_type_template(type,
                                        ((rt_generic_type_t *)host_type)->template_))
                        {
                            type = host_type;
                        }



                        // A generic copy is of a generic param, already of a concrete type.
                        msize_t type_size = copy->copy_type() == xil_copy_type_t::generic_copy?
                                        type->get_variable_size(__env) : type->get_size(__env);

                        // The object of a call that is a generic param: a struct is its address,
                        // else the reference is loaded.
                        if (copy->copy_kind() == xil_copy_kind_t::receiver)
                        {
                            std::string ll = __ll_type_of(type);
                            if (ll[0] == '[')
                                break;

                            llb::value_t address = pop_value("load receiver");
                            if (address.type != "ptr")
                                throw _ED(__e_t::unsupported_type, type->get_name(__env));

                            stack.push_back(f.load(ll, address));
                            break;
                        }

                        // The value that a call returned is stored at the destination below it: a
                        // struct was written there by the call.
                        if (copy->copy_kind() == xil_copy_kind_t::store)
                        {
                            std::string ll = __ll_type_of(type);
                            if (ll[0] == '[')
                                break;

                            llb::value_t value = pop_value("stored value");
                            llb::value_t dst = pop_value("store destination");
                            if (dst.type != "ptr" || value.type != ll)
                                throw _ED(__e_t::bad_stack, fn.display, _T("store of a value"));

                            f.store(value, dst);
                            break;
                        }

                        // The value that a call returned: a struct was written at the
                        // destination that the call had (the region on the top), it is copied to
                        // the destination of this function; else it is the value on the top.
                        if (copy->copy_kind() == xil_copy_kind_t::call_ret)
                        {
                            std::string ll = __ll_type_of(type);
                            if (ll[0] != '[')
                                break;

                            if (!fn.returns_struct)
                                throw _ED(__e_t::bad_stack, fn.display, _T("no return address"));

                            llb::value_t region = pop_value("call result");
                            if (region.type[0] != '[' || region.text[0] != '&')
                                throw _ED(__e_t::bad_stack, fn.display, _T("call result is not a region"));

                            __uses_memcpy = true;
                            f.call("void", "llvm.memcpy.p0.p0.i64", { f.param(0),
                                llb::value_t { llb::types::ptr, region.text.substr(1) },
                                llb::const_int("i64", (int64_t)type_size), llb::const_bool(false) });
                            break;
                        }

                        // (T)obj: a reference is the object (it was checked by the cast), a value is loaded
                        // from the box (a string that is null is null), a struct is copied to the
                        // destination below.
                        if (copy->copy_kind() == xil_copy_kind_t::unbox)
                        {
                            bool is_string = false;     // A String is a reference: it is not boxed.
                            if (is_ref_type(type->get_ttype(__env)) && !is_string)
                                break;

                            std::string ll = __ll_type_of(type);
                            llb::value_t obj = pop_value("unbox source");
                            if (obj.type != "ptr")
                                throw _ED(__e_t::bad_stack, fn.display, _T("unbox of a non reference"));

                            if (is_string)
                            {
                                llb::value_t is_null = f.icmp("eq", obj, llb::const_null());
                                llb::value_t value = f.load("ptr", obj);
                                stack.push_back(f.select(is_null, llb::const_null(), value));
                                break;
                            }

                            llb::value_t key { llb::types::ptr,
                                __iface_symbol(__interface_index(type)) };
                            __uses_cast = true;
                            raise_if_null(obj);
                            checked_cast(obj, key);

                            if (ll[0] == '[')
                            {
                                llb::value_t dst = pop_value("unbox destination");
                                __uses_memcpy = true;
                                f.call("void", "llvm.memcpy.p0.p0.i64", { dst, obj,
                                    llb::const_int("i64", (int64_t)type_size), llb::const_bool(false) });
                            }
                            else
                            {
                                stack.push_back(f.load(ll, obj));
                            }

                            break;
                        }

                        // The object at the address is made an object: a reference is loaded, a
                        // value is boxed.
                        if (copy->copy_kind() == xil_copy_kind_t::box)
                        {
                            bool is_string = false;     // A String is a reference: it is not boxed.

                            std::string ll = __ll_type_of(type);
                            llb::value_t address = pop_value("box source");

                            // A number is the value itself, not its address.
                            bool is_value = address.type == ll && ll != "ptr";
                            if (address.type != "ptr" && !is_value)
                                throw _ED(__e_t::unsupported_type, type->get_name(__env));

                            if (is_ref_type(type->get_ttype(__env)) && !is_string)
                            {
                                stack.push_back(f.load("ptr", address));
                                break;
                            }

                            type->pre_new(__env);
                            __uses_new_object = true;

                            llb::value_t obj = f.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, {
                                llb::const_int("i64", (int64_t)type_size),
                                llb::value_t { llb::types::ptr, "@" + __descriptor_of(type) }
                            });

                            if (ll[0] == '[')
                            {
                                __uses_memcpy = true;
                                f.call("void", "llvm.memcpy.p0.p0.i64", { obj, address,
                                    llb::const_int("i64", (int64_t)type_size), llb::const_bool(false) });
                            }
                            else
                            {
                                llb::value_t value = is_value? address : f.load(ll, address);
                                f.store(value, obj);

                                // A string that is null is a null object.
                                if (is_string)
                                {
                                    obj = f.select(f.icmp("eq", value, llb::const_null()),
                                                   llb::const_null(), obj);
                                }
                            }

                            stack.push_back(obj);
                            break;
                        }

                        // The object at the address is pushed as a value.
                        if (copy->copy_kind() == xil_copy_kind_t::ret)
                        {
                            llb::value_t address = pop_value("load source");
                            std::string ll = __ll_type_of(type);
                            if (address.type != "ptr")
                                throw _ED(__e_t::unsupported_type, type->get_name(__env));

                            // A custom struct: written at the address of the caller.
                            if (ll[0] == '[')
                            {
                                if (!fn.returns_struct)
                                    throw _ED(__e_t::bad_stack, fn.display, _T("no return address"));

                                __uses_memcpy = true;
                                f.call("void", "llvm.memcpy.p0.p0.i64", { f.param(0), address,
                                    llb::const_int("i64", (int64_t)type_size), llb::const_bool(false) });
                                break;
                            }

                            stack.push_back(f.load(ll, address));
                            break;
                        }

                        llb::value_t size = llb::const_int("i64", (int64_t)type_size);
                        llb::value_t dst, src;

                        switch (copy->copy_kind())
                        {
                            case xil_copy_kind_t::default_:      // dst is on the top.
                                dst = pop_value("copy destination");
                                src = pop_value("copy source");
                                break;

                            case xil_copy_kind_t::reverse:       // src is on the top.
                                src = pop_value("copy source");
                                dst = pop_value("copy destination");
                                break;

                            case xil_copy_kind_t::zero:
                                dst = pop_value("zero destination");
                                __uses_memset = true;
                                f.call("void", "llvm.memset.p0.i64",
                                       { dst, llb::const_int("i8", 0), size, llb::const_bool(false) });
                                break;

                            default:
                                throw _ED(__e_t::unsupported_xil, _F(
                                    _T("copy %1%"), copy->copy_kind()
                                ));
                        }

                        if (copy->copy_kind() != xil_copy_kind_t::zero)
                        {
                            __uses_memcpy = true;
                            f.call("void", "llvm.memcpy.p0.p0.i64",
                                   { dst, src, size, llb::const_bool(false) });
                        }
                    }   break;

                    case xil_command_t::jmp: {
                        const jmp_xil_t * jmp = static_cast<const jmp_xil_t *>(xil);

                        if (jmp->model() == xil_jmp_model_t::leave)
                        {
                            if (jmp->step() == 0)
                            {
                                // `leave.ret`: the compiler puts it before the xils that
                                // compute the result, which the interpreter returns without.
                                // The `ret` that follows runs the finally blocks, after the
                                // result is computed.
                                leave_ret_seen = true;
                                break;
                            }

                            size_t target_index = jump_target(xil_index, jmp);
                            jump_through_finally(xil_index, (int64_t)target_index,
                                                 block_labels.at(target_index));
                            break;
                        }

                        if (jmp->model() == xil_jmp_model_t::switch_)
                        {
                            const __switch_table_t & t = switch_tables[jmp->tbl()];

                            llb::value_t v = pop_value("switch value");

                            // A Char (16 bits, unsigned) or a byte: the table is of 32 bits.
                            if (v.type == "i16" || v.type == "i8")
                                v = f.cast("zext", v, "i32");

                            if (v.type != "i32")
                            {
                                throw _ED(__e_t::bad_stack, fn.display,
                                          _F(_T("switch value is %1%"), __wide(v.type)));
                            }

                            std::string def = block_labels.at(switch_target(xil_index, t.default_step));
                            spill(def);

                            std::vector<std::pair<int64_t, std::string>> cases;
                            for (auto & row : t.rows)
                            {
                                std::string label = block_labels.at(switch_target(xil_index, row.second));
                                spill(label);
                                cases.push_back({ row.first, label });
                            }

                            f.switch_(v, def, cases);
                            break;
                        }

                        std::string target = block_labels.at(jump_target(xil_index, jmp));

                        // A jump that goes back is a loop.
                        bool goes_back = jmp->step() <= 0;

                        if (jmp->model() == xil_jmp_model_t::none)
                        {
                            if (goes_back)
                                poll();

                            spill(target);
                            f.br(target);
                            break;
                        }

                        llb::value_t v = pop_value("jump condition");
                        if (v.type != "i8")
                        {
                            throw _ED(__e_t::bad_stack, fn.display,
                                      _F(_T("jump condition is %1%"), __wide(v.type)));
                        }

                        std::string next = block_labels.at(xil_index + 1);
                        spill(target);
                        spill(next);

                        llb::value_t c = f.icmp("ne", v, llb::const_int("i8", 0));

                        if (goes_back)
                            poll();

                        if (jmp->model() == xil_jmp_model_t::true_)
                            f.cond_br(c, target, next);
                        else
                            f.cond_br(c, next, target);
                    }   break;

                    case xil_command_t::al: {
                        const al_xil_t * al = static_cast<const al_xil_t *>(xil);
                        xil_al_command_t cmd = al->cmd();

                        // The arithmetic that raises OverflowException: the operation, and
                        // the check.
                        bool checked = cmd == xil_al_command_t::checked_add
                                    || cmd == xil_al_command_t::checked_sub
                                    || cmd == xil_al_command_t::checked_mul
                                    || cmd == xil_al_command_t::checked_minus;

                        if (checked)
                        {
                            switch (cmd)
                            {
                                case xil_al_command_t::checked_add:   cmd = xil_al_command_t::add;   break;
                                case xil_al_command_t::checked_sub:   cmd = xil_al_command_t::sub;   break;
                                case xil_al_command_t::checked_mul:   cmd = xil_al_command_t::mul;   break;
                                default:                              cmd = xil_al_command_t::minus; break;
                            }
                        }

                        // Unitary.
                        if (cmd == xil_al_command_t::minus || cmd == xil_al_command_t::positive)
                        {
                            xil_type_t rt = __unitary_type(cmd, al->dtype1());
                            if (rt == xil_type_t::empty)
                                throw _ED(__e_t::unsupported_xil, _F(_T("al %1%"), al->dtype1()));

                            llb::value_t v = expect(pop_value("operand"), al->dtype1());
                            v = __convert(f, v, al->dtype1(), rt);

                            if (cmd == xil_al_command_t::minus)
                            {
                                // - MIN does not fit.
                                if (checked && !__num_of(rt).is_float && __num_of(rt).is_signed)
                                {
                                    int bits = __num_of(rt).bits;
                                    int64_t min_value = bits >= 64? INT64_MIN
                                                                  : -((int64_t)1 << (bits - 1));

                                    raise_if(f.icmp("eq", v, llb::const_int(v.type, min_value)),
                                             CoreType_OverflowException);
                                }

                                if (__num_of(rt).is_float)
                                    v = f.binop("fsub", rt == xil_type_t::float_? llb::const_float(-0.0f) : llb::const_double(-0.0), v);
                                else
                                    v = f.binop("sub", llb::const_int(v.type, 0), v);
                            }

                            stack.push_back(v);
                            break;
                        }

                        // Binary.
                        xil_type_t rt = __common_type(al->dtype1(), al->dtype2());
                        if (rt == xil_type_t::empty)
                        {
                            throw _ED(__e_t::unsupported_xil,
                                      _F(_T("al %1% %2%"), al->dtype1(), al->dtype2()));
                        }

                        llb::value_t b = expect(pop_value("operand"), al->dtype2());
                        llb::value_t a = expect(pop_value("operand"), al->dtype1());
                        a = __convert(f, a, al->dtype1(), rt);
                        b = __convert(f, b, al->dtype2(), rt);

                        __num_t n = __num_of(rt);
                        const char * op = nullptr;

                        switch (cmd)
                        {
                            case xil_al_command_t::add:
                                op = n.is_float? "fadd" : "add";
                                break;

                            case xil_al_command_t::sub:
                                op = n.is_float? "fsub" : "sub";
                                break;

                            case xil_al_command_t::mul:
                                op = n.is_float? "fmul" : "mul";
                                break;

                            case xil_al_command_t::div:
                                op = n.is_float? "fdiv" : (n.is_signed? "sdiv" : "udiv");
                                break;

                            case xil_al_command_t::mod:
                                op = n.is_float? "frem" : (n.is_signed? "srem" : "urem");
                                break;

                            default:
                                throw _ED(__e_t::unsupported_xil, _F(_T("al %1%"), cmd));
                        }

                        // Integer division: the divisor is not zero, and the result fits.
                        if (!n.is_float && (cmd == xil_al_command_t::div || cmd == xil_al_command_t::mod))
                        {
                            raise_if(f.icmp("eq", b, llb::const_int(b.type, 0)),
                                     CoreType_DivideByZeroException);

                            if (n.is_signed)
                            {
                                int64_t min_value = n.bits >= 64? INT64_MIN
                                                                : -((int64_t)1 << (n.bits - 1));

                                raise_if(f.binop("and",
                                    f.icmp("eq", a, llb::const_int(a.type, min_value)),
                                    f.icmp("eq", b, llb::const_int(b.type, -1))
                                ), CoreType_OverflowException);
                            }
                        }

                        // Add, sub, mul of integers: the intrinsics tell whether it overflows.
                        if (checked && !n.is_float)
                        {
                            const char * name = cmd == xil_al_command_t::add? "add"
                                              : cmd == xil_al_command_t::sub? "sub" : "mul";

                            std::string intrinsic = std::string("llvm.") + (n.is_signed? "s" : "u")
                                + name + ".with.overflow." + a.type;

                            __overflow_intrinsics[intrinsic] = a.type;

                            std::string pair_type = "{ " + a.type + ", i1 }";
                            llb::value_t pair = f.call(pair_type, intrinsic, { a, b });

                            llb::value_t value = f.extract_value(pair, 0, a.type);
                            llb::value_t overflow = f.extract_value(pair, 1, "i1");

                            raise_if(overflow, CoreType_OverflowException);
                            stack.push_back(value);
                            break;
                        }

                        stack.push_back(f.binop(op, a, b));
                    }   break;

                    case xil_command_t::bit: {
                        const bit_xil_t * bit = static_cast<const bit_xil_t *>(xil);
                        xil_bit_command_t cmd = bit->cmd();

                        if (cmd == xil_bit_command_t::bit_not)
                        {
                            xil_type_t rt = __unitary_type(xil_al_command_t::positive, bit->dtype1());
                            if (rt == xil_type_t::empty || __num_of(rt).is_float)
                                throw _ED(__e_t::unsupported_xil, _F(_T("bit %1%"), bit->dtype1()));

                            llb::value_t v = expect(pop_value("operand"), bit->dtype1());
                            v = __convert(f, v, bit->dtype1(), rt);
                            stack.push_back(f.binop("xor", v, llb::const_int(v.type, -1)));
                            break;
                        }

                        xil_type_t rt = __common_type(bit->dtype1(), bit->dtype2());
                        if (rt == xil_type_t::empty || __num_of(rt).is_float)
                        {
                            throw _ED(__e_t::unsupported_xil,
                                      _F(_T("bit %1% %2%"), bit->dtype1(), bit->dtype2()));
                        }

                        llb::value_t b = expect(pop_value("operand"), bit->dtype2());
                        llb::value_t a = expect(pop_value("operand"), bit->dtype1());
                        a = __convert(f, a, bit->dtype1(), rt);
                        b = __convert(f, b, bit->dtype2(), rt);

                        __num_t n = __num_of(rt);
                        const char * op = nullptr;

                        switch (cmd)
                        {
                            case xil_bit_command_t::bit_and: op = "and"; break;
                            case xil_bit_command_t::bit_or:  op = "or";  break;
                            case xil_bit_command_t::bit_xor: op = "xor"; break;

                            case xil_bit_command_t::left_shift:
                            case xil_bit_command_t::right_shift:
                                // The count is masked, like the hardware (and C#) does.
                                b = f.binop("and", b, llb::const_int(b.type, n.bits - 1));
                                op = cmd == xil_bit_command_t::left_shift? "shl"
                                        : (n.is_signed? "ashr" : "lshr");
                                break;

                            default:
                                throw _ED(__e_t::unsupported_xil, _F(_T("bit %1%"), cmd));
                        }

                        stack.push_back(f.binop(op, a, b));
                    }   break;

                    case xil_command_t::logic: {
                        const logic_xil_t * logic = static_cast<const logic_xil_t *>(xil);

                        if (logic->cmd() == xil_logic_command_t::not_)
                        {
                            llb::value_t v = pop_value("operand");
                            stack.push_back(f.binop("xor", v, llb::const_int("i8", 1)));
                            break;
                        }

                        llb::value_t b = pop_value("operand");
                        llb::value_t a = pop_value("operand");

                        // Both operands are evaluated already: no short circuit here.
                        stack.push_back(f.binop(
                            logic->cmd() == xil_logic_command_t::and_? "and" : "or", a, b
                        ));
                    }   break;

                    case xil_command_t::cmp: {
                        const cmp_xil_t * cmp = static_cast<const cmp_xil_t *>(xil);
                        xil_cmp_command_t cmd = cmp->cmd();

                        xil_type_t t1 = cmp->dtype1(), t2 = cmp->dtype2();

                        llb::value_t b = pop_value("operand");
                        llb::value_t a = pop_value("operand");

                        const char * icond = nullptr, * fcond = nullptr;
                        bool is_unsigned = false;

                        switch (cmd)
                        {
                            case xil_cmp_command_t::greater:
                                icond = "gt"; fcond = "ogt"; break;
                            case xil_cmp_command_t::greater_equal:
                                icond = "ge"; fcond = "oge"; break;
                            case xil_cmp_command_t::less:
                                icond = "lt"; fcond = "olt"; break;
                            case xil_cmp_command_t::less_equal:
                                icond = "le"; fcond = "ole"; break;
                            case xil_cmp_command_t::equal:
                                icond = "eq"; fcond = "oeq"; break;
                            case xil_cmp_command_t::not_equal:
                                icond = "ne"; fcond = "une"; break;
                            default:
                                throw _ED(__e_t::unsupported_xil, _F(_T("cmp %1%"), cmd));
                        }

                        llb::value_t r;
                        if (__num_of(t1).valid && __num_of(t2).valid)
                        {
                            xil_type_t ct = __common_type(t1, t2);
                            a = expect(a, t1);
                            b = expect(b, t2);
                            a = __convert(f, a, t1, ct);
                            b = __convert(f, b, t2, ct);

                            __num_t n = __num_of(ct);
                            if (n.is_float)
                            {
                                r = f.fcmp(fcond, a, b);
                            }
                            else
                            {
                                std::string cond = icond;
                                if (cond != "eq" && cond != "ne")
                                    cond = (n.is_signed? "s" : "u") + cond;

                                r = f.icmp(cond, a, b);
                            }
                        }
                        else if (t1 == t2 && (t1 == xil_type_t::object || t1 == xil_type_t::arch_uint))
                        {
                            // Chars are unsigned.
                            std::string cond = icond;
                            if (cond != "eq" && cond != "ne")
                                cond = "u" + cond;

                            if (a.type != b.type)
                            {
                                throw _ED(__e_t::bad_stack, fn.display,
                                          _T("operands of a comparison differ in type"));
                            }

                            r = f.icmp(cond, a, b);
                        }
                        else
                        {
                            throw _ED(__e_t::unsupported_xil, _F(_T("cmp %1% %2%"), t1, t2));
                        }

                        (void)is_unsigned;
                        stack.push_back(f.cast("zext", r, "i8"));       // bool: i8
                    }   break;

                    default:
                        throw _ED(__e_t::unsupported_xil, _F(_T("%1%"), xil->command()));
                }
            };

            for (xil_index = 0; xil_index < xils.size(); xil_index++)
            {
                // The beginning of a function is a safepoint (a recursion without a loop): a collection of another thread
                // that runs in parallel waits for this one to stop.
                if (xil_index == 0)
                    poll();

                emit_xil(xils[xil_index]);
            }

            // The jumps to the end of the method (see jump_target) arrive here.
            if (auto end_label = block_labels.find(xils.size()); end_label != block_labels.end())
            {
                if (!f.terminated())
                    f.br(end_label->second);

                f.set_block(end_label->second);
                in_dead_code = false;
            }

            // A body that ends without `ret` (or only with dead code) stays well formed.
            if (!f.terminated())
            {
                if (in_dead_code)
                    f.unreachable();
                else if (fn.ret_type == "void")
                    f.ret();
                else
                    f.unreachable();
            }

            // The shared return of the returns that pass finally blocks.
            if (!return_label.empty())
            {
                f.set_block(return_label);
                if (fn.ret_type == "void")
                    f.ret();
                else
                    f.ret(f.load(fn.ret_type, return_slot));
            }

            // The end of the finally blocks: goes back to where the block was entered from.
            for (auto & end : finally_ends)
            {
                int b = end.first;
                f.set_block(end.second);

                // 0: the exception goes on to the enclosing handlers.
                std::vector<std::pair<int64_t, std::string>> cases;
                for (size_t k = 0; k < cont_targets[b].size(); k++)
                    cases.push_back({ (int64_t)k + 1, cont_targets[b][k] });

                std::string reraise = f.new_block("reraise");

                llb::value_t selector = f.load("i32", cont_slots[b]);
                f.switch_(selector, reraise, cases);

                f.set_block(reraise);
                f.store(f.load("ptr", saved_exception_slots[b]), exception_global);
                f.br(dispatch_label(parent_of[b]));
            }

            // The dispatch blocks: the handler of a pending exception. They may need other
            // dispatch blocks, the map grows while they are made.
            std::set<int> made;
            for (bool more = true; more; )
            {
                more = false;

                std::vector<int> todo;
                for (auto & it : dispatch_labels)
                {
                    if (!made.count(it.first))
                        todo.push_back(it.first);
                }

                for (int b : todo)
                {
                    more = true;
                    made.insert(b);
                    f.set_block(dispatch_labels.at(b));

                    if (b == -1)
                    {
                        // No handler in this method: the exception stays pending.
                        if (fn.ret_type == "void")
                            f.ret();
                        else
                            f.ret(zero_of(fn.ret_type));

                        continue;
                    }

                    const method_xil_block_t & blk = xil_blocks[b];
                    if (blk.type == method_xil_block_type_t::finally_)
                    {
                        // Runs the finally block, then goes on looking for the handler.
                        f.store(f.load("ptr", exception_global), saved_exception_slots[b]);
                        f.store(llb::const_null(), exception_global);
                        f.store(llb::const_int("i32", 0), cont_slots[b]);
                        f.br(entry_label_of(b));
                        continue;
                    }

                    // A catch block: for the exceptions of the type.
                    rt_type_t * catch_type = analyzer.get_type(blk.relation_type);
                    if (catch_type == nullptr)
                        throw _ED(__e_t::unsupported_type, _T("(unresolved catch type)"));

                    llb::value_t exception = f.load("ptr", exception_global);
                    llb::value_t key { llb::types::ptr,
                        __iface_symbol(__interface_index(catch_type)) };
                    __uses_cast = true;

                    llb::value_t is = f.call("i8", APRIL_NATIVE_SYM_IS_INSTANCE, { exception, key });
                    llb::value_t match = f.icmp("ne", is, llb::const_int("i8", 0));

                    std::string take = f.new_block("catch");
                    f.cond_br(match, take, dispatch_label(parent_of[b]));

                    f.set_block(take);
                    f.store(llb::const_null(), exception_global);
                    f.store(exception, current_exception_slot());
                    f.store(exception, stack_slot(0, "ptr"));
                    f.br(entry_label_of(b));
                }
            }
        }

        //-------- ---------- ---------- ---------- ----------

        // Returns the type descriptor of a class (generated at the end).
        const std::string & __generator_t::__descriptor_of(rt_type_t * type)
        {
            auto it = __class_of.find(type);
            if (it != __class_of.end())
            {
                it->second->meta_only = false;      // The program uses it: it has its functions.

                // The class of an array has the functions of Array<T>.
                if (it->second->alias != nullptr)
                    it->second->alias->meta_only = false;

                return it->second->name;
            }

            if (type->get_kind() != rt_type_kind_t::general
                    && type->get_kind() != rt_type_kind_t::generic
                    && type->get_kind() != rt_type_kind_t::array)
            {
                throw _ED(__e_t::unsupported_type, type->get_name(__env));
            }

            // An array: its class has the functions of Array<T> (the one of its objects).
            __class_t * alias = nullptr;
            if (type->get_kind() == rt_type_kind_t::array)
            {
                type->pre_new(__env);

                rt_type_t * generic = ((rt_array_type_t *)type)->as_generic(__env);
                __descriptor_of(generic);
                alias = __class_of[generic];
            }

            std::unique_ptr<__class_t> c(new __class_t());
            c->type = type;
            c->alias = alias;
            c->name = __stable_name("april.type.", __type_identity(type));

            __class_t * p = c.get();
            __classes.push_back(std::move(c));
            __class_of[type] = p;

            return p->name;
        }

        // Returns the descriptor of a type that the tables of reflection refer to (a class that has
        // no objects: it is only its names and its tables), or an empty string if the type has
        // none (the others).
        std::string __generator_t::__meta_descriptor_of(rt_type_t * type)
        {
            auto it = __class_of.find(type);
            if (it != __class_of.end())
                return it->second->name;

            if (type->get_kind() != rt_type_kind_t::general
                    && type->get_kind() != rt_type_kind_t::generic
                    && type->get_kind() != rt_type_kind_t::array)
            {
                return std::string();
            }

            // An array: only its type is wanted, the class of Array<T> has no objects either.
            __class_t * alias = nullptr;
            if (type->get_kind() == rt_type_kind_t::array)
            {
                type->pre_new(__env);

                rt_type_t * generic = ((rt_array_type_t *)type)->as_generic(__env);
                __meta_descriptor_of(generic);
                alias = __class_of[generic];
            }

            std::unique_ptr<__class_t> c(new __class_t());
            c->type = type;
            c->alias = alias;
            c->name = __stable_name("april.type.", __type_identity(type));
            c->meta_only = true;

            __class_t * p = c.get();
            __classes.push_back(std::move(c));
            __class_of[type] = p;

            return p->name;
        }

        // Returns the global that holds the object of the static data of a type.
        std::string __generator_t::__static_data_global_of(rt_type_t * type)
        {
            auto sit = __static_data_map.find(type);
            if (sit == __static_data_map.end())
            {
                std::string saved_group = __module.group();
                __module.set_group(__group_of_type(type));

                type->pre_new(__env);

                __static_data_t sd {
                    __stable_name("april.static.", __type_identity(type)),
                    __descriptor_of(type),
                    (int64_t)type->get_size(__env)
                };

                __module.add_global_line("@" + sd.global + " = global ptr null");
                sit = __static_data_map.emplace(type, sd).first;
                __module.set_group(saved_group);
            }

            return sit->second.global;
        }

        // Returns the name of the function a delegate to the method calls: it takes the
        // instance first (after the address of a struct result), then the arguments.
        std::string __generator_t::__delegate_target_of(rt_method_base_t * method)
        {
            __fn_t * target = __function_of(method);
            if (!target->queued)
            {
                target->queued = true;
                __queue.push_back(target);
            }

            // An instance method takes the instance as `this`.
            if (!((decorate_value_t)(*target->method)->decorate).is_static)
                return target->name;

            auto it = __thunks.find(target);
            if (it != __thunks.end())
                return it->second;

            std::string name = target->name + ".thunk";

            std::vector<std::pair<std::string, std::string>> params;
            std::vector<llb::value_t> call_args;

            if (target->returns_struct)
            {
                params.push_back({ "ptr", "retaddr" });
                call_args.push_back(llb::value_t { llb::types::ptr, "%retaddr" });
            }

            params.push_back({ "ptr", "instance" });

            for (size_t k = 0; k < target->param_types.size(); k++)
            {
                params.push_back({ target->param_types[k], "p" + std::to_string(k) });
                call_args.push_back(llb::value_t { target->param_types[k], "%p" + std::to_string(k) });
            }

            llb::function_t & thunk = __module.define(name, target->ret_type, params);
            llb::value_t r = thunk.call(target->ret_type, target->name, call_args);

            if (target->ret_type == "void")
                thunk.ret();
            else
                thunk.ret(r);

            __thunks[target] = name;
            return name;
        }

        // Returns the symbol of a function in the virtual table of a class.
        std::string __generator_t::__virtual_symbol_of(__fn_t * fn)
        {
            bool is_static = ((decorate_value_t)(*fn->method)->decorate).is_static;

            // `this` is the reference of the object, a struct is its address: only the value of a
            // primitive type is not, and a string (the object that boxes a string has its pointer).
            bool this_is_string = false;    // The this of a String is the string (a reference), not a box.

            if (is_static || fn->param_types.empty() || (fn->param_types[0] == "ptr" && !this_is_string)
                    || fn->param_types[0][0] == '[')
                return fn->name;

            auto it = __unbox_thunks.find(fn);
            if (it != __unbox_thunks.end())
                return it->second;

            std::string name = fn->name + ".unbox";

            std::vector<std::pair<std::string, std::string>> params;
            std::vector<llb::value_t> call_args;

            if (fn->returns_struct)
            {
                params.push_back({ "ptr", "retaddr" });
                call_args.push_back(llb::value_t { llb::types::ptr, "%retaddr" });
            }

            params.push_back({ "ptr", "instance" });

            for (size_t k = 1; k < fn->param_types.size(); k++)
                params.push_back({ fn->param_types[k], "p" + std::to_string(k) });

            llb::function_t & thunk = __module.define(name, fn->ret_type, params);

            call_args.push_back(thunk.load(fn->param_types[0],
                                           llb::value_t { llb::types::ptr, "%instance" }));

            for (size_t k = 1; k < fn->param_types.size(); k++)
                call_args.push_back(llb::value_t { fn->param_types[k], "%p" + std::to_string(k) });

            llb::value_t r = thunk.call(fn->ret_type, fn->name, call_args);

            if (fn->ret_type == "void")
                thunk.ret();
            else
                thunk.ret(r);

            __unbox_thunks[fn] = name;
            return name;
        }

        // Returns the name of the function that runs the destructors of the objects of a class, or "" when it has none.
        std::string __generator_t::__finalizer_of(rt_type_t * type)
        {
            auto found = __finalizers.find(type);
            if (found != __finalizers.end())
                return found->second.name;

            std::vector<__fn_t *> functions;

            if (type->get_ttype(__env) == ttype_t::class_)
            {
                // The destructor of the class, then the ones of the base classes. (The methods of an instance of a generic class
                // are those of its template: the destructor is generated for the instance.)
                for (rt_type_t * t = type; t != nullptr; t = t->get_base_type(__env))
                {
                    rt_type_kind_t kind = t->get_kind();
                    if (kind != rt_type_kind_t::general && kind != rt_type_kind_t::generic)
                        break;

                    rt_method_t * destructor = nullptr;
                    t->each_method(__env, [&](ref_t, rt_method_base_t * method_base) {
                        rt_method_t * method = dynamic_cast<rt_method_t *>(method_base);
                        if (method != nullptr && (*method)->trait == method_trait_t::destructor)
                        {
                            destructor = method;
                            return false;
                        }

                        return true;
                    });

                    if (destructor == nullptr)
                        continue;

                    rt_method_base_t * target = destructor;
                    if (kind == rt_type_kind_t::generic)
                    {
                        assembly_analyzer_t analyzer(__env, t->get_assembly());
                        target = analyzer.to_generic_method(destructor, t);
                    }

                    __fn_t * fn = __function_of(target);
                    if (!fn->queued)
                    {
                        fn->queued = true;
                        __queue.push_back(fn);
                    }

                    functions.push_back(fn);
                }
            }

            if (functions.empty())
                return "";

            __finalizer_t & entry = __finalizers[type];
            entry.name = __stable_name("april.fin.", __type_identity(type));
            entry.functions = functions;

            return entry.name;
        }

        // Returns the index of an interface in __interfaces.
        size_t __generator_t::__interface_index(rt_type_t * interface_type)
        {
            for (size_t k = 0; k < __interfaces.size(); k++)
            {
                if (__interfaces[k] == interface_type)
                    return k;
            }

            __interfaces.push_back(interface_type);
            return __interfaces.size() - 1;
        }

        // Finds the functions of the descriptors; returns whether something was added.
        bool __generator_t::__resolve_virtuals()
        {
            bool added = false;

            // Finds the method of a function of a virtual table.
            auto method_of = [&](const rt_vfunction_t & vf, rt_type_t * type) -> rt_method_base_t * {
                if (vf.initialized())
                    throw _ED(__e_t::unsupported_method, _T("(vtable)"), _T("a resolved function"));

                rt_assembly_t * assembly = __env.assemblies.at(vf.assembly_idx);
                assembly_analyzer_t analyzer(__env, assembly);

                rt_method_base_t * base = analyzer.get_method(ref_t(vf.method_idx));
                if (base == nullptr || base->this_type() != rt_member_type_t::general)
                    throw _ED(__e_t::unsupported_method, _T("(vtable)"), _T("a generic method"));

                // The method of a generic type is generated for its type arguments.
                // A method that a generic type has from a base type that is not generic (Object.Equals)
                // is the method of that type.
                if (type->get_kind() == rt_type_kind_t::generic)
                {
                    rt_type_t * declaring = base->get_host_type();
                    bool host_is_generic = declaring != nullptr
                        && (declaring->get_kind() == rt_type_kind_t::generic
                            || (is_general(declaring)
                                && ((rt_general_type_t *)declaring)->is_generic_template()));

                    if (host_is_generic)
                        return analyzer.to_generic_method(static_cast<rt_method_t *>(base), type);
                }
                else if (type->get_kind() == rt_type_kind_t::general)
                {
                    // A method that a class has from an instance of a generic type (U of U : G<String>): the method
                    // of that instance, the one of the template has no types.
                    rt_type_t * declaring = base->get_host_type();
                    if (declaring != nullptr && declaring->get_kind() == rt_type_kind_t::general
                            && ((rt_general_type_t *)declaring)->is_generic_template())
                    {
                        for (rt_type_t * t = type->get_base_type(__env); t != nullptr; t = t->get_base_type(__env))
                        {
                            if (t->get_kind() == rt_type_kind_t::generic
                                    && ((rt_generic_type_t *)t)->template_ == (rt_general_type_t *)declaring)
                                return analyzer.to_generic_method(static_cast<rt_method_t *>(base), t);
                        }
                    }
                }

                return base;
            };

            auto queue = [&](rt_method_base_t * method) {
                __fn_t * fn = __function_of(method);
                if (!fn->queued)
                {
                    fn->queued = true;
                    __queue.push_back(fn);
                }

                return fn;
            };

            // The tables of reflection are objects of the classes of the reflection (Type, Method ...), that have the functions of the
            // interfaces that they implement (the text of a Type is IStringable.ToString): they are classes of the program.
            if (__uses_reflection && !__reflection_classes_added)
            {
                __reflection_classes_added = true;

                for (const char_t * class_name : { _T("Type"), _T("Method"), _T("Field"), _T("Property"), _T("Event"), _T("Parameter"),
                                                   _T("GenericParameter"), _T("Assembly") })
                {
                    try
                    {
                        __descriptor_of(__env.get_core_type(_T("Reflection"), class_name, 0));
                    }
                    catch (...)
                    {
                    }
                }
            }

            // The arrays that a program makes by their types (Reflection_NewArray) are objects of classes: the array types that it knows have
            // their classes (the checks of the casts read them).
            if (__uses_new_array)
            {
                for (size_t k = 0; k < __classes.size(); k++)
                {
                    if (__classes[k]->type->get_kind() == rt_type_kind_t::array)
                        __descriptor_of(__classes[k]->type);
                }
            }

            for (size_t k = 0; k < __classes.size(); k++)       // The list may grow.
            {
                __class_t & c = *__classes[k];
                if (c.meta_only || c.alias != nullptr)
                    continue;

                // An interface has no objects: the methods that it inherits belong to the interfaces it inherits,
                // not to it (its descriptor is only the one of a type).
                if (c.type->get_ttype(__env) == ttype_t::interface_)
                    continue;

                c.type->pre_new(__env);                         // Builds the virtual table.

                rt_vtable_t * vtbl = get_vtable(c.type);
                if (vtbl == nullptr)
                    throw _ED(__e_t::unsupported_type, c.type->get_name(__env));

                // The number of virtual functions: the base types follow them.
                size_t vcount = ((byte_t *)vtbl->base_types - (byte_t *)vtbl->functions)
                                                                / sizeof(rt_vfunction_t);

                {
                    // Every virtual function of the class, and every method of its interfaces (the program may
                    // call any of them, the descriptor of the class does not depend on the program).
                    for (size_t offset = 0; offset < vcount; offset++)
                    {
                        if (c.vfunctions.count((int)offset))
                            continue;

                        rt_method_base_t * target = method_of(vtbl->functions[offset], c.type);
                        rt_method_t * target_method = target->this_type() == rt_member_type_t::general?
                            (rt_method_t *)target : ((rt_generic_method_t *)target)->template_;

                        // A generic method has the functions of its call sites (see __generic_sites).
                        if (((decorate_t)(*target_method)->decorate).is_abstract || target_method->generic_param_count() > 0)
                            continue;

                        c.vfunctions[(int)offset] = queue(target);
                        added = true;
                    }

                    for (msize_t i = 0; i < vtbl->interface_count; i++)
                    {
                        rt_vtable_interface_t * itf = &vtbl->interfaces->interfaces[i];
                        size_t index = __interface_index(itf->interface_type);
                        int count = 0;

                        itf->interface_type->each_method(__env, [&](ref_t method_ref, rt_method_base_t * method) {
                            if (method_ref != ref_t::null && !method->is_static())
                                count++;

                            return true;
                        });

                        for (int offset = 0; offset < count; offset++)
                        {
                            std::pair<size_t, int> key { index, offset };
                            if (c.ifunctions.count(key) || itf->functions[offset].initialized())
                                continue;

                            rt_method_base_t * target = method_of(itf->functions[offset], c.type);
                            rt_method_t * target_method = target->this_type() == rt_member_type_t::general?
                                (rt_method_t *)target : ((rt_generic_method_t *)target)->template_;

                            if (((decorate_t)(*target_method)->decorate).is_abstract || target_method->generic_param_count() > 0)
                                continue;

                            c.ifunctions[key] = queue(target);
                            added = true;
                        }
                    }
                }

                for (auto & site : __virtual_sites)
                {
                    int offset = site.second;
                    if (c.vfunctions.count(offset) || (size_t)offset >= vcount)
                        continue;

                    // Only the classes derived from the declaring type of the call.
                    bool derived = c.type == site.first;
                    for (msize_t b = 0; !derived && b < vtbl->base_type_count; b++)
                        derived = vtbl->base_types[b] == site.first;

                    if (!derived)
                        continue;

                    // An abstract method has no body: the slot of the class that declares it stays empty (a class
                    // that has static fields has a descriptor, though it has no object).
                    rt_method_base_t * target = method_of(vtbl->functions[offset], c.type);
                    rt_method_t * target_method = target->this_type() == rt_member_type_t::general?
                        (rt_method_t *)target : ((rt_generic_method_t *)target)->template_;

                    if (((decorate_t)(*target_method)->decorate).is_abstract)
                        continue;

                    c.vfunctions[offset] = queue(target);
                    added = true;
                }

                for (size_t g = 0; g < __generic_sites.size(); g++)
                {
                    if (c.gfunctions.count(g))
                        continue;

                    const __generic_site_t & site = __generic_sites[g];
                    rt_vfunction_t vf;

                    if (site.is_interface)
                    {
                        rt_vtable_interface_t * itf = vtbl->search_vtable_interface_variant(__env,
                                                            __interfaces[site.interface_index]);
                        if (itf == nullptr)
                            continue;

                        vf = itf->functions[site.offset];
                    }
                    else
                    {
                        bool derived = c.type == site.declared;
                        for (msize_t b = 0; !derived && b < vtbl->base_type_count; b++)
                            derived = vtbl->base_types[b] == site.declared;

                        if (!derived || (size_t)site.offset >= vcount)
                            continue;

                        vf = vtbl->functions[site.offset];
                    }

                    if (vf.initialized())
                        throw _ED(__e_t::unsupported_method, _T("(vtable)"), _T("a resolved function"));

                    rt_assembly_t * assembly = __env.assemblies.at(vf.assembly_idx);
                    assembly_analyzer_t analyzer(__env, assembly);

                    rt_method_base_t * base = analyzer.get_method(ref_t(vf.method_idx));
                    if (base == nullptr || base->this_type() != rt_member_type_t::general)
                        throw _ED(__e_t::unsupported_method, _T("(vtable)"), _T("a generic method"));

                    // The generic arguments are those of the call, the type is the one of the object.
                    rt_method_t * method = static_cast<rt_method_t *>(base);
                    bool is_generic = method->generic_param_count() > 0;

                    rt_method_base_t * target = base;
                    if (is_generic || c.type->get_kind() == rt_type_kind_t::generic)
                    {
                        target = analyzer.to_generic_method(
                            method, c.type,
                            is_generic? const_cast<rt_type_t **>(site.atypes.data()) : nullptr,
                            is_generic? (int)site.atypes.size() : 0
                        );
                    }

                    c.gfunctions[g] = queue(target);
                    added = true;
                }

                for (auto & site : __interface_sites)
                {
                    if (c.ifunctions.count(site))
                        continue;

                    rt_vtable_interface_t * itf = vtbl->search_vtable_interface_variant(__env,
                                                        __interfaces[site.first]);
                    if (itf == nullptr)
                        continue;

                    c.ifunctions[site] = queue(method_of(itf->functions[site.second], c.type));
                    added = true;
                }
            }

            return added;
        }

        // Returns the function that a method of the tables has, null when the method cannot be
        // called by Invoke: it has no function, or returns a struct.
        __generator_t::__fn_t * __generator_t::__invoker_fn_of(rt_reflect_member_t * m)
        {
            if (!__uses_invoke || m->static_data == nullptr || (m->flags & reflect_flag_field) != 0)
                return nullptr;

            // A method of an interface has no function: the one of the object is found when it is
            // called (see __interface_method_of), the signature is the one of the method.
            __fn_t * interface_fn = nullptr;
            if (__is_interface_member(m))
            {
                try
                {
                    interface_fn = __function_of((rt_method_base_t *)m->static_data);
                }
                catch (const error_t &)
                {
                    return nullptr;
                }
            }

            auto it = __fns.find((rt_method_base_t *)m->static_data);
            if (interface_fn == nullptr && (it == __fns.end() || !it->second->queued))
                return nullptr;

            __fn_t & fn = interface_fn != nullptr? *interface_fn : *it->second;
            if (fn.ret_type[0] == '[' || fn.denied)
                return nullptr;

            bool is_static = (m->flags & 16) != 0;
            if (fn.param_types.size() != (size_t)m->param_count + (is_static? 0 : 1))
                return nullptr;

            return &fn;
        }

        // Returns the function that calls the functions of a shape of signature: it takes the
        // function, the units of the values (8 bytes each), and the address of the result.
        std::string __generator_t::__shape_thunk_of(__fn_t & fn)
        {
            std::string key = fn.ret_type + (fn.returns_struct? "!" : "");
            for (const std::string & type : fn.param_types)
                key += "," + type;

            auto it = __shape_thunks.find(key);
            if (it != __shape_thunks.end())
                return it->second;

            std::string name = __stable_name("april.shape.", key);
            __shape_thunks[key] = name;

            llb::function_t & thunk = __module.define(name, "void", {
                { "ptr", "function" }, { "ptr", "values" }, { "ptr", "result" }
            });

            llb::value_t function { llb::types::ptr, "%function" };
            llb::value_t values   { llb::types::ptr, "%values" };
            llb::value_t result   { llb::types::ptr, "%result" };

            // A struct is a block of bytes: it takes the units that its size needs. A struct that
            // the function returns is written to the result, that is passed first.
            std::vector<llb::value_t> args;
            if (fn.returns_struct)
                args.push_back(result);

            int64_t unit = 0;
            for (size_t k = 0; k < fn.param_types.size(); k++)
            {
                const std::string & type = fn.param_types[k];
                args.push_back(thunk.load(type, thunk.gep_bytes(values, 8 * unit)));

                if (type[0] != '[')
                {
                    unit++;
                    continue;
                }

                // [N x i64], or [N x i8].
                int64_t count = std::stoll(type.substr(1));
                unit += type.find("x i64") != std::string::npos? count : (count + 7) / 8;
            }

            llb::value_t r = thunk.call_indirect(fn.ret_type, function, args);
            if (fn.ret_type != "void")
                thunk.store(r, result);

            thunk.ret();
            return name;
        }

        // Returns whether the member is a method of an interface that is called on the objects.
        bool __generator_t::__is_interface_member(rt_reflect_member_t * m)
        {
            return m->offset >= 0 && m->declaring != nullptr
                    && ((rt_type_t *)m->declaring)->get_ttype(__env) == ttype_t::interface_
                    && (m->flags & reflect_flag_field) == 0 && (m->flags & 16) == 0;
        }

        // Returns the key of a type, "null" if it has none.
        std::string __generator_t::__interface_key_of(rt_type_t * type)
        {
            // Object: every object is one (the key is 1, see april_native_is_instance).
            if (type != nullptr && type->get_kind() == rt_type_kind_t::general
                    && type->get_ttype(__env) == ttype_t::class_
                    && type->get_base_type(__env) == nullptr)
            {
                return "inttoptr (i64 1 to ptr)";
            }

            // The objects of reflection (Type, Method, ...) are handles: they have no descriptor
            // before them (the key is 2: they are not checked).
            if (type != nullptr && (type->get_kind() == rt_type_kind_t::general))
            {
                rt_sid_t sid = type->get_full_name(__env);
                string_t full = sid.value != nullptr? (string_t)*sid.value : string_t();

                if (full.find(_T("Reflection.")) == 0 || full.find(_T("System.Reflection.")) == 0)
                    return "inttoptr (i64 2 to ptr)";
            }

            for (size_t k = 0; k < __interfaces.size(); k++)
            {
                if (__interfaces[k] == type)
                    return __iface_symbol(k);
            }

            return "null";
        }

        // Generates the methods that Method.Invoke can call: those of the classes of the program
        // that have objects. Returns whether it found something to generate.
        bool __generator_t::__queue_invokable()
        {
            if (!__uses_invoke)
                return false;

            bool added = false;

            // The constructors of the attributes of the members that the tables have: their
            // classes have objects, and the constructors are called by Invoke.
            if (__uses_attributes)
            {
                auto visit = [&](void * key) {
                    if (!__attributes_done.insert(key).second)
                        return;

                    rt_reflect_attributes_t attributes;
                    if (!__reflection.get_attributes(key, &attributes))
                        return;

                    assembly_analyzer_t analyzer(__env, attributes.assembly);
                    for (ref_t ref : attributes.refs)
                    {
                        rt_attribute_t * attribute = attributes.assembly->get_attribute(ref);
                        rt_method_base_t * constructor = analyzer.get_method((*attribute)->constructor);

                        if (constructor == nullptr || (constructor->this_type() != rt_member_type_t::general
                                                    && constructor->this_type() != rt_member_type_t::generic))
                            continue;

                        try
                        {
                            __descriptor_of(constructor->get_host_type());
                            __invoke_tried.insert(constructor);

                            __fn_t * fn = __function_of(constructor);
                            if (!fn->queued)
                            {
                                fn->queued = true;
                                __queue.push_back(fn);
                            }

                            added = true;
                        }
                        catch (const error_t &)
                        {
                            continue;
                        }

                        // The types of the values that are the arguments of an Object (the box of
                        // a number or of a string) and of a Type: their descriptors are needed.
                        for (ref_t arg_ref : (*attribute)->arguments)
                        {
                            rt_attribute_argument_t * argument =
                                                attributes.assembly->get_attribute_argument(arg_ref);
                            ref_t value_ref = (*argument)->value;
                            if (value_ref == ref_t::null)
                                continue;

                            try
                            {
                                ref_t type_ref;
                                if (attributes.assembly->get_constant_type(value_ref, &type_ref))
                                {
                                    rt_type_t * type = analyzer.get_type(type_ref);
                                    if (type != nullptr)
                                    {
                                        __meta_descriptor_of(type);

                                        // typeof(A) of a class: the class that the program makes by its constructors
                                        // ([JsonConverter(typeof(A))]), its functions are generated.
                                        if (type->get_ttype(__env) == ttype_t::class_
                                                && (type->get_kind() == rt_type_kind_t::general
                                                    || type->get_kind() == rt_type_kind_t::generic)
                                                && !(is_general(type) && ((rt_general_type_t *)type)->is_generic_template()))
                                        {
                                            type->pre_new(__env);
                                            if (__class_of[type]->meta_only)
                                                added = true;

                                            __descriptor_of(type);
                                        }
                                    }
                                }
                                else if ((*argument)->value_type != ref_t::null)
                                {
                                    rt_type_t * type = analyzer.get_type((*argument)->value_type);
                                    if (type != nullptr
                                            && type->get_vtype(__env) != vtype_t::mobject_)
                                    {
                                        type->pre_new(__env);
                                        __descriptor_of(type);
                                        added = true;
                                    }
                                }
                            }
                            catch (const error_t &)
                            {
                                continue;
                            }
                        }
                    }
                };

                for (size_t k = 0; k < __classes.size(); k++)
                {
                    __class_t & c = *__classes[k];
                    if (c.meta_only || (c.type->get_kind() != rt_type_kind_t::general
                                        && c.type->get_kind() != rt_type_kind_t::generic))
                        continue;

                    // The table makes the attributes of the type known.
                    rt_reflect_type_t * info = __reflection.get_type(c.type);
                    visit(c.type);
                    visit(info->assembly);

                    for (int kind = 0; kind < 5; kind++)
                    {
                        rt_reflect_list_t & list = info->lists[kind];
                        for (int64_t i = 0; i < list.count; i++)
                        {
                            visit(list.items[i]);

                            for (int64_t p = 0; p < list.items[i]->param_count; p++)
                                visit(list.items[i]->params[p]);

                            for (int64_t p = 0; p < list.items[i]->gparam_count; p++)
                                visit(list.items[i]->gparams[p]);
                        }
                    }
                }
            }

            // The methods of the interfaces that the tables have: the classes have their functions in
            // the tables of their interfaces (the offset is the one of the method in it).
            for (size_t k = 0; k < __classes.size(); k++)
            {
                __class_t & c = *__classes[k];
                if (c.type->get_ttype(__env) != ttype_t::interface_
                        || (c.type->get_kind() != rt_type_kind_t::general
                            && c.type->get_kind() != rt_type_kind_t::generic))
                    continue;

                rt_reflect_type_t * info = __reflection.get_type(c.type);
                rt_reflect_list_t & list = info->lists[(int)rt_reflect_kind_t::method];

                for (int64_t i = 0; i < list.count; i++)
                {
                    rt_reflect_member_t * m = list.items[i];
                    if (!__is_interface_member(m) || __invoker_fn_of(m) == nullptr)
                        continue;

                    size_t index = __interface_index(c.type);
                    if (__interface_sites.insert({ index, (int)m->offset }).second)
                    {
                        __uses_find_interface = true;
                        added = true;

                        // The box of a number that it returns has its functions (ToString).
                        __promote_result_class(m);
                    }
                }
            }

            for (size_t k = 0; k < __classes.size(); k++)
            {
                __class_t & c = *__classes[k];
                vtype_t class_vtype = c.type->get_vtype(__env);
                bool is_number = (class_vtype >= vtype_t::int8_ && class_vtype < vtype_t::ptr_);

                // The classes, and the structs of the program, and the numbers (Int32.ToString).
                if (c.meta_only || (c.type->get_ttype(__env) != ttype_t::class_
                                    && !is_custom_struct(__env, c.type) && !is_number)
                        || (c.type->get_kind() != rt_type_kind_t::general
                            && c.type->get_kind() != rt_type_kind_t::generic))
                    continue;

                // The arrays have their own layout in native programs: their methods are the
                // functions of the runtime. The delegates are made and called by the code (the
                // constructor and Invoke are expanded inline): they have no functions.
                bool is_delegate = false;
                if (c.type->get_kind() == rt_type_kind_t::generic)
                {
                    string_t name = c.type->get_name(__env);
                    if (name.compare(0, 6, _T("Array<")) == 0)
                        continue;

                    is_delegate = name.compare(0, 9, _T("Delegate<")) == 0;
                }

                rt_reflect_type_t * info = __reflection.get_type(c.type);
                rt_reflect_list_t & list = info->lists[(int)rt_reflect_kind_t::method];

                for (int64_t i = 0; i < list.count; i++)
                {
                    rt_reflect_member_t * m = list.items[i];
                    rt_method_base_t * base = (rt_method_base_t *)m->static_data;

                    if (base == nullptr || (base->this_type() != rt_member_type_t::general
                                            && base->this_type() != rt_member_type_t::generic)
                            || !__invoke_tried.insert(base).second)
                        continue;

                    // The method of an instance of a generic type is generated for its arguments.
                    rt_method_t * method = base->this_type() == rt_member_type_t::general?
                        (rt_method_t *)base : ((rt_generic_method_t *)base)->template_;
                    decorate_t decorate = (decorate_t)(*method)->decorate;

                    // The constructors of a delegate that have params are expanded inline (they have
                    // no body that can be made).
                    bool inline_delegate_ctor = is_delegate && (*method)->trait == method_trait_t::constructor
                                                    && m->param_count > 0;

                    if (method->generic_param_count() > 0 || decorate.is_abstract
                            || decorate.is_extern || inline_delegate_ctor
                            || (*method)->trait == method_trait_t::static_constructor
                            || (is_number && (*method)->trait == method_trait_t::constructor))
                        continue;

                    try
                    {
                        __fn_t * fn = __function_of(base);
                        if (!fn->queued)
                        {
                            fn->queued = true;
                            __queue.push_back(fn);
                        }
                    }
                    catch (const error_t &)
                    {
                        continue;
                    }

                    added = true;
                    __promote_result_class(m);

                    // A virtual method is called through the descriptor of the object.
                    if (m->offset >= 0)
                    {
                        __virtual_sites.insert({ base->get_host_type(), (int)m->offset });
                    }
                }
            }

            return added;
        }

        // Returns whether the function is Invoke of a delegate (Delegate<R, A ...>).
        bool __generator_t::__is_delegate_invoke(__fn_t & fn)
        {
            rt_type_t * host = fn.base->get_host_type();
            if (host == nullptr || host->get_kind() != rt_type_kind_t::generic
                    || fn.base->this_type() != rt_member_type_t::generic)
                return false;

            std::string tname = __narrow(((rt_generic_type_t *)host)->template_->get_name(__env).c_str());
            return tname.compare(0, 9, "Delegate<") == 0 && __narrow(fn.base->get_name().c_str()) == "Invoke";
        }

        // Makes the function of Invoke of a delegate: the instance and the method are the fields of the
        // delegate, the method is called with the instance and the arguments.
        void __generator_t::__emit_delegate_invoke(__fn_t & fn)
        {
            rt_generic_type_t * dtype = (rt_generic_type_t *)fn.base->get_host_type();

            std::vector<msize_t> field_offsets;
            dtype->each_field(__env, [&](ref_t ref, rt_field_base_t *) {
                field_offsets.push_back(dtype->get_field_offset(__env, ref));
                return true;
            });

            if (field_offsets.size() != 2)
                throw _ED(__e_t::unsupported_type, dtype->get_name(__env));

            std::vector<std::pair<std::string, std::string>> params;
            if (fn.returns_struct)
                params.push_back({ "ptr", "retaddr" });

            for (size_t k = 0; k < fn.param_types.size(); k++)
            {
                params.push_back({ fn.param_types[k], "p" + std::to_string(k) });
            }

            const size_t hidden = fn.returns_struct? 1 : 0;
            llb::function_t & f = __module.define(fn.name, fn.ret_type, params);

            llb::value_t self = f.param(hidden);
            llb::value_t instance = f.load("ptr", f.gep_bytes(self, (int64_t)field_offsets[0]));
            llb::value_t target = f.load("ptr", f.gep_bytes(self, (int64_t)field_offsets[1]));

            std::vector<llb::value_t> call_args;
            if (fn.returns_struct)
                call_args.push_back(f.param(0));

            call_args.push_back(instance);
            for (size_t k = 1; k < fn.param_types.size(); k++)
                call_args.push_back(f.param(hidden + k));

            // A pending exception stays pending: the caller of this function looks at it.
            llb::value_t r = f.call_indirect(fn.ret_type, target, call_args);
            if (fn.ret_type == "void")
                f.ret();
            else
                f.ret(r);
        }

        // A function failed. When only Method.Invoke needs it, the method that made it needed is denied
        // and the module is made again (the exception retry_t); the others stop the generation.
        void __generator_t::__give_up(__fn_t * failed)
        {
            if (!__invoke_phase || failed->origin == nullptr || __denied.count(failed->origin->display))
                return;

            throw retry_t { failed->origin->display };
        }

        // Returns the symbol of a string of the program.
        std::string __generator_t::__text_global_of(const rt_char_t * s, bool as_object)
        {
            return __module.add_wstring(__units_of_string(s), 16, as_object).text;
        }

        // Returns the table of the constructor of an attribute, null if the type has none for it.
        rt_reflect_member_t * __generator_t::__constructor_member_of(rt_method_base_t * constructor)
        {
            rt_reflect_type_t * info = __reflection.get_type(constructor->get_host_type());
            rt_reflect_list_t & list = info->lists[(int)rt_reflect_kind_t::method];

            for (int64_t k = 0; k < list.count; k++)
            {
                if (list.items[k]->static_data == (void *)constructor)
                    return list.items[k];
            }

            return nullptr;
        }

        // Returns the field or the property of a type (or of its base types) that has a name.
        rt_reflect_member_t * __generator_t::__named_member_of(rt_type_t * type, const rt_char_t * name)
        {
            for (rt_type_t * t = type; t != nullptr; t = t->get_base_type(__env))
            {
                rt_reflect_type_t * info = __reflection.get_type(t);

                for (int kind : { (int)rt_reflect_kind_t::field, (int)rt_reflect_kind_t::property })
                {
                    rt_reflect_list_t & list = info->lists[kind];
                    for (int64_t k = 0; k < list.count; k++)
                    {
                        if (ustring_t(list.items[k]->name) == ustring_t(name))
                            return list.items[k];
                    }
                }
            }

            return nullptr;
        }

        // Encodes the value of a constant for the table of the attributes: the bits of a number, in
        // the type of what it is the value of, or a string.
        void __generator_t::__encode_attribute_value(const cvalue_t & value, rt_type_t * type,
                                    int64_t value_kind, int64_t size, uint64_t * bits, std::string * text)
        {
            *bits = 0;
            *text = "null";

            if (type == nullptr || value.is_null())
                return;

            vtype_t vtype = type->get_vtype(__env);

            if (vtype == vtype_t::string_)
            {
                if (value.value_type == cvalue_type_t::string)
                    *text = __text_global_of(value.rt_string(), true);   // The value of a String: the object.

                return;
            }

            if (value_kind != (int64_t)rt_reflect_value_kind_t::value
                    || value.value_type != cvalue_type_t::number)
                return;

            cvalue_t number = value.change_type(vtype);

            switch (vtype)
            {
                case vtype_t::float_: {
                    float v = number.number.get_value<float>();
                    uint32_t u = 0;
                    memcpy(&u, &v, sizeof(u));
                    *bits = u;
                }   break;

                case vtype_t::double_: {
                    double v = number.number.get_value<double>();
                    memcpy(bits, &v, sizeof(*bits));
                }   break;

                case vtype_t::bool_:
                    *bits = number.number.get_value<bool>()? 1 : 0;
                    break;

                case vtype_t::uint8_:
                case vtype_t::uint16_:
                case vtype_t::uint32_:
                case vtype_t::uint64_:
                case vtype_t::char_:
                    *bits = (uint64_t)number.number.get_value<uint64_t>();
                    break;

                default:
                    *bits = (uint64_t)number.number.get_value<int64_t>();
                    break;
            }

            if (size > 0 && size < 8)
                *bits &= ((uint64_t)1 << (8 * size)) - 1;
        }

        // Encodes the value of an argument.
        bool __generator_t::__encode_attribute_argument(rt_assembly_t * assembly,
                assembly_analyzer_t & analyzer, rt_attribute_argument_t * argument,
                rt_type_t * param_type, int64_t value_kind, int64_t size, uint64_t * bits,
                std::string * text, __attribute_extra_t * extra)
        {
            *bits = 0;
            *text = "null";

            ref_t value_ref = (*argument)->value;
            if (value_ref == ref_t::null)
                return true;

            // An array of numbers or of strings: the constants that follow one another are the rank,
            // the length of each dimension, and the elements.
            if (value_ref.extra == 1 && (*argument)->value_type != ref_t::null)
            {
                rt_type_t * element = analyzer.get_type((*argument)->value_type);
                if (element == nullptr)
                    return true;

                bool is_string = element->get_vtype(__env) == vtype_t::string_;
                int64_t element_size = is_string? 8 : (int64_t)element->get_size(__env);

                // The units of the block are those of the rank and the lengths, then the elements.
                auto int_at = [&](uint32_t k) {
                    cvalue_t value = assembly->get_constant(ref_t(value_ref.index + k, 1, 0));
                    return value.change_type(vtype_t::int32_).number.get_value<int32_t>();
                };

                int32_t rank = value_ref.count > 0? int_at(0) : 0;
                if (rank < 1 || (uint32_t)rank + 1 > value_ref.count)
                    throw _ED(__e_t::unsupported_type, _T("(an array of an attribute that has no header)"));

                uint32_t first = 1 + (uint32_t)rank;
                std::string units;

                for (uint32_t k = 0; k < value_ref.count; k++)
                {
                    uint64_t item_bits = 0;
                    std::string item_text = "null";

                    if (k < first)
                    {
                        item_bits = (uint64_t)(int64_t)int_at(k);
                    }
                    else
                    {
                        cvalue_t item = assembly->get_constant(ref_t(value_ref.index + k, 1, 0));
                        __encode_attribute_value(item, element,
                                (int64_t)rt_reflect_value_kind_t::value, element_size, &item_bits, &item_text);
                    }

                    units += std::string(k > 0? ", " : "") + "i64 "
                           + (k >= first && is_string? "ptrtoint (ptr " + item_text + " to i64)"
                                                     : std::to_string((int64_t)item_bits));
                }

                std::string block = "@" + __stable_name("april.array.", std::to_string(value_ref.count) + ":" + units, "", true);
                if (__array_block_names.insert(block).second)
                {
                    __module.add_global_line(block + " = constant [" + std::to_string(value_ref.count)
                                             + " x i64] [" + units + "]");
                }

                extra->kind = 5;
                extra->size = element_size;
                *bits = value_ref.count;
                *text = block;
                return true;
            }

            // typeof(A): the Type is the class.
            ref_t type_ref;
            if (assembly->get_constant_type(value_ref, &type_ref))
            {
                rt_type_t * type = analyzer.get_type(type_ref);
                std::string name = type != nullptr? __meta_descriptor_of(type) : std::string();

                if (!name.empty())
                {
                    extra->kind = 4;
                    extra->type = "@" + name;
                }

                return true;
            }

            cvalue_t value = assembly->get_constant(value_ref);

            // An Object takes the type of the value: the number or the string is boxed in it.
            if (param_type != nullptr && param_type->get_vtype(__env) == vtype_t::mobject_
                    && (value.value_type == cvalue_type_t::number
                        || value.value_type == cvalue_type_t::string)
                    && (*argument)->value_type != ref_t::null)
            {
                rt_type_t * value_type = analyzer.get_type((*argument)->value_type);
                if (value_type == nullptr)
                    return true;

                value_type->pre_new(__env);

                extra->kind = value.value_type == cvalue_type_t::string? 3 : 2;
                extra->size = (int64_t)value_type->get_size(__env);
                extra->type = "@" + __descriptor_of(value_type);

                __encode_attribute_value(value, value_type,
                        (int64_t)rt_reflect_value_kind_t::value, extra->size, bits, text);
                return true;
            }

            __encode_attribute_value(value, param_type, value_kind, size, bits, text);
            return true;
        }

        // Returns the symbol of the attributes of a member or of a type (see
        // april_native_attributes_t), "null" if it has none.
        std::string __generator_t::__attributes_of(void * key, const std::string & owner)
        {
            if (!__uses_attributes)
                return "null";

            auto found = __attribute_tables.find(key);
            if (found != __attribute_tables.end())
                return found->second;

            rt_reflect_attributes_t attributes;
            if (!__reflection.get_attributes(key, &attributes))
                return "null";

            std::string symbol = "@" + __stable_name("april.attrs.", owner);
            __attribute_tables[key] = "null";

            assembly_analyzer_t analyzer(__env, attributes.assembly);
            std::string items;
            size_t count = 0;

            for (ref_t ref : attributes.refs)
            {
                rt_attribute_t * attribute = attributes.assembly->get_attribute(ref);
                rt_method_base_t * constructor = analyzer.get_method((*attribute)->constructor);
                if (constructor == nullptr)
                    continue;

                rt_reflect_member_t * member = __constructor_member_of(constructor);
                if (member == nullptr || __invoker_fn_of(member) == nullptr)
                    continue;

                // The arguments of the constructor: the bits of a number, or a string; then the
                // named ones: the field or the property, and the value.
                std::string values, named;
                int64_t position = 0, named_count = 0;

                std::string prefix = symbol + "." + std::to_string(count);

                for (ref_t arg_ref : (*attribute)->arguments)
                {
                    rt_attribute_argument_t * argument = attributes.assembly->get_attribute_argument(arg_ref);

                    uint64_t bits = 0;
                    std::string text = "null";
                    __attribute_extra_t extra;

                    if ((*argument)->name_type == argument_name_type_t::field)
                    {
                        const rt_char_t * name = analyzer.to_cstr((*argument)->name);
                        rt_reflect_member_t * target = __named_member_of(constructor->get_host_type(), name);
                        if (target == nullptr)
                            continue;

                        __encode_attribute_argument(attributes.assembly, analyzer, argument,
                                (rt_type_t *)target->type, target->value_kind, target->size,
                                &bits, &text, &extra);

                        named += std::string(named_count > 0? ", " : "")
                               + "{ ptr, ptr, i64, ptr, i64, i64, ptr } { ptr "
                               + __text_global_of(name, true) + ", ptr " + __reflect_member_of(target) + ", i64 "
                               + std::to_string((int64_t)bits) + ", ptr " + text + ", i64 "
                               + std::to_string(extra.kind) + ", i64 " + std::to_string(extra.size)
                               + ", ptr " + extra.type + " }";
                        named_count++;
                        continue;
                    }

                    rt_reflect_member_t * p = position < member->param_count? member->params[position] : nullptr;
                    if (p != nullptr)
                    {
                        __encode_attribute_argument(attributes.assembly, analyzer, argument,
                                (rt_type_t *)p->type, p->value_kind, p->size, &bits, &text, &extra);
                    }

                    values += std::string(position > 0? ", " : "")
                            + "{ i64, ptr, i64, i64, ptr } { i64 "
                            + std::to_string((int64_t)bits) + ", ptr " + text + ", i64 "
                            + std::to_string(extra.kind) + ", i64 " + std::to_string(extra.size)
                            + ", ptr " + extra.type + " }";
                    position++;
                }

                std::string args = "null", named_table = "null";
                if (position > 0)
                {
                    args = prefix + ".a";
                    __module.add_global_line(args + " = constant [" + std::to_string(position)
                                             + " x { i64, ptr, i64, i64, ptr }] [" + values + "]");
                }

                if (named_count > 0)
                {
                    named_table = prefix + ".n";
                    __module.add_global_line(named_table + " = constant [" + std::to_string(named_count)
                                             + " x { ptr, ptr, i64, ptr, i64, i64, ptr }] [" + named + "]");
                }

                items += std::string(count > 0? ", " : "") + "{ ptr, ptr, i64, ptr } { ptr "
                       + __reflect_member_of(member) + ", ptr " + args + ", i64 "
                       + std::to_string(named_count) + ", ptr " + named_table + " }";
                count++;
            }

            if (count == 0)
                return "null";

            __module.add_global_line(symbol + ".items = constant [" + std::to_string(count)
                                     + " x { ptr, ptr, i64, ptr }] [" + items + "]");
            __module.add_global_line(symbol + " = constant { i64, ptr } { i64 "
                                     + std::to_string(count) + ", ptr " + symbol + ".items }");

            __attribute_tables[key] = symbol;
            return symbol;
        }

        // What a member of the reflection is, as a text (see __reflect_member_of).
        std::string __generator_t::__member_identity(rt_reflect_member_t * m)
        {
            auto found = __member_identities.find(m);
            if (found != __member_identities.end())
                return found->second;

            auto type_id = [&](void * t) { return t == nullptr? std::string("-") : __type_identity((rt_type_t *)t); };

            std::string id = (m->name != nullptr? __narrow(m->name) : std::string()) + "|" + std::to_string(m->flags) + "|"
                           + std::to_string(m->offset) + "|" + std::to_string(m->size) + "|" + std::to_string(m->value_kind) + "|"
                           + std::to_string(m->param_count) + "|" + std::to_string(m->gparam_count)
                           + "|d:" + type_id(m->declaring) + "|t:" + type_id(m->type);

            for (int64_t k = 0; k < m->param_count; k++)
                id += "|p(" + __member_identity(m->params[k]) + ")";

            for (int64_t k = 0; k < m->gparam_count; k++)
                id += "|g(" + __member_identity(m->gparams[k]) + ")";

            if (m->accessor_a != nullptr) id += "|a(" + __member_identity(m->accessor_a) + ")";
            if (m->accessor_b != nullptr) id += "|b(" + __member_identity(m->accessor_b) + ")";
            if (m->accessor_c != nullptr) id += "|c(" + __member_identity(m->accessor_c) + ")";

            rt_type_t * member_class = ((rt_type_t **)m)[-1];
            id += "|k:" + type_id(member_class);

            if (__fn_t * invoker_fn = __invoker_fn_of(m))
                id += "|f:" + invoker_fn->name;

            rt_reflect_attributes_t attributes;
            if (__uses_attributes && __reflection.get_attributes(m, &attributes))
            {
                id += "|attrs:" + __narrow(attributes.assembly->get_name().c_str());
                for (ref_t ref : attributes.refs)
                    id += "," + std::to_string((int64_t)(uint32_t)ref.index);
            }

            __member_identities[m] = id;
            return id;
        }

        // Returns the symbol of the table of a member (a parameter, an assembly): emitted once.
        std::string __generator_t::__reflect_member_of(rt_reflect_member_t * m, const std::string & path)
        {
            auto found = __reflect_members.find(m);
            if (found != __reflect_members.end())
                return found->second;

            // The name is made of what the member is (the same one in every build, whatever way it was found by: the unit and the programs
            // that use it have the same names): its fields, and those of the members that it has. The members of the same identity are the
            // same definition.
            std::string symbol = "@" + __stable_name("april.rm.", __member_identity(m), std::string(), true);
            if (!__reflect_emitted.insert(symbol).second)
            {
                __reflect_members[m] = symbol;
                return symbol;
            }

            __reflect_members[m] = symbol;

            // The names of the tables are read as texts by the library (the first character): Reflection_GetInfoName
            // gives the object of the string.
            auto text_of = [&](const rt_char_t * s) {
                return __module.add_wstring(__units_of(s), 16).text;
            };

            // The Type of a member: the descriptor of its class, null if the type has none.
            auto type_of = [&](void * t) -> std::string {
                if (t == nullptr)
                    return "null";

                auto it = __class_of.find((rt_type_t *)t);
                return it == __class_of.end()? "null" : "@" + it->second->name;
            };

            auto list_of = [&](rt_reflect_member_t ** items, int64_t count, const char * suffix) {
                if (count == 0)
                    return std::string("null");

                std::string text;
                for (int64_t k = 0; k < count; k++)
                    text += std::string(k > 0? ", " : "") + "ptr " + __reflect_member_of(items[k], symbol + suffix + "/" + std::to_string(k));

                std::string list = symbol + suffix;
                __module.add_global_line(list + " = constant [" + std::to_string(count)
                                         + " x ptr] [" + text + "]");
                return list;
            };

            std::string params = list_of(m->params, m->param_count, ".params");
            std::string gparams = list_of(m->gparams, m->gparam_count, ".gparams");
            std::string a = m->accessor_a != nullptr? __reflect_member_of(m->accessor_a, symbol + "/a") : "null";
            std::string b = m->accessor_b != nullptr? __reflect_member_of(m->accessor_b, symbol + "/b") : "null";
            std::string c = m->accessor_c != nullptr? __reflect_member_of(m->accessor_c, symbol + "/c") : "null";

            // A field: the key of the type that has it, or the global of its static data, and the
            // key of its type.
            std::string key_or_static = "null", type_key = "null", invoker = "null";
            __fn_t * invoker_fn = __invoker_fn_of(m);

            if (invoker_fn != nullptr)
            {
                // A method: its function, the key of its type, the function that calls it.
                if (__is_interface_member(m))
                {
                    // The function is the one of the object: found by the key of the interface and
                    // the offset.
                    key_or_static = "null";
                    type_key      = __iface_symbol(__interface_index((rt_type_t *)m->declaring));
                }
                else
                {
                    key_or_static = "@" + invoker_fn->name;
                    type_key      = __interface_key_of((rt_type_t *)m->declaring);
                }

                invoker       = "@" + __shape_thunk_of(*invoker_fn);
            }
            else if ((m->flags & reflect_flag_field) == 0)
            {
                // A parameter: the key of its type.
                if (m->value_kind == (int64_t)rt_reflect_value_kind_t::reference && m->type != nullptr)
                    type_key = __interface_key_of((rt_type_t *)m->type);
            }
            else if (m->value_kind != 0 && m->declaring != nullptr && (m->flags & (1 << 10)) != 0)
            {
                // A constant: the value is in the table.
                key_or_static = "null";
            }
            else if (m->value_kind != 0 && m->declaring != nullptr)
            {
                if ((m->flags & 16) != 0)
                    key_or_static = "@" + __static_data_global_of((rt_type_t *)m->declaring);
                else
                    key_or_static = __iface_symbol(__interface_index((rt_type_t *)m->declaring));

                rt_type_t * field_type = (rt_type_t *)m->type;
                if (field_type != nullptr && (field_type->get_kind() == rt_type_kind_t::general
                                              || field_type->get_kind() == rt_type_kind_t::generic
                                              || field_type->get_kind() == rt_type_kind_t::array))
                {
                    // Object and the objects of reflection have keys of their own.
                    std::string special = __interface_key_of(field_type);
                    type_key = special.compare(0, 8, "inttoptr") == 0? special
                        : __iface_symbol(__interface_index(field_type));
                }
            }

            // The word before the table is the class of the reflection that it is an object of (Method, Field ...).
            rt_type_t * member_class = ((rt_type_t **)m)[-1];
            std::string member_header = "null";
            if (member_class != nullptr)
            {
                auto class_it = __class_of.find(member_class);
                if (class_it != __class_of.end())
                    member_header = "@" + class_it->second->name;
            }

            const std::string member_body = "{ ptr, ptr, ptr, i64, ptr, ptr, i64, ptr, i64, ptr, ptr, i64, ptr, i64, i64, ptr, ptr, ptr }";
            __module.add_global_line(symbol + ".obj = constant { ptr, " + member_body + " } { ptr " + member_header + ", " + member_body + " { ptr "
                + text_of(m->name) + ", ptr " + type_of(m->declaring) + ", ptr " + type_of(m->type)
                + ", i64 " + std::to_string(m->flags) + ", ptr " + a + ", ptr " + b
                + ", i64 " + std::to_string(m->param_count) + ", ptr " + params
                + ", i64 " + std::to_string(m->gparam_count) + ", ptr " + gparams + ", ptr " + c + ", i64 " + std::to_string(m->offset)
                + ", ptr " + key_or_static + ", i64 " + std::to_string(m->size)
                + ", i64 " + std::to_string(m->value_kind) + ", ptr " + type_key
                + ", ptr " + invoker + ", ptr " + __attributes_of(m, symbol) + " } }");
            __module.add_global_line(symbol + " = alias " + member_body + ", ptr getelementptr inbounds ({ ptr, " + member_body
                + " }, ptr " + symbol + ".obj, i32 0, i32 1)");

            return symbol;
        }

        // Emits the table of reflection of a class (see rt_reflect_type_t), returns its symbol.
        std::string __generator_t::__reflect_meta_of(__class_t & c)
        {
            rt_reflect_type_t * info = __reflection.get_type(c.type);
            std::string meta = "@" + c.name + ".meta";

            auto type_of = [&](void * t) -> std::string {
                if (t == nullptr)
                    return "null";

                auto it = __class_of.find((rt_type_t *)t);
                return it == __class_of.end()? "null" : "@" + it->second->name;
            };

            std::string lists;
            for (int k = 0; k < 5; k++)
            {
                rt_reflect_list_t & list = info->lists[k];
                std::string items = "null";

                if (list.count > 0)
                {
                    std::string text;
                    for (int64_t i = 0; i < list.count; i++)
                        text += std::string(i > 0? ", " : "") + "ptr " + __reflect_member_of(list.items[i], meta + ".l" + std::to_string(k) + "/" + std::to_string(i));

                    items = meta + ".l" + std::to_string(k);
                    __module.add_global_line(items + " = constant [" + std::to_string(list.count)
                                             + " x ptr] [" + text + "]");
                }

                lists += std::string(k > 0? ", " : "") + "{ i64, ptr } { i64 " + std::to_string(list.count)
                       + ", ptr " + items + " }";
            }

            std::string assembly = info->assembly != nullptr? __reflect_member_of(info->assembly, "assembly") : "null";

            // The nest types: the descriptors of their classes.
            std::string nested_items = "null";
            if (info->nested.count > 0)
            {
                std::string text;
                for (int64_t i = 0; i < info->nested.count; i++)
                    text += std::string(i > 0? ", " : "") + "ptr " + type_of((void *)info->nested.items[i]);

                nested_items = meta + ".nested";
                __module.add_global_line(nested_items + " = constant [" + std::to_string(info->nested.count)
                                         + " x ptr] [" + text + "]");
            }

            // The size of the objects, and the attributes.
            int64_t size = 0;
            if (!c.meta_only && (c.type->get_ttype(__env) == ttype_t::class_ || c.type->get_ttype(__env) == ttype_t::enum_))
            {
                c.type->pre_new(__env);
                size = (int64_t)c.type->get_size(__env);
            }

            // An array type: the type of its items, whether they hold references, and the member that reads and writes one.
            if (info->element != nullptr)
                size = info->size;

            std::string element_member = info->element_member != nullptr? __reflect_member_of(info->element_member, meta + "/element") : "null";

            __module.add_global_line(meta + " = constant { ptr, i64, ptr, [5 x { i64, ptr }], i64, ptr, { i64, ptr }, ptr, i64, ptr } { ptr "
                + type_of(info->base) + ", i64 " + std::to_string(info->flags) + ", ptr " + assembly
                + ", [5 x { i64, ptr }] [" + lists + "], i64 " + std::to_string(size) + ", ptr "
                + __attributes_of(c.type, c.name) + ", { i64, ptr } { i64 " + std::to_string(info->nested.count)
                + ", ptr " + nested_items + " }, ptr " + type_of(info->element) + ", i64 " + std::to_string(info->element_flags)
                + ", ptr " + element_member + " }");

            return meta;
        }

        // The symbol of the descriptor of a class of the reflection (Reflection.Type ...), null when the program has none.
        std::string __generator_t::__reflection_class_symbol(const char_t * class_name)
        {
            if (!__uses_reflection)
                return "null";

            try
            {
                rt_type_t * type = __env.get_core_type(_T("Reflection"), class_name, 0);
                auto it = __class_of.find(type);
                return it == __class_of.end()? "null" : "@" + it->second->name;
            }
            catch (...)
            {
                return "null";
            }
        }

        // Returns whether a type is one of the classes that the tables of reflection are objects of (Reflection.Type ...): they are
        // tested for (o is Type) and have no functions.
        bool __generator_t::__is_reflection_class(rt_type_t * type)
        {
            if (type == nullptr || type->get_kind() != rt_type_kind_t::general)
                return false;

            for (const char_t * class_name : { _T("Type"), _T("Method"), _T("Field"), _T("Property"), _T("Event"), _T("Parameter"),
                                               _T("GenericParameter"), _T("Assembly"), _T("Member"), _T("ReflectionInfo") })
            {
                try
                {
                    if (type == __env.get_core_type(_T("Reflection"), class_name, 0))
                        return true;
                }
                catch (...)
                {
                }
            }

            return false;
        }

        // Emits the type descriptors.
        void __generator_t::__emit_descriptors()
        {
            __module.set_group(std::string());

            // The tables of reflection refer to other types: they are classes of their own (the
            // list grows).
            if (__uses_reflection)
            {
                // The classes that the tables of reflection are objects of (the word before a descriptor, and before a table).
                for (const char_t * class_name : { _T("Type"), _T("Method"), _T("Field"), _T("Property"), _T("Event"), _T("Parameter"), _T("GenericParameter"), _T("Assembly") })
                {
                    try
                    {
                        __meta_descriptor_of(__env.get_core_type(_T("Reflection"), class_name, 0));
                    }
                    catch (...)
                    {
                    }
                }

                for (size_t k = 0; k < __classes.size(); k++)
                {
                    rt_reflect_type_t * info = __reflection.get_type(__classes[k]->type);
                    __reflection.each_referenced_type(info, [&](rt_type_t * type) {
                        __meta_descriptor_of(type);
                    });
                }

                // The fields are read and written by the runtime: the keys of the types of the
                // checks, and the static data, are made before the tables of the casts are.
                for (size_t k = 0; k < __classes.size(); k++)
                {
                    rt_reflect_type_t * info = __reflection.get_type(__classes[k]->type);
                    rt_reflect_list_t & fields = info->lists[(int)rt_reflect_kind_t::field];

                    for (int64_t i = 0; i < fields.count; i++)
                    {
                        rt_reflect_member_t * m = fields.items[i];
                        if (m->value_kind == 0 || m->declaring == nullptr)
                            continue;

                        if ((m->flags & 16) != 0)
                            __static_data_global_of((rt_type_t *)m->declaring);
                        else
                            __interface_index((rt_type_t *)m->declaring);

                        rt_type_t * field_type = (rt_type_t *)m->type;
                        if (field_type != nullptr && (field_type->get_kind() == rt_type_kind_t::general
                                                      || field_type->get_kind() == rt_type_kind_t::generic
                                                      || field_type->get_kind() == rt_type_kind_t::array))
                            __interface_index(field_type);
                    }
                }

                // The methods are called by the runtime: the keys of the types that have them, and of
                // the types of their parameters that are references.
                for (size_t k = 0; k < __classes.size(); k++)
                {
                    rt_reflect_type_t * info = __reflection.get_type(__classes[k]->type);
                    rt_reflect_list_t & methods = info->lists[(int)rt_reflect_kind_t::method];

                    for (int64_t i = 0; i < methods.count; i++)
                    {
                        rt_reflect_member_t * m = methods.items[i];
                        if (__invoker_fn_of(m) == nullptr)
                            continue;

                        __interface_index((rt_type_t *)m->declaring);

                        for (int64_t p = 0; p < m->param_count; p++)
                        {
                            rt_type_t * type = (rt_type_t *)m->params[p]->type;
                            if (m->params[p]->value_kind == (int64_t)rt_reflect_value_kind_t::reference
                                    && type != nullptr && (type->get_kind() == rt_type_kind_t::general
                                                           || type->get_kind() == rt_type_kind_t::generic
                                                           || type->get_kind() == rt_type_kind_t::array))
                                __interface_index(type);
                        }
                    }
                }
            }

            for (auto & cp : __classes)
            {
                __class_t & c = *cp;
                __module.set_group(__group_of_type(c.type));

                // The functions of the class of an array are those of Array<T>.
                __class_t & functions = c.alias != nullptr? *c.alias : c;

                // The interface table.
                std::string table = "null";
                size_t table_count = functions.ifunctions.size() + functions.gfunctions.size();
                if (table_count > 0)
                {
                    // The rows are sorted by their text (the symbols are the same in every build): the order of the discovery
                    // of the interfaces is not.
                    std::vector<std::string> rows;
                    for (auto & it : functions.ifunctions)
                    {
                        rows.push_back("{ ptr, i64, ptr } { ptr " + __iface_symbol(it.first.first) + ", i64 " + std::to_string(it.first.second)
                                       + ", ptr @" + __virtual_symbol_of(it.second) + " }");
                    }

                    // The functions of the generic sites: the key of the site, offset 0.
                    for (auto & it : functions.gfunctions)
                    {
                        rows.push_back("{ ptr, i64, ptr } { ptr " + __generic_sites.at(it.first).symbol + ", i64 0"
                                       + ", ptr @" + __virtual_symbol_of(it.second) + " }");
                    }

                    std::sort(rows.begin(), rows.end());

                    std::string text = "@" + c.name + ".itab = constant ["
                                     + std::to_string(table_count) + " x { ptr, i64, ptr }] [";
                    for (size_t r = 0; r < rows.size(); r++)
                        text += std::string(r > 0? ", " : "") + rows[r];

                    __module.add_global_line(text + "]");
                    table = "@" + c.name + ".itab";
                }

                // The types the class is derived from or implements, among the keys.
                std::string casts = "null";
                size_t cast_count = 0;
                if (!c.meta_only || __is_reflection_class(c.type))
                {
                    c.type->pre_new(__env);
                    rt_vtable_t * vtbl = get_vtable(c.type);

                    // The class, its base classes and the interfaces it implements are always among the keys (so the
                    // table does not depend on the casts of the rest of the program); a key that the class matches by
                    // the variance of a generic interface is there only when the program uses it. Sorted by the symbols,
                    // which are the same in every build.
                    std::set<std::string> symbols;
                    symbols.insert(__iface_symbol(__interface_index(c.type)));

                    for (msize_t b = 0; b < vtbl->base_type_count; b++)
                        symbols.insert(__iface_symbol(__interface_index(vtbl->base_types[b])));

                    for (msize_t i = 0; i < vtbl->interface_count; i++)
                        symbols.insert(__iface_symbol(__interface_index(vtbl->interfaces->interfaces[i].interface_type)));

                    for (size_t k = 0; k < __interfaces.size(); k++)
                    {
                        rt_type_t * key = __interfaces[k];
                        if (vtbl->search_vtable_interface_variant(__env, key) != nullptr)
                            symbols.insert(__iface_symbol(k));
                    }

                    std::string text;
                    for (const std::string & symbol : symbols)
                    {
                        text += std::string(cast_count > 0? ", " : "") + "ptr " + symbol;
                        cast_count++;
                    }

                    if (cast_count > 0)
                    {
                        __module.add_global_line("@" + c.name + ".casts = constant ["
                                                 + std::to_string(cast_count) + " x ptr] [" + text + "]");
                        casts = "@" + c.name + ".casts";
                    }
                }

                // The virtual functions: the class has the ones up to its last, the name, the full name and the table of reflection
                // are before them (the descriptor does not depend on the other classes of the program).
                size_t vcount = functions.vfunctions.empty()? 0 : (size_t)(functions.vfunctions.rbegin()->first + 1);
                std::string vtext;
                for (size_t k = 0; k < vcount; k++)
                {
                    auto it = functions.vfunctions.find((int)k);
                    vtext += std::string(k > 0? ", " : "") + "ptr "
                           + (it == functions.vfunctions.end()? "null" : "@" + __virtual_symbol_of(it->second));
                }

                // The name of the type.
                llb::value_t name_value = __module.add_wstring(__units_of(c.type->get_name(__env).ce_str()), 16, true);

                // The full name of the type.
                // (the name of the assembly is before it when the assembly is a library, as the reflection of the interpreter does)
                std::u32string full_units = __units_of(c.type->get_full_name(__env).ce_str());
                if (c.type->get_kind() == rt_type_kind_t::general)
                {
                    rt_assembly_t * owner = nullptr;
                    try
                    {
                        owner = c.type->get_assembly();
                    }
                    catch (...)
                    {
                    }

                    if (owner != nullptr && owner->get_entry_point() == nullptr)
                        full_units = __units_of(owner->get_name().ce_str()) + U"." + full_units;
                }

                llb::value_t full_name_value = __module.add_wstring(full_units, 16, true);

                std::string meta = __uses_reflection? __reflect_meta_of(c) : "null";

                // The word before the descriptor is the one that an object has: its class. A descriptor is a Type for the program, and a
                // Type is an object of Reflection.Type (is, as, GetType(), the hash code of a key of a Dictionary).
                std::string vtype = "[" + std::to_string(vcount) + " x ptr]";
                std::string body = "{ ptr, i64, ptr, i64, ptr, ptr, ptr, " + vtype + " }";
                __module.add_global_line(
                    "@" + c.name + ".obj = constant { ptr, " + body + " } { ptr " + __reflection_class_symbol(_T("Type"))
                    + ", " + body + " { ptr "
                    + table + ", i64 " + std::to_string(table_count) + ", ptr " + casts
                    + ", i64 " + std::to_string(cast_count) + ", ptr "
                    + name_value.text + ", ptr " + full_name_value.text + ", ptr " + meta + ", " + vtype + " [" + vtext + "] } }"
                );
                __module.add_global_line(
                    "@" + c.name + " = alias " + body + ", ptr getelementptr inbounds ({ ptr, " + body
                    + " }, ptr @" + c.name + ".obj, i32 0, i32 1)"
                );
            }

            __module.set_group(std::string());

            // The functions that run the destructors of an object: its class, then its base classes. A destructor that throws
            // does not stop the program: the exception that is pending is dropped.
            for (auto & it : __finalizers)
            {
                llb::function_t & thunk = __module.define(it.second.name, "void", { { "ptr", "object" } });

                for (__fn_t * fn : it.second.functions)
                    thunk.call("void", fn->name, { llb::value_t { llb::types::ptr, "%object" } });

                thunk.store(llb::value_t { llb::types::ptr, "null" }, llb::value_t { llb::types::ptr, "@april.exception" });
                thunk.ret();
            }

            for (const __generic_site_t & site : __generic_sites)
                __module.add_global_line(site.symbol + " = constant i8 0");

            for (size_t k = 0; k < __interfaces.size(); k++)
                __module.add_global_line(__iface_symbol(k) + " = constant i8 0");
        }

        // Emits `main` and the initializer of the library functions.
        void __generator_t::__emit_main(__fn_t & entry)
        {
            __module.set_group(std::string());

            if (!__static_data_map.empty())
                __uses_new_object = true;

            // The runtime support, declared.
            __module.declare(APRIL_NATIVE_SYM_INIT,         "void", { "ptr" });
            __module.declare(APRIL_NATIVE_SYM_SET_STRING_TYPE, "void", { "ptr" });
            __module.declare(APRIL_NATIVE_SYM_ADD_ROOT,     "void", { "ptr" });
            __module.declare(APRIL_NATIVE_SYM_SHUTDOWN,     "void", { });
            __module.declare(APRIL_NATIVE_SYM_SET_ARGS,     "void", { "i32", "ptr" });
            __module.declare(APRIL_NATIVE_SYM_EXIT_CODE,    "i32",  { });
            __module.declare(APRIL_NATIVE_SYM_FIND_LIBFUNC, "ptr",  { "ptr" });
            __module.declare(APRIL_NATIVE_SYM_INVOKE,       "void", { "ptr", "ptr" });

            if (__uses_invoke_free)
                __module.declare(APRIL_NATIVE_SYM_INVOKE_FREE, "void", { "ptr", "ptr" });

            if (__uses_new_object)
                __module.declare(APRIL_NATIVE_SYM_NEW_OBJECT, "ptr", { "i64", "ptr" });

            if (__uses_finalizers)
                __module.declare(APRIL_NATIVE_SYM_NEW_FINALIZABLE, "ptr", { "i64", "ptr", "ptr" });

            __module.add_global_line("@april.exception = global ptr null");
            __module.add_global_line("@april.yield = global ptr null");
            __module.declare(APRIL_NATIVE_SYM_UNHANDLED, "void", { "ptr" });
            if (__uses_thread_start)
                __module.declare(APRIL_NATIVE_SYM_EXCEPTION_SLOT, "ptr", { });
            __module.declare(APRIL_NATIVE_SYM_YIELD_FLAG, "ptr", { });

            if (__uses_poll)
                __module.declare(APRIL_NATIVE_SYM_SAFEPOINT, "void", { });

            if (__uses_thread_static)
                __module.declare(APRIL_NATIVE_SYM_THREAD_STATIC, "ptr", { "i64", "ptr" });

            if (__uses_thread_start)
                __module.declare(APRIL_NATIVE_SYM_THREAD_START, "i64", { "ptr", "ptr", "i8" });

            if (__callback_fn != nullptr)
                __module.declare(APRIL_NATIVE_SYM_SET_CALLBACK, "void", { "ptr" });

            if (__uses_find_interface)
                __module.declare(APRIL_NATIVE_SYM_FIND_IFACE, "ptr", { "ptr", "ptr", "i64" });

            if (__uses_field_access)
            {
                __module.declare(APRIL_NATIVE_SYM_REFLECT_CHECK, "i32", { "ptr", "ptr", "ptr", "i32" });
                __module.declare(APRIL_NATIVE_SYM_REFLECT_GET,   "ptr", { "ptr", "ptr" });
                __module.declare(APRIL_NATIVE_SYM_REFLECT_SET,   "void", { "ptr", "ptr", "ptr" });
            }

            if (__uses_find_member)
            {
                __module.declare(APRIL_NATIVE_SYM_REFLECT_FIND_COUNT, "i32", { "ptr", "i32", "ptr" });
                __module.declare(APRIL_NATIVE_SYM_REFLECT_FIND, "ptr", { "ptr", "i32", "ptr", "i32" });
                __module.declare(APRIL_NATIVE_SYM_REFLECT_FIND_CTOR, "ptr", { "ptr" });
            }

            if (__uses_enum_number)
            {
                __module.declare(APRIL_NATIVE_SYM_ENUM_NUMBER, "i64", { "ptr", "ptr" });
                __module.declare(APRIL_NATIVE_SYM_ENUM_TO_STRING, "ptr", { "ptr", "ptr" });
                __module.declare(APRIL_NATIVE_SYM_ENUM_PARSE, "ptr", { "ptr", "ptr", "ptr", "i8" });
            }

            if (__uses_attributes)
            {
                __module.declare(APRIL_NATIVE_SYM_ATTR_COUNT, "i32", { "ptr" });
                __module.declare(APRIL_NATIVE_SYM_ATTR_CTOR, "ptr", { "ptr", "i32" });
                __module.declare(APRIL_NATIVE_SYM_ATTR_ARG_COUNT, "i32", { "ptr", "i32" });
                __module.declare(APRIL_NATIVE_SYM_ATTR_ARG, "ptr", { "ptr", "i32", "i32" });
                __module.declare(APRIL_NATIVE_SYM_ATTR_NAMED_COUNT, "i32", { "ptr", "i32" });
                __module.declare(APRIL_NATIVE_SYM_ATTR_NAMED_NAME, "ptr", { "ptr", "i32", "i32" });
                __module.declare(APRIL_NATIVE_SYM_ATTR_NAMED_VALUE, "ptr", { "ptr", "i32", "i32" });
            }

            if (__uses_invoke)
            {
                __module.declare(APRIL_NATIVE_SYM_REFLECT_CHECK_INVOKE, "i32", { "ptr", "ptr", "ptr" });
                __module.declare(APRIL_NATIVE_SYM_REFLECT_CHECK_METHOD, "i32", { "ptr", "i32" });
                __module.declare(APRIL_NATIVE_SYM_REFLECT_INVOKE, "ptr", { "ptr", "ptr", "ptr" });
            }

            if (__uses_arrays)
            {
                __module.declare(APRIL_NATIVE_SYM_NEW_ARRAY, "ptr", { "i64", "i32", "ptr", "ptr", "i32" });
                __module.declare(APRIL_NATIVE_SYM_ARRAY_ELEMENT, "ptr", { "ptr", "ptr", "i32", "i64" });
                __module.declare(APRIL_NATIVE_SYM_ARRAY_TRY, "ptr", { "ptr", "ptr", "i32", "i64" });
                __module.declare(APRIL_NATIVE_SYM_ARRAY_LINEAR, "ptr", { "ptr", "i32", "i64" });
                __module.declare(APRIL_NATIVE_SYM_ARRAY_LENGTH, "i32", { "ptr" });
                __module.declare(APRIL_NATIVE_SYM_ARRAY_RANK, "i32", { "ptr" });
                __module.declare(APRIL_NATIVE_SYM_ARRAY_LENGTH_OF, "i32", { "ptr", "i32" });
            }

            if (__uses_cast)
            {
                __module.declare(APRIL_NATIVE_SYM_IS_INSTANCE, "i8", { "ptr", "ptr" });
                __module.declare(APRIL_NATIVE_SYM_CAST, "ptr", { "ptr", "ptr" });
            }

            if (__uses_memcpy)
                __module.declare("llvm.memcpy.p0.p0.i64", "void", { "ptr", "ptr", "i64", "i1" });

            if (__uses_memset)
                __module.declare("llvm.memset.p0.i64", "void", { "ptr", "i8", "i64", "i1" });

            if (__uses_trunc)
                __module.declare("llvm.trunc.f64", "double", { "double" });

            if (__uses_trap)
                __module.declare("llvm.trap", "void", { });

            for (auto && it : __math_symbols)
                __module.declare(it.first, "double", std::vector<std::string>((size_t)it.second, "double"));

            for (auto && it : __overflow_intrinsics)
                __module.declare(it.first, "{ " + it.second + ", i1 }", { it.second, it.second });

            // Globals of the library function pointers, resolved at startup by name.
            for (const std::string & name : __used_libfuncs)
            {
                __module.add_global_line(
                    "@" + __libfunc_global(name) + " = global ptr null"
                );
            }

            llb::function_t & init = __module.define("april.init_libfuncs", "void", { });
            for (const std::string & name : __used_libfuncs)
            {
                llb::value_t name_ptr = __module.add_cstring(name);
                llb::value_t fp = init.call("ptr", APRIL_NATIVE_SYM_FIND_LIBFUNC, { name_ptr });

                init.store(fp, llb::value_t { llb::types::ptr, "@" + __libfunc_global(name) });
            }
            init.ret();

            // The variable of the pending exception: one for each thread when the program starts threads.
            llb::function_t & exc_slot = __module.define("april.exc_slot", "ptr", { });
            if (__uses_thread_start)
                exc_slot.ret(exc_slot.call("ptr", APRIL_NATIVE_SYM_EXCEPTION_SLOT, { }));
            else
                exc_slot.ret(llb::value_t { llb::types::ptr, "@april.exception" });

            // The table of an assembly of a unit: the assembly, and the types that it lists. A program that loads the assembly (Assembly.Load)
            // reads it. A program has the tables of the assemblies that it has (Assembly.GetLoaded, Assembly.GetTypes): the types that it defines.
            std::vector<std::string> assembly_tables;
            {
                std::map<std::string, std::vector<rt_type_t *>> listed;
                if (__unit != nullptr && __unit->make)
                {
                    listed = __assembly_types;
                }
                else
                {
                    for (auto & c : __classes)
                    {
                        if (c->alias != nullptr || c->type->get_kind() != rt_type_kind_t::general || __module.is_external(c->name))
                            continue;

                        rt_general_type_t * general = static_cast<rt_general_type_t *>(c->type);
                        if (general->generic_param_count() > 0 || general->is_generic_template() || general->get_host_type() != nullptr
                                || string_t(general->get_name(__env)) == _T("Void"))
                            continue;

                        rt_assembly_t * owner = nullptr;
                        try
                        {
                            owner = general->get_assembly();
                        }
                        catch (...)
                        {
                        }

                        if (owner != nullptr)
                            listed[__narrow(owner->get_name().c_str())].push_back(c->type);
                    }
                }

                for (auto & it : listed)
                {
                    std::string list, assembly = "null";
                    size_t count = 0;

                    for (rt_type_t * type : it.second)
                    {
                        auto found = __class_of.find(type);
                        if (found == __class_of.end())
                            continue;

                        if (assembly == "null")
                        {
                            rt_reflect_type_t * info = __reflection.get_type(type);
                            if (info->assembly != nullptr)
                                assembly = __reflect_member_of(info->assembly, "assembly");
                        }

                        list += std::string(count++ > 0? ", " : "") + "ptr @" + found->second->name;
                    }

                    if (assembly == "null")
                        continue;

                    __module.add_global_line("@april.assembly." + it.first + " = constant { ptr, i64, [" + std::to_string(count) + " x ptr] } { ptr "
                                             + assembly + ", i64 " + std::to_string(count) + ", [" + std::to_string(count) + " x ptr] [" + list + "] }");
                    assembly_tables.push_back("april.assembly." + it.first);
                }
            }

            if (!assembly_tables.empty())
                __module.declare(APRIL_NATIVE_SYM_ADD_ASSEMBLY, "void", { "ptr" });

            // A unit starts instead of main: the pointers of its libfuncs, the static data and the static constructors of its assemblies, which
            // the program calls (april.unit.init) before its own.
            if (__unit != nullptr && __unit->make)
            {
                llb::function_t & unit_init = __module.define("april.unit.init." + (__unit->assemblies.empty()? std::string("System") : __unit->assemblies[0]), "void", { });

                for (const std::string & name : __used_libfuncs)
                {
                    llb::value_t name_ptr = __module.add_cstring(name);
                    llb::value_t fp = unit_init.call("ptr", APRIL_NATIVE_SYM_FIND_LIBFUNC, { name_ptr });

                    unit_init.store(fp, llb::value_t { llb::types::ptr, "@" + __libfunc_global(name) });
                }

                if (__callback_fn != nullptr)
                    unit_init.call("void", APRIL_NATIVE_SYM_SET_CALLBACK, { llb::value_t { llb::types::ptr, "@" + __callback_fn->name } });

                for (const std::string & table : assembly_tables)
                    unit_init.call("void", APRIL_NATIVE_SYM_ADD_ASSEMBLY, { llb::value_t { llb::types::ptr, "@" + table } });

                for (auto & it : __static_data_map)
                {
                    // (the data of the units before it are made by them)
                    if (__module.is_external(it.second.global))
                        continue;

                    llb::value_t slot { llb::types::ptr, "@" + it.second.global };
                    llb::value_t obj = unit_init.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, {
                        llb::const_int("i64", it.second.size),
                        llb::value_t { llb::types::ptr, "@" + it.second.desc }
                    });

                    unit_init.store(obj, slot);
                    unit_init.call("void", APRIL_NATIVE_SYM_ADD_ROOT, { slot });
                }

                for (__fn_t * ctor : __static_constructors)
                {
                    if (!__module.is_external(ctor->name))
                        unit_init.call("void", ctor->name, { });
                }

                unit_init.ret();
                return;
            }

            // main.
            llb::function_t & main_f = __module.define("main", "i32",
                { { "i32", "argc" }, { "ptr", "argv" } }
            );

            // The collector scans the stack up to the frame of `main`.
            llb::value_t stack_base = main_f.alloca_("i8", "stackbase");
            main_f.call("void", APRIL_NATIVE_SYM_INIT, { stack_base });
            main_f.call("void", APRIL_NATIVE_SYM_SET_ARGS,
                        { main_f.param(0), main_f.param(1) });
            main_f.call("void", APRIL_NATIVE_SYM_SET_STRING_TYPE, { llb::value_t { llb::types::ptr, __module.string_type_symbol } });
            main_f.call("void", APRIL_NATIVE_SYM_ADD_ROOT,
                        { llb::value_t { llb::types::ptr, "@april.exception" } });

            // The runtime tells where the flag of the safepoints is.
            main_f.store(main_f.call("ptr", APRIL_NATIVE_SYM_YIELD_FLAG, { }),
                         llb::value_t { llb::types::ptr, "@april.yield" });
            main_f.call("void", "april.init_libfuncs", { });
            if (__callback_fn != nullptr)
                main_f.call("void", APRIL_NATIVE_SYM_SET_CALLBACK, { llb::value_t { llb::types::ptr, "@" + __callback_fn->name } });

            for (const std::string & table : assembly_tables)
                main_f.call("void", APRIL_NATIVE_SYM_ADD_ASSEMBLY, { llb::value_t { llb::types::ptr, "@" + table } });

            // The resources of the assemblies (Resource.GetBytes): they are constants of the program, that the
            // runtime finds by the name. Only a program that reads resources has them.
            // A program that calls a function of a library (DllImport) has the native parts of the assemblies for this platform, so that the
            // libraries that are inside an assembly are found (the resources named <Assembly>.native.<platform>.<file>).
            bool reads_resources = __used_libfuncs.count("Resource_GetSize") != 0 || __used_libfuncs.count("Resource_Read") != 0;
            // The code of System that a unit has is not seen here: it reads resources (the time zones, the tables of the cultures) when it runs.
            if (__unit != nullptr && !__unit->make)
                reads_resources = true;
            if (reads_resources || !__dllimports.empty())
            {
                __module.declare(APRIL_NATIVE_SYM_ADD_RESOURCE, "void", { "ptr", "ptr", "i64" });

                for (int k = 0; k < __env.assemblies.count(); k++)
                {
                    rt_assembly_t * assembly = __env.assemblies.at(k);

                    for (int index = 0, count = assembly->get_resource_count(); index < count; index++)
                    {
                        string_t name = (string_t)assembly->get_resource_name(index);
                        rt_bytes_t bytes = assembly->get_resource_bytes(index);

                        if (!reads_resources && string_convert<char_t, char>(name).find(".native." + os::runtime_id() + ".") == std::string::npos)
                            continue;

                        llb::value_t name_ptr = __module.add_cstring(string_convert<char_t, char>(name));
                        llb::value_t data_ptr = __module.add_cstring(
                            std::string((const char *)bytes.bytes, bytes.bytes == nullptr? 0 : bytes.length)
                        );

                        main_f.call("void", APRIL_NATIVE_SYM_ADD_RESOURCE, {
                            name_ptr, data_ptr, llb::const_int("i64", (int64_t)bytes.length)
                        });
                    }
                }
            }

            // The unit that the program has: its static data and constructors are made by it.
            if (__unit != nullptr && !__unit->make)
            {
                for (const std::string & init : __unit->inits)
                {
                    __module.declare(init, "void", { });
                    main_f.call("void", init, { });
                }
            }

            for (auto & it : __static_data_map)
            {
                if (__module.is_external(it.second.global))
                    continue;

                llb::value_t slot { llb::types::ptr, "@" + it.second.global };
                llb::value_t obj = main_f.call("ptr", APRIL_NATIVE_SYM_NEW_OBJECT, {
                    llb::const_int("i64", it.second.size),
                    llb::value_t { llb::types::ptr, "@" + it.second.desc }
                });

                main_f.store(obj, slot);
                main_f.call("void", APRIL_NATIVE_SYM_ADD_ROOT, { slot });
            }

            for (__fn_t * ctor : __static_constructors)
            {
                if (!__module.is_external(ctor->name))
                    main_f.call("void", ctor->name, { });
            }

            main_f.call(entry.ret_type, entry.name, { });

            // An exception that nothing caught.
            llb::value_t pending = main_f.load("ptr", main_f.call("ptr", "april.exc_slot", { }));
            std::string unhandled = main_f.new_block("unhandled"), finish = main_f.new_block("finish");
            main_f.cond_br(main_f.icmp("ne", pending, llb::const_null()), unhandled, finish);

            main_f.set_block(unhandled);
            main_f.call("void", APRIL_NATIVE_SYM_UNHANDLED, { pending });
            main_f.unreachable();

            main_f.set_block(finish);
            main_f.call("void", APRIL_NATIVE_SYM_SHUTDOWN, { });
            main_f.ret(main_f.call("i32", APRIL_NATIVE_SYM_EXIT_CODE, { }));
        }

        //-------- ---------- ---------- ---------- ----------

        // Generates the module text.
        void __generator_t::generate()
        {
            rt_assembly_t * main_assembly = __env.assemblies.load_main_assembly();
            rt_method_t * entry_point = main_assembly->get_entry_point();

            if (entry_point == nullptr)
                throw _ED(__e_t::no_entry_point, main_assembly->get_name());

            __fn_t * entry = __function_of(entry_point);

            // (A task that the program waits for in the entry point is a reference that nothing uses.)
            if (!entry->param_types.empty() || (entry->ret_type != "void" && entry->ret_type != "ptr"))
            {
                throw _ED(__e_t::unsupported_method, entry->display,
                          _T("entry points with arguments or a return value"));
            }

            // Making a unit has no program: the functions that the assemblies have are the roots.
            const bool making_unit = __unit != nullptr && __unit->make;

            if (__unit != nullptr && !__unit->make)
            {
                std::unordered_set<std::string> names(__unit->defined.begin(), __unit->defined.end());
                __module.set_external(std::move(names));
            }
            else if (making_unit)
            {
                // What the programs define, and the unit uses: declared in the unit; and what the units before it define (a unit is made over them).
                std::unordered_set<std::string> names(__unit->defined.begin(), __unit->defined.end());
                for (const char * name : { "main", "april.init_libfuncs", "april.exc_slot", "april.exception", "april.yield" })
                    names.insert(name);

                __module.set_external(std::move(names));
            }

            if (!making_unit)
            {
                entry->queued = true;
                __queue.push_back(entry);
            }

            // The bodies of the functions of the unit are not made here, and they set these flags: a program that has the
            // unit makes its classes and code as the unit does.
            if (__unit != nullptr)
            {
                // The programs that have the unit use what they like of it: its tables are those of a program that reflects on everything
                // (the invokers of the methods, the attributes, the fields), and its code has the safepoints and the exception slot of a program
                // with threads.
                __uses_reflection = __uses_field_access = __uses_enum_number = __uses_find_member = true;
                __uses_invoke = __uses_attributes = true;
                __uses_thread_start = __uses_poll = true;
            }

            // The static constructors of the libraries run before the entry point (the main assembly calls its own at the
            // beginning of the entry point): the core library first, the others use it.
            auto add_static_constructors = [&](rt_assembly_t * assembly) {
                if (assembly == main_assembly)
                    return;

                assembly->each_static_constructor([&](ref_t ref) {
                    __fn_t * ctor = __function_of(assembly->get_method(ref));
                    if (!ctor->queued)
                    {
                        ctor->queued = true;
                        __queue.push_back(ctor);
                    }

                    __static_constructors.push_back(ctor);
                });
            };

            // The libraries that the program refers to are loaded now, not when the code that uses them runs.
            load_referenced_assemblies(__env);

            // The assemblies of a unit are all in it, the ones that the program that makes it does not refer to too.
            if (making_unit)
            {
                for (const std::string & name : __unit->assemblies)
                    __env.assemblies.load_assembly(_T(""), string_convert<char, char_t>(name));
            }

            add_static_constructors(__env.get_core_assembly());

            for (int k = 0; k < __env.assemblies.count(); k++)
            {
                if (__env.assemblies.at(k) != __env.get_core_assembly())
                    add_static_constructors(__env.assemblies.at(k));
            }

            // The functions that the queue got since `from` have the origin: only Method.Invoke
            // needs them.
            auto set_origins = [&](size_t from, __fn_t * origin) {
                for (size_t k = from; k < __queue.size(); k++)
                {
                    if (__queue[k]->origin == nullptr)
                        __queue[k]->origin = origin != nullptr? origin : __queue[k];
                }
            };

            // The strings of the program are objects of System.String: the head of each one holds the descriptor of the type.
            {
                rt_general_type_t * string_type = __env.get_core_type(_T(""), _T("String"), 0);
                string_type->pre_new(__env);
                __module.string_type_symbol = "@" + __descriptor_of(string_type);
            }

            // Emitting functions finds classes and call sites, which find functions...
            auto run_queue = [&]() {
                do
                {
                    do
                    {
                        while (!__queue.empty())
                        {
                            __fn_t * fn = __queue.front();
                            __queue.pop_front();

                            size_t queued_before = __queue.size();

                            try
                            {
                                __emit(*fn);
                            }
                            catch (const error_t &)
                            {
                                __give_up(fn);
                                throw;
                            }
                            catch (const llb::ll_error_t &)
                            {
                                __give_up(fn);
                                throw;
                            }

                            if (__invoke_phase)
                                set_origins(queued_before, fn->origin);

                            if (__trim != nullptr && __trim->progress)
                                __trim->progress((int)++__made_count, (int)(__made_count + __queue.size()));
                        }

                        // The functions that the program needs are all made before the first of those that
                        // only Invoke needs: a failure of the latter does not stop the program.
                        size_t queued_before = __queue.size();
                        bool more = __resolve_virtuals();

                        if (__invoke_phase)
                            set_origins(queued_before, nullptr);

                        if (!more && __queue.empty())
                            break;
                    }
                    while (true);

                    size_t queued_before = __queue.size();
                    bool more = __queue_invokable();

                    if (more)
                        __invoke_phase = true;

                    set_origins(queued_before, nullptr);

                    if (!more)
                        break;
                }
                while (true);
            };

            run_queue();

            // APRIL_NATIVE_ROOTS=System,...: every function (not generic) and every class (not generic) of the assemblies
            // are in the module too, as if Method.Invoke needed them (one that cannot be made is left out): the module of a
            // library that is made once, whatever the programs use of it.
            std::string roots_text;
            if (making_unit)
            {
                for (const std::string & name : __unit->assemblies)
                    roots_text += (roots_text.empty()? "" : ",") + name;
            }
            else if (const char * roots = std::getenv("APRIL_NATIVE_ROOTS"))
            {
                roots_text = roots;
            }

            // Not trimmed: every assembly (but the ones that the unit has) gives all its functions and classes.
            const bool all_roots = __trim != nullptr && __trim->all_roots;
            std::string except_names = ",";
            if (all_roots)
            {
                for (const std::string & name : __trim->except)
                    except_names += name + ",";
            }

            if (!roots_text.empty() || all_roots)
            {
                std::string names = std::string(",") + roots_text + ",";
                __invoke_phase = true;

                for (int k = 0; k < __env.assemblies.count(); k++)
                {
                    rt_assembly_t * assembly = __env.assemblies.at(k);
                    std::string assembly_name = __narrow(assembly->get_name().c_str());
                    bool wanted = all_roots? except_names.find("," + assembly_name + ",") == std::string::npos
                                           : names.find("," + assembly_name + ",") != std::string::npos;
                    if (!wanted)
                        continue;

                    for (int index = 0, count = assembly->get_type_count(); index < count; index++)
                    {
                        rt_general_type_t * type = assembly->get_type(ref_t(index));
                        // (System.Void has no value: its methods have no `this`.)
                        if (type == nullptr || type->generic_param_count() > 0 || type->is_generic_template()
                                || string_t(type->get_name(__env)) == _T("Void"))
                            continue;

                        try
                        {
                            if (type->get_ttype(__env) == ttype_t::class_ || type->get_ttype(__env) == ttype_t::struct_)
                            {
                                type->pre_new(__env);
                                __descriptor_of(type);
                            }
                            else if (making_unit)
                            {
                                __meta_descriptor_of(type);
                            }

                            if (making_unit && type->get_host_type() == nullptr)
                                __assembly_types[assembly_name].push_back(type);

                            ref_range_t methods = assembly->range_of(type->mt->methods);
                            for (uint32_t i = 0; i < methods.count; i++)
                            {
                                rt_method_t * method = assembly->get_method(methods[i]);
                                if (method == nullptr || method->generic_param_count() > 0)
                                    continue;

                                if (assembly->get_method_body(method).length == 0)
                                    continue;

                                __fn_t * fn = __function_of(method);
                                if (fn->queued)
                                    continue;

                                fn->queued = true;
                                fn->origin = fn;
                                __queue.push_back(fn);
                            }
                        }
                        catch (const error_t &)
                        {
                            continue;
                        }
                    }
                }

                run_queue();
            }

            // A unit has the descriptor of a generic class (a delegate, a list of Int32) in full, whatever its assemblies do with it: the program
            // that uses the class in other ways has not another one (only one definition of a name is linked).
            if (making_unit)
            {
                bool changed;
                do
                {
                    changed = false;

                    // The types that the tables of reflection refer to (the tables are made at the end: they are known now).
                    for (size_t k = 0; k < __classes.size(); k++)
                    {
                        try
                        {
                            rt_reflect_type_t * info = __reflection.get_type(__classes[k]->type);
                            __reflection.each_referenced_type(info, [&](rt_type_t * type) {
                                size_t before = __classes.size();
                                __meta_descriptor_of(type);
                                if (__classes.size() != before)
                                    changed = true;
                            });
                        }
                        catch (const error_t &)
                        {
                        }
                    }

                    for (size_t k = 0; k < __classes.size(); k++)
                    {
                        __class_t & c = *__classes[k];
                        if (!c.meta_only)
                            continue;

                        rt_type_kind_t kind = c.type->get_kind();
                        if (kind != rt_type_kind_t::generic && kind != rt_type_kind_t::array)
                            continue;

                        try
                        {
                            ttype_t ttype = c.type->get_ttype(__env);
                            if (ttype != ttype_t::class_ && ttype != ttype_t::struct_)
                                continue;

                            c.type->pre_new(__env);
                            rt_type_t * type = c.type;
                            __descriptor_of(type);
                            changed = true;
                        }
                        catch (const error_t &)
                        {
                            // (it stays as it is)
                        }
                    }

                    if (changed)
                        run_queue();
                }
                while (changed);
            }

            __emit_descriptors();
            __emit_main(*entry);

            if (making_unit)
                __unit->defined = __module.defined_symbols();
            else if (__trim != nullptr && __trim->want_symbols)
                __trim->program_symbols = __module.defined_symbols();
        }

    }   // anonymous namespace

    ////////// ////////// ////////// ////////// //////////

    // Generates the LLVM IR of the program, in one module, or (when the text is longer than `split_size`) in `buckets` modules.
    std::vector<std::string> generate_ir_parts(rt_context_t & ctx, size_t split_size, unsigned buckets, unit_options_t * unit, trim_options_t * trim)
    {
        // A method that only Method.Invoke needs may be one that native programs cannot have: it is
        // denied (its Invoke fails) and the module is made again, the program stays native.
        std::set<string_t> denied;

        while (true)
        {
            try
            {
                // APRIL_NATIVE_TIMING=1: the times of making the module and of sharing it among the buckets, and the sizes of the biggest.
                bool timing = std::getenv("APRIL_NATIVE_TIMING") != nullptr;
                auto t0 = std::chrono::steady_clock::now();
                auto ms = [&]() {
                    auto t1 = std::chrono::steady_clock::now();
                    int r = (int)std::chrono::duration_cast<std::chrono::milliseconds>(t1 - t0).count();
                    t0 = t1;
                    return r;
                };

                __generator_t generator(ctx, denied, unit, trim);
                generator.generate();
                if (trim != nullptr)
                    trim->reflection_by_name = generator.reflects_by_name();

                if (timing)
                    std::fprintf(stderr, "native: made the module in %d ms\n", ms());

                size_t approx = generator.module().approx_size();
                if (timing)
                    std::fprintf(stderr, "native: approx size %zu KB in %d ms\n", approx >> 10, ms());

                if (approx > split_size || generator.module().has_external())
                {
                    std::vector<std::string> parts = generator.module().buckets(buckets);

                    if (timing)
                    {
                        std::vector<size_t> sizes;
                        for (const std::string & part : parts)
                            sizes.push_back(part.size());

                        std::sort(sizes.rbegin(), sizes.rend());
                        std::fprintf(stderr, "native: shared it among %zu buckets in %d ms; the biggest (KB):", parts.size(), ms());
                        for (size_t k = 0; k < sizes.size() && k < 6; k++)
                            std::fprintf(stderr, " %zu", sizes[k] >> 10);

                        std::fprintf(stderr, "\n");
                    }

                    return parts;
                }

                return { generator.module().str() };
            }
            catch (const __generator_t::retry_t & retry)
            {
                denied.insert(retry.method);
            }
        }
    }

    // Generates the LLVM IR of the program.
    std::string generate_ir(rt_context_t & ctx, trim_options_t * trim)
    {
        return generate_ir_parts(ctx, (size_t)-1, 1, nullptr, trim).at(0);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::native
