#include <modules/lang_april.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>
#include <algorithm.h>

// The builders of the nodes of the rules of april: the names (mname), the imports and the usings. They are the common branches of the compiler (import,
// using_, mname): the nodes are the same ones that the other languages make, the rules are here.

namespace X_ROOT_NS::modules::lang_april {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t     __t;
    typedef common_log_code_t                       __cc_t;

    // The values of the branches of april (they are common values of the compiler).
    static const analyze_node_value_t __mname  = (analyze_node_value_t)xbranch_value_t::mname;
    static const analyze_node_value_t __import = (analyze_node_value_t)common_branch_value_t::import;
    static const analyze_node_value_t __using  = (analyze_node_value_t)common_branch_value_t::using_;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // name . name . name
        class __mname_builder_t : public x_ast_builder_base_t<mname_ast_node_t, __mname_builder_t>
        {
            typedef x_ast_builder_base_t<mname_ast_node_t, __mname_builder_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                if ((__t)token->value == __t::name)
                    this->__node->append_part(this->__to_name(token), token);
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override { }
            virtual void on_completed(__completed_args_t & args) override { }
        };

        //-------- ---------- ---------- ---------- ----------

        // import a.b as c; , from a.b import c.d;
        class __import_builder_t : public x_ast_builder_base_t<import_ast_node_t, __import_builder_t>
        {
            typedef x_ast_builder_base_t<import_ast_node_t, __import_builder_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                if ((__t)token->value == __t::name)
                    this->__node->set_alias(this->__to_name(token), token);
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                if (node->value() != (element_value_t)__mname)
                    return;

                if (al::starts_with(args.flag, _T("f")))            // from
                    this->__node->set_child(import_ast_node_t::__package__, node);
                else if (al::starts_with(args.flag, _T("i")))       // import
                    this->__node->set_child(import_ast_node_t::__assembly__, node);
            }

            virtual void on_completed(__completed_args_t & args) override { }
        };

        //-------- ---------- ---------- ---------- ----------

        // using a.b; , using static a.b; , using x = a.b; , using lang x = a.b; , using language a.b;
        class __using_builder_t : public x_ast_builder_base_t<using_ast_node_t, __using_builder_t>
        {
            typedef x_ast_builder_base_t<using_ast_node_t, __using_builder_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                // The parameters of a language, (key: value, ...): the loader read them, the node does not have them.
                if ((__t)token->value == __t::left_bracket)
                    __in_params = true;

                if (__in_params)
                    return;

                switch ((__t)token->value)
                {
                    case __t::name:
                        __names++;
                        if (__names == 1)
                            __first = token;

                        this->__node->set_alias(this->__to_name(token), token);
                        break;

                    case __t::k_static:
                        this->__node->is_static = true;
                        break;

                    case __t::assign:
                    case __t::equal:        // (vb writes = with the value of the comparison)
                        __assigned = true;
                        break;

                    default:
                        break;
                }
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                if (node->value() == (element_value_t)__mname)
                    this->__node->set_child(using_ast_node_t::__ns__, node);
            }

            virtual void on_completed(__completed_args_t & args) override
            {
                // using language xx = a.b; : the name that the file gives to the language (the loader read it).
                if (__names == 2 && __assigned && __first != nullptr)
                {
                    string_t word = _str(__first);
                    for (auto & c : word)
                    {
                        if (c >= _T('A') && c <= _T('Z'))
                            c = (char_t)(c + (_T('a') - _T('A')));
                    }

                    if (word == _T("language"))
                    {
                        this->__node->is_language = true;
                        symbol_query_keyword(&__first->code_unit);
                        return;
                    }
                }

                // using language a.b; : a name and no =. The word `language` is not a keyword: the grammar has taken the form, and it is told here.
                if (__names == 1 && !__assigned)
                {
                    string_t alias = this->__node->alias;
                    for (auto & c : alias)
                    {
                        if (c >= _T('A') && c <= _T('Z'))
                            c = (char_t)(c + (_T('a') - _T('A')));
                    }

                    if (alias != _T("language"))
                    {
                        xlogger_t logger(this->__context.logger);
                        logger.log_errorf(__first, __cc_t::unexpected_using_namespace, string_t(this->__node->alias));
                        return;
                    }

                    // The file chose the languages at its head (the loader read them before the grammar): there is nothing to do with it.
                    this->__node->is_language = true;
                    if (__first != nullptr)
                        symbol_query_keyword(&__first->code_unit);
                }
            }

        private:
            int         __names = 0;
            bool        __in_params = false;
            bool        __assigned = false;
            token_t *   __first = nullptr;
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Whether the branch value is one of the nodes that april builds.
    bool is_april_branch(analyze_node_value_t value)
    {
        return value == __mname || value == __import || value == __using;
    }

    // Builds the node of a branch of april.
    ast_node_t * build_april_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (args.node_value == __mname)
            return __mname_builder_t(context, args).build();

        if (args.node_value == __import)
            return __import_builder_t(context, args).build();

        if (args.node_value == __using)
            return __using_builder_t(context, args).build();

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_april
