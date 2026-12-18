#ifndef __APRIL_MD_HTML_H__
#define __APRIL_MD_HTML_H__

#include <string>

// Markdown as a web page: the subset that the documents of april use (docs/lang-command.md): headings (with an id, `## Syntax {#syntax}`), paragraphs, lists (nested), tables,
// block quotes, rules, fenced blocks of code, and in the text `code`, **strong**, *emphasis*, [links](url). The page has its style inside it (no script, no file, nothing
// from the net) and a list of the headings. The text is UTF-8.

namespace X_ROOT_NS::modules::april {

    // The HTML of a page that shows the Markdown `markdown`. `culture` is the language of the text (en, zh: the attribute lang of the page, empty: none).
    std::string april_markdown_to_html(const std::string & markdown, const std::string & culture);

}   // namespace X_ROOT_NS::modules::april

#endif  // __APRIL_MD_HTML_H__
