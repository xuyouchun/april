
#include <modules/lang_cs/ast.h>

namespace X_ROOT_NS::modules::lang_cs {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////
    // _attribute_group_assign

    // Sets name.
    void _attribute_group_assign_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__assign_name(__argument.name, name, el, _T("attribute param"));
    }

    // Commits this node.
    void _attribute_group_assign_ast_node_t::on_commit()
    {
        __argument.expression = __to_eobject<expression_t *>(__expression__);
        __argument.name_type  = argument_name_type_t::field;

        this->__check_name_empty(__argument.name, _T("attribute param"));
    }

    // Returns this eobject.
    argument_t * _attribute_group_assign_ast_node_t::to_eobject()
    {
        return &__argument;
    }

    // Walks this node.
    bool _attribute_group_assign_ast_node_t::on_walk(ast_walk_context_t & context,
                                                            int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // new_assign

    // Sets name.
    void new_assign_ast_node_t::set_name(name_t name, __el_t * el)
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
    // _attribute_group

    // Commits this node.
    void _attribute_group_ast_node_t::on_commit()
    {
        // Empty.
    }

    // Returns eobject count.
    size_t _attribute_group_ast_node_t::eobject_count() const
    {
        return this->child_count(__items__);
    }

    // Returns eobject at specified index.
    attribute_t * _attribute_group_ast_node_t::eobject_at(size_t index) const
    {
        return ((_attribute_group_item_ast_node_t *)this->child_at(__items__, index))
                                                        ->to_eobject();
    }

    // Walks this node.
    bool _attribute_group_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // _attribute_group_item

    // Attribute group item ast node.
    bool _attribute_group_item_ast_node_t::on_walk(ast_walk_context_t & context, int step,
                                                                                 void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // _assembly_group_assign

    // Sets name.
    void _assembly_group_assign_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__assign_name(__argument.name, name, el, _T("attribute param"));
    }

    // Commits this node.
    void _assembly_group_assign_ast_node_t::on_commit()
    {
        __argument.expression = __to_eobject<expression_t *>(__expression__);
        __argument.name_type  = argument_name_type_t::field;

        this->__check_name_empty(__argument.name, _T("attribute param"));
    }

    // Returns this eobject.
    argument_t * _assembly_group_assign_ast_node_t::to_eobject()
    {
        return &__argument;
    }

    // Walks this node.
    bool _assembly_group_assign_ast_node_t::on_walk(ast_walk_context_t & context,
                                                            int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // _assembly_group

    // Commits this node.
    void _assembly_group_ast_node_t::on_commit()
    {
        // Empty.
    }

    // Walks this node.
    bool _assembly_group_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        // The attributes are those of the assembly.
        if ((walk_step_t)step == walk_step_t::default_)
        {
            for (size_t k = 0, count = this->child_count(__items__); k < count; k++)
            {
                attribute_t * attribute = ((_assembly_group_item_ast_node_t *)this->child_at(
                                                            __items__, k))->to_eobject();

                if (context.assembly.attributes == nullptr)
                    context.assembly.attributes = __new_obj<attributes_t>();

                context.assembly.attributes->push_back(attribute);
            }
        }

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // _assembly_group_item

    // Attribute group item ast node.
    bool _assembly_group_item_ast_node_t::on_walk(ast_walk_context_t & context, int step,
                                                                                 void * tag)
    {
        this->assembly_target = true;
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////

    // Walks this node.
    bool _attribute_type_name_ast_node_t::on_walk(ast_walk_context_t & context, int step,
                                                                                void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                this->__delay(context, walk_step_t::confirm);
                return __super_t::on_walk(context, step, tag);

            case walk_step_t::confirm:
                return __walk_confirm(context);

            default: return true;
        }
    }

    // Walks confirm step.
    bool _attribute_type_name_ast_node_t::__walk_confirm(ast_walk_context_t & context)
    {
        typedef ascertain_type_error_t e_t;

        general_type_name_t * type_name = as<general_type_name_t *>(to_eobject());
        if (type_name != nullptr)
        {
            e_t e;

            // The arguments of a generic attribute ([Range<Int32>(1, 5)]) are known first: this node is confirmed before them.
            for (name_unit_t * unit : type_name->units)
            {
                if (unit == nullptr || unit->args == nullptr)
                    continue;

                for (generic_arg_t * arg : *unit->args)
                {
                    if (arg != nullptr && arg->type_name != nullptr)
                        arg->type_name->resolve(context);
                }
            }

            if (!__try_resolve_with_postfix(context, type_name) &&
                (e = __ascertain_type(context, type_name)) != e_t::__default__)
            {
                this->__log(e, type_name);
            }
        }

        return true;
    }

    // Ascertains type.
    ascertain_type_error_t _attribute_type_name_ast_node_t::__ascertain_type(
                    ast_walk_context_t & context, general_type_name_t * type_name)
    {
        try
        {
            type_t * type = ascertain_type(this->__context, context, type_name);
            type_name->type = type;

            return ascertain_type_error_t::__default__;
        }
        catch (const logic_error_t<ascertain_type_error_t> & e)
        {
            type_name->type = unknown_type_t::instance();
            return e.code;
        }
    }

    // Try resolve type with postfix 'Attribute'.
    bool _attribute_type_name_ast_node_t::__try_resolve_with_postfix(
            ast_walk_context_t & context, general_type_name_t * type_name)
    {
        name_unit_t * unit;
        if (type_name->units.size() > 0 && 
            (unit = type_name->units[type_name->units.size() - 1]) != nullptr)
        {
            name_t old_name = unit->name;
            unit->name = __to_name(_F(_T("%s%s"), _str(old_name), _T("Attribute")));

            if (__ascertain_type(context, type_name) == ascertain_type_error_t::unknown_type)
            {
                unit->name = old_name;
                return false;
            }

            return true;
        }

        return false;
    }

    ////////// ////////// ////////// ////////// //////////
    // _defination_st_item

    // Sets name.
    void _defination_st_item_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__assign_name(__item.name, name, el, _T("variable"));
    }

    // Commits this node.
    void _defination_st_item_ast_node_t::on_commit()
    {
        __item.expression = __to_eobject<expression_t *>(__expression__);
        this->transform_child_to(__length__, __item.length_exps);
        __item.type_name  = __to_eobject<type_name_t *>(__type_name__);

        // (__el_t *)this of this class is not the element: the node is.
        if (__item.name == name_t::null)
            this->__log((ast_node_t *)this, __c_t::name_empty, _T("variable"));
    }

    // Returns this eobject.
    defination_statement_item_t * _defination_st_item_ast_node_t::to_eobject()
    {
        return &__item;
    }

    // Walks this node.
    bool _defination_st_item_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////

    // Commits this node.
    void _fields_ast_node_t::on_commit()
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

    // Commits this node: the fields are the items of an enum.
    void _enum_fields_ast_node_t::on_commit()
    {
        __super_t::on_commit();

        this->each_child<field_t *>(__items__, [](field_t * field) {
            field->is_enum_item = true;
        });
    }

    // Returns eobject count.
    size_t _fields_ast_node_t::eobject_count() const
    {
        return this->child_count(__items__);
    }

    // Returns eobject at specified index.
    field_t * _fields_ast_node_t::eobject_at(size_t index) const
    {
        return ((_fields_item_ast_node_t *)this->child_at(__items__, index))->to_eobject();
    }

    // Walks this node.
    bool _fields_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_cs

