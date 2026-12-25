#include <docs.h>
#include <algorithm>
#include <set>

namespace X_ROOT_NS::modules::docs {

    namespace {

        ////////// ////////// ////////// ////////// //////////
        // A small reader of XML: the documents are made by this library (or written as the comments are), their structure is plain. It finds the tags and the
        // elements at the top of a text; it does not check the text.

        struct __tag_t
        {
            enum kind_t { open, close, self, other } kind = other;
            string_t name;
            std::map<string_t, string_t> attrs;
            size_t begin = 0;       // Where the `<` is.
            size_t end = 0;         // After the `>`.
        };

        bool __starts(const string_t & text, size_t pos, const char_t * s)
        {
            size_t n = std::char_traits<char_t>::length(s);
            return text.compare(pos, n, s) == 0;
        }

        bool __is_space(char_t c)
        {
            return c == ' ' || c == '\t' || c == '\r' || c == '\n';
        }

        // Finds the next tag from `pos`. False when there is none (the rest is text).
        bool __next_tag(const string_t & text, size_t pos, size_t limit, __tag_t & tag)
        {
            while (pos < limit)
            {
                size_t lt = text.find(_T('<'), pos);
                if (lt == string_t::npos || lt >= limit)
                    return false;

                tag = __tag_t();
                tag.begin = lt;

                if (__starts(text, lt, _T("<!--")))
                {
                    size_t e = text.find(_T("-->"), lt + 4);
                    pos = e == string_t::npos? limit : e + 3;
                    continue;
                }

                if (__starts(text, lt, _T("<![CDATA[")))
                {
                    size_t e = text.find(_T("]]>"), lt + 9);
                    pos = e == string_t::npos? limit : e + 3;
                    continue;
                }

                if (__starts(text, lt, _T("<?")))
                {
                    size_t e = text.find(_T("?>"), lt + 2);
                    pos = e == string_t::npos? limit : e + 2;
                    continue;
                }

                // The end of the tag: the `>` that is not in a quote.
                size_t i = lt + 1;
                char_t quote = 0;
                while (i < limit && (quote != 0 || text[i] != '>'))
                {
                    if (quote != 0)
                    {
                        if (text[i] == quote)
                            quote = 0;
                    }
                    else if (text[i] == '"' || text[i] == '\'')
                        quote = text[i];

                    i++;
                }

                if (i >= limit)
                    return false;

                tag.end = i + 1;
                size_t p = lt + 1;
                bool closing = p < i && text[p] == '/';
                if (closing)
                    p++;

                size_t name_begin = p;
                while (p < i && !__is_space(text[p]) && text[p] != '/')
                    p++;

                tag.name = text.substr(name_begin, p - name_begin);

                // The attributes: name="value".
                while (p < i)
                {
                    while (p < i && (__is_space(text[p]) || text[p] == '/'))
                        p++;

                    size_t an = p;
                    while (p < i && text[p] != '=' && !__is_space(text[p]) && text[p] != '/')
                        p++;

                    string_t aname = text.substr(an, p - an);
                    while (p < i && __is_space(text[p]))
                        p++;

                    if (p < i && text[p] == '=')
                    {
                        p++;
                        while (p < i && __is_space(text[p]))
                            p++;

                        if (p < i && (text[p] == '"' || text[p] == '\''))
                        {
                            char_t q = text[p++];
                            size_t vb = p;
                            while (p < i && text[p] != q)
                                p++;

                            if (!aname.empty())
                                tag.attrs[aname] = text.substr(vb, p - vb);

                            p++;
                        }
                    }
                }

                bool selfclosed = i > lt + 1 && text[i - 1] == '/';
                tag.kind = closing? __tag_t::close : selfclosed? __tag_t::self : __tag_t::open;
                return true;
            }

            return false;
        }

        // The elements at the top of a part of a text, and the text that is between them.
        struct __element_t
        {
            string_t name;
            std::map<string_t, string_t> attrs;
            size_t inner_begin = 0;
            size_t inner_end = 0;
        };

        void __top_elements(const string_t & text, size_t begin, size_t end, std::vector<__element_t> & elements, string_t * loose)
        {
            size_t pos = begin;
            size_t text_from = begin;
            int depth = 0;
            __element_t current;
            __tag_t tag;

            while (__next_tag(text, pos, end, tag))
            {
                if (depth == 0 && loose != nullptr && tag.begin > text_from)
                    *loose += text.substr(text_from, tag.begin - text_from);

                switch (tag.kind)
                {
                    case __tag_t::open:
                        if (depth == 0)
                        {
                            current = __element_t();
                            current.name = tag.name;
                            current.attrs = tag.attrs;
                            current.inner_begin = tag.end;
                        }

                        depth++;
                        break;

                    case __tag_t::self:
                        if (depth == 0)
                        {
                            __element_t e;
                            e.name = tag.name;
                            e.attrs = tag.attrs;
                            e.inner_begin = e.inner_end = tag.end;
                            elements.push_back(e);
                        }
                        break;

                    case __tag_t::close:
                        if (depth > 0)
                        {
                            depth--;
                            if (depth == 0)
                            {
                                current.inner_end = tag.begin;
                                elements.push_back(current);
                            }
                        }
                        break;

                    default:
                        break;
                }

                pos = tag.end;
                text_from = tag.end;
            }

            if (depth == 0 && loose != nullptr && text_from < end)
                *loose += text.substr(text_from, end - text_from);
        }

        string_t __decode(const string_t & s)
        {
            string_t r;
            for (size_t i = 0; i < s.size(); i++)
            {
                if (s[i] != '&')
                {
                    r += s[i];
                    continue;
                }

                size_t semi = s.find(_T(';'), i);
                if (semi == string_t::npos || semi - i > 10)
                {
                    r += s[i];
                    continue;
                }

                string_t name = s.substr(i + 1, semi - i - 1);
                if (name == _T("lt"))
                    r += _T('<');
                else if (name == _T("gt"))
                    r += _T('>');
                else if (name == _T("amp"))
                    r += _T('&');
                else if (name == _T("quot"))
                    r += _T('"');
                else if (name == _T("apos"))
                    r += _T('\'');
                else if (name.size() > 1 && name[0] == '#')
                {
                    bool hex = name[1] == 'x' || name[1] == 'X';
                    unsigned long code = 0;
                    try { code = std::stoul(hex? name.substr(2) : name.substr(1), nullptr, hex? 16 : 10); }
                    catch (...) { r += s[i]; continue; }

                    if (code > 0 && code < 0x10000)
                        r += (char_t)code;
                    else
                        r += _T('?');
                }
                else
                {
                    r += s[i];
                    continue;
                }

                i = semi;
            }

            return r;
        }

        string_t __trim(const string_t & s)
        {
            size_t b = 0, e = s.size();
            while (b < e && __is_space(s[b]))
                b++;

            while (e > b && __is_space(s[e - 1]))
                e--;

            return s.substr(b, e - b);
        }

        string_t __lower(string_t s)
        {
            for (auto & c : s)
            {
                if (c >= 'A' && c <= 'Z')
                    c = (char_t)(c + ('a' - 'A'));
            }

            return s;
        }

        // The name of a cref without its kind (`T:System.String` is System.String).
        string_t __cref_text(const string_t & cref)
        {
            if (cref.size() > 2 && cref[1] == ':')
                return cref.substr(2);

            return cref;
        }

        ////////// ////////// ////////// ////////// //////////
        // The plain text of a part.

        const char_t __para = 1;      // A break of a paragraph while the text is made.

        string_t __plain(const string_t & xml)
        {
            string_t raw;
            size_t pos = 0;
            __tag_t tag;

            while (__next_tag(xml, pos, xml.size(), tag))
            {
                raw += __decode(xml.substr(pos, tag.begin - pos));
                string_t name = __lower(tag.name);

                if (tag.kind != __tag_t::close && (name == _T("see") || name == _T("seealso")))
                {
                    auto cref = tag.attrs.find(_T("cref"));
                    auto word = tag.attrs.find(_T("langword"));
                    auto href = tag.attrs.find(_T("href"));
                    if (cref != tag.attrs.end())
                        raw += __cref_text(__decode(cref->second));
                    else if (word != tag.attrs.end())
                        raw += __decode(word->second);
                    else if (href != tag.attrs.end() && tag.kind == __tag_t::self)
                        raw += __decode(href->second);
                }
                else if (tag.kind != __tag_t::close && (name == _T("paramref") || name == _T("typeparamref")))
                {
                    auto n = tag.attrs.find(_T("name"));
                    if (n != tag.attrs.end())
                        raw += __decode(n->second);
                }
                else if (name == _T("para") || name == _T("br") || name == _T("list") || name == _T("item") || name == _T("listheader"))
                {
                    raw += __para;
                }

                pos = tag.end;
            }

            raw += __decode(xml.substr(pos));

            // The spaces go together, a break of a paragraph is a line.
            string_t text;
            bool space = false;
            for (char_t c : raw)
            {
                if (c == __para)
                {
                    while (!text.empty() && text.back() == ' ')
                        text.pop_back();

                    if (!text.empty() && text.back() != '\n')
                        text += _T('\n');

                    space = false;
                }
                else if (__is_space(c))
                {
                    space = !text.empty() && text.back() != '\n';
                }
                else
                {
                    if (space)
                        text += _T(' ');

                    space = false;
                    text += c;
                }
            }

            return __trim(text);
        }

        ////////// ////////// ////////// ////////// //////////

        void __put(std::vector<std::pair<string_t, string_t>> & list, const string_t & name, const string_t & text)
        {
            for (auto & item : list)
            {
                if (item.first == name)
                {
                    item.second = text;
                    return;
                }
            }

            list.push_back(std::make_pair(name, text));
        }

        // The languages that are tried for a tag: zh-CN, zh, the default one (""). The last is the one that is looked at first (a more exact one replaces it).
        std::vector<string_t> __chain(const string_t & tag)
        {
            std::vector<string_t> chain;
            chain.push_back(string_t());

            string_t lower = __lower(tag);
            if (!lower.empty())
            {
                size_t dash = lower.find(_T('-'));
                if (dash != string_t::npos && dash > 0)
                    chain.push_back(lower.substr(0, dash));

                chain.push_back(lower);
            }

            return chain;
        }

        const char_t * const __xmldoc = _T(".xmldoc");

        string_t __escape_xml_text(const string_t & s)
        {
            string_t r;
            for (char_t c : s)
            {
                switch (c)
                {
                    case '&': r += _T("&amp;"); break;
                    case '<': r += _T("&lt;"); break;
                    case '>': r += _T("&gt;"); break;
                    case '"': r += _T("&quot;"); break;
                    default: r += c; break;
                }
            }

            return r;
        }
    }

    ////////// ////////// ////////// ////////// //////////

    string_t doc_resource_name(const string_t & assembly, const string_t & lang)
    {
        return assembly + __xmldoc + (lang.empty()? string_t() : _T(".") + __lower(lang));
    }

    bool is_doc_resource_name(const string_t & name, string_t * lang)
    {
        size_t at = name.rfind(__xmldoc);
        // (rfind with a string returns the 32 bits npos here, not string_t::npos: a position that is not in the name is the one that is not less than the size.)
        if (at >= name.size())
            return false;

        size_t end = at + std::char_traits<char_t>::length(__xmldoc);
        if (end == name.size())
        {
            if (lang != nullptr)
                lang->clear();

            return true;
        }

        if (name[end] == '.' && end + 1 < name.size())
        {
            if (lang != nullptr)
                *lang = name.substr(end + 1);

            return true;
        }

        return false;
    }

    string_t extract_doc_comment(const char_t * begin, const char_t * declaration)
    {
        if (begin == nullptr || declaration == nullptr || declaration < begin)
            return string_t();

        // The start of the line of the declaration.
        const char_t * line = declaration;
        while (line > begin && line[-1] != '\n')
            line--;

        std::vector<string_t> lines;
        while (line > begin)
        {
            // The line before: from its start to the `\n` before `line`.
            const char_t * end = line - 1;
            const char_t * start = end;
            while (start > begin && start[-1] != '\n')
                start--;

            string_t text(start, end - start);
            string_t trimmed = __trim(text);

            if (trimmed.compare(0, 3, _T("///")) == 0)
            {
                lines.push_back(trimmed.substr(3));
                line = start;
                continue;
            }

            // An attribute between the comment and the declaration.
            if (trimmed.size() >= 2 && trimmed[0] == '[' && trimmed.back() == ']')
            {
                line = start;
                continue;
            }

            break;
        }

        string_t result;
        for (size_t i = lines.size(); i > 0; i--)
        {
            if (!result.empty())
                result += _T('\n');

            result += lines[i - 1];
        }

        return __trim(result).empty()? string_t() : result;
    }

    string_t doc_plain_text(const string_t & xml)
    {
        return __plain(xml);
    }

    ////////// ////////// ////////// ////////// //////////

    std::string doc_set_t::to_utf8(const string_t & text)
    {
        return ustring_to_utf8(to_ustring(text));
    }

    string_t doc_set_t::from_utf8(const char * bytes, size_t length)
    {
        // A mark of the order of the bytes of a UTF-8 file.
        if (length >= 3 && (unsigned char)bytes[0] == 0xEF && (unsigned char)bytes[1] == 0xBB && (unsigned char)bytes[2] == 0xBF)
        {
            bytes += 3;
            length -= 3;
        }

        return to_host_string(utf8_to_ustring(bytes, length));
    }

    void doc_set_t::add(const string_t & id, const string_t & comment, const string_t & lang)
    {
        if (id.empty())
            return;

        std::vector<__element_t> elements;
        string_t loose;
        __top_elements(comment, 0, comment.size(), elements, &loose);

        string_t default_lang = __lower(lang);
        auto place = [&](const string_t & part_lang, __part_t part) {
            std::vector<__part_t> & parts = __members[id][part_lang];
            for (auto & p : parts)
            {
                if (p.name == part.name && p.attribute == part.attribute)
                {
                    p = part;
                    return;
                }
            }

            parts.push_back(part);
        };

        for (const __element_t & e : elements)
        {
            __part_t part;
            part.name = __lower(e.name);
            part.xml = __trim(comment.substr(e.inner_begin, e.inner_end - e.inner_begin));

            if (part.name == _T("param") || part.name == _T("typeparam"))
            {
                auto n = e.attrs.find(_T("name"));
                if (n == e.attrs.end())
                    continue;

                part.attribute = n->second;
            }
            else if (part.name == _T("exception"))
            {
                auto c = e.attrs.find(_T("cref"));
                part.attribute = c == e.attrs.end()? string_t() : c->second;
            }

            auto l = e.attrs.find(_T("lang"));
            place(l == e.attrs.end()? default_lang : __lower(l->second), part);
        }

        // Text that is not in an element is the summary.
        if (elements.empty() && !__trim(loose).empty())
        {
            __part_t part;
            part.name = _T("summary");
            part.xml = __trim(loose);
            place(default_lang, part);
        }
    }

    void doc_set_t::merge(const doc_set_t & other)
    {
        for (const auto & member : other.__members)
        {
            for (const auto & langs : member.second)
            {
                std::vector<__part_t> & parts = __members[member.first][langs.first];
                for (const __part_t & part : langs.second)
                {
                    bool done = false;
                    for (auto & p : parts)
                    {
                        if (p.name == part.name && p.attribute == part.attribute)
                        {
                            p = part;
                            done = true;
                            break;
                        }
                    }

                    if (!done)
                        parts.push_back(part);
                }
            }
        }
    }

    std::vector<string_t> doc_set_t::languages() const
    {
        std::set<string_t> found;
        for (const auto & member : __members)
        {
            for (const auto & langs : member.second)
                found.insert(langs.first);
        }

        return std::vector<string_t>(found.begin(), found.end());
    }

    std::vector<string_t> doc_set_t::ids() const
    {
        std::vector<string_t> ids;
        for (const auto & member : __members)
            ids.push_back(member.first);

        return ids;
    }

    string_t doc_set_t::to_xml(const string_t & assembly, const string_t & lang) const
    {
        string_t key = __lower(lang);
        string_t xml = _T("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<doc>\n  <assembly>\n    <name>") + __escape_xml_text(assembly)
                     + _T("</name>\n  </assembly>\n  <members>\n");

        for (const auto & member : __members)
        {
            auto it = member.second.find(key);
            if (it == member.second.end() || it->second.empty())
                continue;

            xml += _T("    <member name=\"") + __escape_xml_text(member.first) + _T("\">\n");
            for (const __part_t & part : it->second)
            {
                xml += _T("      <") + part.name;
                if (part.name == _T("param") || part.name == _T("typeparam"))
                    xml += _T(" name=\"") + __escape_xml_text(part.attribute) + _T("\"");
                else if (part.name == _T("exception") && !part.attribute.empty())
                    xml += _T(" cref=\"") + __escape_xml_text(part.attribute) + _T("\"");

                xml += _T(">") + part.xml + _T("</") + part.name + _T(">\n");
            }

            xml += _T("    </member>\n");
        }

        xml += _T("  </members>\n</doc>\n");
        return xml;
    }

    bool doc_set_t::add_xml(const string_t & xml, const string_t & lang)
    {
        std::vector<__element_t> top;
        __top_elements(xml, 0, xml.size(), top, nullptr);

        bool found = false;
        for (const __element_t & doc : top)
        {
            if (__lower(doc.name) != _T("doc"))
                continue;

            std::vector<__element_t> sections;
            __top_elements(xml, doc.inner_begin, doc.inner_end, sections, nullptr);
            for (const __element_t & section : sections)
            {
                if (__lower(section.name) != _T("members"))
                    continue;

                found = true;
                std::vector<__element_t> members;
                __top_elements(xml, section.inner_begin, section.inner_end, members, nullptr);
                for (const __element_t & member : members)
                {
                    auto n = member.attrs.find(_T("name"));
                    if (__lower(member.name) != _T("member") || n == member.attrs.end())
                        continue;

                    add(__decode(n->second), xml.substr(member.inner_begin, member.inner_end - member.inner_begin), lang);
                }
            }
        }

        return found;
    }

    bool doc_set_t::find(const string_t & id, const string_t & lang, doc_entry_t & entry) const
    {
        auto member = __members.find(id);
        if (member == __members.end())
            return false;

        entry = doc_entry_t();
        for (const string_t & key : __chain(lang))
        {
            auto langs = member->second.find(key);
            if (langs == member->second.end())
                continue;

            for (const __part_t & part : langs->second)
            {
                string_t text = __plain(part.xml);
                if (part.name == _T("summary"))
                    entry.summary = text;
                else if (part.name == _T("remarks"))
                    entry.remarks = text;
                else if (part.name == _T("returns"))
                    entry.returns = text;
                else if (part.name == _T("value"))
                    entry.value = text;
                else if (part.name == _T("example"))
                    entry.example = text;
                else if (part.name == _T("param"))
                    __put(entry.params, part.attribute, text);
                else if (part.name == _T("typeparam"))
                    __put(entry.typeparams, part.attribute, text);
                else if (part.name == _T("exception"))
                    __put(entry.exceptions, __cref_text(part.attribute), text);
            }
        }

        return !entry.empty();
    }

}   // namespace X_ROOT_NS::modules::docs
