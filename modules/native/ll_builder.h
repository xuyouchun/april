
#ifndef __NATIVE_LL_BUILDER_H__
#define __NATIVE_LL_BUILDER_H__

// A small builder of textual LLVM IR (.ll), header only, depends on the standard
// library only: the native back end of April generates IR as text and lets
// clang / llc do the rest, so that april itself needs no LLVM to be built, and
// is not affected by changes of the LLVM C++ API.
//
// Requires LLVM 15+ to consume the output: it uses opaque pointers (`ptr`).
//
// The builder checks the structure while it builds (every block ends with exactly
// one terminator, names are unique, operands are well formed); type correctness of
// the operands is up to the caller, and finally verified by clang / llvm-as.

#include <algorithm>
#include <chrono>
#include <cstdlib>
#include <cstdint>
#include <cstdio>
#include <map>
#include <set>
#include <memory>
#include <stdexcept>
#include <string>
#include <string_view>
#include <unordered_map>
#include <unordered_set>
#include <utility>
#include <vector>

#ifndef X_ROOT_NS
#define X_ROOT_NS april
#endif

namespace X_ROOT_NS::modules::native::ll {

    ////////// ////////// ////////// ////////// //////////

    // Thrown when the builder is used in a wrong way.
    class ll_error_t : public std::logic_error
    {
    public:
        using std::logic_error::logic_error;
    };

    ////////// ////////// ////////// ////////// //////////

    // An operand: its type and the way to write it (e.g. "%t3", "42", "@str0").
    struct value_t
    {
        std::string type;
        std::string text;

        bool valid() const { return !type.empty() && !text.empty(); }
    };

    // Common types.
    namespace types
    {
        inline const char * const void_ = "void";
        inline const char * const i1    = "i1";
        inline const char * const i8    = "i8";
        inline const char * const i16   = "i16";
        inline const char * const i32   = "i32";
        inline const char * const i64   = "i64";
        inline const char * const f32   = "float";
        inline const char * const f64   = "double";
        inline const char * const ptr   = "ptr";

        // An array type: [count x element].
        inline std::string array(size_t count, const std::string & element)
        {
            return "[" + std::to_string(count) + " x " + element + "]";
        }
    }

    // Constants.
    inline value_t const_int(const std::string & type, int64_t value)
    {
        return value_t { type, std::to_string(value) };
    }

    inline value_t const_bool(bool value)
    {
        return value_t { types::i1, value? "true" : "false" };
    }

    inline value_t const_null()
    {
        return value_t { types::ptr, "null" };
    }

    // A floating point constant, written as the exact bit pattern (LLVM accepts
    // the hexadecimal form of doubles: it is lossless, also for float).
    inline value_t const_double(double value)
    {
        union { double d; uint64_t u; } bits;
        bits.d = value;

        char buffer[32];
        std::snprintf(buffer, sizeof(buffer), "0x%016llX", (unsigned long long)bits.u);

        return value_t { types::f64, buffer };
    }

    inline value_t const_float(float value)
    {
        // A float constant is written as the double it converts to exactly.
        value_t v = const_double((double)value);
        v.type = types::f32;
        return v;
    }

    ////////// ////////// ////////// ////////// //////////

    class module_t;

    // A function being defined.
    class function_t
    {
        friend class module_t;

    public:

        // Returns the parameter with the specified index as an operand.
        value_t param(size_t index) const
        {
            if (index >= __params.size())
                throw ll_error_t("parameter index out of range");

            return value_t { __params[index].first, "%" + __params[index].second };
        }

        size_t param_count() const { return __params.size(); }

        const std::string & name() const { return __name; }

        // Basic blocks ----------

        // Creates a new block (not yet current), returns its label.
        std::string new_block(const std::string & hint = "bb")
        {
            std::string label = __unique(hint);
            __blocks.push_back(__block_t { label, { }, false });

            return label;
        }

        // Makes the block current: instructions are appended to it.
        void set_block(const std::string & label)
        {
            __current = __find(label);

            if (__blocks[__current].terminated)
                throw ll_error_t("block '" + label + "' is already terminated");
        }

        // Returns the label of the current block.
        const std::string & current_block() const { return __blocks[__current].label; }

        // Returns whether the current block already ends with a terminator.
        bool terminated() const { return __blocks[__current].terminated; }

        // Instructions ----------

        // alloca <type>
        value_t alloca_(const std::string & type, const std::string & hint = "t")
        {
            std::string r = __temp(hint);
            __emit(r + " = alloca " + type);

            return value_t { types::ptr, r };
        }

        // alloca in the entry block (after the allocas already there), whatever the current
        // block is: allocas of other blocks would grow the stack in loops.
        value_t alloca_entry(const std::string & type, const std::string & hint = "t")
        {
            std::string r = __temp(hint);
            __block_t & entry = __blocks[0];

            entry.lines.insert(entry.lines.begin() + __entry_allocas,
                               r + " = alloca " + type + __alignment_of(type));
            __entry_allocas++;

            return value_t { types::ptr, r };
        }

        // load <type>, ptr <ptr>
        value_t load(const std::string & type, const value_t & ptr)
        {
            __expect_ptr(ptr);

            std::string r = __temp();
            __emit(r + " = load " + type + ", ptr " + ptr.text);

            return value_t { type, r };
        }

        // load volatile <type>, ptr <ptr>: a value that other threads change (the optimizer does not keep it).
        value_t load_volatile(const std::string & type, const value_t & ptr)
        {
            __expect_ptr(ptr);

            std::string r = __temp();
            __emit(r + " = load volatile " + type + ", ptr " + ptr.text);

            return value_t { type, r };
        }

        // atomicrmw <op> ptr, <value> seq_cst: the value that was in the place (op is add, xchg...).
        value_t atomic_rmw(const std::string & op, const value_t & ptr, const value_t & value)
        {
            __expect_ptr(ptr);

            std::string r = __temp();
            __emit(r + " = atomicrmw " + op + " ptr " + ptr.text + ", " + value.type + " " + value.text + " seq_cst");

            return value_t { value.type, r };
        }

        // cmpxchg ptr, <comparand>, <value> seq_cst seq_cst: the value that was in the place.
        value_t atomic_cmpxchg(const value_t & ptr, const value_t & comparand, const value_t & value)
        {
            __expect_ptr(ptr);

            std::string pair = __temp();
            __emit(pair + " = cmpxchg ptr " + ptr.text + ", " + comparand.type + " " + comparand.text + ", "
                   + value.type + " " + value.text + " seq_cst seq_cst");

            std::string r = __temp();
            __emit(r + " = extractvalue { " + comparand.type + ", i1 } " + pair + ", 0");

            return value_t { comparand.type, r };
        }

        // store <type> <value>, ptr <ptr>
        void store(const value_t & value, const value_t & ptr)
        {
            __expect_value(value);
            __expect_ptr(ptr);

            __emit("store " + value.type + " " + value.text + ", ptr " + ptr.text);
        }

        // load <type>, ptr <ptr>, align 1: the address of a pointer of the program is any address.
        value_t load_unaligned(const std::string & type, const value_t & ptr)
        {
            __expect_ptr(ptr);

            std::string r = __temp();
            __emit(r + " = load " + type + ", ptr " + ptr.text + ", align 1");

            return value_t { type, r };
        }

        // store <type> <value>, ptr <ptr>, align 1
        void store_unaligned(const value_t & value, const value_t & ptr)
        {
            __expect_value(value);
            __expect_ptr(ptr);

            __emit("store " + value.type + " " + value.text + ", ptr " + ptr.text + ", align 1");
        }

        // <op> <type> a, b: add, sub, mul, sdiv, udiv, srem, urem, fadd, fsub, fmul,
        // fdiv, frem, and, or, xor, shl, lshr, ashr.
        value_t binop(const std::string & op, const value_t & a, const value_t & b)
        {
            __expect_value(a);
            __expect_value(b);

            if (a.type != b.type)
                throw ll_error_t("binop " + op + ": operand types differ: "
                                 + a.type + " and " + b.type);

            std::string r = __temp();
            __emit(r + " = " + op + " " + a.type + " " + a.text + ", " + b.text);

            return value_t { a.type, r };
        }

        // icmp <cond> (eq, ne, sgt, sge, slt, sle, ugt, uge, ult, ule) -> i1
        value_t icmp(const std::string & cond, const value_t & a, const value_t & b)
        {
            return __cmp("icmp", cond, a, b);
        }

        // fcmp <cond> (oeq, one, ogt, oge, olt, ole, ...) -> i1
        value_t fcmp(const std::string & cond, const value_t & a, const value_t & b)
        {
            return __cmp("fcmp", cond, a, b);
        }

        // <op> <from> v to <type>: trunc, zext, sext, fptrunc, fpext, fptoui, fptosi,
        // uitofp, sitofp, ptrtoint, inttoptr, bitcast.
        value_t cast(const std::string & op, const value_t & v, const std::string & to)
        {
            __expect_value(v);

            std::string r = __temp();
            __emit(r + " = " + op + " " + v.type + " " + v.text + " to " + to);

            return value_t { to, r };
        }

        // extractvalue <aggregate>, <index>: a field of the value that a call returns, such as
        // { i32, i1 } of llvm.sadd.with.overflow.i32 .
        value_t extract_value(const value_t & aggregate, int index, const std::string & type)
        {
            __expect_value(aggregate);

            std::string r = __temp();
            __emit(r + " = extractvalue " + aggregate.type + " " + aggregate.text + ", "
                   + std::to_string(index));

            return value_t { type, r };
        }

        // getelementptr inbounds <elem>, ptr <base>, i64 <index>
        value_t gep(const std::string & element_type, const value_t & base,
                    const value_t & index)
        {
            __expect_ptr(base);
            __expect_value(index);

            std::string r = __temp();
            __emit(r + " = getelementptr inbounds " + element_type + ", ptr " + base.text
                   + ", " + index.type + " " + index.text);

            return value_t { types::ptr, r };
        }

        // getelementptr inbounds i8, ptr <base>, i64 <offset>: byte offset.
        value_t gep_bytes(const value_t & base, int64_t offset)
        {
            return gep(types::i8, base, const_int(types::i64, offset));
        }

        // call <ret> @callee(args...). `callee` is a function name (without '@'),
        // returns an invalid value when the return type is void.
        value_t call(const std::string & ret_type, const std::string & callee,
                     const std::vector<value_t> & args)
        {
            std::string text = "call " + ret_type + " @" + callee + "(";

            for (size_t k = 0; k < args.size(); k++)
            {
                __expect_value(args[k]);
                text += (k > 0? ", " : "") + args[k].type + " " + args[k].text;
            }

            text += ")";

            if (ret_type == types::void_)
            {
                __emit(text);
                return value_t { };
            }

            std::string r = __temp();
            __emit(r + " = " + text);

            return value_t { ret_type, r };
        }

        // call <ret> <fn>(args...), where `fn` is a pointer operand (an indirect call).
        value_t call_indirect(const std::string & ret_type, const value_t & fn,
                              const std::vector<value_t> & args)
        {
            __expect_ptr(fn);

            std::string text = "call " + ret_type + " " + fn.text + "(";

            for (size_t k = 0; k < args.size(); k++)
            {
                __expect_value(args[k]);
                text += (k > 0? ", " : "") + args[k].type + " " + args[k].text;
            }

            text += ")";

            if (ret_type == types::void_)
            {
                __emit(text);
                return value_t { };
            }

            std::string r = __temp();
            __emit(r + " = " + text);

            return value_t { ret_type, r };
        }

        // select i1 c, <type> a, <type> b
        value_t select(const value_t & cond, const value_t & a, const value_t & b)
        {
            __expect_value(cond);
            __expect_value(a);
            __expect_value(b);

            std::string r = __temp();
            __emit(r + " = select i1 " + cond.text + ", " + a.type + " " + a.text + ", "
                   + b.type + " " + b.text);

            return value_t { a.type, r };
        }

        // Terminators ----------

        void ret()
        {
            __terminate("ret void");
        }

        void ret(const value_t & value)
        {
            __expect_value(value);
            __terminate("ret " + value.type + " " + value.text);
        }

        void br(const std::string & label)
        {
            __find(label);
            __terminate("br label %" + label);
        }

        void cond_br(const value_t & cond, const std::string & if_true,
                     const std::string & if_false)
        {
            __expect_value(cond);
            __find(if_true);
            __find(if_false);

            __terminate("br i1 " + cond.text + ", label %" + if_true
                        + ", label %" + if_false);
        }

        // switch <type> v, label %default [ <type> c, label %target ... ]
        void switch_(const value_t & value, const std::string & default_label,
                     const std::vector<std::pair<int64_t, std::string>> & cases)
        {
            __expect_value(value);
            __find(default_label);

            std::string text = "switch " + value.type + " " + value.text
                             + ", label %" + default_label + " [";

            for (auto && c : cases)
            {
                __find(c.second);
                text += " " + value.type + " " + std::to_string(c.first)
                      + ", label %" + c.second;
            }

            __terminate(text + " ]");
        }

        void unreachable()
        {
            __terminate("unreachable");
        }

    private:

        // Blocks of bytes ([N x i8]) hold structs of the interpreter layout, whose fields
        // may need 8 byte alignment.
        static std::string __alignment_of(const std::string & type)
        {
            return type.size() > 0 && type[0] == '['? ", align 8" : "";
        }

        struct __block_t
        {
            std::string                 label;
            std::vector<std::string>    lines;
            bool                        terminated;
        };

        function_t(std::string name, std::string ret_type, std::string linkage,
                   std::vector<std::pair<std::string, std::string>> params)
            : __name(std::move(name)), __ret_type(std::move(ret_type))
            , __linkage(std::move(linkage)), __params(std::move(params))
        {
            for (auto && p : __params)
            {
                if (!__names.insert(p.second).second)
                    throw ll_error_t("duplicated parameter name '" + p.second + "'");
            }

            __names.insert("entry");
            __blocks.push_back(__block_t { "entry", { }, false });
        }

        // The declaration of the function (for the module that calls it, and does not define it).
        std::string declaration() const
        {
            std::string out = "declare " + __ret_type + " @" + __name + "(";

            for (size_t k = 0; k < __params.size(); k++)
                out += (k > 0? ", " : "") + __params[k].first;

            return out + ")";
        }

        // About the size of the text of the function.
        size_t approx_size() const
        {
            size_t size = 64 + __name.size() + __params.size() * 16;

            for (const __block_t & block : __blocks)
            {
                size += block.label.size() + 4;
                for (const std::string & line : block.lines)
                    size += line.size() + 3;
            }

            return size;
        }

        // Writes the function.
        void write(std::string & out) const
        {
            out += "define " + (__linkage.empty()? std::string() : __linkage + " ")
                 + __ret_type + " @" + __name + "(";

            for (size_t k = 0; k < __params.size(); k++)
            {
                out += (k > 0? ", " : "") + __params[k].first + " %" + __params[k].second;
            }

            out += ") {\n";

            for (const __block_t & block : __blocks)
            {
                if (!block.terminated)
                {
                    throw ll_error_t("block '" + block.label + "' of function '" + __name
                                     + "' has no terminator");
                }

                out += block.label + ":\n";
                for (const std::string & line : block.lines)
                    out += "  " + line + "\n";
            }

            out += "}\n";
        }

        std::string __unique(const std::string & hint)
        {
            std::string name = hint;
            for (int k = 0; !__names.insert(name).second; )
                name = hint + std::to_string(++k);

            return name;
        }

        std::string __temp(const std::string & hint = "t")
        {
            // Temporaries are numbered by the module wide counter of this function.
            return "%" + hint + std::to_string(__temp_index++);
        }

        size_t __find(const std::string & label) const
        {
            for (size_t k = 0; k < __blocks.size(); k++)
            {
                if (__blocks[k].label == label)
                    return k;
            }

            throw ll_error_t("unknown block '" + label + "'");
        }

        void __emit(const std::string & line)
        {
            __block_t & block = __blocks[__current];
            if (block.terminated)
                throw ll_error_t("instruction after the terminator of block '" + block.label + "'");

            block.lines.push_back(line);
        }

        void __terminate(const std::string & line)
        {
            __emit(line);
            __blocks[__current].terminated = true;
        }

        value_t __cmp(const char * op, const std::string & cond, const value_t & a,
                      const value_t & b)
        {
            __expect_value(a);
            __expect_value(b);

            if (a.type != b.type)
                throw ll_error_t(std::string(op) + ": operand types differ");

            std::string r = __temp();
            __emit(r + " = " + op + " " + cond + " " + a.type + " " + a.text + ", " + b.text);

            return value_t { types::i1, r };
        }

        static void __expect_value(const value_t & v)
        {
            if (!v.valid())
                throw ll_error_t("invalid operand (a void call result?)");
        }

        static void __expect_ptr(const value_t & v)
        {
            __expect_value(v);
            if (v.type != types::ptr)
                throw ll_error_t("operand of type " + v.type + " is not a pointer");
        }

        std::string     __name, __ret_type, __linkage;
        std::vector<std::pair<std::string, std::string>> __params;   // (type, name)

        std::vector<__block_t>          __blocks;
        size_t                          __current = 0;
        size_t                          __temp_index = 0;
        size_t                          __entry_allocas = 0;
        std::unordered_set<std::string> __names;
    };

    ////////// ////////// ////////// ////////// //////////

    // An IR module.
    // A name that is made of what the thing is, not of the place it has in the program: the same thing has the same name in every
    // build, whatever else the program has. The 64 bit FNV-1a hash of the identity, in 16 hex digits.
    inline std::string stable_hash(const std::string & identity)
    {
        uint64_t h = 14695981039346656037ull;
        for (unsigned char c : identity)
        {
            h ^= c;
            h *= 1099511628211ull;
        }

        char text[20];
        std::snprintf(text, sizeof(text), "%016llx", (unsigned long long)h);
        return text;
    }

    class module_t
    {
    public:

        module_t(std::string source_name = "april")
            : __source_name(std::move(source_name)) { }

        // The symbol of the type of the strings (System.String), that is in the head of the strings of the program ("" when
        // it is not known: null).
        std::string string_type_symbol;

        // The group of what is made next: the definitions of a group are in the same module of buckets() (the functions and the
        // tables of a type, so that a program that uses a few types needs a few modules). "" is none: the hash of the name.
        void set_group(const std::string & group) { __group = group; }
        const std::string & group() const { return __group; }

        // The names that other objects define (a precompiled unit): what the module made of them is not written, a module that uses
        // one declares it. Only buckets() does this, a program that has them is in buckets.
        void set_external(std::unordered_set<std::string> names) { __external = std::move(names); }
        bool is_external(const std::string & name) const { return __external.count(name) != 0; }
        bool has_external() const { return !__external.empty(); }

        // The names that the module defines (not the copies of the contents, not the external ones): what buckets() writes.
        std::vector<std::string> defined_symbols() const
        {
            std::vector<std::string> names;

            for (const std::string & g : __globals)
            {
                size_t end = g.find(' ');
                std::string name = g.substr(1, end - 1);

                if (name.compare(0, 6, ".wstr.") == 0 || name.compare(0, 5, ".str.") == 0 || name.compare(0, 12, "april.array.") == 0
                        || __external.count(name))
                    continue;

                names.push_back(std::move(name));
            }

            for (auto && f : __functions)
            {
                if (!__external.count(f->name()))
                    names.push_back(f->name());
            }

            std::sort(names.begin(), names.end());
            return names;
        }

        // Declares an external function (e.g. of the native runtime).
        void declare(const std::string & name, const std::string & ret_type,
                     const std::vector<std::string> & param_types)
        {
            __check_function_name(name);

            std::string text = "declare " + ret_type + " @" + name + "(";
            for (size_t k = 0; k < param_types.size(); k++)
                text += (k > 0? ", " : "") + param_types[k];

            text += ")";
            __declarations.push_back(text);
        }

        // Defines a function: params are (type, name) pairs.
        // The function is owned by the module and stays valid.
        function_t & define(const std::string & name, const std::string & ret_type,
                const std::vector<std::pair<std::string, std::string>> & params,
                const std::string & linkage = "")
        {
            __check_function_name(name);

            if (!__group.empty())
                __group_of[name] = __group;

            __functions.push_back(std::unique_ptr<function_t>(
                new function_t(name, ret_type, linkage, params)
            ));

            return *__functions.back();
        }

        // Adds a wide string constant (a NUL-terminated array of 32 bit chars, the
        // layout of april's wchar_t strings on Linux; 16 bit chars on Windows), returns
        // a pointer operand.
        value_t add_wstring(const std::u32string & chars, unsigned char_bits = 32, bool as_object = false)
        {
            // The name is that of the content: the same text is one global.
            std::string identity = std::to_string(char_bits) + ":";
            identity.append((const char *)chars.data(), chars.size() * sizeof(char32_t));
            std::string name = __content_global("@.wstr.", identity);
            bool exists = __content_exists;

            // The strings of the virtual machine (16 bits) are objects: the head of 16 bytes is the type (64 bits),
            // the length (32 bits) and 32 bits that are reserved. The pointer is to the first character, or to
            // the reference of the object (the value of a String: after the type) when as_object.
            if (char_bits == 16)
            {
                const std::string i16 = types::i16;

                // { the type of the object, the length (32 bits), 32 bits that are reserved, the characters, 0 }
                std::string text = name + " = unnamed_addr constant <{ ptr, "
                                 + types::array(chars.size() + 1 + 4, i16) + " }> <{ ptr "
                                 + (string_type_symbol.empty()? std::string("null") : string_type_symbol) + ", "
                                 + types::array(chars.size() + 1 + 4, i16) + " [";

                uint32_t length = (uint32_t)chars.size();
                text += i16 + " " + std::to_string(length & 0xFFFF) + ", "
                      + i16 + " " + std::to_string(length >> 16) + ", "
                      + i16 + " 0, " + i16 + " 0, ";

                for (char32_t ch : chars)
                    text += i16 + " " + std::to_string((uint32_t)ch) + ", ";

                text += i16 + " 0] }>, align 8";
                if (!exists)
                    __globals.push_back(text);

                // The reference of an object points after the word of the type.
                if (as_object)
                    return value_t { types::ptr, "getelementptr inbounds (i8, ptr " + name + ", i64 8)" };

                return value_t { types::ptr, "getelementptr inbounds (i8, ptr " + name + ", i64 16)" };
            }

            std::string type = types::i32;

            std::string text = name + " = unnamed_addr constant "
                             + types::array(chars.size() + 1, type) + " [";

            for (char32_t ch : chars)
                text += type + " " + std::to_string((uint32_t)ch) + ", ";

            text += type + " 0]";
            if (!exists)
                __globals.push_back(text);

            return value_t { types::ptr, name };
        }

        // Adds a byte string constant (NUL-terminated), returns a pointer operand.
        value_t add_cstring(const std::string & bytes)
        {
            std::string name = __content_global("@.str.", bytes);
            bool exists = __content_exists;

            std::string text = name + " = unnamed_addr constant "
                             + types::array(bytes.size() + 1, types::i8) + " c\"";

            for (unsigned char c : bytes)
            {
                if (c >= 0x20 && c < 0x7F && c != '"' && c != '\\')
                {
                    text += (char)c;
                }
                else
                {
                    char hex[8];
                    std::snprintf(hex, sizeof(hex), "\\%02X", (unsigned)c);
                    text += hex;
                }
            }

            text += "\\00\"";
            if (!exists)
                __globals.push_back(text);

            return value_t { types::ptr, name };
        }

        // Adds a raw global definition line (the caller formats it).
        void add_global_line(const std::string & line)
        {
            if (!__group.empty() && line.size() > 1 && line[0] == '@')
                __group_of[line.substr(1, line.find(' ') - 1)] = __group;

            __globals.push_back(line);
        }


        // About the size of the text of the module.
        size_t approx_size() const
        {
            size_t size = 0;

            for (const std::string & g : __globals)
                size += g.size() + 1;

            for (const std::string & d : __declarations)
                size += d.size() + 1;

            for (auto && f : __functions)
                size += f->approx_size();

            return size;
        }

        // Generates the text of the module as `count` modules: a definition is in the one that its name tells (a descriptor is
        // with its object), so that it is in the same one in every build; what a module uses from the others is declared
        // in it. The same definitions are the same text, in the same order (see str). Modules without a definition are not
        // in the result.
        std::vector<std::string> buckets(unsigned count) const
        {
            if (count < 1)
                count = 1;

            struct __what_t { int kind; unsigned bucket; const function_t * function; const std::string * line; };

            // The globals of the contents (strings, arrays of values) are not shared by the modules: each one that uses them has
            // a copy of its own (internal), so that a function does not need a module for a string.
            auto is_local = [](std::string_view name) {
                return name.substr(0, 6) == ".wstr." || name.substr(0, 5) == ".str." || name.substr(0, 12) == "april.array.";
            };

            auto hash_of = [](std::string_view text) {
                uint64_t h = 14695981039346656037ull;
                for (unsigned char c : text)
                {
                    h ^= c;
                    h *= 1099511628211ull;
                }

                return h;
            };

            // The group of a name: the one that was set when it was made, or the one of the name without its last parts (the
            // tables of a type are named by the name of the type and a suffix), or the name.
            auto bucket_of = [&](std::string_view name) {
                std::string key(name);

                for (int k = 0; k < 6; k++)
                {
                    auto found = __group_of.find(key);
                    if (found != __group_of.end())
                        return (unsigned)(hash_of(found->second) % count);

                    size_t dot = key.rfind('.');
                    if (dot >= key.size() || dot < 8)
                        break;

                    key.resize(dot);
                }

                return (unsigned)(hash_of(name) % count);
            };

            // The names of the globals: the line is "@name = ...".
            auto name_of_global = [](const std::string & line) {
                size_t end = line.find(' ');
                return std::string_view(line).substr(1, end - 1);
            };

            // The name of a declaration: "declare type @name(...)".
            auto name_of_declaration = [](const std::string & line) {
                size_t at = line.find('@');
                size_t end = line.find('(', at);
                return std::string_view(line).substr(at + 1, end - at - 1);
            };

            auto t_table = std::chrono::steady_clock::now();
            std::unordered_map<std::string_view, __what_t> table;
            table.reserve(__globals.size() + __functions.size() + __declarations.size());

            std::vector<std::vector<const std::string *>>   globals(count);
            std::vector<std::vector<const function_t *>>    functions(count);

            for (const std::string & g : __globals)
            {
                std::string_view name = name_of_global(g);

                if (is_local(name))
                {
                    table[name] = __what_t { 3, 0, nullptr, &g };
                    continue;
                }

                if (!__external.empty() && __external.count(std::string(name)))
                {
                    table[name] = __what_t { 0, (unsigned)-1, nullptr, &g };
                    continue;
                }

                unsigned b = bucket_of(name);

                table[name] = __what_t { 0, b, nullptr, &g };
                globals[b].push_back(&g);
            }

            for (auto && f : __functions)
            {
                if (!__external.empty() && __external.count(f->name()))
                {
                    table[f->name()] = __what_t { 1, (unsigned)-1, f.get(), nullptr };
                    continue;
                }

                unsigned b = bucket_of(f->name());

                table[f->name()] = __what_t { 1, b, f.get(), nullptr };
                functions[b].push_back(f.get());
            }

            for (const std::string & d : __declarations)
                table[name_of_declaration(d)] = __what_t { 2, 0, nullptr, &d };

            std::vector<std::string> result;
            const bool timing = std::getenv("APRIL_NATIVE_TIMING") != nullptr;
            auto t_start = std::chrono::steady_clock::now();
            double t_write = 0, t_scan = 0, t_local = 0;
            auto since = [](std::chrono::steady_clock::time_point & from) {
                auto now = std::chrono::steady_clock::now();
                double r = std::chrono::duration<double, std::milli>(now - from).count();
                from = now;
                return r;
            };
            if (timing) std::fprintf(stderr, "native: table built, %zu names, %d ms\n", table.size(), (int)std::chrono::duration<double, std::milli>(t_start - t_table).count());

            for (unsigned b = 0; b < count; b++)
            {
                if (globals[b].empty() && functions[b].empty())
                    continue;

                std::sort(globals[b].begin(), globals[b].end(), [](const std::string * x, const std::string * y) { return *x < *y; });
                std::sort(functions[b].begin(), functions[b].end(),
                          [](const function_t * x, const function_t * y) { return x->name() < y->name(); });

                auto t_lap = std::chrono::steady_clock::now();
                std::string body;
                for (const std::string * g : globals[b])
                    body += *g + "\n";

                body += "\n";

                std::string code;
                for (const function_t * f : functions[b])
                {
                    f->write(code);
                    code += "\n";
                }

                // What the module uses and does not define: the names that follow a '@'. The copies of the contents (local) are
                // made, and what they use is looked for too.
                std::set<std::string_view> used, locals;
                std::vector<std::string_view> pending;

                auto scan = [&](const std::string & t) {
                    size_t i = 0;
                    const size_t n = t.size();

                    while (i < n)
                    {
                        if (t[i] != '@')
                        {
                            i++;
                            continue;
                        }

                        size_t begin = ++i;
                        while (i < n)
                        {
                            char ch = t[i];
                            if (!((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')
                                    || ch == '.' || ch == '_' || ch == '$' || ch == '-'))
                                break;

                            i++;
                        }

                        auto found = table.find(std::string_view(t).substr(begin, i - begin));
                        if (found == table.end())
                            continue;

                        if (found->second.kind == 3)
                        {
                            if (locals.insert(found->first).second)
                                pending.push_back(found->first);
                        }
                        else if (found->second.kind == 2 || found->second.bucket != b)
                            used.insert(found->first);
                    }
                };

                t_write += since(t_lap);
                scan(body);
                scan(code);
                t_scan += since(t_lap);

                std::string local_text;
                std::vector<std::string> local_lines;
                while (!pending.empty())
                {
                    std::string_view name = pending.back();
                    pending.pop_back();

                    std::string line = *table.at(name).line;
                    size_t at = line.find(" = ");
                    line.insert(at + 3, "internal ");

                    local_lines.push_back(std::move(line));
                    scan(local_lines.back());
                }

                std::sort(local_lines.begin(), local_lines.end());
                for (const std::string & line : local_lines)
                    local_text += line + "\n";

                t_local += since(t_lap);
                std::string declarations;
                for (std::string_view name : used)
                {
                    const __what_t & what = table.at(name);

                    if (what.kind == 0)
                        declarations += "@" + std::string(name) + " = external global i8\n";
                    else if (what.kind == 1)
                        declarations += what.function->declaration() + "\n";
                    else
                        declarations += *what.line + "\n";
                }

                std::string out = "; ModuleID = '" + __source_name + "'\n";
                out += "source_filename = \"" + __source_name + "\"\n\n";
                out += body + local_text + declarations + "\n" + code;

                result.push_back(std::move(out));
            }

            if (timing)
                std::fprintf(stderr, "native: buckets: write %d ms, scan %d ms, local copies %d ms, total %d ms\n", (int)t_write, (int)t_scan, (int)t_local, (int)std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - t_start).count());

            return result;
        }

        // Generates the module text. Throws ll_error_t on a malformed function.
        std::string str() const
        {
            std::string out = "; ModuleID = '" + __source_name + "'\n";
            out += "source_filename = \"" + __source_name + "\"\n\n";

            // The order of the text is the one of the names, not the one in which the program was found: the same
            // definition has the same text and place in every build, so that a bucket of it (see april_jit.cpp) is the same.
            auto sorted = [](const std::vector<std::string> & lines) {
                std::vector<const std::string *> r;
                r.reserve(lines.size());

                for (const std::string & line : lines)
                    r.push_back(&line);

                std::sort(r.begin(), r.end(), [](const std::string * a, const std::string * b) { return *a < *b; });
                return r;
            };

            for (const std::string * g : sorted(__globals))
                out += *g + "\n";

            if (!__globals.empty())
                out += "\n";

            for (const std::string * d : sorted(__declarations))
                out += *d + "\n";

            if (!__declarations.empty())
                out += "\n";

            std::vector<const function_t *> functions;
            for (auto && f : __functions)
                functions.push_back(f.get());

            std::sort(functions.begin(), functions.end(),
                      [](const function_t * a, const function_t * b) { return a->name() < b->name(); });

            for (const function_t * f : functions)
            {
                f->write(out);
                out += "\n";
            }

            return out;
        }

    private:

        void __check_function_name(const std::string & name)
        {
            if (name.empty())
                throw ll_error_t("empty function name");

            if (!__function_names.insert(name).second)
                throw ll_error_t("duplicated function '" + name + "'");
        }

        std::string                 __source_name;
        std::vector<std::string>    __globals, __declarations;
        std::string                 __group;
        std::unordered_map<std::string, std::string>    __group_of;
        std::unordered_set<std::string>                 __external;

        // The globals of the contents (the strings) that were made: the name -> the identity. The hash of an identity is the
        // name; an identity that is not the one of the name (the hash is the same by chance) takes the next name.
        std::map<std::string, std::string>  __contents;
        bool                        __content_exists = false;

        // Returns the name of the global of a content; __content_exists tells that it was made before.
        std::string __content_global(const std::string & prefix, const std::string & identity)
        {
            std::string base = prefix + stable_hash(identity);

            for (int k = 0;; k++)
            {
                std::string name = k == 0? base : base + "." + std::to_string(k);
                auto it = __contents.find(name);

                if (it == __contents.end())
                {
                    __contents.emplace(name, identity);
                    __content_exists = false;
                    return name;
                }

                if (it->second == identity)
                {
                    __content_exists = true;
                    return name;
                }
            }
        }
        std::unordered_set<std::string> __function_names;
        std::vector<std::unique_ptr<function_t>> __functions;
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::native::ll

#endif  // __NATIVE_LL_BUILDER_H__
