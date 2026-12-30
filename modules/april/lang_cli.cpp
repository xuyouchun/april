#include <april.h>
#include "lang_cli.h"
#include "md_html.h"

#include <algorithm>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <map>
#include <set>

#include <os_system.h>

namespace X_ROOT_NS::modules::april {

    ////////// ////////// ////////// ////////// //////////
    // Text.

    // The text of the compiler as UTF-8 (a pair of surrogates is one character).
    std::string april_to_utf8(const string_t & text)
    {
        std::string result;

        for (size_t k = 0; k < text.size(); k++)
        {
            uint32_t c = (uint32_t)text[k];

            if (sizeof(char_t) == 2 && c >= 0xD800 && c < 0xDC00 && k + 1 < text.size())
            {
                uint32_t d = (uint32_t)text[k + 1];
                if (d >= 0xDC00 && d < 0xE000)
                {
                    c = 0x10000 + ((c - 0xD800) << 10) + (d - 0xDC00);
                    k++;
                }
            }

            if (c < 0x80)
            {
                result.push_back((char)c);
            }
            else if (c < 0x800)
            {
                result.push_back((char)(0xC0 | (c >> 6)));
                result.push_back((char)(0x80 | (c & 0x3F)));
            }
            else if (c < 0x10000)
            {
                result.push_back((char)(0xE0 | (c >> 12)));
                result.push_back((char)(0x80 | ((c >> 6) & 0x3F)));
                result.push_back((char)(0x80 | (c & 0x3F)));
            }
            else
            {
                result.push_back((char)(0xF0 | (c >> 18)));
                result.push_back((char)(0x80 | ((c >> 12) & 0x3F)));
                result.push_back((char)(0x80 | ((c >> 6) & 0x3F)));
                result.push_back((char)(0x80 | (c & 0x3F)));
            }
        }

        return result;
    }

    namespace
    {
        // The result of a search that finds nothing (npos is a 32-bit number in some builds of the library: it is not compared).
        const size_t __none = 0x7FFFFFFF;

        // The number of characters of UTF-8 text.
        size_t __length_of(const std::string & text)
        {
            size_t count = 0;
            for (char c : text)
            {
                if (((unsigned char)c & 0xC0) != 0x80)
                    count++;
            }

            return count;
        }

        // The first `count` characters of UTF-8 text.
        std::string __left_of(const std::string & text, size_t count)
        {
            size_t at = 0, seen = 0;
            for (; at < text.size(); at++)
            {
                if (((unsigned char)text[at] & 0xC0) != 0x80)
                {
                    if (seen == count)
                        break;

                    seen++;
                }
            }

            return text.substr(0, at);
        }

        std::string __pad(const std::string & text, size_t width)
        {
            size_t length = __length_of(text);
            return length >= width? text : text + std::string(width - length, ' ');
        }

        std::string __lower(std::string text)
        {
            for (char & c : text)
            {
                if (c >= 'A' && c <= 'Z')
                    c = (char)(c - 'A' + 'a');
            }

            return text;
        }

        std::string __trim(const std::string & text)
        {
            size_t a = 0, b = text.size();
            while (a < b && (text[a] == ' ' || text[a] == '\t' || text[a] == '\r' || text[a] == '\n'))
                a++;

            while (b > a && (text[b - 1] == ' ' || text[b - 1] == '\t' || text[b - 1] == '\r' || text[b - 1] == '\n'))
                b--;

            return text.substr(a, b - a);
        }

        bool __starts_with(const std::string & text, const char * prefix)
        {
            return text.compare(0, std::strlen(prefix), prefix) == 0;
        }

        // The lines of a text (without the end of the line).
        std::vector<std::string> __lines_of(const std::string & text)
        {
            std::vector<std::string> lines;
            size_t start = 0;

            while (start <= text.size())
            {
                size_t end = text.find('\n', start);
                if (end >= __none)
                    end = text.size();

                std::string line = text.substr(start, end - start);
                if (!line.empty() && line.back() == '\r')
                    line.pop_back();

                lines.push_back(line);
                start = end + 1;
            }

            if (!lines.empty() && lines.back().empty())
                lines.pop_back();

            return lines;
        }

        // The text as a string of JSON (UTF-8 stays as it is).
        std::string __json(const std::string & text)
        {
            std::string result = "\"";
            for (char c : text)
            {
                switch (c)
                {
                    case '"':   result += "\\\""; break;
                    case '\\':  result += "\\\\"; break;
                    case '\n':  result += "\\n"; break;
                    case '\r':  result += "\\r"; break;
                    case '\t':  result += "\\t"; break;

                    default:
                        if ((unsigned char)c < 0x20)
                        {
                            char buffer[8];
                            std::snprintf(buffer, sizeof(buffer), "\\u%04x", (unsigned)(unsigned char)c);
                            result += buffer;
                        }
                        else
                        {
                            result.push_back(c);
                        }
                        break;
                }
            }

            return result + "\"";
        }

        std::string __json_array(const std::vector<std::string> & items)
        {
            std::string result = "[";
            for (size_t k = 0; k < items.size(); k++)
                result += (k == 0? "" : ", ") + __json(items[k]);

            return result + "]";
        }

        // The standard output as UTF-8 (the console of Windows has its code page).
        void __prepare_output()
        {
            os::set_console_utf8();
        }

        void __error(const std::string & message)
        {
            std::cerr << "error: " << message << std::endl;
        }

        ////////// ////////// ////////// ////////// //////////
        // The details: <info><key>text</key>...</info>.

        std::string __unescape(const std::string & text)
        {
            static const std::pair<const char *, char> entities[] = { { "&lt;", '<' }, { "&gt;", '>' }, { "&quot;", '"' }, { "&apos;", '\'' }, { "&amp;", '&' } };

            std::string result;
            for (size_t k = 0; k < text.size(); k++)
            {
                bool done = false;
                if (text[k] == '&')
                {
                    for (auto & entity : entities)
                    {
                        if (text.compare(k, std::strlen(entity.first), entity.first) == 0)
                        {
                            result.push_back(entity.second);
                            k += std::strlen(entity.first) - 1;
                            done = true;
                            break;
                        }
                    }
                }

                if (!done)
                    result.push_back(text[k]);
            }

            return result;
        }

        // The keys of the details and their texts, in the order they were written.
        std::vector<std::pair<std::string, std::string>> __info_items(const std::string & xml)
        {
            std::vector<std::pair<std::string, std::string>> items;
            size_t at = xml.find("<info>");
            at = at >= __none? 0 : at + 6;

            while (true)
            {
                size_t open = xml.find('<', at);
                if (open >= __none || open + 1 >= xml.size() || xml[open + 1] == '/')
                    break;

                size_t close = xml.find('>', open);
                if (close >= __none)
                    break;

                std::string key = xml.substr(open + 1, close - open - 1);
                if (!key.empty() && key.back() == '/')
                {
                    key.pop_back();
                    items.push_back({ key, std::string() });
                    at = close + 1;
                    continue;
                }

                std::string end = "</" + key + ">";
                size_t stop = xml.find(end, close);
                if (stop >= __none)
                    break;

                items.push_back({ key, __unescape(xml.substr(close + 1, stop - close - 1)) });
                at = stop + end.size();
            }

            return items;
        }

        std::string __info_value(const lang_entry_t & language, const char * key)
        {
            for (auto & item : __info_items(language.info))
            {
                if (item.first == key)
                    return item.second;
            }

            return std::string();
        }

        ////////// ////////// ////////// ////////// //////////
        // The headings of a document.

        struct __heading_t
        {
            int             level = 0;
            std::string     id;         // From {#id}, or empty.
            std::string     title;      // Without the id.
            size_t          line = 0;   // The line of the heading.
            size_t          end = 0;    // The line after the section (its sub sections are in it).
        };

        // Whether a line opens or closes a block of code (``` or ~~~).
        bool __is_fence(const std::string & line)
        {
            std::string t = __trim(line);
            return __starts_with(t, "```") || __starts_with(t, "~~~");
        }

        // The text of a heading line (without the #s): the title and the id.
        bool __parse_heading(const std::string & line, __heading_t & heading)
        {
            size_t level = 0;
            while (level < line.size() && line[level] == '#')
                level++;

            if (level == 0 || level > 6 || level >= line.size() || line[level] != ' ')
                return false;

            std::string text = __trim(line.substr(level));
            std::string id;

            size_t open = text.rfind("{#");
            if (open < __none && text.back() == '}')
            {
                id = text.substr(open + 2, text.size() - open - 3);
                text = __trim(text.substr(0, open));
            }

            heading.level = (int)level;
            heading.title = text;
            heading.id = id;
            return true;
        }

        std::vector<__heading_t> __headings_of(const std::vector<std::string> & lines)
        {
            std::vector<__heading_t> headings;
            bool fenced = false;

            for (size_t k = 0; k < lines.size(); k++)
            {
                if (__is_fence(lines[k]))
                {
                    fenced = !fenced;
                    continue;
                }

                __heading_t heading;
                if (!fenced && __parse_heading(lines[k], heading))
                {
                    heading.line = k;
                    headings.push_back(heading);
                }
            }

            for (size_t k = 0; k < headings.size(); k++)
            {
                headings[k].end = lines.size();
                for (size_t j = k + 1; j < headings.size(); j++)
                {
                    if (headings[j].level <= headings[k].level)
                    {
                        headings[k].end = headings[j].line;
                        break;
                    }
                }
            }

            return headings;
        }

        // The text of the lines, the ids of the headings are not shown ({#id} is for `--section`).
        std::string __show_lines(const std::vector<std::string> & lines, size_t from, size_t to, bool keep_ids = false)
        {
            std::string text;
            bool fenced = false;

            for (size_t k = from; k < to && k < lines.size(); k++)
            {
                __heading_t heading;

                // A comment of one line (<!-- ... -->) is for the tools (the header of the tests of the examples): it is not shown.
                std::string trimmed = __trim(lines[k]);
                if (!fenced && __starts_with(trimmed, "<!--") && trimmed.size() >= 7 && trimmed.compare(trimmed.size() - 3, 3, "-->") == 0)
                    continue;

                if (__is_fence(lines[k]))
                {
                    fenced = !fenced;
                    text += lines[k];
                }
                else if (!keep_ids && !fenced && __parse_heading(lines[k], heading) && !heading.id.empty())
                {
                    text += std::string((size_t)heading.level, '#') + " " + heading.title;
                }
                else
                {
                    text += lines[k];
                }

                text += "\n";
            }

            return text;
        }

        ////////// ////////// ////////// ////////// //////////
        // The languages that are wanted.

        // A culture as it is compared: lowercase, - between its words ("zh_CN.UTF-8" is "zh-cn").
        std::string __culture_of(std::string text)
        {
            size_t cut = text.find_first_of(".@");
            if (cut < __none)
                text = text.substr(0, cut);

            for (char & c : text)
            {
                if (c == '_')
                    c = '-';
            }

            return __lower(__trim(text));
        }

        // The languages of the system, in the order of the wish: APRIL_LANG, the variables of the locale, the language of the user (Windows).
        std::vector<std::string> __system_cultures()
        {
            std::vector<std::string> wanted;

            auto add = [&](const std::string & text) {
                std::string culture = __culture_of(text);
                if (!culture.empty() && culture != "c" && culture != "posix")
                    wanted.push_back(culture);
            };

            if (const char * value = std::getenv("APRIL_LANG"))
                add(value);

            for (const char * name : { "LC_ALL", "LC_MESSAGES", "LANG" })
            {
                if (const char * value = std::getenv(name))
                    add(value);
            }

            if (const char * value = std::getenv("LANGUAGE"))
            {
                std::string list = value;
                size_t start = 0;
                while (start <= list.size())
                {
                    size_t end = list.find(':', start);
                    if (end >= __none)
                        end = list.size();

                    add(list.substr(start, end - start));
                    start = end + 1;
                }
            }

            std::string locale_name = os::user_locale_name();
            if (!locale_name.empty())
                add(locale_name);

            return wanted;
        }

        std::string __join(const std::vector<std::string> & items, const char * separator)
        {
            std::string result;
            for (size_t k = 0; k < items.size(); k++)
                result += (k == 0? "" : separator) + items[k];

            return result;
        }

        ////////// ////////// ////////// ////////// //////////
        // The languages: the names.

        std::string __display_name(const lang_entry_t & language)
        {
            if (!language.name.empty())
                return language.name;

            size_t dot = language.class_name.rfind('.');
            return dot >= __none? language.class_name : language.class_name.substr(dot + 1);
        }

        // A name, an alias or the full name.
        const lang_entry_t * __find(const std::vector<lang_entry_t> & languages, const std::string & name)
        {
            for (const lang_entry_t & language : languages)
            {
                if (name == language.class_name || (!language.name.empty() && name == language.name))
                    return &language;

                for (const std::string & alias : language.aliases)
                {
                    if (name == alias)
                        return &language;
                }
            }

            return nullptr;
        }

        // The text of the document of a language for the languages that are wanted, and how it was chosen. False: there is none (the message).
        struct __document_t
        {
            std::string culture;        // The language of the document (empty: it has none).
            std::string resource;
            std::string text;
            bool        exact = false;  // One of the wished languages.
            std::vector<std::string> available;     // The cultures of its documents.
        };

        bool __read_document(const lang_entry_t & language, const std::vector<std::string> & wanted, const lang_document_reader_t & reader,
                             __document_t & document, std::string & error)
        {
            auto entries = april_doc_entries(language.doc);

            for (auto & entry : entries)
                document.available.push_back(entry.first.empty()? std::string("-") : entry.first);

            if (entries.empty())
            {
                error = "the language '" + __display_name(language) + "' has no document";
                return false;
            }

            int chosen = april_doc_choose(entries, wanted, document.exact);
            document.culture = entries[chosen].first;
            document.resource = entries[chosen].second;

            if (!reader(language.host_index, chosen, document.resource, document.text, error))
            {
                if (error.empty())
                    error = "the document '" + document.resource + "' of the language '" + __display_name(language) + "' cannot be read";
                else
                    error = "the document '" + document.resource + "' of the language '" + __display_name(language) + "': " + error;

                return false;
            }

            return true;
        }

        ////////// ////////// ////////// ////////// //////////
        // The actions.

        bool __do_list(const std::vector<lang_entry_t> & languages, const lang_request_t & request, const lang_document_reader_t & reader)
        {
            std::vector<std::string> wanted = __system_cultures();
            if (!request.culture.empty())
                wanted.insert(wanted.begin(), __culture_of(request.culture));

            struct row_t { std::string name, aliases, full_name, source, summary, docs; };
            std::vector<row_t> rows;

            for (const lang_entry_t & language : languages)
            {
                row_t row;
                row.name = __display_name(language);
                row.aliases = __join(language.aliases, ", ");
                row.full_name = language.class_name;
                row.source = language.source;

                // The summary that the language gives (info { summary "..."; }), else the first paragraph of its document, else its description.
                row.summary = __info_value(language, "summary");

                __document_t document;
                std::string error;
                if (__read_document(language, wanted, reader, document, error) && row.summary.empty())
                    row.summary = april_doc_summary(document.text);

                if (row.summary.empty())
                    row.summary = __info_value(language, "description");

                row.docs = __join(document.available, ",");
                rows.push_back(row);
            }

            if (request.format == "json")
            {
                std::cout << "[";
                for (size_t k = 0; k < rows.size(); k++)
                {
                    const lang_entry_t & language = languages[k];

                    std::vector<std::string> cultures;
                    for (auto & entry : april_doc_entries(language.doc))
                        cultures.push_back(entry.first);

                    std::cout << (k == 0? "\n" : ",\n") << "  {\"name\": " << __json(language.name) << ", \"aliases\": " << __json_array(language.aliases)
                              << ", \"class\": " << __json(language.class_name) << ", \"source\": " << __json(rows[k].source)
                              << ", \"summary\": " << __json(rows[k].summary) << ", \"documents\": " << __json_array(cultures)
                              << ", \"support\": " << __json(language.support) << ", \"path\": " << __json(language.path) << "}";
                }

                std::cout << (rows.empty()? "]" : "\n]") << std::endl;
                return true;
            }

            size_t w_name = 4, w_aliases = 7, w_full = 9, w_source = 6;
            for (const row_t & row : rows)
            {
                w_name = std::max(w_name, __length_of(row.name));
                w_aliases = std::max(w_aliases, __length_of(row.aliases));
                w_full = std::max(w_full, __length_of(row.full_name));
                w_source = std::max(w_source, __length_of(row.source));
            }

            std::cout << __pad("NAME", w_name) << "  " << __pad("ALIASES", w_aliases) << "  " << __pad("FULL NAME", w_full) << "  " << __pad("SOURCE", w_source) << "  SUMMARY" << "\n";

            for (const row_t & row : rows)
            {
                // A summary is a short line; one that is not (the first paragraph of a document) is cut.
                std::string summary = row.summary;
                if (__length_of(summary) > 60)
                    summary = __left_of(summary, 57) + "...";

                std::cout << __pad(row.name, w_name) << "  " << __pad(row.aliases, w_aliases) << "  " << __pad(row.full_name, w_full) << "  " << __pad(row.source, w_source) << "  " << summary << "\n";
            }

            std::cout.flush();
            return true;
        }

        // rules: the public rules of the common patterns (modules/compile/common.src): the rules that every language names, and adds alternatives to with
        // `$+name: ... ;`. The comment before each rule says what it is (the node that it makes, when it has a contract).
        bool __do_rules(const lang_request_t & request)
        {
            struct rule_t { std::string name, text; };
            std::vector<rule_t> rules;

            std::string text = april_to_utf8(compile::get_common_analyze_pattern()), comment;
            std::string::size_type position = 0;

            while (position < text.size())
            {
                std::string::size_type end = text.find('\n', position);
                if (end == std::string::npos)
                    end = text.size();

                std::string line = text.substr(position, end - position);
                position = end + 1;

                if (!line.empty() && line[0] == '[')
                {
                    // a mark [complete: ...]: it belongs to the rule that follows, the comment above stays
                }
                else if (!line.empty() && line[0] == '#')
                {
                    if (line.size() > 2)
                        comment += (comment.empty()? "" : " ") + line.substr(2);
                }
                else if (line.size() > 1 && line[0] == '$' && line[1] != ':' && line[1] != '+')
                {
                    std::string::size_type colon = line.find(':');
                    if (colon != std::string::npos)
                        rules.push_back({ line.substr(1, colon - 1), comment });

                    comment.clear();
                }
                else
                {
                    comment.clear();
                }
            }

            if (request.format == "json")
            {
                std::cout << "[";
                for (size_t k = 0; k < rules.size(); k++)
                    std::cout << (k == 0? "\n" : ",\n") << "  {\"name\": " << __json(rules[k].name) << ", \"description\": " << __json(rules[k].text) << "}";

                std::cout << (rules.empty()? "]" : "\n]") << std::endl;
                return true;
            }

            std::cout << "The public rules (modules/compile/common.src). A language names them as $name, and adds its alternatives with $+name: ... ;\n"
                         "The rules that a language has of its own begin with its prefix (lq_, rec_, c_ ...) and are private to it.\n\n";

            for (const rule_t & rule : rules)
                std::cout << "$" << rule.name << "\n    " << rule.text << "\n";

            std::cout.flush();
            return true;
        }

        // check: the documents that each language declares can be read, are not empty and have a summary. A document that cannot be read is an error (the
        // command fails); a language without document, or a document without a summary, is a warning.
        bool __do_check(const std::vector<lang_entry_t> & languages, const lang_request_t & request, const lang_document_reader_t & reader)
        {
            struct problem_t { bool error; std::string text; };
            struct result_t { std::string name, cultures; std::vector<problem_t> problems; };

            std::vector<result_t> results;
            size_t errors = 0, warnings = 0;

            for (const lang_entry_t & language : languages)
            {
                result_t result;
                result.name = __display_name(language);

                auto entries = april_doc_entries(language.doc);
                std::vector<std::string> cultures;
                std::set<std::string> seen;

                if (entries.empty())
                    result.problems.push_back({ false, "declares no document" });

                for (size_t k = 0; k < entries.size(); k++)
                {
                    const std::string & culture = entries[k].first;
                    const std::string & resource = entries[k].second;
                    std::string label = "the document '" + resource + "' (" + (culture.empty()? std::string("no language") : culture) + ")";

                    cultures.push_back(culture.empty()? std::string("-") : culture);

                    if (!seen.insert(culture).second)
                        result.problems.push_back({ true, label + ": the language is declared twice" });

                    std::string text, error;
                    if (!reader(language.host_index, (int)k, resource, text, error))
                    {
                        result.problems.push_back({ true, label + " cannot be read" + (error.empty()? std::string() : ": " + error) });
                        continue;
                    }

                    if (__trim(text).empty())
                        result.problems.push_back({ true, label + " is empty" });
                    else if (april_doc_summary(text).empty())
                        result.problems.push_back({ false, label + " has no summary (a first paragraph after the title)" });
                }

                // The short line of `list`: info { summary "..."; }. Without it the list cuts the first paragraph of the document.
                if (__info_value(language, "summary").empty())
                    result.problems.push_back({ false, "has no summary for the list (info { summary \"...\"; }: a short line)" });
                else if (__length_of(__info_value(language, "summary")) > 60)
                    result.problems.push_back({ false, "its summary is longer than 60 characters: the list cuts it" });

                result.cultures = __join(cultures, ", ");

                for (const problem_t & problem : result.problems)
                    (problem.error? errors : warnings)++;

                results.push_back(result);
            }

            if (request.format == "json")
            {
                std::cout << "{\"languages\": [";
                for (size_t k = 0; k < results.size(); k++)
                {
                    std::cout << (k == 0? "\n" : ",\n") << "  {\"name\": " << __json(results[k].name) << ", \"documents\": " << __json(results[k].cultures) << ", \"problems\": [";

                    for (size_t j = 0; j < results[k].problems.size(); j++)
                    {
                        std::cout << (j == 0? "" : ", ") << "{\"level\": " << __json(results[k].problems[j].error? "error" : "warning")
                                  << ", \"message\": " << __json(results[k].problems[j].text) << "}";
                    }

                    std::cout << "]}";
                }

                std::cout << "\n], \"errors\": " << errors << ", \"warnings\": " << warnings << "}" << std::endl;
            }
            else
            {
                size_t width = 4;
                for (const result_t & result : results)
                    width = std::max(width, __length_of(result.name));

                for (const result_t & result : results)
                {
                    bool has_error = false;
                    for (const problem_t & problem : result.problems)
                        has_error = has_error || problem.error;

                    std::cout << __pad(result.name, width) << "  " << (has_error? "ERROR  " : (result.problems.empty()? "ok     " : "warning")) << "  "
                              << (result.cultures.empty()? std::string("-") : result.cultures) << "\n";

                    for (const problem_t & problem : result.problems)
                        std::cout << "    " << (problem.error? "error: " : "warning: ") << problem.text << "\n";
                }

                std::cout << results.size() << " languages, " << errors << " errors, " << warnings << " warnings" << std::endl;
            }

            if (errors > 0)
            {
                std::cout.flush();
                __error("the check found " + std::to_string(errors) + " errors");
                return false;
            }

            return true;
        }

        bool __do_info(const lang_entry_t & language, const lang_request_t & request)
        {
            auto items = __info_items(language.info);
            auto entries = april_doc_entries(language.doc);

            if (request.format == "json")
            {
                std::cout << "{\"name\": " << __json(language.name) << ", \"aliases\": " << __json_array(language.aliases) << ", \"class\": " << __json(language.class_name)
                          << ", \"source\": " << __json(language.source) << ", \"info\": {";

                for (size_t k = 0; k < items.size(); k++)
                    std::cout << (k == 0? "" : ", ") << __json(items[k].first) << ": " << __json(items[k].second);

                std::vector<std::string> cultures;
                for (auto & entry : entries)
                    cultures.push_back(entry.first);

                std::cout << "}, \"documents\": " << __json_array(cultures) << "}" << std::endl;
                return true;
            }

            auto line = [](const std::string & label, const std::string & value) {
                std::cout << "  " << __pad(label + ":", 14) << value << "\n";
            };

            std::cout << __display_name(language) << "\n";
            line("full name", language.class_name);

            if (!language.aliases.empty())
                line("aliases", __join(language.aliases, ", "));

            line("source", language.source);

            // The known keys first, in their order; then the others.
            static const char * known[] = { "author", "copyright", "url", "version", "summary", "description", "usage" };
            std::vector<bool> shown(items.size(), false);

            for (const char * key : known)
            {
                for (size_t k = 0; k < items.size(); k++)
                {
                    if (items[k].first == key)
                    {
                        line(items[k].first, items[k].second);
                        shown[k] = true;
                    }
                }
            }

            for (size_t k = 0; k < items.size(); k++)
            {
                if (!shown[k])
                    line(items[k].first, items[k].second);
            }

            if (!entries.empty())
            {
                std::vector<std::string> cultures;
                for (auto & entry : entries)
                    cultures.push_back(entry.first.empty()? std::string("-") : entry.first);

                line("documents", __join(cultures, ", ") + "   (april lang document " + __display_name(language) + ")");
            }

            std::cout.flush();
            return true;
        }

        // document --html, --open, --output: the text as a web page. It goes to the standard output (--html alone), or to a file: the one of --output, else one in the temporary
        // directory (april-doc) that the next page of the same document replaces. --open shows the file in the default browser (APRIL_NO_OPEN: the file is only written).
        bool __show_page(const lang_entry_t & language, const __document_t & document, const lang_request_t & request, const std::string & text)
        {
            std::string page = april_markdown_to_html(text, document.culture);

            if (request.output.empty() && !request.open)
            {
                std::cout << page;
                std::cout.flush();
                return true;
            }

            std::filesystem::path target;

            if (!request.output.empty())
            {
                target = std::filesystem::path(request.output);
            }
            else
            {
                std::string name = __display_name(language) + "." + (document.culture.empty()? std::string("doc") : document.culture);
                if (!request.section.empty())
                    name += "." + request.section;

                for (char & c : name)
                {
                    if (!std::isalnum((unsigned char)c) && c != '.' && c != '-')
                        c = '_';
                }

                std::error_code ec;
                std::filesystem::path directory = std::filesystem::temp_directory_path(ec) / "april-doc";
                std::filesystem::create_directories(directory, ec);
                target = directory / (name + ".html");
            }

            {
                std::error_code ec;
                if (target.has_parent_path())
                    std::filesystem::create_directories(target.parent_path(), ec);

                std::ofstream out(target, std::ios::binary);
                if (!out)
                {
                    __error("cannot write the file '" + target.string() + "'");
                    return false;
                }

                out << page;
            }

            if (!request.open)
                return true;

            std::error_code ec;
            std::filesystem::path full = std::filesystem::absolute(target, ec);
            std::cerr << "note: the page is " << full.string() << std::endl;

            const char * no_open = std::getenv("APRIL_NO_OPEN");
            if (no_open != nullptr && no_open[0] != '\0')
                return true;

            if (!os::open_with_default_app(full))
                std::cerr << "note: the default browser cannot be opened; open the file" << std::endl;

            return true;
        }

        bool __do_document(const lang_entry_t & language, const lang_request_t & request, const lang_document_reader_t & reader)
        {
            std::vector<std::string> wanted;
            if (!request.culture.empty())
                wanted.push_back(__culture_of(request.culture));
            else
                wanted = __system_cultures();

            __document_t document;
            std::string error;
            if (!__read_document(language, wanted, reader, document, error))
            {
                __error(error);
                return false;
            }

            if (!request.culture.empty() && !document.exact)
                std::cerr << "note: no document in '" << request.culture << "' (it has: " << __join(document.available, ", ") << "), the document '"
                          << (document.culture.empty()? std::string("-") : document.culture) << "' is shown" << std::endl;

            std::vector<std::string> lines = __lines_of(document.text);
            std::vector<__heading_t> headings = __headings_of(lines);

            if (request.list)
            {
                if (request.format == "json")
                {
                    std::cout << "{\"language\": " << __json(__display_name(language)) << ", \"culture\": " << __json(document.culture) << ", \"documents\": "
                              << __json_array(document.available) << ", \"sections\": [";

                    for (size_t k = 0; k < headings.size(); k++)
                        std::cout << (k == 0? "" : ", ") << "{\"id\": " << __json(headings[k].id) << ", \"title\": " << __json(headings[k].title)
                                  << ", \"level\": " << headings[k].level << "}";

                    std::cout << "]}" << std::endl;
                    return true;
                }

                std::cout << "documents: " << __join(document.available, ", ") << "   (shown: " << (document.culture.empty()? std::string("-") : document.culture) << ")\n";
                std::cout << "sections:\n";

                for (const __heading_t & heading : headings)
                    std::cout << "  " << std::string((size_t)(heading.level - 1) * 2, ' ') << __pad(heading.id.empty()? std::string("-") : heading.id, 14) << heading.title << "\n";

                std::cout.flush();
                return true;
            }

            size_t from = 0, to = lines.size();

            if (!request.section.empty())
            {
                const __heading_t * found = nullptr;
                std::string wanted_section = __lower(request.section);

                for (const __heading_t & heading : headings)
                {
                    if (!heading.id.empty() && __lower(heading.id) == wanted_section)
                    {
                        found = &heading;
                        break;
                    }
                }

                // Else the title: the same, or the start of it.
                for (int pass = 0; found == nullptr && pass < 2; pass++)
                {
                    for (const __heading_t & heading : headings)
                    {
                        std::string title = __lower(heading.title);
                        if (pass == 0? title == wanted_section : __starts_with(title, wanted_section.c_str()))
                        {
                            found = &heading;
                            break;
                        }
                    }
                }

                if (found == nullptr)
                {
                    std::string ids;
                    for (const __heading_t & heading : headings)
                    {
                        if (!heading.id.empty())
                            ids += (ids.empty()? "" : ", ") + heading.id;
                    }

                    __error("the document has no section '" + request.section + "'" + (ids.empty()? std::string() : "; the sections: " + ids));
                    return false;
                }

                from = found->line;
                to = found->end;
            }

            // A page keeps the ids of the headings: they are its anchors.
            if (request.html || request.open || !request.output.empty())
                return __show_page(language, document, request, __show_lines(lines, from, to, true));

            std::string text = __show_lines(lines, from, to);

            if (request.format == "json")
            {
                std::cout << "{\"language\": " << __json(__display_name(language)) << ", \"culture\": " << __json(document.culture) << ", \"resource\": "
                          << __json(document.resource) << ", \"text\": " << __json(text) << "}" << std::endl;
            }
            else
            {
                std::cout << text;
            }

            std::cout.flush();
            return true;
        }

    }   // namespace

    ////////// ////////// ////////// ////////// //////////
    // The parts that are open.

    std::vector<std::pair<std::string, std::string>> april_doc_entries(const std::string & doc)
    {
        std::vector<std::pair<std::string, std::string>> entries;
        size_t start = 0;

        while (start <= doc.size())
        {
            size_t end = doc.find(';', start);
            if (end >= __none)
                end = doc.size();

            std::string item = __trim(doc.substr(start, end - start));
            if (!item.empty())
            {
                size_t eq = item.find('=');
                if (eq >= __none)
                    entries.push_back({ std::string(), item });
                else
                    entries.push_back({ __culture_of(item.substr(0, eq)), __trim(item.substr(eq + 1)) });
            }

            start = end + 1;
        }

        return entries;
    }

    int april_doc_choose(const std::vector<std::pair<std::string, std::string>> & entries, const std::vector<std::string> & wanted, bool & exact)
    {
        exact = false;
        if (entries.empty())
            return -1;

        for (const std::string & wish : wanted)
        {
            std::string language = wish.substr(0, wish.find('-'));

            // The same; the language of a culture (zh-cn: zh); a culture of the language (zh: zh-cn).
            for (int rank = 0; rank < 3; rank++)
            {
                for (size_t k = 0; k < entries.size(); k++)
                {
                    const std::string & culture = entries[k].first;
                    if (culture.empty())
                        continue;

                    bool match = rank == 0? culture == wish
                               : rank == 1? culture == language && wish != language
                               : wish.find('-') >= __none && __starts_with(culture, (wish + "-").c_str());

                    if (match)
                    {
                        exact = true;
                        return (int)k;
                    }
                }
            }
        }

        // The document that has no language, else English, else the first.
        for (size_t k = 0; k < entries.size(); k++)
        {
            if (entries[k].first.empty())
                return (int)k;
        }

        for (size_t k = 0; k < entries.size(); k++)
        {
            if (entries[k].first == "en")
                return (int)k;
        }

        return 0;
    }

    std::string april_doc_summary(const std::string & text)
    {
        std::string summary;
        bool comment = false, fenced = false;

        for (const std::string & raw : __lines_of(text))
        {
            std::string line = __trim(raw);

            if (comment)
            {
                comment = line.find("-->") >= __none;
                continue;
            }

            if (__starts_with(line, "<!--"))
            {
                comment = line.find("-->") >= __none;
                continue;
            }

            if (__is_fence(line))
            {
                fenced = !fenced;
                if (!summary.empty())
                    break;

                continue;
            }

            if (fenced)
                continue;

            if (line.empty() || line[0] == '#' || __starts_with(line, "---") || __starts_with(line, "===") || line[0] == '|' || line[0] == '>')
            {
                if (!summary.empty())
                    break;

                continue;
            }

            summary += (summary.empty()? "" : " ") + line;
        }

        return summary;
    }

    const lang_entry_t * april_lang_find(const std::vector<lang_entry_t> & languages, const std::string & name)
    {
        return __find(languages, name);
    }

    const lang_entry_t * april_lang_pick(const std::vector<lang_entry_t> & languages, const std::string & name)
    {
        __prepare_output();

        const lang_entry_t * language = __find(languages, name);
        if (language == nullptr)
        {
            std::string names;
            for (const lang_entry_t & entry : languages)
                names += (names.empty()? "" : ", ") + __display_name(entry);

            __error("there is no language '" + name + "'; the languages: " + names);
        }

        return language;
    }

    std::string april_lang_word(const lang_entry_t & language)
    {
        if (!language.name.empty())
            return language.name;

        return language.aliases.empty()? language.class_name : language.aliases[0];
    }

    std::vector<lang_entry_t> april_builtin_languages()
    {
        // The name, the alias that is its short form (and the extension of its files, as the name is too), and the documents: resources of System.apl.
        auto make = [](const char * name, std::vector<std::string> aliases, const char * class_name, const char * summary, const char * description) {
            lang_entry_t language;
            language.name = name;
            language.aliases = aliases;
            language.class_name = class_name;
            language.source = "built-in";
            language.doc = std::string("en=") + class_name + ".en.md;zh=" + class_name + ".zh.md";
            language.info = std::string("<info><summary>") + summary + "</summary><description>" + description + "</description></info>";
            return language;
        };

        std::vector<lang_entry_t> languages;
        languages.push_back(make("dialect", { "dl" },"System.Compiler.Languages.Dialect", "The language that makes languages (.dialect)", "The text of a language that is written in a few lines (a .dialect file)."));
        languages.push_back(make("linq", { "lq" }, "System.Compiler.Languages.Linq", "Queries over collections", "Queries over collections (from ... where ... select ...)."));
        languages.push_back(make("loom", { "lm" }, "System.Compiler.Languages.Loom", "Parallel pipelines, groups and reductions", "Parallel computing: pipelines, groups and reductions over collections."));
        languages.push_back(make("c", { }, "System.Compiler.Languages.C", "C code in a block of C#", "C code in a block of C#."));
        languages.push_back(make("csharp", { "cs" }, "System.Compiler.Languages.CSharp", "The main language: C# with the words of april", "The main language: C# with the types and the words of april."));
        languages.push_back(make("visualbasic", { "vb" }, "System.Compiler.Languages.VisualBasic", "Visual Basic as a main language (.vb files)", "A main language: Visual Basic, with the types and the words of april."));
        languages.push_back(make("async", { "asy" }, "System.Compiler.Languages.Async", "await expressions and async lambdas", "await expressions, await foreach, await using and async lambdas."));
        languages.push_back(make("collections", { "col" }, "System.Compiler.Languages.Collections", "Collection literals and expressions", "Collection literals and expressions."));
        languages.push_back(make("dynamic", { "dyn" }, "System.Compiler.Languages.Dynamic", "The type dynamic and late-bound operations", "The type dynamic and the late-bound operations on it."));
        languages.push_back(make("extensions", { "ext" }, "System.Compiler.Languages.Extensions", "Extension methods and extension blocks", "Extension methods: this parameters and their calls."));
        languages.push_back(make("layout", { "lay" }, "System.Compiler.Languages.Layout", "Structs, unions and bit fields of C", "Structs and unions of C with bit fields: layout of memory."));
        languages.push_back(make("literals", { "lit" }, "System.Compiler.Languages.Literals", "Tagged raw strings: json and xml with holes", "Tagged raw strings: json and xml with holes."));
        languages.push_back(make("patterns", { "pat" }, "System.Compiler.Languages.Patterns", "is, switch, positional, list and property patterns", "Patterns: is, switch, positional, list and property patterns."));
        languages.push_back(make("ranges", { "rng" }, "System.Compiler.Languages.Ranges", "Index from the end (^1) and ranges (1..3)", "Index from the end (^1) and ranges (1..3)."));
        languages.push_back(make("records", { "rec" }, "System.Compiler.Languages.Records", "Records: value equality, with, deconstruction", "Records: types with value equality, with and deconstruction."));
        return languages;
    }

    bool april_lang_run(const lang_request_t & request, const std::vector<lang_entry_t> & languages, const lang_document_reader_t & reader)
    {
        __prepare_output();

        if (request.format != "md" && request.format != "json")
        {
            __error("--format is md or json");
            return false;
        }

        if (request.action == "list")
            return __do_list(languages, request, reader);

        if (request.action == "check")
            return __do_check(languages, request, reader);

        if (request.action == "rules")
            return __do_rules(request);

        const lang_entry_t * language = __find(languages, request.name);
        if (language == nullptr)
        {
            std::string names;
            for (const lang_entry_t & entry : languages)
                names += (names.empty()? "" : ", ") + __display_name(entry);

            __error("there is no language '" + request.name + "'; the languages: " + names);
            return false;
        }

        if (request.action == "info")
            return __do_info(*language, request);

        return __do_document(*language, request, reader);
    }

}   // namespace X_ROOT_NS::modules::april
