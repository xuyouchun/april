#ifndef __LITERAL_CHECK_H__
#define __LITERAL_CHECK_H__

#include <lang_literals.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::lang_literals {

    ////////// ////////// ////////// ////////// //////////

    // The texts of the tagged literals json"""...""" and xml"""...""" are checked when the code is compiled (docs/literals.md). `text` is the text of the string,
    // with the character U+E000 for each hole. When it is right the result is true and `checked` is the template that the program gets (see
    // core_lib JsonLiteral.cs and XmlLiteral.cs): U+E000 where a hole is a value (or a content), U+E001 where a hole is in a string (or in the value of an
    // attribute). Else it is false and `error` tells what is wrong and where (line and column of the text of the string).
    bool check_json(const string_t & text, string_t & checked, string_t & error);
    bool check_xml(const string_t & text, string_t & checked, string_t & error);

    // The tags of the literals: the reader of the forms gives them to the reader of the family.
    const common_tags_t & literal_tags();

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_literals

#endif  // __LITERAL_CHECK_H__
