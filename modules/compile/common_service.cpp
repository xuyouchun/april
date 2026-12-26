#include <modules/common_service.h>

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    ////////// ////////// ////////// ////////// //////////

    // The token of the common vocabulary that a value is, whatever the language that reads it is (a language reads the tokens of the vocabulary in its own
    // range: see lang_token_range_t); the other values are the ones of the languages.
    static token_value_t __vocabulary(token_value_t value)
    {
        int kind = lang_token_range_t::kind_of(value);
        return kind >= 0? (token_value_t)kind : value;
    }

    // Returns token reader.
    token_reader_t * common_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        return context.new_obj<common_token_reader_t>(context, __lang);
    }

    // Returns token property.
    const token_property_t * common_lang_service_t::get_token_property(token_value_t value)
    {
        return get_common_token_property((common_token_value_t)__vocabulary(value));
    }

    // Returns string description of a token.
    const string_t common_lang_service_t::get_token_string(token_value_t value)
    {
        // (The value of another language that is asked here, a token that the language of the code does not know, has no name: it is written by its number.)
        token_value_t kind = __vocabulary(value);
        if (kind < 0 || kind >= (token_value_t)common_token_value_t::__end__)
            return _T("token#") + string_t(std::to_wstring((int)value).c_str());

        return get_common_token_string((common_token_value_t)kind);
    }

    // Whether the token is a kind of words: a name, a constant, a comment.
    bool common_lang_service_t::is_token_kind(token_value_t value)
    {
        switch ((common_token_value_t)__vocabulary(value))
        {
            case common_token_value_t::name:
            case common_token_value_t::cvalue:
            case common_token_value_t::comment:
            case common_token_value_t::line_end:
                return true;

            default:
                return false;
        }
    }

    // Returns string description of branch.
    const string_t common_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        if (value >= (analyze_node_value_t)xbranch_value_t::__user_defined__)
            return _T("?");

        return _title((xbranch_value_t)value);
    }

    // Returns operator property.
    const operator_property_t * common_lang_service_t::get_operator_property(token_value_t value)
    {
        return get_common_token_property((common_token_value_t)__vocabulary(value));
    }

    // Returns expression box property.
    const expression_box_property_t * common_lang_service_t::get_expression_box_property(token_value_t value)
    {
        return get_common_token_property((common_token_value_t)__vocabulary(value));
    }

    // Builds expression: the default one.
    expression_t * common_lang_service_t::build_expression(lang_expression_build_context_t & ctx,
                                                   const lang_expression_build_args_t & args)
    {
        return ctx.create_default_expression(args);
    }

    // Returns analyze pattern: the public rules and the root of a file.
    const string_t common_lang_service_t::get_analyze_pattern(global_context_t & context)
    {
        return string_t(get_common_analyze_pattern()) + _T("\n") + get_file_root_pattern() + _T("\n");
    }

    // Gets node value.
    analyze_node_value_t common_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        switch (node_type)
        {
            case analyze_node_type_t::token:
                return (analyze_node_value_t)(common_token_value_t)X_ET(common_token_value_t, name);

            case analyze_node_type_t::branch:
            case analyze_node_type_t::branch_ref:
                return (analyze_node_value_t)(xbranch_value_t)X_ET(xbranch_value_t, name);

            default:
                return -1;
        }
    }

    // Builds ast: the service has no rules of its own.
    ast_node_t * common_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile
