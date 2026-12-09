#include <modules/lang_records.h>
#include <set>
#include <algorithm>

// The compiler of the language `records` (see include/modules/lang_records.h): reads the tree that the pattern matched, and writes the C# text of the
// class. The code of cs that the declaration has (the types, the values of the parameters, the arguments of the base, the members) is copied, with a mark
// before each piece, so an error in it is told at the code of the user.

namespace X_ROOT_NS::modules::lang_records {

    using namespace core;
    using namespace compile;
    using namespace lang_apl;

    ////////// ////////// ////////// ////////// //////////

    // The pattern (__pattern): modules/lang_records/text.src.
    #include "text.csec"

    const char_t * const records_full_name = _T("System.Compiler.Languages.Records");

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        typedef apl_syntax_t::element_t __element_t;

        // A parameter of the record: Type Name = value.
        struct __param_t
        {
            string_t    type;
            size_t      type_offset = 0;
            string_t    name;
            string_t    init;
            size_t      init_offset = 0;
            bool        has_init = false;
        };

        // A piece of cs code that is copied: the text and the place.
        struct __piece_t
        {
            string_t    text;
            size_t      offset = 0;
        };

        // What the declaration says.
        struct __record_t
        {
            std::vector<string_t>   mods;
            bool                    is_struct = false;
            string_t                name;
            std::vector<string_t>   generic_names;
            std::vector<__param_t>  params;
            bool                    has_params = false;
            std::vector<__piece_t>  bases;          // The types that follow the colon.
            bool                    has_base_args = false;
            __piece_t               base_args;
            bool                    has_body = false;
            size_t                  body_begin = 0; // The text between the brackets of the body.
            size_t                  body_end = 0;
            std::vector<size_t>     member_offsets; // Where the members of the body start.
        };

        //-------- ---------- ---------- ---------- ----------

        // The name of a rule, without the owner (records::rec_decl).
        string_t __short_rule(const string_t & rule)
        {
            string_t::size_type p = rule.rfind(_T("::"));
            return p == string_t::npos? rule : rule.substr(p + 2);
        }

        // Whether the node is of the rule.
        bool __is_rule(const __element_t & e, const char_t * rule)
        {
            return e.node != nullptr && __short_rule(e.node->rule) == rule;
        }

        // Whether the element is the token of the text.
        bool __is_token(const __element_t & e, const char_t * text)
        {
            return e.token && e.text == text;
        }

        // The node of the rule that is in the tree (the first one, from the root).
        const apl_syntax_t * __find(const apl_syntax_t & node, const char_t * rule)
        {
            if (__short_rule(node.rule) == rule)
                return &node;

            for (const __element_t & e : node.elements)
            {
                if (e.node != nullptr)
                {
                    if (const apl_syntax_t * found = __find(*e.node, rule))
                        return found;
                }
            }

            return nullptr;
        }

        // The code of a node of cs (a public rule): its text.
        __piece_t __piece_of(const apl_syntax_t & node, const string_t & code)
        {
            __piece_t piece;
            piece.offset = node.offset;

            if (node.length > 0 && node.offset + node.length <= code.length())
                piece.text = code.substr(node.offset, node.length);
            else
            {
                for (const __element_t & e : node.elements)
                {
                    if (e.token && e.kind == _T("code"))
                    {
                        piece.text = e.text;
                        piece.offset = e.offset;
                    }
                }
            }

            return piece;
        }

        //-------- ---------- ---------- ---------- ----------

        // Reads the declaration.
        bool __read(const apl_syntax_t & decl, const string_t & code, __record_t & record, string_t & error)
        {
            bool seen_record = false;
            bool seen_name = false;
            bool seen_end = false;

            for (const __element_t & e : decl.elements)
            {
                if (e.node != nullptr)
                {
                    const apl_syntax_t & node = *e.node;
                    string_t rule = __short_rule(node.rule);

                    if (rule == _T("rec_mod"))
                    {
                        for (const __element_t & t : node.elements)
                        {
                            if (t.token)
                                record.mods.push_back(t.text);
                        }
                    }
                    else if (rule == _T("rec_generics"))
                    {
                        for (const __element_t & t : node.elements)
                        {
                            if (t.token && t.text != _T("<") && t.text != _T(">") && t.text != _T(","))
                                record.generic_names.push_back(t.text);
                        }
                    }
                    else if (rule == _T("rec_params"))
                    {
                        record.has_params = true;

                        for (const __element_t & p : node.elements)
                        {
                            if (!__is_rule(p, _T("rec_param")))
                                continue;

                            __param_t param;
                            bool after_equal = false;

                            for (const __element_t & t : p.node->elements)
                            {
                                if (t.node != nullptr)
                                {
                                    __piece_t piece = __piece_of(*t.node, code);
                                    if (after_equal)
                                    {
                                        param.init = piece.text;
                                        param.init_offset = piece.offset;
                                        param.has_init = true;
                                    }
                                    else
                                    {
                                        param.type = piece.text;
                                        param.type_offset = piece.offset;
                                    }
                                }
                                else if (__is_token(t, _T("=")))
                                    after_equal = true;
                                else if (t.token && !after_equal)
                                    param.name = t.text;
                            }

                            record.params.push_back(param);
                        }
                    }
                    else if (rule == _T("rec_bases"))
                    {
                        bool in_args = false;
                        for (const __element_t & t : node.elements)
                        {
                            if (t.node != nullptr)
                            {
                                if (in_args)
                                    record.base_args = __piece_of(*t.node, code);
                                else
                                    record.bases.push_back(__piece_of(*t.node, code));
                            }
                            else if (__is_token(t, _T("(")) && record.bases.size() == 1)
                            {
                                record.has_base_args = true;
                                in_args = true;
                            }
                            else if (__is_token(t, _T(")")))
                                in_args = false;
                        }
                    }
                    else if (rule == _T("member"))
                    {
                        record.member_offsets.push_back(node.offset);
                    }

                    continue;
                }

                if (!e.token)
                    continue;

                if (!seen_record)
                {
                    if (e.text == _T("record"))
                        seen_record = true;

                    continue;
                }

                if (!seen_name)
                {
                    if (e.text == _T("class"))
                        record.is_struct = false;
                    else if (e.text == _T("struct"))
                        record.is_struct = true;
                    else
                    {
                        record.name = e.text;
                        seen_name = true;
                    }

                    continue;
                }

                if (e.text == _T("{") && !seen_end)
                {
                    record.has_body = true;
                    record.body_begin = e.offset + 1;
                }
                else if (e.text == _T("}") && record.has_body)
                {
                    record.body_end = e.offset;
                    seen_end = true;
                }
            }

            if (record.name.empty())
            {
                error = _T("the record has no name");
                return false;
            }

            if (record.has_body && record.body_end < record.body_begin)
            {
                error = _T("the body of the record is not closed");
                return false;
            }

            return true;
        }

        //-------- ---------- ---------- ---------- ----------

        // The names that the members of the body declare (a type, a property, a method, a field): the identifiers at the first level of the body
        // that are followed by `(`, `{`, `=`, `=>` or `;`, and are not in the value of another member.
        std::set<string_t> __declared_names(const string_t & text)
        {
            std::set<string_t> names;
            int depth = 0;
            bool in_value = false;
            size_t n = text.length();

            auto is_start = [](char_t c) { return (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c == _T('_'); };
            auto is_part = [&](char_t c) { return is_start(c) || (c >= _T('0') && c <= _T('9')); };

            for (size_t i = 0; i < n; )
            {
                char_t c = text[i];

                // A comment.
                if (c == _T('/') && i + 1 < n && text[i + 1] == _T('/'))
                {
                    while (i < n && text[i] != _T('\n'))
                        i++;

                    continue;
                }

                if (c == _T('/') && i + 1 < n && text[i + 1] == _T('*'))
                {
                    string_t::size_type end = text.find(_T("*/"), i + 2);
                    i = end == string_t::npos? n : end + 2;
                    continue;
                }

                // A text or a character.
                if (c == _T('"') || c == _T('\''))
                {
                    bool verbatim = i > 0 && text[i - 1] == _T('@');
                    i++;

                    while (i < n)
                    {
                        if (verbatim)
                        {
                            if (text[i] == _T('"'))
                            {
                                if (i + 1 < n && text[i + 1] == _T('"')) { i += 2; continue; }
                                break;
                            }
                        }
                        else if (text[i] == _T('\\'))
                        {
                            i += 2;
                            continue;
                        }
                        else if (text[i] == c)
                            break;

                        i++;
                    }

                    i++;
                    continue;
                }

                if (c == _T('{') || c == _T('(') || c == _T('['))
                {
                    depth++;
                    i++;
                    continue;
                }

                if (c == _T('}') || c == _T(')') || c == _T(']'))
                {
                    depth--;
                    i++;
                    continue;
                }

                if (depth == 0)
                {
                    if (c == _T(';'))
                        in_value = false;
                    else if (c == _T('=') && !(i + 1 < n && text[i + 1] == _T('=')) && (i == 0 || (text[i - 1] != _T('=') && text[i - 1] != _T('!')
                                && text[i - 1] != _T('<') && text[i - 1] != _T('>'))))
                        in_value = true;

                    if (is_start(c))
                    {
                        size_t j = i;
                        while (j < n && is_part(text[j]))
                            j++;

                        string_t word = text.substr(i, j - i);
                        size_t k = j;
                        while (k < n && (text[k] == _T(' ') || text[k] == _T('\t') || text[k] == _T('\r') || text[k] == _T('\n')))
                            k++;

                        if (!in_value && k < n && (text[k] == _T('(') || text[k] == _T('{') || text[k] == _T('=') || text[k] == _T(';')))
                            names.insert(word);

                        i = j;
                        continue;
                    }
                }

                i++;
            }

            return names;
        }

        //-------- ---------- ---------- ---------- ----------

        // The names that the base gets as its arguments (a parameter that is passed as it is, is a property of the base).
        std::set<string_t> __inherited_names(const __record_t & record)
        {
            std::set<string_t> names;
            if (!record.has_base_args)
                return names;

            const string_t & args = record.base_args.text;
            size_t start = 0;
            int depth = 0;

            for (size_t k = 0; k <= args.length(); k++)
            {
                char_t c = k < args.length()? args[k] : _T(',');
                if (c == _T('(') || c == _T('[') || c == _T('{') || c == _T('<'))
                    depth++;
                else if (c == _T(')') || c == _T(']') || c == _T('}') || c == _T('>'))
                    depth--;
                else if (c == _T(',') && depth == 0)
                {
                    string_t item = args.substr(start, k - start);
                    string_t::size_type b = item.find_first_not_of(_T(" \t\r\n"));
                    string_t::size_type e = item.find_last_not_of(_T(" \t\r\n"));
                    if (b != string_t::npos)
                        names.insert(item.substr(b, e - b + 1));

                    start = k + 1;
                }
            }

            return names;
        }

        // The writer of the text of the class.
        class __writer_t
        {
        public:
            __writer_t(const string_t & code, const apl_translate_info_t & info, const __record_t & record)
                : __code(code), __info(info), __record(record)
            { }

            string_t write()
            {
                const __record_t & r = __record;

                std::set<string_t> declared;
                if (r.has_body)
                    declared = __declared_names(__code.substr(r.body_begin, r.body_end - r.body_begin));

                bool readonly_ = std::find(r.mods.begin(), r.mods.end(), _T("readonly")) != r.mods.end();
                bool sealed_ = std::find(r.mods.begin(), r.mods.end(), _T("sealed")) != r.mods.end();

                // A record that has the arguments of a base is derived from another record: what it overrides, and the properties that its base has.
                bool derived = r.has_base_args && !r.is_struct;
                std::set<string_t> inherited = __inherited_names(r);
                string_t virt = r.is_struct? _T("") : (derived? _T("override ") : (sealed_? _T("") : _T("virtual ")));
                string_t base_type = derived && !r.bases.empty()? r.bases[0].text : string_t();

                // The type itself: Name<A, B>.
                string_t self = r.name;
                if (!r.generic_names.empty())
                    self += _T("<") + __join(r.generic_names, _T(", ")) + _T(">");

                // The header.
                for (const string_t & mod : r.mods)
                {
                    if (mod != _T("readonly"))
                        __out += mod + _T(" ");
                }

                __out += (r.is_struct? _T("struct ") : _T("class ")) + r.name;
                if (!r.generic_names.empty())
                    __out += _T("<") + __join(r.generic_names, _T(", ")) + _T(">");

                __out += _T(" : ");
                for (const __piece_t & base : r.bases)
                    __out += __copy(base) + _T(", ");

                __out += _T("System.IStringable, System.IEquality, System.IEquatable<") + self + _T(">\n{\n");

                // The properties.
                for (const __param_t & p : r.params)
                {
                    if (declared.count(p.name) || inherited.count(p.name))
                        continue;

                    __out += _T("    public ") + __copy(p.type, p.type_offset) + _T(" ") + p.name
                           + ((r.is_struct && !readonly_)? _T(" { get; set; }\n") : _T(" { get; init; }\n"));
                }

                // The constructor.
                if (r.has_params && !r.params.empty())
                {
                    __out += _T("    public ") + r.name + _T("(");
                    for (size_t k = 0; k < r.params.size(); k++)
                    {
                        const __param_t & p = r.params[k];
                        __out += (k > 0? _T(", ") : _T("")) + __copy(p.type, p.type_offset) + _T(" ") + p.name;
                        if (p.has_init)
                            __out += _T(" = ") + __copy(p.init, p.init_offset);
                    }

                    __out += _T(")");
                    if (r.has_base_args)
                        __out += _T(" : base(") + __copy(r.base_args) + _T(")");

                    __out += _T("\n    {\n");
                    for (const __param_t & p : r.params)
                    {
                        if (!inherited.count(p.name))
                            __out += _T("        this.") + p.name + _T(" = ") + p.name + _T(";\n");
                    }

                    __out += _T("    }\n");

                    // The deconstruction.
                    __out += _T("    public Void Deconstruct(");
                    for (size_t k = 0; k < r.params.size(); k++)
                        __out += string_t(k > 0? _T(", ") : _T("")) + _T("out ") + __copy(r.params[k].type, r.params[k].type_offset) + _T(" ") + r.params[k].name;

                    __out += _T(")\n    {\n");
                    for (const __param_t & p : r.params)
                        __out += _T("        ") + p.name + _T(" = this.") + p.name + _T(";\n");

                    __out += _T("    }\n");
                }

                // The copy that `with` makes (a class): a constructor that copies the properties, and the method that calls it.
                if (!r.is_struct)
                {
                    __out += _T("    protected ") + r.name + _T("(") + self + _T(" original)");
                    if (derived)
                        __out += _T(" : base(original)");

                    __out += _T("\n    {\n");
                    for (const __param_t & p : r.params)
                    {
                        if (!declared.count(p.name) && !inherited.count(p.name))
                            __out += _T("        this.") + p.name + _T(" = original.") + p.name + _T(";\n");
                    }

                    __out += _T("    }\n");
                    __out += _T("    public ") + virt + (derived? base_type : self) + _T(" __Clone()\n    {\n        return new ") + self + _T("(this);\n    }\n");
                }

                // The members of the body.
                if (r.has_body)
                    __body();

                // The text.
                if (!declared.count(_T("ToString")))
                {
                    __out += _T("    public ") + virt + _T("String ToString()\n    {\n        return \"") + r.name + _T(" {");
                    for (size_t k = 0; k < r.params.size(); k++)
                    {
                        __out += string_t(k > 0? _T(",") : _T("")) + _T(" ") + r.params[k].name + _T(" = \" + System.Runtime.CompilerServices.RecordSupport.Text(this.")
                                + r.params[k].name + _T(") + \"");
                    }

                    __out += _T(" }\";\n    }\n");
                }

                // The equality: a class is equal to an object of its own type that has the same values (the records that derive from it override it).
                const string_t support = _T("System.Runtime.CompilerServices.RecordSupport");

                if (!declared.count(_T("Equals")))
                {
                    if (derived)
                        __out += _T("    public override Boolean Equals(") + base_type + _T(" other)\n    {\n        return other is ") + self + _T(" && Equals((") + self
                               + _T(")other);\n    }\n");

                    __out += _T("    public ") + string_t(derived? _T("") : virt) + _T("Boolean Equals(") + self + _T(" other)\n    {\n");

                    if (!r.is_struct)
                    {
                        __out += _T("        if (") + support + _T(".IsNull(other))\n            return false;\n");
                        __out += _T("        if (") + support + _T(".IsSame(this, other))\n            return true;\n");
                        if (!derived)
                            __out += _T("        if (!") + support + _T(".SameType(this, other))\n            return false;\n");
                    }

                    __out += derived? (_T("        return base.Equals((") + base_type + _T(")other)")) : string_t(_T("        return true"));
                    for (const __param_t & p : r.params)
                    {
                        if (!inherited.count(p.name))
                            __out += _T("\n            && ") + support + _T(".Same(this.") + p.name + _T(", other.") + p.name + _T(")");
                    }

                    __out += _T(";\n    }\n");

                    if (!derived)
                        __out += _T("    public ") + virt + _T("Boolean Equals(Object? obj)\n    {\n        return obj is ") + self + _T(" && Equals((") + self + _T(")obj);\n    }\n");
                }

                if (!declared.count(_T("GetHashCode")))
                {
                    __out += _T("    public ") + virt + _T("Int32 GetHashCode()\n    {\n        Int32 hash = ") + string_t(derived? _T("base.GetHashCode()") : _T("17")) + _T(";\n");
                    for (const __param_t & p : r.params)
                    {
                        if (!inherited.count(p.name))
                            __out += _T("        hash = ") + support + _T(".Mix(hash, ") + support + _T(".Hash(this.") + p.name + _T("));\n");
                    }

                    __out += _T("        return hash;\n    }\n");
                }

                // The operators.
                __out += _T("    public static Boolean operator ==(") + self + _T(" left, ") + self + _T(" right)\n    {\n");
                if (r.is_struct)
                    __out += _T("        return left.Equals(right);\n    }\n");
                else
                    __out += _T("        if (System.Runtime.CompilerServices.RecordSupport.IsNull(left))\n            return System.Runtime.CompilerServices.RecordSupport.IsNull(right);\n")
                             _T("        return left.Equals(right);\n    }\n");

                __out += _T("    public static Boolean operator !=(") + self + _T(" left, ") + self + _T(" right)\n    {\n        return !(left == right);\n    }\n");

                __out += _T("}\n");
                return __out;
            }

        private:
            const string_t &                __code;
            const apl_translate_info_t &    __info;
            const __record_t &              __record;
            string_t                        __out;

            static string_t __join(const std::vector<string_t> & items, const char_t * separator)
            {
                string_t result;
                for (size_t k = 0; k < items.size(); k++)
                    result += (k > 0? string_t(separator) : string_t()) + items[k];

                return result;
            }

            // The mark of a place of the code: /*@line:column*/ (in the file).
            string_t __mark(size_t offset) const
            {
                int line = __info.begin_line, column = __info.begin_column;
                for (size_t k = 0; k < offset && k < __code.length(); k++)
                {
                    if (__code[k] == _T('\n'))
                    {
                        line++;
                        column = 1;
                    }
                    else
                        column++;
                }

                return _F(_T("/*@%1%:%2%*/"), line, column);
            }

            // A piece of cs code of the user, with its mark.
            string_t __copy(const string_t & text, size_t offset) const
            {
                return __mark(offset) + text;
            }

            string_t __copy(const __piece_t & piece) const
            {
                return __copy(piece.text, piece.offset);
            }

            // The members of the body: the code of the user, with a mark before each member.
            void __body()
            {
                const __record_t & r = __record;
                std::vector<size_t> offsets = r.member_offsets;
                std::sort(offsets.begin(), offsets.end());

                size_t at = r.body_begin;
                for (size_t offset : offsets)
                {
                    if (offset < at || offset >= r.body_end)
                        continue;

                    __out += __code.substr(at, offset - at) + __mark(offset);
                    at = offset;
                }

                __out += __code.substr(at, r.body_end - at) + _T("\n");
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // The translation: the C# text of the class.
    static bool __translate(const apl_syntax_t & root, const string_t & code, const apl_translate_info_t & info, string_t & text, lang_translate_error_t & error)
    {
        const apl_syntax_t * decl = __find(root, _T("rec_decl"));
        if (decl == nullptr)
        {
            error.message = _T("the code is not a record");
            return false;
        }

        __record_t record;
        string_t problem;

        if (!__read(*decl, code, record, problem))
        {
            error.message = problem;
            return false;
        }

        text = __writer_t(code, info, record).write();
        return true;
    }

    // The language `records`.
    apl_language_def_t records_language_def()
    {
        apl_language_def_t def;

        def.full_name = records_full_name;
        def.name = _T("records");
        def.aliases.push_back(_T("rec"));
        def.info = _T("<info><description>The records of C#: record Point(int X, int Y);</description></info>");
        def.pattern = __pattern;
        def.lexicon = _T("base csharp\nwords record ;");
        def.native_translate = __translate;

        return def;
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_records
