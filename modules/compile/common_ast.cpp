#include <modules/common_ast.h>

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    ////////// ////////// ////////// ////////// //////////
    // new_assign

    // Sets name.
    void new_assign_ast_node_t::set_name(name_t name, code_element_t * el)
    {
        this->__assign_name(__argument.name, name, el, _T("member of an object initializer"));
    }

    // Appends the value of an element.
    void new_assign_ast_node_t::append_value(ast_node_t * node)
    {
        if (this->child_at(__expression__) == nullptr)
            this->set_child(__expression__, node);
        else
            this->append_child(__more__, node);
    }

    // Commits this node.
    void new_assign_ast_node_t::on_commit()
    {
        __argument.expression = __to_eobject<expression_t *>(__expression__);

        // Name = value sets a member, a value is an item of a collection: Add(value), Add(a, b) of { a, b }.
        if (__argument.name == name_t::null)
        {
            __argument.name_type = argument_name_type_t::item;

            // [key] = value, when the language of the collections is before cs, is read as the assignment of a value to a collection expression ([key]):
            // it is the item that sets the indexer, the items of the collection expression are the keys.
            if (__argument.expression != nullptr && __argument.expression->this_family() == expression_family_t::binary)
            {
                auto * assign = (binary_expression_t *)__argument.expression;
                if (assign->op() == operator_t::assign && assign->exp1() != nullptr
                        && assign->exp1()->this_family() == expression_family_t::tuple
                        && ((tuple_expression_t *)assign->exp1())->is_collection)
                {
                    auto * keys = (tuple_expression_t *)assign->exp1();
                    bool plain = true;
                    for (auto kind : keys->item_kinds)
                        plain = plain && kind == tuple_expression_t::item_kind_t::value;

                    if (plain)
                    {
                        __argument.name_type = argument_name_type_t::index;
                        __argument.keys.clear();
                        for (expression_t * key : *keys)
                            __argument.keys.push_back(key);

                        __argument.expression = assign->exp2();

                        // The node of the expression walks the value: the keys are walked with the indexer.
                        if (expression_ast_node_t * node = dynamic_cast<expression_ast_node_t *>(this->child_at(__expression__)))
                            node->set_expression(__argument.expression);

                        return;
                    }
                }
            }

            if (this->braced && this->child_count(__more__) > 0)
            {
                auto * values = __new_obj<system_expression_t<tuple_expression_t>>();
                values->append(__argument.expression);

                this->each_child_node<expression_ast_t>(__more__, [&](expression_ast_t * more) {
                    values->append(more->to_eobject());
                });

                __argument.expression = values;
            }

            return;
        }

        __argument.name_type = argument_name_type_t::field;
    }

    // Returns this eobject.
    argument_t * new_assign_ast_node_t::to_eobject()
    {
        return &__argument;
    }

    // Walks this node.
    bool new_assign_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // impl_fields

    // Commits this node.
    void impl_fields_ast_node_t::on_commit()
    {
        this->each_child<field_t *>(__items__, [this](field_t * field) {
            field->type_name = __to_eobject<type_name_t *>(__type_name__);
            field->decorate  = __to_eobject<decorate_t *>(__decorate__);

            // The attributes of the declaration are those of its fields ([Author] Int32 a, b;).
            if (field->attributes == nullptr)
            {
                field->attributes = __to_eobject_with_owner<attributes_t *>(
                    __attributes__, field
                );
            }
        });
    }

    // Returns eobject count.
    size_t impl_fields_ast_node_t::eobject_count() const
    {
        return this->child_count(__items__);
    }

    // Returns eobject at specified index.
    field_t * impl_fields_ast_node_t::eobject_at(size_t index) const
    {
        return ((impl_fields_item_ast_node_t *)this->child_at(__items__, index))->to_eobject();
    }

    // Walks this node.
    bool impl_fields_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile
