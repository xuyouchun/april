#include "col_tree.h"
#include <modules/common_ast_maker.h>

namespace X_ROOT_NS::modules::lang_collections {

    using namespace core;
    using namespace compile;

    typedef compile::compile_error_code_t   __e_t;
    typedef common_token_value_t       __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        //-------- ---------- ---------- ---------- ----------

        // The ast node of an item of the initializer of an object, that has a form that cs has not: it is a node of cs (a new_assign, the one of
        // `A = 1`), whose argument has the keys of the indexer or the items of the member.
        class __init_node_t : public RawAstName(new_assign), public argument_ast_t
        {
            typedef RawAstName(new_assign) __super_t;

        public:
            using __super_t::__super_t;

            argument_t  argument;                   // [keys] = value, or Name = { items }.
            size_t      key_count = 0;              // The keys are the first children of the slot __more__, the items follow.
            bool        is_index = false;

            virtual void on_commit() override
            {
                argument.expression = nullptr;

                if (is_index)
                {
                    argument.name_type = argument_name_type_t::index;

                    if (auto * value = dynamic_cast<expression_ast_t *>(this->child_at(__expression__)))
                        argument.expression = value->to_eobject();
                }
                else
                {
                    argument.name_type = argument_name_type_t::nested;
                }

                argument.keys.clear();
                argument.nested_inits.clear();

                for (size_t index = 0, count = this->child_count(__more__); index < count; index++)
                {
                    ast_node_t * child = this->child_at(__more__, index);

                    if (index < key_count)
                    {
                        if (auto * key = dynamic_cast<expression_ast_t *>(child))
                            argument.keys.push_back(key->to_eobject());
                    }
                    else if (auto * nested = dynamic_cast<argument_ast_t *>(child))
                    {
                        argument.nested_inits.push_back(nested->to_eobject());
                    }
                }
            }

            virtual argument_t * to_eobject() override { return &argument; }

            virtual const string_t to_string() const override { return _T("[collection initializer ast]"); }
        };

        //-------- ---------- ---------- ---------- ----------

        // Builds an item of an initializer:
        //   [a, b] = value             the tokens `[`, the nodes of the keys, `]`, `=`, the node of the value
        //   Name = { item, item }      the token `name`, `=`, `{`, the nodes of the items (they are those of cs, or of a language that adds forms), `}`
        class __init_builder_t : public tast_builder_t<__init_node_t>
        {
            typedef tast_builder_t<__init_node_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                switch ((__cs_token_t)token->value)
                {
                    case __cs_token_t::left_square:
                    case __cs_token_t::left_bracket:
                        __node->is_index = true;
                        break;

                    case __cs_token_t::right_square:
                    case __cs_token_t::right_bracket:
                        __keys_done = true;
                        break;

                    case __cs_token_t::name: {
                        common_node_maker_t maker(__context);
                        __node->argument.name = maker.name_of(token);
                    }   break;

                    default:
                        break;
                }
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                if (__node->is_index)
                {
                    // The nodes before `]` are the keys, the one after it is the value.
                    if (!__keys_done)
                    {
                        __node->append_child(__init_node_t::__more__, node);
                        __node->key_count++;
                    }
                    else
                    {
                        __node->set_child(__init_node_t::__expression__, node);
                    }

                    return;
                }

                __node->append_child(__init_node_t::__more__, node);
            }

            virtual void completed(__completed_args_t & args) override
            {
                __node->on_commit();
            }

        private:
            bool __keys_done = false;
        };


        //-------- ---------- ---------- ---------- ----------

        // The ast node of a collection expression: an expression of cs whose expression is a tuple that is a collection ([1, ..a, k: v]); the nodes of its
        // items are its children (they are walked).
        class __list_node_t : public common_single_node_t
        {
            typedef common_single_node_t __super_t;

        public:
            using __super_t::__super_t;

            tuple_expression_t * tuple = nullptr;

            virtual void on_commit() override { }

            virtual expression_t * to_eobject() override
            {
                if (tuple != nullptr && tuple->code_unit == nullptr)
                    tuple->code_unit = this->code_unit;

                return tuple;
            }

            virtual const string_t to_string() const override { return _T("[collection expression ast]"); }
        };

        //-------- ---------- ---------- ---------- ----------

        // Builds a collection expression: the tokens `[`, `..` before a spread item, `:` between a key and its value, `,`, `]`, and the nodes of the
        // expressions of the items.
        class __list_builder_t : public tast_builder_t<__list_node_t>
        {
            typedef tast_builder_t<__list_node_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                if (__node->tuple == nullptr)
                {
                    __node->tuple = __context.compile_context.new_obj<system_expression_t<tuple_expression_t>>();
                    __node->tuple->is_collection = true;
                    __node->tuple->closed = true;
                }

                switch ((__cs_token_t)token->value)
                {
                    case __cs_token_t::dot_dot:
                        __spread = true;
                        break;

                    case __cs_token_t::base_mark:       // key: value
                        __pair = true;
                        break;

                    default:
                        // The dots of the language (col_dots) are read where the host has no `..` (vb): the text tells.
                        if (token->code_unit.length == 2 && token->code_unit.s[0] == _T('.') && token->code_unit.s[1] == _T('.'))
                            __spread = true;
                        break;
                }
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                typedef tuple_expression_t::item_kind_t __kind_t;

                auto * item = dynamic_cast<expression_ast_t *>(node);
                if (item == nullptr)
                    return;

                // [..a] is a spread of a: the grammar of the language ranges can read the item as the range ..a, that is not what it means here (write
                // [(..a)] for a range as an item).
                if (!__pair)
                {
                    auto * range = dynamic_cast<index_range_ast_node_t *>(item->to_eobject());
                    ast_node_t * end = range == nullptr? nullptr : range->child_at(index_range_ast_node_t::__to__);

                    if (end != nullptr && range->dots && !range->to_hat && range->child_at(index_range_ast_node_t::__from__) == nullptr
                            && dynamic_cast<expression_ast_t *>(end) != nullptr)
                    {
                        node = end;
                        item = dynamic_cast<expression_ast_t *>(end);
                        __spread = true;
                    }
                }

                __node->append_expression(node);

                tuple_expression_t * tuple = __node->tuple;
                tuple->append(item->to_eobject());

                if (__pair)
                {
                    tuple->item_kinds.back() = __kind_t::key;
                    tuple->item_kinds.push_back(__kind_t::pair_value);
                    __pair = false;
                    return;
                }

                // (The key is known when its colon comes: it is a value until then.)
                tuple->item_kinds.push_back(__spread? __kind_t::spread : __kind_t::value);
                __spread = false;
            }

            virtual void completed(__completed_args_t & args) override
            {
                if (__node->tuple == nullptr)
                {
                    __node->tuple = __context.compile_context.new_obj<system_expression_t<tuple_expression_t>>();
                    __node->tuple->is_collection = true;
                    __node->tuple->closed = true;
                }
            }

        private:
            bool __spread = false;
            bool __pair = false;
        };
        //-------- ---------- ---------- ---------- ----------
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_collections_ast(ast_context_t & context, lang_ast_build_args_t & args, collections_branch_t branch)
    {
        if (branch == collections_branch_t::col_list)
            return __list_builder_t(context, args).build();

        return __init_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_collections
