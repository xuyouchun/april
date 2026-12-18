#include <april.h>
#include "md_html.h"

#include <cctype>
#include <cstring>
#include <set>
#include <sstream>
#include <vector>

namespace X_ROOT_NS::modules::april {

    namespace
    {
        ////////// ////////// ////////// ////////// //////////
        // Text.

        std::string __escape(const std::string & text)
        {
            std::string result;
            result.reserve(text.size() + 16);

            for (char c : text)
            {
                switch (c)
                {
                    case '&':   result += "&amp;"; break;
                    case '<':   result += "&lt;"; break;
                    case '>':   result += "&gt;"; break;
                    case '"':   result += "&quot;"; break;
                    default:    result += c; break;
                }
            }

            return result;
        }

        std::string __ltrim(const std::string & text)
        {
            size_t k = 0;
            while (k < text.size() && (text[k] == ' ' || text[k] == '\t'))
                k++;

            return text.substr(k);
        }

        std::string __trim(const std::string & text)
        {
            std::string result = __ltrim(text);
            while (!result.empty() && (result.back() == ' ' || result.back() == '\t' || result.back() == '\r'))
                result.pop_back();

            return result;
        }

        bool __starts_with(const std::string & text, const char * prefix)
        {
            return text.compare(0, std::strlen(prefix), prefix) == 0;
        }

        bool __blank(const std::string & line)
        {
            return __trim(line).empty();
        }

        // The spaces before the text (a tab is four).
        size_t __indent_of(const std::string & line)
        {
            size_t width = 0;

            for (char c : line)
            {
                if (c == ' ')
                    width++;
                else if (c == '\t')
                    width += 4;
                else
                    break;
            }

            return width;
        }

        // The line without its first `count` columns of indentation.
        std::string __unindent(const std::string & line, size_t count)
        {
            size_t k = 0, width = 0;

            while (k < line.size() && width < count && (line[k] == ' ' || line[k] == '\t'))
            {
                width += line[k] == '\t'? 4 : 1;
                k++;
            }

            return line.substr(k);
        }

        bool __punctuation(char c)
        {
            return c != '\0' && std::strchr("\\`*_{}[]()#+-.!|<>~\"'&$%/:;=?@^,", c) != nullptr;
        }

        bool __word_char(char c)
        {
            return std::isalnum((unsigned char)c) || ((unsigned char)c >= 0x80);
        }

        ////////// ////////// ////////// ////////// //////////
        // The converter.

        struct __heading_t
        {
            int         level;
            std::string id;
            std::string html;
        };

        class __converter_t
        {
        public:
            std::vector<__heading_t> headings;

            // The blocks of the lines. `tight`: the paragraphs have no <p> (the text of an item of a list).
            std::string blocks(const std::vector<std::string> & lines, bool tight)
            {
                std::string out;
                size_t i = 0, n = lines.size();

                while (i < n)
                {
                    const std::string & line = lines[i];

                    if (__blank(line))
                    {
                        i++;
                        continue;
                    }

                    std::string text = __ltrim(line);

                    // A comment (the tests of the documents are in them).
                    if (__starts_with(text, "<!--"))
                    {
                        while (i < n && lines[i].find("-->") == std::string::npos)
                            i++;

                        i++;
                        continue;
                    }

                    if (__starts_with(text, "```"))
                    {
                        i = fence(lines, i, out);
                        continue;
                    }

                    if (__heading_line(text))
                    {
                        heading(text, out);
                        i++;
                        continue;
                    }

                    if (__rule_line(text))
                    {
                        out += "<hr>\n";
                        i++;
                        continue;
                    }

                    if (text[0] == '|' && i + 1 < n && __table_separator(lines[i + 1]))
                    {
                        i = table(lines, i, out);
                        continue;
                    }

                    if (text[0] == '>')
                    {
                        i = quote(lines, i, out);
                        continue;
                    }

                    if (__list_item(line, nullptr, nullptr, nullptr))
                    {
                        i = list(lines, i, out);
                        continue;
                    }

                    i = paragraph(lines, i, tight, out);
                }

                return out;
            }

        private:
            std::set<std::string> __ids;

            static bool __heading_line(const std::string & text)
            {
                size_t k = 0;
                while (k < text.size() && text[k] == '#')
                    k++;

                return k >= 1 && k <= 6 && k < text.size() && text[k] == ' ';
            }

            static bool __rule_line(const std::string & text)
            {
                std::string t = __trim(text);
                if (t.size() < 3)
                    return false;

                char c = t[0];
                if (c != '-' && c != '*' && c != '_')
                    return false;

                for (char x : t)
                {
                    if (x != c && x != ' ')
                        return false;
                }

                return true;
            }

            static bool __table_separator(const std::string & line)
            {
                std::string t = __trim(line);
                if (t.empty() || t.find('-') == std::string::npos)
                    return false;

                for (char c : t)
                {
                    if (c != '|' && c != '-' && c != ':' && c != ' ')
                        return false;
                }

                return true;
            }

            // Whether the line starts an item of a list: the indentation, the width of the marker with the spaces after it, whether it is a number.
            static bool __list_item(const std::string & line, size_t * indent, size_t * content, bool * ordered)
            {
                size_t k = 0, width = __indent_of(line);
                while (k < line.size() && (line[k] == ' ' || line[k] == '\t'))
                    k++;

                size_t start = k;
                bool number = false;

                if (k < line.size() && (line[k] == '-' || line[k] == '*' || line[k] == '+'))
                {
                    k++;
                }
                else
                {
                    while (k < line.size() && std::isdigit((unsigned char)line[k]))
                        k++;

                    if (k == start || k >= line.size() || line[k] != '.')
                        return false;

                    k++;
                    number = true;
                }

                if (k >= line.size() || (line[k] != ' ' && line[k] != '\t'))
                    return false;

                // `---` and `***` are rules, not items.
                if (!number && __rule_line(line))
                    return false;

                size_t spaces = 0;
                while (k + spaces < line.size() && line[k + spaces] == ' ')
                    spaces++;

                if (indent != nullptr)
                    *indent = width;
                if (content != nullptr)
                    *content = width + (k - start) + (spaces > 0 && spaces < 5? spaces : 1);
                if (ordered != nullptr)
                    *ordered = number;

                return true;
            }

            static std::string __slug(const std::string & text)
            {
                std::string slug;

                for (char c : text)
                {
                    if (std::isalnum((unsigned char)c) || (unsigned char)c >= 0x80)
                        slug += (char)std::tolower((unsigned char)c);
                    else if ((c == ' ' || c == '-' || c == '_') && !slug.empty() && slug.back() != '-')
                        slug += '-';
                }

                while (!slug.empty() && slug.back() == '-')
                    slug.pop_back();

                return slug.empty()? std::string("section") : slug;
            }

            void heading(const std::string & text, std::string & out)
            {
                size_t level = 0;
                while (level < text.size() && text[level] == '#')
                    level++;

                std::string title = __trim(text.substr(level));
                std::string id;

                // `Title {#id}`.
                size_t open = title.rfind("{#");
                if (open != std::string::npos && !title.empty() && title.back() == '}')
                {
                    id = title.substr(open + 2, title.size() - open - 3);
                    title = __trim(title.substr(0, open));
                }

                if (id.empty())
                    id = __slug(title);

                std::string unique = id;
                for (int k = 2; !__ids.insert(unique).second; k++)
                    unique = id + "-" + std::to_string(k);

                std::string html = inline_text(title);
                headings.push_back({ (int)level, unique, html });
                out += "<h" + std::to_string(level) + " id=\"" + __escape(unique) + "\">" + html + "</h" + std::to_string(level) + ">\n";
            }

            size_t fence(const std::vector<std::string> & lines, size_t i, std::string & out)
            {
                size_t indent = __indent_of(lines[i]);
                std::string info = __trim(__ltrim(lines[i]).substr(3));
                std::string kind = info.substr(0, info.find(' '));
                std::string code;

                i++;
                while (i < lines.size() && !__starts_with(__ltrim(lines[i]), "```"))
                {
                    code += __unindent(lines[i], indent) + "\n";
                    i++;
                }

                std::string css = "code";
                if (kind == "output")
                    css += " output";
                else if (!kind.empty())
                    css += " lang-" + __escape(kind);

                out += "<pre class=\"" + css + "\"";
                if (!kind.empty())
                    out += " data-lang=\"" + __escape(kind) + "\"";

                out += "><code>" + __escape(code) + "</code></pre>\n";
                return i + 1;
            }

            static std::vector<std::string> __cells(const std::string & line)
            {
                std::string t = __trim(line);
                if (!t.empty() && t[0] == '|')
                    t = t.substr(1);
                if (!t.empty() && t.back() == '|' && (t.size() < 2 || t[t.size() - 2] != '\\'))
                    t.pop_back();

                std::vector<std::string> cells;
                std::string current;
                bool code = false;

                for (size_t k = 0; k < t.size(); k++)
                {
                    char c = t[k];

                    if (c == '\\' && k + 1 < t.size() && t[k + 1] == '|')
                    {
                        current += '|';
                        k++;
                    }
                    else if (c == '`')
                    {
                        code = !code;
                        current += c;
                    }
                    else if (c == '|' && !code)
                    {
                        cells.push_back(__trim(current));
                        current.clear();
                    }
                    else
                    {
                        current += c;
                    }
                }

                cells.push_back(__trim(current));
                return cells;
            }

            size_t table(const std::vector<std::string> & lines, size_t i, std::string & out)
            {
                std::vector<std::string> head = __cells(lines[i]);
                std::vector<std::string> align = __cells(lines[i + 1]);

                out += "<table>\n<thead><tr>";
                for (size_t k = 0; k < head.size(); k++)
                    out += "<th" + __align(align, k) + ">" + inline_text(head[k]) + "</th>";
                out += "</tr></thead>\n<tbody>\n";

                i += 2;
                while (i < lines.size() && !__blank(lines[i]) && __ltrim(lines[i])[0] == '|')
                {
                    std::vector<std::string> cells = __cells(lines[i]);
                    out += "<tr>";

                    for (size_t k = 0; k < head.size(); k++)
                        out += "<td" + __align(align, k) + ">" + inline_text(k < cells.size()? cells[k] : std::string()) + "</td>";

                    out += "</tr>\n";
                    i++;
                }

                out += "</tbody>\n</table>\n";
                return i;
            }

            static std::string __align(const std::vector<std::string> & align, size_t k)
            {
                if (k >= align.size() || align[k].empty())
                    return std::string();

                bool left = align[k][0] == ':', right = align[k].back() == ':';
                if (left && right)
                    return " style=\"text-align:center\"";

                return right? std::string(" style=\"text-align:right\"") : std::string();
            }

            size_t quote(const std::vector<std::string> & lines, size_t i, std::string & out)
            {
                std::vector<std::string> inner;

                while (i < lines.size() && !__blank(lines[i]) && __ltrim(lines[i])[0] == '>')
                {
                    std::string text = __ltrim(lines[i]).substr(1);
                    if (!text.empty() && text[0] == ' ')
                        text = text.substr(1);

                    inner.push_back(text);
                    i++;
                }

                out += "<blockquote>\n" + blocks(inner, false) + "</blockquote>\n";
                return i;
            }

            size_t list(const std::vector<std::string> & lines, size_t i, std::string & out)
            {
                size_t base = 0, content = 0;
                bool ordered = false;
                __list_item(lines[i], &base, &content, &ordered);

                out += ordered? "<ol>\n" : "<ul>\n";

                while (i < lines.size())
                {
                    size_t indent = 0, offset = 0;
                    bool number = false;

                    if (!__list_item(lines[i], &indent, &offset, &number) || indent != base || number != ordered)
                        break;

                    // The text of the item, and the lines that belong to it: the ones that are indented more, and the blank lines between them.
                    std::vector<std::string> item;
                    item.push_back(lines[i].substr(offset < lines[i].size()? offset : lines[i].size()));
                    i++;

                    while (i < lines.size())
                    {
                        if (__blank(lines[i]))
                        {
                            size_t next = i;
                            while (next < lines.size() && __blank(lines[next]))
                                next++;

                            if (next < lines.size() && __indent_of(lines[next]) > base)
                            {
                                for (; i < next; i++)
                                    item.push_back(std::string());

                                continue;
                            }

                            break;
                        }

                        if (__indent_of(lines[i]) > base)
                        {
                            item.push_back(__unindent(lines[i], offset));
                            i++;
                            continue;
                        }

                        break;
                    }

                    out += "<li>" + blocks(item, true) + "</li>\n";

                    // Blank lines between the items.
                    size_t next = i;
                    while (next < lines.size() && __blank(lines[next]))
                        next++;

                    if (next < lines.size() && next > i && __list_item(lines[next], &indent, &offset, &number) && indent == base && number == ordered)
                        i = next;
                }

                out += ordered? "</ol>\n" : "</ul>\n";
                return i;
            }

            size_t paragraph(const std::vector<std::string> & lines, size_t i, bool tight, std::string & out)
            {
                std::string text;
                bool first = true;

                while (i < lines.size() && !__blank(lines[i]))
                {
                    std::string t = __ltrim(lines[i]);

                    if (!first && (__starts_with(t, "```") || __heading_line(t) || t[0] == '>' || __list_item(lines[i], nullptr, nullptr, nullptr) || __starts_with(t, "<!--")))
                        break;

                    if (!first && t[0] == '|' && i + 1 < lines.size() && __table_separator(lines[i + 1]))
                        break;

                    // A line that ends with two spaces or a backslash breaks the line.
                    std::string raw = lines[i];
                    bool hard = raw.size() >= 2 && raw.compare(raw.size() - 2, 2, "  ") == 0;

                    text += (first? "" : "\n") + __trim(raw) + (hard? "\x01" : "");
                    first = false;
                    i++;
                }

                std::string html = inline_text(text);

                // The break of a line is a space; the hard break was marked.
                std::string result;
                for (size_t k = 0; k < html.size(); k++)
                {
                    if (html[k] == '\x01')
                        result += "<br>";
                    else
                        result += html[k];
                }

                out += tight? result + "\n" : "<p>" + result + "</p>\n";
                return i;
            }

        public:
            // The text of a line: `code`, **strong**, *emphasis*, [link](url), the rest as text.
            std::string inline_text(const std::string & s)
            {
                std::string out;
                size_t k = 0, n = s.size();

                while (k < n)
                {
                    char c = s[k];

                    if (c == '\\' && k + 1 < n && __punctuation(s[k + 1]))
                    {
                        out += __escape(std::string(1, s[k + 1]));
                        k += 2;
                        continue;
                    }

                    if (c == '`')
                    {
                        size_t run = 0;
                        while (k + run < n && s[k + run] == '`')
                            run++;

                        size_t close = k + run;
                        bool found = false;

                        while (close < n)
                        {
                            size_t at = s.find('`', close);
                            if (at == std::string::npos)
                                break;

                            size_t length = 0;
                            while (at + length < n && s[at + length] == '`')
                                length++;

                            if (length == run)
                            {
                                std::string code = s.substr(k + run, at - k - run);
                                if (code.size() >= 2 && code.front() == ' ' && code.back() == ' ')
                                    code = code.substr(1, code.size() - 2);

                                out += "<code>" + __escape(code) + "</code>";
                                k = at + length;
                                found = true;
                                break;
                            }

                            close = at + length;
                        }

                        if (!found)
                        {
                            out += std::string(run, '`');
                            k += run;
                        }

                        continue;
                    }

                    if (c == '[')
                    {
                        size_t end = s.find(']', k);
                        if (end != std::string::npos && end + 1 < n && s[end + 1] == '(')
                        {
                            size_t close = s.find(')', end + 2);
                            if (close != std::string::npos)
                            {
                                out += "<a href=\"" + __escape(__trim(s.substr(end + 2, close - end - 2))) + "\">" + inline_text(s.substr(k + 1, end - k - 1)) + "</a>";
                                k = close + 1;
                                continue;
                            }
                        }
                    }

                    if (c == '<' && (__starts_with(s.substr(k), "<http://") || __starts_with(s.substr(k), "<https://")))
                    {
                        size_t close = s.find('>', k);
                        if (close != std::string::npos)
                        {
                            std::string url = s.substr(k + 1, close - k - 1);
                            out += "<a href=\"" + __escape(url) + "\">" + __escape(url) + "</a>";
                            k = close + 1;
                            continue;
                        }
                    }

                    if (c == '*' || c == '_')
                    {
                        size_t run = (k + 1 < n && s[k + 1] == c)? 2 : 1;
                        char before = k > 0? s[k - 1] : ' ';
                        bool opens = k + run < n && s[k + run] != ' ' && (c == '*' || !__word_char(before));

                        if (opens)
                        {
                            std::string marks(run, c);
                            size_t close = k + run;

                            while ((close = s.find(marks, close)) != std::string::npos)
                            {
                                char after = close + run < n? s[close + run] : ' ';
                                bool closes = s[close - 1] != ' ' && close > k + run && (c == '*' || !__word_char(after)) && !(run == 1 && after == c);

                                if (closes)
                                    break;

                                close += run;
                            }

                            if (close != std::string::npos)
                            {
                                const char * tag = run == 2? "strong" : "em";
                                out += std::string("<") + tag + ">" + inline_text(s.substr(k + run, close - k - run)) + "</" + tag + ">";
                                k = close + run;
                                continue;
                            }
                        }
                    }

                    out += __escape(std::string(1, c));
                    k++;
                }

                return out;
            }
        };

        // The style of the page: no net, the colors follow the system.
        const char * const __style =
            ":root{--bg:#fff;--fg:#1f2328;--muted:#59636e;--line:#d1d9e0;--code:#f6f8fa;--link:#0969da;--accent:#0969da;--out:#eef7ee}"
            "@media (prefers-color-scheme:dark){:root{--bg:#0d1117;--fg:#e6edf3;--muted:#9198a1;--line:#3d444d;--code:#151b23;--link:#4493f8;--accent:#4493f8;--out:#12261a}}"
            "*{box-sizing:border-box}"
            "body{margin:0;background:var(--bg);color:var(--fg);font:16px/1.65 -apple-system,'Segoe UI','Microsoft YaHei','PingFang SC','Noto Sans CJK SC',Helvetica,Arial,sans-serif}"
            "nav{position:fixed;top:0;left:0;bottom:0;width:15.5rem;overflow:auto;padding:1.5rem 1rem;border-right:1px solid var(--line);font-size:.875rem}"
            "nav .title{font-weight:600;margin-bottom:.75rem}"
            "nav ul{list-style:none;margin:0;padding:0}nav li{margin:.2rem 0}nav li.l3{padding-left:1rem}"
            "nav a{color:var(--muted);text-decoration:none}nav a:hover{color:var(--link)}"
            "main{max-width:52rem;margin:0 auto;padding:2rem 1.5rem 5rem}"
            "@media (min-width:1100px){main{margin-left:17rem;margin-right:2rem}}"
            "@media (max-width:1099px){nav{display:none}}"
            "h1,h2,h3,h4{line-height:1.3;margin:2rem 0 .8rem}h1{font-size:2rem;margin-top:0;padding-bottom:.4rem;border-bottom:1px solid var(--line)}"
            "h2{font-size:1.5rem;padding-bottom:.3rem;border-bottom:1px solid var(--line)}h3{font-size:1.2rem}h4{font-size:1rem}"
            "a{color:var(--link)}p,ul,ol,table,pre,blockquote{margin:0 0 1rem}ul,ol{padding-left:1.8rem}li>ul,li>ol{margin:.2rem 0}"
            "code{font:.875em/1.4 ui-monospace,SFMono-Regular,Consolas,'Cascadia Mono',Menlo,monospace;background:var(--code);padding:.15em .35em;border-radius:4px}"
            "pre{background:var(--code);border:1px solid var(--line);border-radius:6px;padding:.9rem 1rem;overflow:auto}pre code{background:none;padding:0;font-size:.85rem;line-height:1.5}"
            "pre.output{background:var(--out);position:relative;margin-top:-.5rem}pre.output::before{content:'output';position:absolute;top:.2rem;right:.6rem;font-size:.7rem;color:var(--muted)}"
            "table{border-collapse:collapse;display:block;overflow:auto}th,td{border:1px solid var(--line);padding:.35rem .7rem;text-align:left}th{background:var(--code)}"
            "blockquote{border-left:4px solid var(--line);margin-left:0;padding:0 1rem;color:var(--muted)}hr{border:0;border-top:1px solid var(--line);margin:1.5rem 0}";
    }

    // The HTML of a page that shows the Markdown.
    std::string april_markdown_to_html(const std::string & markdown, const std::string & culture)
    {
        std::vector<std::string> lines;
        {
            std::string current;
            std::istringstream in(markdown);

            while (std::getline(in, current))
            {
                if (!current.empty() && current.back() == '\r')
                    current.pop_back();

                lines.push_back(current);
            }
        }

        __converter_t converter;
        std::string body = converter.blocks(lines, false);

        // The title of the page: the first heading, as text.
        std::string title = "April";
        if (!converter.headings.empty())
        {
            title.clear();
            bool tag = false;

            for (char c : converter.headings[0].html)
            {
                if (c == '<')
                    tag = true;
                else if (c == '>')
                    tag = false;
                else if (!tag)
                    title += c;
            }
        }

        std::string html = "<!DOCTYPE html>\n<html" + (culture.empty()? std::string() : " lang=\"" + __escape(culture) + "\"") + ">\n<head>\n<meta charset=\"utf-8\">\n"
                         "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n<title>" + title + "</title>\n<style>" + __style + "</style>\n</head>\n<body>\n";

        // The list of the headings.
        size_t inner = 0;
        for (const __heading_t & heading : converter.headings)
            inner += heading.level >= 2 && heading.level <= 3? 1 : 0;

        if (inner >= 2)
        {
            html += "<nav>\n<div class=\"title\">" + (converter.headings[0].level == 1? converter.headings[0].html : std::string("April")) + "</div>\n<ul>\n";

            for (const __heading_t & heading : converter.headings)
            {
                if (heading.level >= 2 && heading.level <= 3)
                    html += std::string("<li class=\"l") + std::to_string(heading.level) + "\"><a href=\"#" + __escape(heading.id) + "\">" + heading.html + "</a></li>\n";
            }

            html += "</ul>\n</nav>\n";
        }

        return html + "<main>\n" + body + "</main>\n</body>\n</html>\n";
    }

}   // namespace X_ROOT_NS::modules::april
