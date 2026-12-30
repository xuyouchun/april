
#include <compile.h>
#include <compile_docs.h>
#include <unordered_set>

namespace X_ROOT_NS::modules::compile {

    typedef common_log_code_t __c_t;
    typedef code_element_t    __el_t;

    using namespace core;

    #define __Log(_code, _args...)                                                      \
        this->__log(this, __c_t::_code, ##_args)

    ////////// ////////// ////////// ////////// //////////

    X_ENUM_INFO(xbranch_value_t)

        // Asts
        X_C(asts,                       _T("asts"))

        // Namespace
        X_C(namespace_,                 _T("namespace"))

        // Multi-name
        X_C(mname,                      _T("mname"))

        // Array type name
        X_C(array_type_name,            _T("array_type_name"))

        // General type name.
        X_C(general_type_name,          _T("general_type_name"))

        // Name unit.
        X_C(name_unit,                  _T("name_unit"))

        // Uncertain type name.
        X_C(uncertain_type_name,        _T("uncertain_type_name"))

        // Typedef.
        X_C(type_def,                   _T("type_def"))

        // Typedef param.
        X_C(type_def_param,             _T("type_def_param"))

        // Typedef params.
        X_C(type_def_params,            _T("type_def_params"))

        // Typeof
        X_C(type_of,                    _T("type_of"))

        // Expressions.
        X_C(expressions,                _T("expressions"))

        // Argument.
        X_C(argument,                   _T("argument"))

        // Arguments.
        X_C(arguments,                  _T("arguments"))

        // Param.
        X_C(param,                      _T("param"))

        // Params.
        X_C(params,                     _T("params"))

        // Generic param.
        X_C(generic_param,              _T("generic_param"))

        // Generic params.
        X_C(generic_params,             _T("generic_params"))

        // Generic constraint.
        X_C(generic_constraint,         _T("generic_constraint"))

        // Generic constraints.
        X_C(generic_constraints,        _T("generic_constraints"))

        // Generic argument.
        X_C(generic_arg,                _T("generic_arg"))

        // Generic arguments.
        X_C(generic_args,               _T("generic_args"))

        // Decorate.
        X_C(decorate,                   _T("decorate"))

        // Method body.
        X_C(method_body,                _T("method_body"))

        // Statements.
        X_C(statements,                 _T("statements"))

        // Expression statement.
        X_C(expression_st,              _T("expression_st"))

        // Typedef statement.
        X_C(type_def_st,                _T("type_def_st"))

        // Defination statement.
        X_C(defination_st,              _T("defination_st"))

        // Break statement.
        X_C(break_st,                   _T("break_st"))

        // Continue statement.
        X_C(continue_st,                _T("continue_st"))

        // Throw statement.
        X_C(throw_st,                   _T("throw_st"))

        // Goto statement.
        X_C(goto_st,                    _T("goto_st"))

        // Return statement.
        X_C(return_st,                  _T("return_st"))

        // Do...while statement.
        X_C(do_while_st,                _T("do_while_st"))

        // Loop...until statement.
        X_C(loop_until_st,              _T("loop_until_st"))

        // While statement.
        X_C(while_st,                   _T("while_st"))

        // For statement.
        X_C(for_st,                     _T("for_st"))

        // For...each statement.
        X_C(for_each_st,                _T("for_each_st"))

        // If statement.
        X_C(if_st,                      _T("if_st"))

        // Switch statement.
        X_C(switch_st,                  _T("switch_st"))

        // Case statement.
        X_C(case_,                      _T("case_"))

        // Try statement.
        X_C(try_st,                     _T("try_st"))

        // Catch statement.
        X_C(catch_,                     _T("catch_"))

        // Statement group statement.
        X_C(statement_group_st,         _T("statement_group_st"))

        // Typename expression.
        X_C(type_name_exp,              _T("type_name_exp"))

        // A name that declares a variable.
        X_C(declaration_exp,            _T("declaration_exp"))

        // Type cast expression.
        X_C(type_cast_exp,              _T("type_cast_exp"))

        // Function calling expression.
        X_C(function,                   _T("function"))

        // Index expression.
        X_C(index,                      _T("index"))

        // New expression.
        X_C(new_,                       _T("new"))

        // Array initializer.
        X_C(array_initializer,          _T("array_initializer"))

        // Array lengths.
        X_C(array_lengths,              _T("array_lengths"))

        // New array expression.
        X_C(new_array,                  _T("new_array"))

        // Default value expression.
        X_C(default_value,              _T("default_value"))

        // Checked expression.
        X_C(checked_exp,                _T("checked_exp"))
        X_C(await_exp,                  _T("await_exp"))
        X_C(throw_exp,                  _T("throw_exp"))
        X_C(index_range,                _T("index_range"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Ast error codes.
    X_ENUM_INFO(ast_error_code_t)

        // Multi-name empty.
        X_C(mname_empty, _T("mname_empty"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    X_ENUM_INFO(common_log_code_t)

        // ---- warnings.

        // Hides inherit virtual member.
        X_D(hides_inherit_virtual_member,
            _T("\"%1%\" hides inherited member \"%2%\": add \"override\" to override ")
            _T("it, or \"new\" to hide it"))

        // Hides inherit member.
        X_D(hides_inherit_member,
            _T("\"%1%\" hides inherited member \"%2%\": add \"new\" if hiding is ")
            _T("intended"))

        // An event has the add accessor or the remove accessor, not both.
        X_D(event_accessor_missing, _T("the event \"%1%\" has no \"%2%\" accessor: add and remove go together"))

        // The type of an event is not a delegate.
        X_D(event_type_not_delegate, _T("the type \"%1%\" of the event \"%2%\" is not a delegate (System.Delegate<...>)"))

        // An event is used as a value outside of the type that has it.
        X_D(event_cannot_be_used, _T("the event \"%1%\" can only be added to or removed from (+=, -=) outside of the type that defines it"))

        // The raise accessor is not valid for the event.
        X_D(event_raise_not_valid, _T("the event \"%1%\" cannot have a raise accessor: %2%"))

        // The member does not hide an accessible member. The new keyword is not required.
        X_D(not_hides_inherit_member, _T("\"%1%\" does not hide an accessible member: \"new\" is not required"))

        // A value that can be null is converted to a type that cannot be null.
        X_D(nullable_convert, _T("converting a possibly null value to the non-nullable type \"%1%\""))

        // The null literal is converted to a type that cannot be null.
        X_D(nullable_null_literal, _T("cannot convert the null literal to the non-nullable type \"%1%\""))

        // A value that can be null is dereferenced.
        X_D(nullable_dereference, _T("dereference of a possibly null reference \"%1%\""))

        // A value that can be null is returned by a method that returns a type that cannot be.
        X_D(nullable_return, _T("possible null reference return"))

        // A value that can be null is an argument of a param that cannot be null.
        X_D(nullable_argument, _T("possible null reference argument for parameter \"%1%\" of \"%2%\""))

        // A field that cannot be null is not initialized when a constructor exits.
        X_D(nullable_field_uninitialized,
            _T("non-nullable field \"%1%\" must contain a non-null value when the ")
            _T("constructor exits, consider declaring it as nullable"))

        // The argument of a generic type can be null, the param cannot be.
        X_D(nullable_constraint,
            _T("the nullable type \"%1%\" cannot be used as type parameter \"%2%\" of ")
            _T("\"%3%\", which cannot be null"))

        // A param of an alias is not used.
        X_D(type_def_param_unused, _T("the param \"%1%\" of the typedef \"%2%\" is not used by the type that it names"))

        // where N > 5 and N < 3.
        X_D(generic_value_constraint_unsatisfiable,
            _T("no values satisfy the condition on the values of the generic params (where %1%): nothing can be instantiated from the declaration"))

        // ---- AP0100 - AP0199: malformed code (names, missing parts, things that are not allowed there).

        // Name empty.
        X_D(name_empty, _T("%1% name is missing"))

        // Assembly name missing.
        X_D(assembly_name_missing, _T("package name is missing"))

        // Namespace name missing.
        X_D(namespace_name_missing, _T("namespace name is missing"))

        // Type name missing.
        X_D(type_name_missing, _T("the type of %1% is missing"))

        // Argument missing.
        X_D(argument_missing, _T("argument is missing"))

        // Condition missing.
        X_D(condition_missing, _T("%1% condition is missing"))

        // Body missing.
        X_D(body_missing, _T("%1% body is missing"))

        // Iterator missing.
        X_D(iterator_missing, _T("%1% requires an expression to iterate"))

        // Statement missing.
        X_D(statement_missing, _T("statement is missing"))

        // Expression missing.
        X_D(expression_missing, _T("%1% requires an expression"))

        // Catch or finally missing.
        X_D(catch_or_finally_missing, _T("\"try\" requires a \"catch\" or a \"finally\" block"))

        // Array lengths missing.
        X_D(array_lengths_missing, _T("length of array \"%1%\" is missing"))

        // Expected array length.
        X_D(expected_array_length, _T("array length is missing"))

        // Unexpected first char in a name.
        X_D(name_unexpected_first_char, _T("unexpected first character \"%1%\" in name \"%2%\""))

        // Unexpected char in a name.
        X_D(name_unexpected_char, _T("unexpected character \"%1%\" in name \"%2%\""))

        // Argument type error.
        X_D(argument_type_error, _T("%1% argument must be a variable"))

        // Unexpected param default value.
        X_D(unexpected_param_default_value, _T("%1%"))

        // Unexpected params.
        X_D(unexpected_params, _T("unexpected %1% parameters"))

        // Generic arguments redundance in function.
        X_D(function_generic_args_redundance, _T("the generic arguments of the function are redundant"))

        // Unexpected variable defination.
        X_D(unexpected_variable_defination, _T("variables cannot be defined here: \"%1%\""))

        // Unexpected field defination.
        X_D(unexpected_field_defination, _T("fields cannot be defined here: \"%1%\""))

        // Unexpected property defination.
        X_D(unexpected_property_defination, _T("properties cannot be defined here: \"%1%\""))

        // Unexpected method defination.
        X_D(unexpected_method_defination, _T("methods cannot be defined here: \"%1%\""))

        // Unexpected param defination.
        X_D(unexpected_param_defination, _T("parameters cannot be defined here: \"%1%\""))

        // Unexpected typedef decorate.
        X_D(unexpected_type_def_decorate, _T("modifiers on a typedef are only allowed when it is a member of a type"))

        // Unexpected typedef attribute.
        X_D(unexpected_type_def_attribute, _T("attributes cannot be applied to a typedef statement"))

        // Unexpected import.
        X_D(unexpected_import, _T("unexpected import \"%1%\""))

        // Unexpected using namespace.
        X_D(unexpected_using_namespace, _T("unexpected using namespace \"%1%\""))

        // The language has no goto statement.
        X_D(goto_not_supported, _T("\"goto\" is not supported"))

        // Array initializer error.
        X_D(array_initializer_error, _T("invalid array initializer: %1%"))

        // Partial specialization not supported.
        X_D(partial_specialization_not_supported, _T("partial specialization of a generic type is not supported"))

        // ---- AP2100 - AP2199: members and modifiers.

        // The modifier is not valid for this item.
        X_D(modifier_not_valid, _T("the modifier \"%1%\" is not valid for this item"))

        // The modifier is not valid for interface members.
        X_D(modifier_not_valid_for_interface_members, _T("the modifier \"%1%\" is not valid for interface members"))

        // Virtual or abstract members cannot be private
        X_D(virtual_member_cannot_be_private, _T("\"%1%\": virtual or abstract members cannot be private"))

        // A static member cannot be marked as override, virtual, or abstract
        X_D(static_member_cannot_be_virtual,
            _T("static member \"%1%\" cannot be marked as \"override\", \"virtual\" ")
            _T("or \"abstract\""))

        // A member marked as override cannot be marked as new or virtual
        X_D(override_member_cannot_be_new,
            _T("member \"%1%\" marked as \"override\" cannot be marked as \"new\" or ")
            _T("\"virtual\""))

        // Member is abstract but it is contained in non-abstract type.
        X_D(abstract_member_on_non_abstract_type,
            _T("\"%1%\" is abstract but it is contained in the non-abstract type ")
            _T("\"%2%\""))

        // Extern members should be marked as static.
        X_D(extern_member_should_be_static, _T("extern member \"%1%\" must be static"))

        // Extern method cannot declare a body.
        X_D(extern_method_cannot_declare_body, _T("extern method \"%1%\" cannot have a body"))

        // Abstract method cannot declare a body.
        X_D(abstract_method_cannot_declare_body, _T("\"%1%\": an abstract member cannot have a body"))

        // Cannot be sealed because it is not an override member.
        X_D(sealed_member_but_not_override, _T("\"%1%\": only an override member can be sealed"))

        // No suitable member found to override.
        X_D(no_suitable_member_to_override, _T("\"%1%\": no suitable member found to override"))

        // Cannot override inherited member because it is sealed.
        X_D(cannot_override_sealed_members, _T("\"%1%\": cannot override inherited member \"%2%\" because it is sealed"))

        // Return type changed when override inherit members.
        X_D(override_member_return_type_changed,
            _T("\"%1%\": return type must be \"%2%\" to match overridden member ")
            _T("\"%3%\""))

        // Cannot change access modifiers when overriding inherited member.
        X_D(access_modifier_changed,
            _T("\"%1%\": cannot change the access modifier \"%2%\" when overriding ")
            _T("inherited member \"%3%\""))

        // Cannot change return types when override inherited members.
        X_D(return_type_changed,
            _T("\"%1%\": return type must be \"%2%\" to match overridden member ")
            _T("\"%3%\""))

        // Member is inaccessible to its protection level.
        X_D(inaccessible_protection_level, _T("\"%1%\" is inaccessible due to its protection level"))

        // A static class has only static members.
        X_D(static_class_instance_member, _T("\"%1%\": cannot declare instance members in a static class"))

        // A struct that has [StructLayout] has no references: its memory is read as it is.
        X_D(layout_field_has_references, _T("\"%1%\": a field of the struct \"%2%\" that has [StructLayout] cannot have references"))

        // A field of a struct that has the layout Explicit has its offset.
        X_D(layout_field_offset_missing, _T("\"%1%\": a field of a struct that has the layout Explicit needs [FieldOffset]"))

        // [FieldOffset] is for the fields of a struct that has the layout Explicit.
        X_D(layout_field_offset_misplaced, _T("\"%1%\": [FieldOffset] is for an instance field of a struct that has [StructLayout(LayoutKind.Explicit)]"))

        // The arguments.
        X_D(layout_argument_invalid, _T("\"%1%\": %2%"))

        // A generic struct has no layout.
        X_D(layout_generic_type, _T("the generic type \"%1%\" cannot have [StructLayout]"))

        // [BitField(field, shift, width)] needs a field of the type, an integer type, and bits that are in the field.
        X_D(bit_field_invalid, _T("\"%1%\": [BitField] needs the name of a field of the type, an integer or Boolean type and the bits (shift and width, at most 64 bits) in it"))

        // ---- AP2200 - AP2299: types, inheritance and interfaces.

        // No base type.
        X_D(no_base_type, _T("type \"%1%\" has no base type"))

        // Circular base type dependency.
        X_D(circle_base_type_dependency, _T("circular base type dependency between \"%1%\" and \"%2%\""))

        // A type is declared partial in a place, and is not in another.
        X_D(partial_modifier_missing,
            _T("type \"%1%\" is declared partial in another declaration, the ")
            _T("\"partial\" modifier is missing here"))

        // The partial declarations of a type disagree: kind, access, generic params, base class.
        X_D(partial_conflict, _T("the partial declarations of type \"%1%\" have conflicting %2%"))

        // A non-abstract type does not implement an inherited abstract member.
        X_D(abstract_member_not_implemented, _T("\"%1%\" does not implement inherited abstract member \"%2%\""))

        // A non-abstract type does not implement an interface member.
        X_D(interface_member_not_implemented, _T("\"%1%\" does not implement interface member \"%2%\""))

        // Interfaces cannot contain instance fields.
        X_D(interfaces_cannot_contain_instance_fields, _T("interfaces cannot contain instance fields"))

        // Interface members cannot have defination.
        X_D(interface_members_cannot_have_defination, _T("\"%1%\": interface members cannot have a definition"))

        // A static member of an interface that is not abstract must have a body.
        X_D(interface_static_member_needs_body,
            _T("\"%1%\": a static member of an interface must have a body unless it ")
            _T("is abstract"))

        // A static abstract (or virtual) member is used through the interface.
        X_D(interface_static_member_through_interface,
            _T("\"%1%\": a static abstract or virtual member of an interface can be ")
            _T("used only through a generic parameter that has the interface as a ")
            _T("constraint"))

        // Do not need a default constructor.
        X_D(do_not_need_default_constructor, _T("struct \"%1%\" cannot define a parameterless constructor"))

        // ---- AP2300 - AP2399: constructors, properties and constants.

        // Constructor method should no return type.
        X_D(constructor_method_should_no_return_type, _T("constructor \"%1%\" cannot have a return type"))

        // Destructor method should no return type.
        X_D(destructor_method_should_no_return_type, _T("destructor \"%1%\" cannot have a return type"))

        // Static constructor method should no return type.
        X_D(static_constructor_method_should_no_return_type, _T("static constructor \"%1%\" cannot have a return type"))

        // Destructor method should no params.
        X_D(destructor_method_should_no_params, _T("destructor \"%1%\" cannot have parameters"))

        // Static constructor method should no params.
        X_D(static_constructor_method_should_no_params, _T("static constructor \"%1%\" cannot have parameters"))

        // A constructor cannot call itself.
        X_D(constructor_calls_itself, _T("constructor of \"%1%\" calls itself"))

        // Property method body uniformity.
        X_D(property_method_body_missing, _T("property \"%1%\" must declare a body"))

        // Property or indexer must have at least one accessor.
        X_D(property_accessor_missing, _T("property or indexer \"%1%\" must have at least one accessor"))

        // A constant variable require a value to be provided.
        X_D(constant_variable_initialize_missing, _T("constant \"%1%\" requires a value"))

        // The expression beging assigned to constant variable must be constant.
        X_D(constant_variable_required_constant_value, _T("the value assigned to \"%1%\" must be a constant"))

        // Expect constant value.
        X_D(expect_constant_value, _T("the expression \"%1%\" assigned to \"%2%\" must be a constant"))

        // Invalid initialize value.
        X_D(invalid_initialize_value, _T("invalid initial value \"%1%\""))

        // The param "this" is not the first param.
        X_D(this_param_not_first, _T("the modifier \"this\" can only be on the first param"))

        // An extension method is not a static method of a static class.
        X_D(extension_method_wrong_container,
            _T("an extension method must be a static method of a static class that is not generic"))

        // ---- AP2400 - AP2499: enums.

        // Unexpected decorate on enum fields.
        X_D(unexpected_enum_decorate, _T("unexpected modifier \"%1%\" on enum field \"%2%\""))

        // Unexpected type on enum fields.
        X_D(unexpected_enum_type, _T("unexpected type \"%1%\" on enum field \"%2%\""))

        // Enum field prototype error,
        X_D(enum_field_prototype_error, _T("enum field \"%1%\" must be static and const"))

        // Unexpected underlying type.
        X_D(unexpected_underlying_type, _T("the underlying type of an enum must be an integer type"))

        // The enum value is too large
        X_D(enum_value_too_large, _T("the enum value %1% is too large for underlying type \"%2%\""))

        // The enum value is too small
        X_D(enum_value_too_small, _T("the enum value %1% is too small for underlying type \"%2%\""))

        // The evaluation of the constant value involves a circular definition.
        X_D(enum_field_circular_definition,
            _T("the evaluation of the constant value of \"%1%\" involves a circular ")
            _T("definition"))

        // An enum has no field except const ones, no event, and no constructor: its value is the integer, and its static
        // data has no place for them.
        X_D(enum_instance_member_error,
            _T("enum \"%1%\" cannot have the field or event \"%2%\", only const fields are allowed"))

        X_D(enum_constructor_error, _T("enum \"%1%\" cannot have a constructor"))

        // ---- AP2500 - AP2599: operator overloading.

        // Operator overload prototype error.
        X_D(operator_overload_prototype_error, _T("an operator overload must be declared public and static"))

        // Unitary operator overload prototype error: Wrong param count.
        X_D(unitary_operator_overload_wrong_param_count, _T("overloaded unary operator \"%1%\" takes one parameter"))

        // Binary operator overload prototype error: Wrong param count.
        X_D(binary_operator_overload_wrong_param_count, _T("overloaded binary operator \"%1%\" takes two parameters"))

        // Operator overload prototype error: One of the parameters must be the containing type.
        X_D(unitary_operator_overload_wrong_containing_type, _T("the parameter of unary operator \"%1%\" must be the containing type"))

        // Operator overload prototype error: The parameter must be the containing type.
        X_D(binary_operator_overload_wrong_containing_type,
            _T("one of the parameters of binary operator \"%1%\" must be the ")
            _T("containing type"))

        // Operator overload prototype error; User-defined operators cannot return void.
        X_D(operator_overload_cannot_return_void, _T("user-defined operators cannot return void"))

        // Operator cannot ber overloaded.
        X_D(operator_cannot_be_overloaded, _T("operator \"%1%\" cannot be overloaded"))

        // A conversion operator must be implicit or explicit.
        X_D(conversion_kind_missing, _T("a conversion operator must be declared implicit or explicit"))

        // A conversion operator takes one parameter.
        X_D(conversion_wrong_param_count, _T("a conversion operator takes one parameter"))

        // A conversion operator converts from or to the containing type.
        X_D(conversion_wrong_containing_type,
            _T("the parameter or the result of a conversion operator must be the containing type"))

        // ---- AP3100 - AP3199: definitions and duplicates.

        // Duplicated
        X_D(duplicate, _T("duplicate %1% \"%2%\""))

        // Variable defination duplicated.
        X_D(variable_defination_duplicate, _T("a variable named \"%1%\" is already defined in this scope"))

        // Type defination duplicated.
        X_D(type_defination_duplicate, _T("type \"%1%\" is already defined"))

        // Typedef defination duplicated.
        X_D(type_def_defination_duplicate, _T("typedef \"%1%\" is already defined"))

        // An alias refers to itself.
        X_D(type_def_circular, _T("the typedef \"%1%\" refers to itself"))

        // An alias has the name of a type.
        X_D(type_def_conflicts_with_type, _T("the typedef \"%1%\" conflicts with the type \"%2%\", that has the same name and number of generic params"))

        // An alias of a namespace has an access that is not public or internal.
        X_D(type_def_access_invalid, _T("a typedef that is a member of a namespace can only be public or internal"))

        // An alias has a modifier that is not an access.
        X_D(type_def_modifier_invalid, _T("the modifier \"%1%\" is not valid for a typedef"))

        // An alias is a generic param.
        X_D(type_def_target_is_param, _T("a typedef cannot be the generic param \"%1%\""))

        // The params of an alias have the same name.
        X_D(type_def_param_duplicate, _T("the typedef \"%1%\" has two params named \"%2%\""))

        // using Name = Type; : the alias of a type is a typedef.
        X_D(using_alias_of_type, _T("\"%2%\" is a type: its alias is declared with typedef (typedef %1% = %2%;)"))

        // The pack of an alias is not its last param.
        X_D(type_def_pack_not_last, _T("the param \"%1%\" of the typedef \"%2%\" is a pack: only the last param can be one"))

        // The constraints of a param of an alias are in conflict.
        X_D(type_def_constraint_conflict, _T("\"%1%\" of the typedef \"%2%\" cannot be any type: %3%"))

        // Member defination duplicated.
        X_D(member_defination_duplicated, _T("type \"%1%\" already defines a member \"%2%\" with the same name"))

        // Member names cannot be the same as their enclosing type.
        X_D(member_same_as_enclosing_type, _T("member names cannot be the same as their enclosing type"))

        // A static field of a generic type has an initial value.
        X_D(static_init_in_generic_type,
            _T("the static field \"%1%\" of the generic type \"%2%\" cannot have an initial ")
            _T("value, assign it in a method"))

        // ---- AP3200 - AP3299: names and lookup.

        // Variable undefined.
        X_D(variable_undefined, _T("variable \"%1%\" is not defined"))

        // Type undefined.
        X_D(type_undefined, _T("type \"%1%\" is not defined"))

        // Typedef unsolved.
        X_D(type_def_unsolved, _T("typedef \"%1%\" cannot be resolved"))

        // Type undetermind.
        X_D(type_undetermind, _T("cannot determine the type of \"%1%\""))

        // Cannot determine local type.
        X_D(cannot_determine_local_variable_type, _T("cannot determine the type of local variable \"%1%\""))

        // Property index undetermind.
        X_D(property_index_undetermind, _T("cannot determine the property index \"%1%\""))

        // Member not found.
        X_D(member_not_found, _T("member \"%1%\" is not defined in type \"%2%\""))

        // Method not found.
        X_D(method_not_found, _T("method \"%1%\" is not defined in type \"%2%\""))

        // Method not match.
        X_D(method_not_match, _T("no overload of method \"%1%\" in type \"%2%\" matches the call"))

        // The type of an item of a tuple literal is not known.
        X_D(tuple_item_undetermined, _T("cannot determine the type of item %1% of the tuple"))

        // The name of an item of a tuple type is used twice, or is a member of the tuple.
        X_D(tuple_item_name_invalid, _T("\"%1%\" cannot be the name of an item of a tuple"))
        X_D(lambda_param_default, _T("the param \"%1%\" of a lambda cannot have a default value: the params of a lambda are those of its delegate type"))
        X_D(delegate_argument_count, _T("the delegate \"%1%\" takes %2% arguments, %3% are given"))
        X_D(condition_not_boolean, _T("the condition must be a Boolean, it is of the type \"%1%\""))

        X_D(collection_target_invalid, _T("a collection expression cannot be made for the type \"%1%\": %2%"))
        X_D(collection_untyped, _T("a collection expression has no type of its own: the type of a variable, a parameter or a return value tells it"))
        X_D(position_not_supported, _T("the type \"%1%\" cannot be taken by %2%: %3%"))
        X_D(position_evaluated_twice, _T("%1% of an expression that does something is evaluated twice: assign the expression to a variable first"))
        X_D(position_not_assignable, _T("%1% cannot be assigned: it is a value that is read"))
        X_D(extension_member_not_supported, _T("%1% is not supported in an extension block: %2%"))
        X_D(dynamic_not_supported, _T("%1% is not supported on a dynamic value"))
        X_D(ref_modifier_not_struct, _T("the modifier \"ref\" is for a struct (ref struct), \"%1%\" is not one"))
        X_D(delegate_type_default_error, _T("%1%"))
        X_D(delegate_argument_name_error, _T("%1%"))
        X_D(ref_struct_field_not_ref_struct, _T("the field \"%1%\" is of the ref struct \"%2%\": only a ref struct has a field of such a type"))
        X_D(compound_operator_prototype_error, _T("the operator \"%1%\" of a type is a public instance method that takes one parameter and returns void"))

        X_D(static_keyword_not_allowed, _T("a lambda and a local function are not written with the keyword static: they are static when ")
                                        _T("they use no variable of the method and no member of the object"))

        // The count of the items of a tuple literal is not that of its type.
        X_D(tuple_item_count_mismatch, _T("a tuple of %1% items cannot be made for type \"%2%\""))

        // Attribute constructor not match.
        X_D(attribute_constructor_not_match, _T("no constructor of attribute \"%1%\" matches (%2%)"))

        // The field or the property of an attribute is not found.
        X_D(attribute_named_argument_not_found, _T("attribute \"%1%\" has no field or property \"%2%\" to assign"))

        // An obsolete member or type is used.
        X_D(obsolete_error, _T("\"%1%\" is obsolete%2%"))
        X_D(obsolete_used, _T("\"%1%\" is obsolete%2%"))

        // An attribute is not valid on what it is put on.
        X_D(attribute_target_invalid, _T("attribute \"%1%\" is not valid on %2%: it is valid on %3%"))

        // An argument of an attribute is not a constant.
        X_D(attribute_argument_not_constant, _T("an argument of the attribute \"%1%\" must be a constant (a number, a string, a typeof, a const)"))

        // An attribute is put twice, and does not allow it.
        X_D(attribute_duplicated, _T("attribute \"%1%\" is put more than once on %2%: its AttributeUsage does not allow multiple"))

        // Type consturctor not matched.
        X_D(type_constructor_not_match, _T("no constructor of type \"%1%\" matches (%2%)"))

        // Constructor method not found.
        X_D(constructor_method_not_found, _T("constructor \"%1%(%2%)\" is not found"))

        // Method conflict.
        X_D(method_conflict, _T("method \"%1%\" conflicts in type \"%2%\": %3%"))

        // Cannot find method with prototype.
        X_D(cannot_find_method_with_prototype, _T("cannot find a method with prototype \"%1%\""))

        // Unexpected symbol.
        X_D(unexpected_symbol, _T("unexpected symbol \"%1%\""))

        // A variable that is not a delegate is called.
        X_D(variable_not_callable, _T("\"%1%\" is of the type \"%2%\", it is not a delegate and cannot be called"))
        X_D(property_not_callable, _T("the delegate of the property \"%1%\" cannot be called: read it into a variable first"))

        // ---- AP3300 - AP3399: assemblies.

        // A reference of itself.
        X_D(assembly_reference_itself, _T("assembly \"%1%\" references itself"))

        // Assembly circular reference.
        X_D(assembly_circular_reference, _T("assembly \"%1%\" has a circular reference"))

        // Assembly not found.
        X_D(assembly_not_found, _T("assembly \"%1%\" is not found"))

        // ---- AP5100 - AP5199: methods and statements.

        // Not all code paths return a value.
        X_D(method_no_return, _T("method \"%1%\": not all code paths return a value"))

        // The return keyword must not be followed by an expression in void method.
        X_D(method_unexpected_return_value,
            _T("method \"%1%\": \"return\" cannot be followed by an expression in a ")
            _T("void method"))

        // The return keyword must followed by an expression in non-void method.
        X_D(method_return_value_missing,
            _T("method \"%1%\": \"return\" must be followed by an expression in a ")
            _T("non-void method"))

        // Incompatible return type.
        X_D(method_incompatible_return_value, _T("method \"%1%\": incompatible return type"))

        // The type of the expression of a for each statement is not supported.
        X_D(for_each_type_not_supported, _T("\"foreach\" is not supported for type \"%1%\""))

        // The type of the variable of a using statement has no Dispose().
        X_D(using_type_not_disposable, _T("\"using\" requires a type with Dispose(): \"%1%\""))
        X_D(lock_type_not_reference, _T("\"lock\" requires a reference: \"%1%\""))

        // A local variable is read before a value is assigned to it.
        X_D(flow_unassigned_variable, _T("the local variable \"%1%\" is used before a value is assigned to it"))

        // An out param is not assigned when the method returns.
        X_D(flow_out_param_not_assigned, _T("the out param \"%1%\" must be assigned before the method returns"))

        // break is not in a loop or a switch.
        X_D(flow_break_outside, _T("\"break\" is not in a loop or a switch"))

        // continue is not in a loop.
        X_D(flow_continue_outside, _T("\"continue\" is not in a loop"))

        // The statements of a case reach the next case.
        X_D(flow_readonly_assigned, _T("the readonly field \"%1%\" can only be assigned in a constructor of its type (or in its initializer)"))

        X_D(flow_switch_fall_through, _T("control cannot fall through from a case to the next one (end it with break, return, throw or goto)"))

        // ---- AP5200 - AP5299: lambdas and iterators.

        // A lambda is only in a method.
        X_D(lambda_outside_method, _T("a lambda can only be used in a method"))

        // The return type of a lambda is that of the delegate it is converted to.
        X_D(lambda_type_undetermined,
            _T("the type of the lambda cannot be determined, it is not converted to a ")
            _T("delegate"))

        // A lambda that uses local variables is not supported here.
        X_D(lambda_capture_not_supported, _T("a lambda that uses local variables is not supported: %1%"))

        // A local variable that a lambda uses is modified (only the variables that cannot be shared: a ref/out param, a param of a lambda, a variable or a param of an iterator or of a method that awaits, of foreach or catch).
        X_D(lambda_capture_modified, _T("local variable \"%1%\" is used by a lambda and cannot be modified"))

        // A lambda that uses local variables uses a member of the object.
        X_D(lambda_capture_member,
            _T("a lambda that uses local variables cannot use the members of the ")
            _T("object"))

        // The iterator cannot be made.
        X_D(iterator_not_supported, _T("iterator \"%1%\" is not supported: %2%"))

        // A method with yield returns IEnumerable<T> or IEnumerator<T>.
        X_D(iterator_return_type_invalid,
            _T("\"%1%\": a method that has yield statements must return ")
            _T("IEnumerable<T> or IEnumerator<T>"))

        // A yield statement is only in a method that returns IEnumerable<T> or IEnumerator<T>.
        X_D(yield_outside_iterator,
            _T("\"yield\" can only be used in a method that returns IEnumerable<T> or ")
            _T("IEnumerator<T>"))

        // The method that waits with await cannot be made.
        // A local function is called before its declaration, in an iterator or a method that awaits.
        X_D(local_function_called_early, _T("the local function \"%1%\" is called before its declaration, in a lambda of an iterator or of a method that awaits: it has to be declared before the lambda"))

        // A local function that has type params is a method of the type: it does not see the variables of the method that has it.
        X_D(generic_local_function_uses_variable, _T("the local function \"%1%\" has type params, it is a method of the type: it cannot use the variable \"%2%\" of its method"))

        X_D(await_not_supported, _T("the await of \"%1%\" is not supported: %2%"))

        // ---- AP5300 - AP5399: expressions.

        // Unexpected expression.
        X_D(unexpected_expression, _T("unexpected expression \"%1%\""))

        // Invalid expression.
        X_D(invalid_expression, _T("invalid expression \"%1%\""))

        // Cannot implicitly convert a type to another type.
        X_D(invalid_type_cast, _T("cannot implicitly convert type \"%1%\" to \"%2%\""))

        // The type arguments for method cannot be inferred from the usage. Try specifying the type arguments explicitly.
        X_D(type_arguments_cannot_be_inferred,
            _T("the type arguments of method \"%1%\" in type \"%2%\" cannot be ")
            _T("inferred from the usage, specify them explicitly"))

        // Operator overload not defined.
        X_D(operator_overload_not_defined, _T("operator \"%1%\" is not defined for %2%"))

        // The operator is ambiguous: more than one method fits the operands.
        X_D(operator_overload_ambiguous, _T("operator \"%1%\" is ambiguous for %2%"))

        // The value is assigned to a member of ?. .
        X_D(null_conditional_assign,
            _T("the left-hand side of an assignment cannot contain a null-conditional ")
            _T("operator"))

        // The operator ?. is used with the object of a type that cannot be null.
        X_D(null_conditional_wrong_type,
            _T("operator \"?.\" cannot be applied to an operand of type \"%1%\", ")
            _T("which cannot be null"))

        // A constant operation overflows in checked mode.
        X_D(constant_overflow, _T("the operation overflows at compile time in checked mode"))

        // A constant conversion overflows in checked mode.
        X_D(conversion_overflow, _T("the conversion overflows at compile time in checked mode"))

        // An array is indexed by a number of indices that is not one, or its dimension.
        X_D(array_index_count_mismatch,
            _T("the array \"%1%\" cannot be indexed by %2% indices, expected %3%"))

        // Only the items of a params generic parameter, or a tuple of them, can be passed with ... .
        X_D(items_expected,
            _T("only the items of a params generic parameter, or a tuple of them, can be passed ")
            _T("with \"...\""))

        // The items of a params generic parameter are passed with ... .
        X_D(items_without_dots,
            _T("the items of a params generic parameter \"%1%\" are many arguments, they are ")
            _T("passed with ...: \"%1% ...\""))

        // An object initializer of a type that is not a class or a struct.
        X_D(object_initializer_not_supported,
            _T("the members of an object of the type \"%1%\" cannot be set by an object initializer, ")
            _T("only the objects of a class or a struct can"))

        // An init only property is set where it cannot be.
        X_D(init_only_property_assigned,
            _T("the property \"%1%\" has an init accessor: it is set only in an object initializer, ")
            _T("in a constructor of its type, or by its own accessor"))

        // A switch has cases of strings, and the value of it is not a string.
        X_D(switch_string_expected, _T("the cases of the switch are strings, its value is of the type \"%1%\""))

        // goto jumps to a label that the method does not define.
        X_D(goto_label_undefined, _T("the label \"%1%\" is not defined in the method"))

        // A label is defined twice in a method.
        X_D(goto_label_duplicate, _T("the label \"%1%\" is defined twice in the method"))

        // The type of a default literal is not known.
        X_D(default_literal_untyped,
            _T("the type of \"default\" is not known here: write default(Type), or assign it to a variable that has a type"))

        // A property that has an initial value must be an auto property.
        X_D(property_initializer_not_auto,
            _T("the property \"%1%\" has an initial value: only an auto property (get; set;) can have one"))

        // The type of the elements of new[] { ... } is one that all the elements are converted to.
        X_D(array_element_type_unknown,
            _T("the type of the elements of the array cannot be known: give it, new Type[] { ... }, or make the elements of one type"))

        // Byte buf[16].
        X_D(enum_in_generic_type,
            _T("the enum \"%1%\" is nested in a generic type: it is not supported yet, write it outside of the type"))

        X_D(inline_array_length_invalid,
            _T("the length of the inline array \"%1%\" must be a constant integer from 0 to 1048576 (and at most that many items in all of its dimensions)"))

        // Int32 m[2][3] = { {1, 2, 3}, {4, 5, 6} }.
        // new A(null) of two constructors that fit it.
        X_D(constructor_call_ambiguous,
            _T("the call of a constructor of \"%1%\" is ambiguous for (%2%): more than one constructor fits the arguments"))

        // Generic params that are constants (Int32 N).
        X_D(generic_value_expected,
            _T("the generic param of \"%1%\" is a constant: its argument must be a constant (Foo<4>), not a type"))

        X_D(generic_type_expected,
            _T("the generic param of \"%1%\" is a type: its argument must be a type, not a constant"))

        X_D(generic_value_out_of_range,
            _T("the constant that is the argument of \"%1%\" does not fit the type of the generic param"))

        X_D(generic_value_type_not_supported,
            _T("the type of a generic param that is a constant must be a number, Bool or Char (in \"%1%\")"))

        X_D(generic_value_constraint_violated,
            _T("\"%1%\" does not satisfy the condition on the values of its generic params: where %2%"))

        X_D(generic_value_constraint_unproven,
            _T("cannot prove that \"%1%\" satisfies the condition on the values of its generic params (where %2%): \"%3%\" is not told by the conditions of the declaration that has them; write it in its where clause"))

        X_D(generic_value_constraint_invalid,
            _T("the condition on the values of the generic params must be made of the params that are constants and of constants: %1%"))

        X_D(inline_array_initializer_shape,
            _T("the initializer of the inline array \"%1%\" has not its shape: a list of braces for each dimension but the last, no more items than its lengths"))

        // return ref x; and a method that returns ref T.
        X_D(method_ref_return_mismatch,
            _T("method \"%1%\": a method that returns ref T returns the address of a variable (return ref x;), and only such a method does"))

        // A ref local variable is the name of a variable.
        X_D(ref_local_not_variable,
            _T("a ref local variable is another name of a variable (a local variable, a param or a field): ref Type name = ref variable;"))

        // A with expression copies a struct.
        X_D(with_not_struct, _T("\"with\" copies a struct: \"%1%\" is not one"))

        // A member that is required is not set by the object initializer.
        X_D(required_member_not_set,
            _T("the required member \"%1%\" of \"%2%\" must be set by the object initializer"))

        // The type of new(...) is not known.
        X_D(target_new_untyped,
            _T("the type of \"new(...)\" is not known here: write new Type(...), or assign it to a variable that has a type"))

        // An anonymous type is not supported where it is written.
        X_D(anonymous_type_not_supported, _T("an anonymous type (new { Name = value }) is not supported here"))

        // A value of a generic param is cast to a number, and the param has no conversion to it.
        X_D(invalid_generic_cast, _T("cannot convert the generic type \"%1%\" to \"%2%\": it has no conversion to it"))

        // The value of a positional or list pattern is of a type that has no such items.
        X_D(positional_pattern_value, _T("the type \"%1%\" cannot be matched by this pattern: a positional pattern needs a tuple or a type that has Deconstruct, a list pattern a type that has Length or Count"))

        // A positional pattern has a count of items that is not the one of the tuple.
        X_D(positional_pattern_count, _T("a positional pattern has %1% items, and the tuple has %2%"))

        X_D(generic_condition_unknown, _T("\"%1%\" is not a generic type or method (found once) that has a condition: %2%"))

        X_D(generic_condition_not_value, _T("\"%1%\" has constraints of types: it is a clause of its own, it is not a value of && || !"))

        X_D(type_used_as_value, _T("\"%1%\" is a type, not a value: (%1%)-x subtracts x from it, the cast of a negative value is written (%1%)(-x)"))

        X_D(generic_condition_empty, _T("\"%1%\" has no where clause: there is no condition"))

        // The code cannot be reached.
        X_D(unreachable_code, _T("unreachable code detected"))

        // A throw expression is where the type of its value is not known.
        X_D(throw_expression_untyped,
            _T("a throw expression is the right operand of ??, or a branch of ?: whose other branch has a type"))

        // ---- AP6100 - AP6199: generics and constraints.

        // Class1<T>' does not define type parameter 'K'
        X_D(generic_parameter_not_defined, _T("\"%1%\" does not define type parameter \"%2%\""))

        // The type 'string' cannot be used as type parameter 'T' in the generic type or method 'Class1<T>'. There is no implicit reference conversion from 'string' to 'Project1.Class2'.
        X_D(constraint_no_implicit_conversion,
            _T("type \"%1%\" cannot be used as type parameter \"%2%\" in \"%3%\": ")
            _T("there is no implicit reference conversion from \"%1%\" to \"%4%\""))

        // The type 'string' must be a non-nullable value type in order to use it as parameter 'T' in the generic type or method 'Class1<T>'
        X_D(constraint_expect_value_type,
            _T("type \"%1%\" must be a non-nullable value type to be used as ")
            _T("parameter \"%2%\" in \"%3%\""))

        // The type 'int' must be a reference type in order to use it as parameter 'T' in the generic type or method 'Class1<T>'
        X_D(constraint_expect_reference_type,
            _T("type \"%1%\" must be a reference type to be used as parameter \"%2%\" ")
            _T("in \"%3%\""))

        // 'long' is not a valid constraint. A type used as a constraint must be an interface, a non-sealed class or a type parameter
        X_D(constraint_invalid_type,
            _T("\"%1%\" is not a valid constraint: a constraint type must be an ")
            _T("interface, a non-sealed class or a type parameter"))

        // The 'class', 'struct', 'unmanaged', 'notnull', and 'default' constraints cannot be combined or duplicated.
        X_D(constraint_combined_or_duplicated,
            _T("the \"class\", \"struct\", \"unmanaged\", \"notnull\" and \"default\" ")
            _T("constraints cannot be combined or duplicated"))

        // The 'class', 'struct', 'unmanaged', 'notnull', and 'default' constraints must be specified first in the constraints list.
        X_D(constraint_must_be_first,
            _T("the \"class\", \"struct\", \"unmanaged\", \"notnull\" and \"default\" ")
            _T("constraints must be specified first in the constraints list"))

        // The 'new()' constraint cannot be used with the 'struct' constraint
        X_D(constraint_new_cannot_be_used_with_struct, _T("the \"new()\" constraint cannot be used with the \"struct\" constraint"))

        // 'Class2' must be a non-abstract type with a public parameterless constructor in order to use it as parameter 'T' in the generic type or method 'Class1<T>'
        X_D(constraint_expect_public_parameterless_constructor,
            _T("\"%1%\" must be a non-abstract type with a public parameterless ")
            _T("constructor to be used as parameter \"%2%\" in \"%3%\""))

        // Duplicate constraint 'Class2' for type parameter 'T'
        X_D(constraint_duplicate_types, _T("duplicate constraint \"%1%\" for type parameter \"%2%\""))

        // Constraint cannot be special class 'object'
        X_D(constraint_cannot_be_special_type, _T("constraint cannot be the special class \"%1%\""))

        // A constraint clause has already been specified for type parameter 'T'. All of the constraints for a type parameter must be specified in a single where clause.
        X_D(constraint_duplicate_specified,
            _T("a constraint clause is already specified for type parameter \"%1%\": ")
            _T("all constraints of a type parameter must be in one \"where\" clause"))

        // The class type constraint 'Class3' must come before any other constraints
        X_D(constraint_type_position_error, _T("the class constraint \"%1%\" must come before any other constraints"))

        // Circular constraint dependency involving 'T' and 'K'
        X_D(constraint_circular_dependency, _T("circular constraint dependency involving \"%1%\""))

        // The type 'string' must be a type that has no references in order to use it as parameter 'T' in the generic type or method 'Class1<T>'
        X_D(constraint_expect_unmanaged_type,
            _T("type \"%1%\" must be an unmanaged type (a number, bool, char, pointer, enum, or a struct ")
            _T("that has only them) to be used as parameter \"%2%\" in \"%3%\""))

        // Cannot create an instance of the variable type 'T' because it does not have the new() constraint
        X_D(generic_param_new_invalid, _T("cannot create an instance of the generic param \"%1%\": %2%"))

        // 'Class3': cannot specify both a constraint class and the 'class' or 'struct' constraint
        X_D(constraint_unexpected_class_or_struct,
            _T("\"%1%\": cannot specify both a constraint class and the \"class\" or ")
            _T("\"struct\" constraint"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////
    // common functions

    // Returns whether it's a compile time attribute.
    static bool __is_compile_time_attribute(attribute_t * attr)
    {
        general_type_name_t * type_name = as<general_type_name_t *>(attr->type_name);
        return type_name && type_name->equals(JC_COMPILE_ATTRIBUTE_NAME);
    }

    ////////// ////////// ////////// ////////// //////////
    // __utils_t

    // Check member duplicate or format correct.
    template<typename _code_element_t>
    bool __utils_t::__check_duplicate(type_t * type, member_t * member,
                                                _code_element_t * code_element)
    {
        _A(type != nullptr);
        _A(member != nullptr);

        typedef common_log_code_t c_t;

        code_element_t * ce = dynamic_cast<code_element_t *>(code_element);
        if (ce == nullptr)
            ce = (code_element_t *)this;

        // Same as type name.
        if (member->get_name() == type->get_name())
        {
            if (member->this_type() != member_type_t::method ||
                !is_constructor_or_destructor((method_t *)member))
            {
                this->__log(ce, c_t::member_same_as_enclosing_type);
                return false;
            }
        }

        // Check duplicate with self class.
        {
            member_t * member1 = type->check_duplicate(member);

            // The declaration of a partial method that has an implementation is not a member (the types merged the parts already).
            if (member1 != nullptr && member1->this_type() == member_type_t::method)
            {
                auto * node1 = dynamic_cast<method_ast_node_t *>(member1);
                if (node1 != nullptr && node1->is_partial_skipped())
                    member1 = nullptr;
            }

            if (member1 != nullptr)
            {
                this->__log(ce, c_t::member_defination_duplicated, type, member1);
                return false;
            }
        }

        return true;

        #undef __Return
    }

    // Check member decorate corrected.
    template<typename _member_t, typename _code_element_t>
    bool __utils_t::__check_modifier(type_t * type, _member_t * member,
                                                _code_element_t * code_element)
    {
        typedef common_log_code_t c_t;
        typedef member_type_t m_t;

        code_element_t * ce = dynamic_cast<code_element_t *>(code_element);
        if (ce == nullptr)
            ce = (code_element_t *)this;

        member_type_t member_type = member->this_type();

        type_t * base_type = type->get_base_type();
        member_t * base_member = nullptr;

        if (base_type != nullptr)
        {
            member_t * base_member1 = base_type->check_duplicate(member, true);
            if (base_member1 != nullptr && base_member1->host_type != type)
                base_member = base_member1;
        }

        // A static class has only static members (a nested type is not a member of this kind).
        if (type->this_gtype() == gtype_t::general && ((general_type_t *)type)->is_static()
            && al::in(member_type, m_t::field, m_t::method, m_t::property, m_t::event) && !member->is_static()
            && !(member_type == m_t::method && ((method_t *)member)->is_lambda))
        {
            this->__log(ce, c_t::static_class_instance_member, member->to_prototype());
            return false;
        }

        // Interfaces.
        if (type->this_ttype() == ttype_t::interface_)
        {
            // Interfaces cannot contain instance fields (a static field is one of the interface, as a static method).
            if (al::in(member_type, m_t::field) && !member->is_static())
            {
                this->__log(ce, c_t::interfaces_cannot_contain_instance_fields);
                return false;
            }

            // The static members of an interface (methods and properties) are of three kinds:
            //   static          a function of the interface, with a body;
            //   static virtual  has a default body, that a type that implements it can replace;
            //   static abstract has no body, a type that implements it must have the member.
            // They are called through the interface (static), or through a generic param that has
            // the interface as a constraint (all). The others have not the modifiers.
            bool static_member = member->is_static()
                                    && al::in(member_type, m_t::method, m_t::property, m_t::field);

            // Modifier not valid for interface members.
            const char_t * modifier =
                (member->is_virtual() && !static_member)?   _T("virtual") :
                (member->is_static() && !static_member)?    _T("static") :
                (member->is_abstract() && !static_member)?  _T("abstract") :
                member->is_sealed()?    _T("sealed") :
                member->is_const()?     _T("const") :
                (member->is_readonly() && member_type != m_t::field)?  _T("readonly") :
                member->is_extern()?    _T("extern") :
                (member->has_access_modifier() && !static_member)? _T("access modifier") : nullptr
            ;

            if (modifier != nullptr)
            {
                this->__log(ce, c_t::modifier_not_valid_for_interface_members, modifier);
                return false;
            }

            if (member->is_abstract() && member->is_virtual())
            {
                this->__log(ce, c_t::modifier_not_valid_for_interface_members, _T("virtual"));
                return false;
            }

            // The methods: an instance method and a static abstract one have no body, the others
            // (static, static virtual) have it.
            if (member_type == m_t::method)
            {
                method_t * method = (method_t *)member;
                bool need_body = member->is_static() && !member->is_abstract();

                // A static abstract method has no body; an instance method that has one is the default method: a type that
                // does not implement it has this one.
                if (method->body != nullptr && !need_body && member->is_static())
                {
                    this->__log(ce, c_t::interface_members_cannot_have_defination,
                                                                    member->to_prototype());
                    return false;
                }

                if (method->body == nullptr && need_body && method->relation_member == nullptr)
                {
                    this->__log(ce, c_t::interface_static_member_needs_body, member->to_prototype());
                    return false;
                }
            }

            // Interface properties cannot have defination, but static ones that are not abstract
            // have it.
            if (member_type == m_t::property)
            {
                property_t * property = (property_t *)member;
                bool need_body = member->is_static() && !member->is_abstract();

                if (need_body)
                {
                    for (method_t * accessor : { property->get_method, property->set_method })
                    {
                        if (accessor != nullptr && accessor->body == nullptr)
                        {
                            this->__log(accessor, c_t::interface_static_member_needs_body,
                                                                    member->to_prototype());
                            return false;
                        }
                    }
                }
                else if (member->is_static() && property->get_method != nullptr && property->get_method->body != nullptr)
                {
                    this->__log(property->get_method, c_t::interface_members_cannot_have_defination,
                        property->get_method);

                    return false;
                }

                if (!need_body && member->is_static() && property->set_method != nullptr
                                        && property->set_method->body != nullptr)
                {
                    this->__log(property->set_method, c_t::interface_members_cannot_have_defination,
                        property->set_method);

                    return false;
                }
            }
        }

        // Check virtual members.
        else if (al::in(member_type, m_t::property, m_t::method, m_t::event))
        {
            if (is_virtual_or_abstract_or_override(member))
            {
                // Private member cannot be virtual, abstract or override.
                if (is_private(member))
                {
                    this->__log(ce, c_t::virtual_member_cannot_be_private, member->to_prototype());
                    return false;
                }

                // Static member cannot be virtual, abstract or override.
                if (member->is_static())
                {
                    this->__log(ce, c_t::static_member_cannot_be_virtual, member->to_prototype());
                    return false;
                }
            }

            if (member->is_override())
            {
                // Override member cannot be new, virtual.
                if (member->is_virtual() || member->is_new())
                {
                    this->__log(ce, c_t::override_member_cannot_be_new, member->to_prototype());
                    return false;
                }

                // No suitable member to override.
                if (base_member == nullptr || !is_virtual_or_abstract_or_override(base_member))
                {
                    this->__log(ce, c_t::no_suitable_member_to_override, member->to_prototype());
                    return false;
                }

                if (base_member != nullptr)
                {
                    // Cannot override because it is sealed.
                    if (base_member->is_sealed())
                    {
                        this->__log(ce, c_t::cannot_override_sealed_members, member->to_prototype(),
                            base_member->to_prototype());
                        return false;
                    }

                    // Return type changed.
                    if (base_member->get_type() != member->get_type())
                    {
                        this->__log(ce, c_t::return_type_changed, member->to_prototype(),
                            base_member->get_type(), base_member->to_prototype());
                        return false;
                    }
                }
            }

            // Member is abstract but in non-abstract type.
            if (member->is_abstract() && !type->is_abstract())
            {
                this->__log(ce, c_t::abstract_member_on_non_abstract_type, member->to_prototype(),
                    type->to_prototype());

                return false;
            }

            // Sealed member but not override.
            if (member->is_sealed() && !member->is_override())
            {
                this->__log(ce, c_t::sealed_member_but_not_override, member->to_prototype());
                return false;
            }

            // Other modifiers. (A member of a struct can be readonly: it does not change the struct.)
            const char_t * modifier = 
                (member->is_readonly() && type->this_ttype() != ttype_t::struct_)?  _T("readonly") :
                member->is_const()?     _T("const") : nullptr;

            if (modifier != nullptr)
            {
                this->__log(ce, c_t::modifier_not_valid, modifier);
                return false;
            }

            // Extern method.
            if (member->is_extern())
            {
                if (member_type != m_t::method)
                {
                    this->__log(ce, c_t::modifier_not_valid, modifier);
                    return false;
                }

                if (!member->is_static())
                {
                    this->__log(ce, c_t::extern_member_should_be_static, member->to_prototype());
                    return false;
                }

                method_t * method = (method_t *)member;
                if (method->body != nullptr)
                {
                    this->__log(ce, c_t::extern_method_cannot_declare_body, member->to_prototype());
                    return false;
                }
            }
        }
        else    // Field, typedef
        {
            const char_t * modifier = 
                member->is_virtual()?   _T("virtual") :
                member->is_abstract()?  _T("abstract") :
                member->is_override()?  _T("override") :
                member->is_extern() ?   _T("extern") :
                member->is_sealed() ?   _T("sealed") : nullptr;

            if (modifier != nullptr)
            {
                this->__log(ce, c_t::modifier_not_valid, modifier);
                return false;
            }

            if (member_type == member_type_t::type_def)
            {
                const char_t * modifier1 =
                    member->is_const()?     _T("const") :
                    member->is_readonly()?  _T("readonly") :
                    member->is_static()?    _T("static") : nullptr;

                if (modifier1 != nullptr)
                {
                    this->__log(ce, c_t::modifier_not_valid, modifier1);
                    return false;
                }
            }
        }

        // Check duplicate with base class.
        if (base_member != nullptr && !is_private(base_member))
        {
            if (!is_private(member))
            {
                if (member->this_type() == base_member->this_type()
                    && is_virtual_or_abstract_or_override(base_member))
                {
                    if (!member->is_override() && !member->is_new())
                    {
                        // Missing override or new keywords.
                        this->__log(ce, c_t::hides_inherit_virtual_member,
                            member->to_prototype(), base_member->to_prototype()
                        );
                    }
                    else if (!is_same_access_modifier(member, base_member))
                    {
                        // Access modifier changed.
                        this->__log(ce, c_t::access_modifier_changed,
                            member->to_prototype(), base_member->get_access_value(),
                            base_member->to_prototype());

                        return false;
                    }
                }
                else
                {
                    // A member that is a member of an interface of the type too is a way to
                    // replace a member that is not virtual (ToString of IStringable and the
                    // ToString of Object): it hides it as it is meant to.
                    bool implements = false;
                    if (!member->is_new())
                    {
                        type->each_super_type([&](type_t * super_type) {
                            if (super_type->this_ttype() == ttype_t::interface_
                                    && super_type->check_duplicate(member, true) != nullptr)
                            {
                                implements = true;
                                return false;
                            }

                            return true;
                        });
                    }

                    // The items of an enum are the names that the author chose: one that has the name of a member of Enum (Parse, Format)
                    // hides nothing that is used (the members of Enum are those of the type, not of the item).
                    bool enum_item = type->this_ttype() == ttype_t::enum_ && member->this_type() == member_type_t::field;

                    // A constructor does not hide the one of the base class (they are not inherited).
                    bool constructor = member->this_type() == member_type_t::method && is_constructor_or_destructor((method_t *)member);

                    if (!member->is_new() && !implements && !enum_item && !constructor)
                    {
                        // Missing new keyword.
                        this->__log(ce, c_t::hides_inherit_member,
                            member->to_prototype(), base_member->to_prototype()
                        );
                    }
                }
            }
            else if (member->is_new())
            {
                // new keyword is not required.
                this->__log(ce, c_t::not_hides_inherit_member, member->to_prototype());
            }
        }

        return true;
    }

    // Check member duplicate and decorate corrected.
    template<typename _member_t, typename _code_element_t>
    bool __utils_t::__check_member(type_t * type, _member_t * member,
                                                    _code_element_t * code_element)
    {
        // Outside types.
        if (type == nullptr)
        {
            // TODO: when outside types.
            return true;
        }

        if (!__check_duplicate(type, member, code_element))
            return false;

        if (!__check_modifier(type, member, code_element))
            return false;

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // module

    // Walk this node.
    bool __module_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                return __super_t::on_walk(context, step, tag);

            case walk_step_t::post_confirm: {
                eobject_commit_context_t ctx(context.logger);
                __module->commit(ctx);
                context.commit_types();
                context.delay(this, (int)walk_step_t::end, tag);
                return true;
            }

            case walk_step_t::end:
                context.commit_types();
                return true;

            default: return true;
        }
    }

    // Walk this node.
    bool __module_ast_node_t::do_walk(ast_walk_context_t & context, int step, void * tag)
    {
        bool r = __super_t::do_walk(context, step, tag);
        context.delay(this, (int)walk_step_t::post_confirm, tag);
        return r;
    }

    ////////// ////////// ////////// ////////// //////////
    // mname

    // Appends a part.
    void mname_ast_node_t::append_part(name_t name, __el_t * el)
    {
        this->__validate_name(name, el);
        __this_mname()->append_part(name);
    }

    // Commits this node.
    void mname_ast_node_t::on_commit()
    {
        // The cache of the multi-names is for one thread at a time (the files are read by many threads).
        al::concurrent_lock_t<std::recursive_mutex> lock(__global_context().xpool.mutex);

        __this_mname()->commit(__global_context().xpool.spool);
        const mname_t * mname =  mname_t::to_internal(
            to_mname_operate_context(), __this_mname()
        );

        __this_mname()->~mname_t();
        new ((void *)__emname) emname_t(mname);
    }

    // Returns this eobject.
    emname_t * mname_ast_node_t::to_eobject()
    {
        return __this_emname();
    }

    // Walks this node.
    bool mname_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // expressions

    // Commits this node.
    void expressions_ast_node_t::on_commit()
    {
        this->transform_child_to(__expressions__, *this);
    }

    // Returns this eobject.
    expression_t * expressions_ast_node_t::to_eobject()
    {
        if (this->expression_count() == 1)
        {
            expression_t * exp = this->expression_at(0);
            return exp->parent = nullptr, exp;
        }

        return this;
    }

    // Walk this node.
    bool expressions_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                // Several expressions that are not a part of another one (the increase of a for statement: a++, b++) are analyzed as one.
                if (this->expression_count() > 1 && is_top_expression(this))
                    this->__delay(context, walk_step_t::analysis);

                return __super_t::on_walk(context, step, tag);

            case walk_step_t::analysis:
                if (!this->walked)
                    walk_expression(this->__context, context, this);

                return true;

            default:
                return __super_t::on_walk(context, step, tag);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // type_name

    // Commits this node.
    void type_name_ast_node_t::on_commit()
    {
        this->__check_empty(to_eobject(), this, __c_t::type_name_missing, _T(""));
    }

    // Returns this eobject.
    type_name_t * type_name_ast_node_t::to_eobject()
    {
        return __to_eobject<type_name_t *>(__underlying__);
    }

    // Walks this node.
    bool type_name_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////

    // Global types
    X_ENUM_INFO(global_type_t)

        // Root. e.g. System.Text
        X_C(root,       _T("root"))

        // Global, e.g. ::System.Text
        X_C(global,     _T("global"))

    X_ENUM_INFO_END

    //-------- ---------- ---------- ---------- ----------

    // Converts to string.
    name_unit_t::operator string_t() const
    {
        if (args == nullptr)
            return _str(name);

        return _F(_T("%1%<%2%>"), _str(name), _str(args));
    }

    // The generic arguments of the last unit are those of the type, unless they are told by the names of the
    // items (the type of a var, an alias).
    size_t general_type_name_t::arg_name_count() const
    {
        if (!args_known && !units.empty() && units[units.size() - 1] != nullptr
                && units[units.size() - 1]->args != nullptr)
            return units[units.size() - 1]->args->size();

        return type_name_t::arg_name_count();
    }

    type_name_t * general_type_name_t::arg_name_at(size_t index) const
    {
        if (!args_known && !units.empty() && units[units.size() - 1] != nullptr
                && units[units.size() - 1]->args != nullptr)
        {
            generic_args_t * args = units[units.size() - 1]->args;
            return index < args->size() && (*args)[index] != nullptr? (*args)[index]->type_name : nullptr;
        }

        return type_name_t::arg_name_at(index);
    }

    // Converts to string.
    X_DEFINE_TO_STRING(general_type_name_t)
    {
        if (type != nullptr)
            return _str(type);

        return al::join_str(units.begin(), units.end(), _T("."),
            [](auto it) { return _str(it); }
        );
    }

    // Converts to string.
    X_DEFINE_TO_STRING(array_type_name_t)
    {
        if (type != nullptr)
            return _str(type);

        stringstream_t ss;
        ss << _str(element_type_name) << _T("[");

        int index = 0;
        for (expression_t * exp : dimensions)
        {
            if (index++ > 0)
                ss << _T(",");

            if (exp != 0)
                ss << _str(exp);
        }

        ss << _T("]");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////
    // name_unit_t

    // Returns whether it's partial specialization.
    template<typename args_t>
    bool __is_partial_specialization(const args_t & args)
    {
        enum { unknown, yes, no } is_empty = unknown;

        if (args.size() <= 1)
            return false;

        for (generic_arg_t * arg : args)
        {
            if (is_empty == unknown)
            {
                is_empty = (arg? yes : no);
            }
            else if ((arg? yes : no) != is_empty)
            {
                return true;
            }
        }

        return false;
    }

    // Returns whether it's partial specialization.
    bool name_unit_t::is_partial_specialization() const
    {
        return args != nullptr && __is_partial_specialization(*args);
    }

    ////////// ////////// ////////// ////////// //////////
    // general_type_name

    // Sets global type.
    void general_type_name_ast_node_t::set_global_type(global_type_t global_type)
    {
        this->global_type = global_type;
    }

    // Commits this node.
    void general_type_name_ast_node_t::on_commit()
    {
        this->transform_child_to(__units__, this->units);

        // (Int32 Number, String Str): the names of the items.
        if (!this->units.empty() && this->units[this->units.size() - 1] != nullptr && this->units[this->units.size() - 1]->args != nullptr)
        {
            bool named = false;
            for (generic_arg_t * arg : *this->units[this->units.size() - 1]->args)
                named = named || (arg != nullptr && arg->name != name_t::null);

            if (named)
            {
                for (generic_arg_t * arg : *this->units[this->units.size() - 1]->args)
                    this->item_names.push_back(arg == nullptr? name_t::null : arg->name);

                // The names of the items are different, and are not those of the members of a tuple.
                for (size_t index = 0; index < this->item_names.size(); index++)
                {
                    name_t name = this->item_names[index];
                    if (name == name_t::null)
                        continue;

                    string_t text = (string_t)(sid_t)name;
                    bool invalid = text == _T("GetSize") || text == _T("Get") || text == _T("Create");

                    // ItemN is the name of the item N only.
                    if (text.size() > 4 && text.compare(0, 4, _T("Item")) == 0
                            && text.find_first_not_of(_T("0123456789"), 4) == string_t::npos)
                        invalid = text != _F(_T("Item%1%"), index + 1);

                    for (size_t k = 0; k < index && !invalid; k++)
                        invalid = this->item_names[k] == name;

                    if (invalid)
                        this->__log(this, __c_t::tuple_item_name_invalid, name);
                }

                // Delegate<Int32 ret, Int32 a, Int32 b = 2>: the default values of the params.
                bool defaulted = false;
                for (generic_arg_t * arg : *this->units[this->units.size() - 1]->args)
                    defaulted = defaulted || (arg != nullptr && arg->default_value != nullptr);

                if (defaulted)
                {
                    for (generic_arg_t * arg : *this->units[this->units.size() - 1]->args)
                        this->item_defaults.push_back(arg == nullptr? nullptr : arg->default_value);

                    if (this->item_defaults[0] != nullptr)
                        this->__log(this->item_defaults[0], __c_t::delegate_type_default_error,
                                    _T("the return type of a delegate type has no default value"));
                }
            }
        }
    }

    // Returns this eobject.
    type_name_t * general_type_name_ast_node_t::to_eobject()
    {
        return this;
    }

    // [Obsolete]: what the attribute of a type or of a member says.
    namespace
    {
        // The general type that a type is (the template of a generic type).
        general_type_t * __general_of(type_t * type)
        {
            if (type == nullptr)
                return nullptr;

            if (type->this_gtype() == gtype_t::generic)
                return ((generic_type_t *)type)->template_;

            return type->this_gtype() == gtype_t::general? (general_type_t *)type : nullptr;
        }

        struct __obsolete_t
        {
            bool    found   = false;
            bool    error   = false;
            string_t message;
        };

        // The method that a method of a generic type, or of a generic method, stands for.
        method_t * __raw_method_of(method_base_t * method)
        {
            for (int depth = 0; method != nullptr && depth < 8; depth++)
            {
                switch (method->this_family())
                {
                    case member_family_t::generic:  method = ((generic_method_t *)method)->template_; break;
                    case member_family_t::impl:     method = ((impl_method_t *)method)->raw; break;
                    case member_family_t::general:   return (method_t *)method;
                    default:                        return nullptr;
                }
            }

            return nullptr;
        }

        // The member that an impl of the member of a generic type stands for.
        member_t * __raw_member_of(member_t * member)
        {
            for (int depth = 0; member != nullptr && depth < 8; depth++)
            {
                if (auto * field = dynamic_cast<impl_field_t *>(member))            member = field->raw;
                else if (auto * property = dynamic_cast<impl_property_t *>(member)) member = property->raw;
                else if (auto * event = dynamic_cast<impl_event_t *>(member))       member = event->raw;
                else if (auto * method = dynamic_cast<impl_method_t *>(member))     member = (member_t *)method->raw;
                else return member;
            }

            return nullptr;
        }

        // The text that tells a method: its name, the type for a constructor.
        string_t __method_display(method_t * method)
        {
            if (method->trait == method_trait_t::constructor && method->host_type != nullptr)
                return method->host_type->to_string();

            return _F(_T("%1%"), method->name);
        }

        // What [Obsolete] of an object that has attributes says.
        __obsolete_t __obsolete_of(with_attributes_object_t * object)
        {
            __obsolete_t result;
            general_type_t * obsolete_type = __XPool.get_obsolete_attribute_type();

            if (object == nullptr || obsolete_type == nullptr)
                return result;

            attribute_t * attribute = object->get_attribute(obsolete_type);
            if (attribute == nullptr)
                return result;

            result.found = true;

            if (attribute->arguments != nullptr)
            {
                size_t index = 0;
                for (argument_t * argument : *attribute->arguments)
                {
                    if (argument->name_type == argument_name_type_t::field || argument->expression == nullptr)
                        continue;

                    try
                    {
                        cvalue_t value = argument->expression->execute();

                        if (index == 0 && value.value_type == cvalue_type_t::string)
                            result.message = string_t(value.string, value.get_string_length());
                        else if (index == 1 && value.value_type == cvalue_type_t::number)
                            result.error = (int64_t)value.number != 0;
                    }
                    catch (const error_t &)
                    {
                    }

                    index++;
                }
            }

            return result;
        }

        // What [Obsolete] of a type says (the template of a generic type).
        __obsolete_t __obsolete_of_type(type_t * type)
        {
            general_type_t * general = __general_of(type);
            return __obsolete_of(general);
        }
    }

    // Walks this node.
    bool general_type_name_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                if (__super_t::on_walk(context, step, tag))
                {
                    this->__delay(context, walk_step_t::confirm);
                    return true;
                }

                return false;

            case walk_step_t::confirm:
                if (__walk_confirm(context))
                {
                    this->__delay(context, walk_step_t::analysis);
                    return true;
                }

                return false;

            case walk_step_t::analysis:
                return __walk_analysis(context);

            default: return true;
        }
    }

    // Walks confirm step.
    bool general_type_name_ast_node_t::__walk_confirm(ast_walk_context_t & context)
    {
        // ref T: System.Ref<T>, the type of the name of T is known.
        if (this->type == nullptr && this->is_ref_wrapper)
        {
            type_name_t * element_name = this->ref_element != nullptr? this->ref_element->to_eobject() : nullptr;

            if (element_name == nullptr && !this->units.empty() && this->units[this->units.size() - 1] != nullptr
                    && this->units[this->units.size() - 1]->args != nullptr && !this->units[this->units.size() - 1]->args->empty())
            {
                generic_arg_t * arg = (*this->units[this->units.size() - 1]->args)[0];
                element_name = arg != nullptr? arg->type_name : nullptr;
            }

            if (element_name != nullptr)
                element_name->resolve(context);

            if (element_name != nullptr && element_name->type != nullptr)
            {
                type_collection_t types = { typex_t(element_name->type) };
                xtype_collection_t xtypes(types);

                this->type = context.assembly.types.new_generic_type(__XPool.get_tref_type(), xtypes, nullptr);
            }

            return true;
        }

        if (this->type == nullptr)
        {
            this->type = __ascertain_type(context, (general_type_name_t *)this);

            // [Obsolete] type.
            if (this->type != nullptr && __XPool.get_obsolete_attribute_type() != nullptr)
            {
                __obsolete_t info = __obsolete_of_type(this->type);
                if (info.found)
                {
                    string_t text = info.message.empty()? string_t() : (string_t(_T(": ")) + info.message);
                    this->__log(this, info.error? __c_t::obsolete_error : __c_t::obsolete_used, this->type, text);
                }
            }

            // T? of a reference is the type that can be null, it is the type.
            if (__nullable && this->type != nullptr
                    && (can_be_null(this->type) || is_generic_param(this->type)))
            {
                this->nullable = true;
            }
            // T? is Nullable<T>.
            else if (__nullable && this->type != nullptr)
            {
                type_collection_t types = { typex_t(this->type) };
                xtype_collection_t xtypes(types);

                this->type = context.assembly.types.new_generic_type(
                    __XPool.get_nullable_type(), xtypes, nullptr
                );
            }
        }

        return true;
    }

    // Resolves the type now.
    void general_type_name_ast_node_t::resolve(ast_walk_context_t & context)
    {
        if (this->type != nullptr)
            return;

        // The arguments of the generic types are known first.
        for (name_unit_t * unit : this->units)
        {
            if (unit == nullptr || unit->args == nullptr)
                continue;

            for (generic_arg_t * arg : *unit->args)
            {
                if (arg != nullptr && arg->type_name != nullptr)
                    arg->type_name->resolve(context);
            }
        }

        this->__walk_confirm(context);
    }

    class __generic_param_types_t
    {
    public:

        // Fill generic type map.
        template<typename _entity_t>
        void fill_by_generic(_entity_t * entity)
        {
            _A(entity != nullptr);
            __fill(entity->template_, entity->args, entity->host_type);
        }

        // Fill generic type map.
        template<typename _entity_t>
        void fill_by_general(_entity_t * entity)
        {
            _A(entity != nullptr);
            type_t * host_type = entity->host_type;

            if (is_generic(host_type))
                fill_by_generic((generic_type_t *)host_type);
        }

        // Returns type of specified name.
        type_t * get_type(name_t name)
        {
            auto it = __type_map.find(name);
            if (it == std::end(__type_map))
                return nullptr;

            return it->second;
        }

        // Transform type.
        type_t * get_type(type_t * type)
        {
            return transform_type(type, [this](name_t name) { return this->get_type(name); });
        }

    private:

        std::map<name_t, type_t *> __type_map;

        // Fill generic type map.
        void __fill(general_type_t * type, type_collection_t & types, type_t * host_type)
        {
            _A(type != nullptr);
            _A(types.size() >= type->params_count());

            __fill(type->params, types, host_type);
        }

        // Fill generic type map.
        void __fill(method_t * method, type_collection_t & types, type_t * host_type)
        {
            _A(method != nullptr);
            _A(types.size() >= method->generic_param_count());

            __fill(method->generic_params, types, host_type);
        }

        void __fill(generic_params_t * params, type_collection_t & types, type_t * host_type)
        {
            _A(params != nullptr);

            int index = 0;
            for (generic_param_t * gp : *params)
            {
                type_t * type = types[index++];
                __type_map[gp->name] = type;
            }

            if (host_type != nullptr && is_generic(host_type))
                fill_by_generic((generic_type_t *)host_type);
        }
    };

    // Returns whether the type is, or is made of, a param of an alias (a type that is not known yet).
    static bool __has_type_def_param(type_t * type)
    {
        for (; type != nullptr; type = type->host_type)
        {
            switch (type->this_gtype())
            {
                case gtype_t::type_def_param:
                    return true;

                case gtype_t::array:
                    if (__has_type_def_param(((array_type_t *)type)->element_type))
                        return true;
                    break;

                case gtype_t::generic:
                    for (type_t * arg : ((generic_type_t *)type)->args)
                    {
                        if (__has_type_def_param(arg))
                            return true;
                    }
                    break;

                default:
                    break;
            }
        }

        return false;
    }

    // The range of the values of a generic param that is a constant, by its type.
    static void __value_range_of_param(generic_param_t * param, int64_t & low, int64_t & high)
    {
        type_t * value_type = to_type(param->value_type_name);
        vtype_t vtype = value_type == nullptr? vtype_t::__unknown__ : value_type->this_vtype();

        if (vtype == vtype_t::bool_)
        {
            low = 0, high = 1;
            return;
        }

        int bits = (int)get_vtype_size(vtype) * 8;
        if (bits <= 0 || bits > 64)
        {
            low = INT64_MIN / 4, high = INT64_MAX / 4;
            return;
        }

        if (is_unsigned_vtype(vtype))
            low = 0, high = bits >= 63? INT64_MAX / 4 : ((int64_t)1 << bits) - 1;
        else
            low = bits >= 63? INT64_MIN / 4 : -((int64_t)1 << (bits - 1)), high = bits >= 63? INT64_MAX / 4 : ((int64_t)1 << (bits - 1)) - 1;
    }

    static value_constraint_t * __value_constraint_of(ast_context_t & cctx, ast_walk_context_t & wctx, method_t * method);
    static value_constraint_t * __value_constraint_of(ast_context_t & cctx, ast_walk_context_t & wctx, general_type_t * type);

    // Builds the condition on the values of the generic params that are constants (where N >= 0 and N <= 100, where N % M == 0) from the expressions of
    // the where clauses: the names of the params that are constants, the constants (that the compiler calculates), the operators of numbers, of
    // comparison and of logic. The where clauses of a declaration are joined by and.
    class __value_constraint_builder_t
    {
    public:
        __value_constraint_builder_t(ast_context_t & cctx, ast_walk_context_t & wctx, generic_params_t * params)
            : __cctx(cctx), __wctx(wctx), __params(params)
        { }

        // The condition; null when there is none, or when one of the expressions is not valid (it is told).
        value_constraint_t * build(generic_constraints_t * constraints)
        {
            if (constraints == nullptr)
                return nullptr;

            __result = nullptr;
            int root = -1;

            for (generic_constraint_t * constraint : *constraints)
            {
                if (constraint->value_expression == nullptr)
                    continue;

                if (__result == nullptr)
                    __result = __XPool.new_obj<value_constraint_t>();

                __element = constraint;
                int node = __build(constraint->value_expression, true);
                if (node == -3)
                    continue;

                if (node < 0)
                    return nullptr;

                root = root < 0? node : __result->add_binary(operator_t::logic_and, root, node);
                __result->text += (__result->text.empty()? string_t() : string_t(_T(" and "))) + _str(constraint->value_expression);
                __first = __first == nullptr? constraint : __first;
            }

            if (root < 0)
                return nullptr;

            __warn_unsatisfiable();
            return __result;
        }

        // The name of a condition: `Rules.Small<N>` -> the qualifier (Rules), the last unit (Small<N>); false when it is not one.
        static bool condition_name_of(expression_t * exp, std::vector<name_t> & qualifier, name_unit_expression_t *& last,
                                      generic_args_t ** outer_args = nullptr)
        {
            return __condition_name_of(exp, qualifier, last, outer_args);
        }

    private:
        ast_context_t &         __cctx;
        ast_walk_context_t &    __wctx;
        generic_params_t *      __params;
        value_constraint_t *    __result = nullptr;
        generic_constraint_t *  __element = nullptr;
        generic_constraint_t *  __first = nullptr;

        // No values satisfy the condition: a mistake (where N > 5 and N < 3). It is told only when it is proved.
        void __warn_unsatisfiable()
        {
            if (__result == nullptr || __result->empty() || __params == nullptr || __first == nullptr)
                return;

            value_proof_t proof;
            std::vector<value_proof_t::var_t> vars;

            for (generic_param_t * param : *__params)
            {
                if (!param->is_value())
                {
                    vars.push_back(nullptr);
                    continue;
                }

                int64_t low, high;
                __value_range_of_param(param, low, high);

                proof.set_range(param, low, high);
                vars.push_back(param);
            }

            proof.add_fact(__result, vars);
            if (proof.contradicts())
                ast_log(__cctx, __first, __c_t::generic_value_constraint_unsatisfiable, __result->text);
        }

        int __invalid(expression_t * exp)
        {
            ast_log(__cctx, __element, __c_t::generic_value_constraint_invalid, exp == nullptr? string_t(_T("?")) : _str(exp));
            return -1;
        }

        // The index of the param that has the name; -1 when the param is a type or there is none.
        int __param_index(name_t name)
        {
            if (__params == nullptr)
                return -1;

            int index = 0;
            for (generic_param_t * param : *__params)
            {
                if (param->name == name)
                    return param->is_value()? index : -1;

                index++;
            }

            return -1;
        }

        // Returns whether the expression has the name of a param of the declaration.
        bool __has_param(expression_t * exp)
        {
            if (exp == nullptr)
                return false;

            // A named condition: it is built from its definition, not calculated.
            if (exp->this_family() == expression_family_t::name_unit && ((name_unit_expression_t *)exp)->generic_args_count() > 0)
                return true;

            if (exp->this_family() == expression_family_t::name)
            {
                name_expression_t * name_exp = (name_expression_t *)exp;
                if (name_exp->expression_type == name_expression_type_t::generic_value)
                    return true;

                if (__params != nullptr)
                {
                    for (generic_param_t * param : *__params)
                    {
                        if (param->name == name_exp->name)
                            return true;
                    }
                }

                return false;
            }

            for (size_t k = 0, count = exp->expression_count(); k < count; k++)
            {
                if (__has_param(exp->expression_at(k)))
                    return true;
            }

            return false;
        }

        // The generic arguments of a name of a condition (Rules.Small<N>, Small<N>): the qualifier (the names before the last), the last name, its arguments.
        // False when the expression is not one.
        static bool __condition_name_of(expression_t * exp, std::vector<name_t> & qualifier, name_unit_expression_t *& last,
                                        generic_args_t ** outer_args = nullptr)
        {
            if (exp->this_family() == expression_family_t::name_unit)
            {
                last = (name_unit_expression_t *)exp;
                return last->generic_args_count() > 0;
            }

            if (exp->this_family() != expression_family_t::binary || ((binary_expression_t *)exp)->op() != operator_t::member_point)
                return false;

            expression_t * right = exp->expression_at(1);
            if (right == nullptr || right->this_family() != expression_family_t::name_unit)
                return false;

            last = (name_unit_expression_t *)right;
            if (last->generic_args_count() == 0)
                return false;

            // The names before: A.B.
            std::function<bool(expression_t *)> collect = [&](expression_t * left) -> bool {
                if (left == nullptr)
                    return false;

                if (left->this_family() == expression_family_t::name || left->this_family() == expression_family_t::name_unit)
                {
                    // The arguments of the host: Outer<A>.Rule<B> (they come first, before the arguments of the definition).
                    if (left->this_family() == expression_family_t::name_unit && ((name_unit_expression_t *)left)->generic_args_count() > 0)
                    {
                        if (outer_args == nullptr || left != exp->expression_at(0))
                            return false;

                        *outer_args = ((name_unit_expression_t *)left)->generic_args;
                    }

                    qualifier.push_back(((name_expression_t *)left)->name);
                    return true;
                }

                if (left->this_family() == expression_family_t::binary && ((binary_expression_t *)left)->op() == operator_t::member_point)
                {
                    expression_t * name = left->expression_at(1);
                    if (!collect(left->expression_at(0)) || name == nullptr
                            || (name->this_family() != expression_family_t::name && name->this_family() != expression_family_t::name_unit))
                        return false;

                    qualifier.push_back(((name_expression_t *)name)->name);
                    return true;
                }

                return false;
            };

            return collect(exp->expression_at(0));
        }

        // The node of the argument of a name of a condition: a constant, a param of the declaration, an expression of them.
        int __argument_node(generic_arg_t * arg, expression_t * whole)
        {
            if (arg->value_expression != nullptr)
                return __build(arg->value_expression);

            type_name_t * type_name = arg->type_name;
            if (type_name == nullptr)
                return __invalid(whole);

            // A constant that was read as it is (1, -1): the type of it has the value.
            if (type_name->type != nullptr && type_name->type->this_gtype() == gtype_t::const_value)
                return __result->add_constant(((const_value_type_t *)type_name->type)->value);

            general_type_name_t * general = dynamic_cast<general_type_name_t *>(type_name);
            if (general == nullptr || general->units.empty() || general->nullable || general->global_type != global_type_t::__default__)
                return __invalid(whole);

            // N: a param of the declaration; Limit, Color.Red, Config.Limit: a constant.
            if (general->units.size() == 1 && general->units[0]->args == nullptr)
            {
                int index = __param_index(general->units[0]->name);
                if (index >= 0)
                    return __result->add_param(index);
            }

            expression_t * exp = nullptr;
            for (name_unit_t * unit : general->units)
            {
                if (unit == nullptr || unit->args != nullptr)
                    return __invalid(whole);

                expression_t * name_exp = __XPool.new_obj<name_expression_t>(unit->name);
                exp = exp == nullptr? name_exp : (expression_t *)__XPool.new_obj<binary_expression_t>(operator_t::member_point, exp, name_exp);
            }

            return __build(exp);
        }

        // A name of a condition: `where Rules.Small<N, M>` is the condition of the where clause of the generic method (or type) Small, with its params replaced by
        // the arguments, in the order. -2: the expression is not a name of a condition. A condition of types (T : Base) is a clause of its own.
        int __named(expression_t * exp, bool alone)
        {
            std::vector<name_t> qualifier;
            name_unit_expression_t * last = nullptr;
            generic_args_t * outer_args = nullptr;
            if (!__condition_name_of(exp, qualifier, last, &outer_args))
                return -2;

            generic_args_t * generic_args = last->generic_args;
            size_t count = last->generic_args_count();

            condition_definition_t found = find_condition_definition(__cctx, __wctx, qualifier, last->name, count, outer_args != nullptr? outer_args->size() : 0);
            if (found.count != 1)
            {
                ast_log(__cctx, __element, __c_t::generic_condition_unknown, _str(exp), found.count == 0? _T("it is not found") : _T("it is found more than once"));
                return -1;
            }

            generic_params_t * params = found.method != nullptr? found.method->generic_params : found.type->params;
            generic_constraints_t * constraints = found.method != nullptr? found.method->constraints : found.type->constraints;
            value_constraint_t * source = found.method != nullptr? __value_constraint_of(__cctx, __wctx, found.method)
                                                                 : __value_constraint_of(__cctx, __wctx, found.type);

            bool has_type_constraints = false;
            if (constraints != nullptr)
            {
                for (generic_constraint_t * constraint : *constraints)
                {
                    if (constraint->value_expression == nullptr)
                        has_type_constraints = true;
                }
            }

            if (source == nullptr && !has_type_constraints)
            {
                ast_log(__cctx, __element, __c_t::generic_condition_empty, _str(exp));
                return __result->add_constant(1);
            }

            if (has_type_constraints)
            {
                // A condition of types is a clause of its own: it is made of the constraints of the types (they are written in the walk of the constraints).
                if (!alone)
                {
                    ast_log(__cctx, __element, __c_t::generic_condition_not_value, _str(exp));
                    return -1;
                }

                if (source == nullptr)
                    return -3;
            }

            // The nodes of the arguments, for the params that are constants (the arguments of the params that are types tell nothing here).
            std::vector<int> arg_nodes(count, -1);
            for (size_t k = 0; k < count; k++)
            {
                generic_param_t * param = params != nullptr && k < params->size()? (*params)[k] : nullptr;
                if (param == nullptr || !param->is_value())
                    continue;

                int node = __argument_node((*generic_args)[k], exp);
                if (node < 0)
                    return -1;

                arg_nodes[k] = node;
            }

            // The nodes of the condition, with the params replaced by the nodes of the arguments.
            std::vector<int> mapped(source->nodes.size(), -1);
            for (size_t k = 0; k < source->nodes.size(); k++)
            {
                const value_constraint_node_t & node = source->nodes[k];
                switch (node.kind)
                {
                    case value_constraint_node_t::kind_t::constant:
                        mapped[k] = __result->add_constant(node.value);
                        break;

                    case value_constraint_node_t::kind_t::param:
                        if (node.param < 0 || (size_t)node.param >= arg_nodes.size() || arg_nodes[node.param] < 0)
                            return __invalid(exp);

                        mapped[k] = arg_nodes[node.param];
                        break;

                    case value_constraint_node_t::kind_t::unary:
                        mapped[k] = __result->add_unary(node.op, mapped[node.left]);
                        break;

                    case value_constraint_node_t::kind_t::binary:
                        mapped[k] = __result->add_binary(node.op, mapped[node.left], mapped[node.right]);
                        break;
                }
            }

            return mapped.empty()? __invalid(exp) : mapped.back();
        }

        int __build(expression_t * exp, bool alone = false)
        {
            if (exp == nullptr)
                return __invalid(exp);

            int named = __named(exp, alone);
            if (named != -2)
                return named;

            // (N >= 0)
            if (exp->this_family() == expression_family_t::expressions && exp->expression_count() == 1)
                return __build(exp->expression_at(0));

            // A part that has no param is a constant: the compiler calculates it (a literal, a const, an item of an enum, an expression of them).
            if (!__has_param(exp))
            {
                if (!exp->walked)
                    walk_expression(__cctx, __wctx, exp);

                cvalue_t value = exp->execute();
                if (is_nan(value) || !is_number(value))
                    return __invalid(exp);

                return __result->add_constant((int64_t)value);
            }

            switch (exp->this_family())
            {
                case expression_family_t::name: {
                    name_expression_t * name_exp = (name_expression_t *)exp;
                    int index = name_exp->expression_type == name_expression_type_t::generic_value?
                            __param_index(((generic_param_t *)name_exp->type)->name) : __param_index(name_exp->name);

                    return index < 0? __invalid(exp) : __result->add_param(index);
                }

                case expression_family_t::unitary: {
                    unitary_expression_t * unitary = (unitary_expression_t *)exp;
                    operator_t op = unitary->op();

                    if (op != operator_t::minus && op != operator_t::positive && op != operator_t::bit_not && op != operator_t::logic_not)
                        return __invalid(exp);

                    int operand = __build(unitary->exp());
                    return operand < 0? -1 : __result->add_unary(op, operand);
                }

                case expression_family_t::binary: {
                    binary_expression_t * binary = (binary_expression_t *)exp;
                    operator_t op = binary->op();

                    switch (op)
                    {
                        case operator_t::add: case operator_t::sub: case operator_t::mul: case operator_t::div: case operator_t::mod:
                        case operator_t::left_shift: case operator_t::right_shift:
                        case operator_t::bit_and: case operator_t::bit_or: case operator_t::bit_xor:
                        case operator_t::equal: case operator_t::not_equal: case operator_t::less: case operator_t::less_equal:
                        case operator_t::greater: case operator_t::greater_equal:
                        case operator_t::logic_and: case operator_t::logic_or:
                            break;

                        default:
                            return __invalid(exp);
                    }

                    int left = __build(binary->expression_at(0));
                    if (left < 0)
                        return -1;

                    int right = __build(binary->expression_at(1));
                    return right < 0? -1 : __result->add_binary(op, left, right);
                }

                default:
                    return __invalid(exp);
            }
        }
    };

    // The condition on the values of the generic params of a type or of a method: built when it is needed, once.
    static std::set<void *> __value_constraints_tried;

    static value_constraint_t * __value_constraint_of(ast_context_t & cctx, ast_walk_context_t & wctx, general_type_t * type)
    {
        if (type->value_constraint == nullptr && type->constraints != nullptr && set_insert(__value_constraints_tried, (void *)type))
        {
            __value_constraint_builder_t builder(cctx, wctx, type->params);
            type->value_constraint = builder.build(type->constraints);
        }

        return type->value_constraint;
    }

    static value_constraint_t * __value_constraint_of(ast_context_t & cctx, ast_walk_context_t & wctx, method_t * method)
    {
        if (method->value_constraint == nullptr && method->constraints != nullptr && set_insert(__value_constraints_tried, (void *)method))
        {
            __value_constraint_builder_t builder(cctx, wctx, method->generic_params);
            method->value_constraint = builder.build(method->constraints);
        }

        return method->value_constraint;
    }

    template<typename _entity_t, typename _code_element_t>
    class __check_generic_constraints_t
    {
        typedef generic_constraint_ttype_t __f_t;

    public:

        __check_generic_constraints_t(ast_context_t & cctx, ast_walk_context_t & wctx,
                        _entity_t * entity, _code_element_t * code_element)
            : __cctx(cctx), __wctx(wctx), __entity(entity), __code_element(code_element)
        {
            _A(entity != nullptr);
        }

        // Check constraints.
        bool check()
        {
            bool values_ok = __check_value_constraint();

            generic_constraints_t * constraints = __entity->template_->constraints;
            if (constraints == nullptr)
                return __check_core_constraints() && values_ok;

            __param_types.fill_by_generic(__entity);

            bool ret = values_ok;
            for (generic_constraint_t * constraint : *constraints)
            {
                if (constraint->value_expression != nullptr)     // A condition on values: not about a type.
                    continue;

                if (!__check(constraint))
                    ret = false;
            }

            return ret;
        }

    private:

        // The values of the arguments that are constants satisfy the condition on the values of the params (where N >= 0 and N <= 100).
        bool __check_value_constraint()
        {
            value_constraint_t * constraint = __value_constraint_of(__cctx, __wctx, __entity->template_);

            // An argument that is an expression of params (N + 1) fits the type of its param.
            bool ranges_ok = __check_expr_ranges();

            if (constraint == nullptr || constraint->empty())
                return ranges_ok;

            std::vector<int64_t> values(__entity->args.size(), 0);
            std::vector<value_proof_t::arg_t> proof_args(__entity->args.size());
            bool has_vars = false;

            for (size_t k = 0; k < __entity->args.size(); k++)
            {
                type_t * arg = (type_t *)__entity->args[k];
                if (arg == nullptr)
                    return true;

                if (arg->this_gtype() == gtype_t::const_value)
                {
                    values[k] = ((const_value_type_t *)arg)->value;
                    proof_args[k].value = values[k];
                }
                else if (arg->this_gtype() == gtype_t::generic_param && ((generic_param_t *)arg)->is_value())
                {
                    // A param of the declaration that has this instance: the conditions of the declaration are the facts.
                    proof_args[k].is_var = true;
                    proof_args[k].var = arg;
                    has_vars = true;
                }
                else if (arg->this_gtype() == gtype_t::const_expr)
                {
                    // An expression of the params of the declaration (N + 1).
                    const_expr_type_t * expr = (const_expr_type_t *)arg;
                    proof_args[k].nodes = expr->nodes;

                    for (type_t * param : expr->params)
                        proof_args[k].vars.push_back(param);

                    has_vars = true;
                }
            }

            if (has_vars)
                return __prove_value_constraint(constraint, proof_args) && ranges_ok;

            if (constraint->is_satisfied(values))
                return true;

            this->__log(__c_t::generic_value_constraint_violated, __entity, constraint->text);
            return false;
        }

        static generic_param_t * __param_at(general_type_t * type, size_t index)
        {
            return index < type->params_count()? type->param_at(index) : nullptr;
        }

        static generic_param_t * __param_at(method_t * method, size_t index)
        {
            return method->generic_params != nullptr && index < method->generic_params->size()? (*method->generic_params)[index] : nullptr;
        }

        // The value of an argument that is an expression of the params (N + 1) fits the type of the param that it is for (it is told by the conditions of
        // the declaration that has the instance).
        bool __check_expr_ranges()
        {
            auto * template_ = __entity->template_;
            bool ok = true;

            for (size_t k = 0; k < __entity->args.size(); k++)
            {
                type_t * arg = (type_t *)__entity->args[k];
                generic_param_t * param = __param_at(template_, k);
                if (arg == nullptr || param == nullptr || arg->this_gtype() != gtype_t::const_expr)
                    continue;

                const_expr_type_t * expr = (const_expr_type_t *)arg;
                int64_t low, high;
                __value_range_of_param(param, low, high);

                // low <= expr and expr <= high, over the params of the expression (they are the params 0, 1, ... of the condition).
                value_constraint_t * range = __XPool.new_obj<value_constraint_t>();
                range->nodes = expr->nodes;

                int root = (int)range->nodes.size() - 1;
                int lo_node = range->add_binary(operator_t::greater_equal, root, range->add_constant(low));
                int hi_node = range->add_binary(operator_t::less_equal, root, range->add_constant(high));
                range->add_binary(operator_t::logic_and, lo_node, hi_node);
                range->text = expr->text + _T(" fits the type of ") + _str(param->name);

                std::vector<value_proof_t::arg_t> args(expr->params.size());
                for (size_t p = 0; p < expr->params.size(); p++)
                    args[p].is_var = true, args[p].var = expr->params[p];

                if (!__prove_value_constraint(range, args))
                    ok = false;
            }

            return ok;
        }

        // The range of the values of a param by its type.
        static void __range_of(generic_param_t * param, int64_t & low, int64_t & high)
        {
            __value_range_of_param(param, low, high);
        }

        // The facts: the conditions of the declarations that have the code that has the instance (the method, the type, the types that have it).
        void __add_facts(value_proof_t & proof, generic_params_t * params, value_constraint_t * constraint)
        {
            if (params == nullptr)
                return;

            std::vector<value_proof_t::var_t> vars;
            for (generic_param_t * param : *params)
            {
                if (!param->is_value())
                {
                    vars.push_back(nullptr);
                    continue;
                }

                int64_t low, high;
                __range_of(param, low, high);

                proof.set_name(param, _str(param->name));
                proof.set_range(param, low, high);
                vars.push_back(param);
            }

            proof.add_fact(constraint, vars);
        }

        // The condition holds for arguments that are params of the declarations that have the instance.
        bool __prove_value_constraint(value_constraint_t * constraint, const std::vector<value_proof_t::arg_t> & args)
        {
            value_proof_t proof;

            if (method_t * method = __wctx.current_method())
                __add_facts(proof, method->generic_params, __value_constraint_of(__cctx, __wctx, method));

            for (type_t * type = __wctx.current_type(); type != nullptr; type = type->host_type)
            {
                if (type->this_gtype() == gtype_t::general)
                    __add_facts(proof, ((general_type_t *)type)->params, __value_constraint_of(__cctx, __wctx, (general_type_t *)type));
            }

            string_t reason;
            if (proof.prove(constraint, args, &reason))
                return true;

            this->__log(__c_t::generic_value_constraint_unproven, __entity, constraint->text, reason);
            return false;
        }

        ast_walk_context_t &    __wctx;
        ast_context_t &         __cctx;
        _entity_t *             __entity;
        _code_element_t *       __code_element;

        __generic_param_types_t __param_types;

        #define __LogAndRet(_code, _args ...)    do {                                   \
                this->__log(__c_t::_code, ##_args);                                     \
                return false;                                                           \
            } while (false)

        // The constraints of the types of the core are not kept by the assemblies: the argument of Ptr<T>
        // is an unmanaged type.
        bool __check_core_constraints()
        {
            if constexpr (std::is_same<_entity_t, generic_type_t>::value)
            {
                if (__entity->template_ != __XPool.get_tptr_type())
                    return true;

                bool ret = true;
                for (type_t * arg : __entity->args)
                {
                    if (arg != nullptr && !__is_unmanaged(arg))
                    {
                        this->__log(__c_t::constraint_expect_unmanaged_type, arg, _T("T"), __entity);
                        ret = false;
                    }
                }

                return ret;
            }

            return true;
        }

        bool __check(generic_constraint_t * constraint)
        {
            name_t name = constraint->param_name;
            type_t * type = __param_types.get_type(name);

            // The argument is a param of an alias: it is any type, the constraints that the alias has are those of the
            // places where it is used (see the analysis of the alias), and they are checked where the alias is used.
            if (__has_type_def_param(type))
                return true;

            // Check type compatible.
            {
                for (type_name_t * type_name : constraint->type_names)
                {
                    type_t * type0 = __param_types.get_type(type_name->type);
                    if (type0 == nullptr || __has_type_def_param(type0))
                        continue;

                    if (is_struct(type0))
                        __LogAndRet(constraint_invalid_type, type0);

                    if (!__is_type_compatible(type, type0))
                        __LogAndRet(constraint_no_implicit_conversion, type, name, __entity, type0);
                }
            }

            // Check cttype 
            {
                if (bit_has_flag(constraint->cttype, __f_t::class_) && !__is_ref_type(type))
                    __LogAndRet(constraint_expect_reference_type, type, name, __entity);

                if (bit_has_flag(constraint->cttype, __f_t::struct_) && !__is_value_type(type))
                    __LogAndRet(constraint_expect_value_type, type, name, __entity);

                if (bit_has_flag(constraint->cttype, __f_t::new_) &&
                    !__has_public_default_constructor(type))
                    __LogAndRet(constraint_expect_public_parameterless_constructor, type, name,
                                                                                __entity);

                if (bit_has_flag(constraint->cttype, __f_t::unmanaged_) && !__is_unmanaged(type))
                    __LogAndRet(constraint_expect_unmanaged_type, type, name, __entity);
            }

            return true;
        }

        // Returns whether it's an unmanaged type: a generic param is, when it has the constraint.
        bool __is_unmanaged(type_t * type)
        {
            // The params are looked for in the fields of a generic struct too (Pair<T> where T is unmanaged).
            std::function<bool (type_t *)> param_is_unmanaged = [this](type_t * param) {
                generic_constraint_t * constraint = __search_constraint(((generic_param_t *)param)->name);
                return constraint != nullptr && bit_has_flag(constraint->cttype, __f_t::unmanaged_);
            };

            return is_unmanaged(type, &param_is_unmanaged);
        }

        bool __is_type_compatible(type_t * from_type, type_t * to_type)
        {
            if (is_generic_param(from_type))
            {
                generic_param_t * gp = (generic_param_t *)from_type;
                generic_constraint_t * constraint = __search_constraint(gp->name);

                if (constraint == nullptr)
                    return false;

                for (type_name_t * type_name : constraint->type_names)
                {
                    type_t * type0 = type_name->type;
                    _A(type0 != nullptr);

                    if (is_type_compatible(type0, to_type))
                        return true;
                }

                return false;
            }

            return is_type_compatible(from_type, to_type);
        }

        // Returns whether it's a reference type.
        bool __is_ref_type(type_t * type)
        {
            if (is_generic_param(type))
            {
                generic_param_t * gp = (generic_param_t *)type;
                generic_constraint_t * constraint = __search_constraint(gp->name);

                if (constraint == nullptr)
                    return false;

                if (bit_has_flag(constraint->cttype, __f_t::class_))
                    return true;

                for (type_name_t * type_name : constraint->type_names)
                {
                    type_t * type0 = type_name->type;
                    _A(type0 != nullptr);

                    if (type0 == __XPool.get_enum_type() || type0 == __XPool.get_object_type())
                        continue;

                    if (is_class(type0))
                        return true;
                }

                return false;
            }

            // A string is a reference, although it is a number of the runtime.
            return is_ref_type(type) || type->this_vtype() == vtype_t::string_ || type == __XPool.get_string_type();
        }

        // Returns whether it's a value type.
        bool __is_value_type(type_t * type)
        {
            return !__is_ref_type(type);
        }

        // Returns whether a type has public default constructor.
        bool __has_public_default_constructor(type_t * type)
        {
            if (is_generic_param(type))
            {
                generic_param_t * gp = (generic_param_t *)type;
                generic_constraint_t * constraint = __search_constraint(gp->name);

                return constraint != nullptr && bit_has_flag(constraint->cttype, __f_t::new_);
            }

            return (is_class(type) || is_struct(type)) && has_public_default_constructor(type);
        }

        // Search constraint by name.
        generic_constraint_t * __search_constraint(name_t name)
        {
            // Search method
            {
                // There is no method when it is the constraint of a type: where T : C<T>.
                method_t * method = to_general(__wctx.current_method());
                generic_constraint_t * constraint = method != nullptr?
                            __search_constraint(method->constraints, name) : nullptr;

                if (constraint != nullptr)
                    return constraint;
            }

            // Search type
            {
                general_type_t * type = _M(general_type_t *, to_general(__wctx.current_type()));
                for (; type != nullptr; type = _M(general_type_t *, to_general(type->host_type)))
                {
                    generic_constraint_t * constraint = __search_constraint(type->constraints, name);

                    if (constraint != nullptr)
                        return constraint;
                }
            }

            return nullptr;
        }

        // Search constraint by name.
        generic_constraint_t * __search_constraint(generic_constraints_t * constraints, name_t name)
        {
            if (constraints == nullptr)
                return nullptr;

            for (generic_constraint_t * constraint : *constraints)
            {
                if (constraint->value_expression != nullptr)     // A condition on values: not about a type.
                    continue;

                if (constraint->param_name == name)
                    return constraint;
            }

            return nullptr;
        }

        // Output and record logs.
        template<typename ... _args_t>
        void __log(common_log_code_t code, _args_t ... args)
        {
            ast_log(__cctx, __code_element, code, std::forward<_args_t>(args) ...);
        }

        #undef __LogAndRet
    };

    template<typename _entity_t, typename _code_element_t>
    bool __check_generic_constraints(ast_context_t & cctx, ast_walk_context_t & wctx,
                        _entity_t * entity, _code_element_t * code_element)
    {
        __check_generic_constraints_t c(cctx, wctx, entity, code_element);
        return c.check();
    }

    // Walks analysis step.
    bool general_type_name_ast_node_t::__walk_analysis(ast_walk_context_t & context)
   {
        type_t * type = this->type;

        if (type == nullptr)
            return true;

        // Check access modifier.
        this->__check_access(context, type, (general_type_name_t *)this);

        // The default values of the params are those of a delegate type, they are constants: Delegate<Int32, Int32 a = 2>.
        if (!this->item_defaults.empty())
        {
            if (!is_generic(type) || ((generic_type_t *)type)->template_ != __XPool.get_delegate_type())
            {
                this->__log(this, __c_t::delegate_type_default_error,
                            _T("only the params of a delegate type (Delegate<..>, Func<..>, Action<..>) have default values"));
            }
            else
            {
                for (expression_t * exp : this->item_defaults)
                {
                    if (exp == nullptr)
                        continue;

                    try
                    {
                        if (is_nan(this->__execute_expression(exp)))
                            this->__log(exp, __c_t::delegate_type_default_error, _T("the default value of a param is not a constant"));
                    }
                    catch (logic_error_t<expression_execute_error_code_t> & e)
                    {
                        this->__log(exp, __c_t::delegate_type_default_error, e.get_message());
                    }
                }
            }
        }

        // Check 
        if (is_generic(type))
        {
            generic_type_t * generic_type = (generic_type_t *)type;
            __check_generic_constraints(this->__context, context, generic_type, this);

            // The arguments that can be null (Box<String?>), and the constraints notnull.
            if (nullable_directive_seen)
            {
                check_nullable_constraints((general_type_name_t *)this, this,
                                           this->__context.logger);
            }
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // name_unit

    // Sets name.
    void name_unit_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__assign_name(this->name, name, el, _T("type"));
    }

    // Commits this node.
    void name_unit_ast_node_t::on_commit()
    {
        this->args = __to_eobject<generic_args_t *>(__generic_args__);
    }

    // Returns this eobject.
    name_unit_t * name_unit_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool name_unit_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_empty(this->name, this, __c_t::name_empty, _T("type name unit"));

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // array_type_name

    // Commits this node.
    void array_type_name_ast_node_t::on_commit()
    {
        this->transform_child_to(__dimensions__, this->dimensions);

        this->element_type_name = __to_eobject<type_name_t *>(__element_type_name__);
    }

    // Returns this eobject.
    type_name_t * array_type_name_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool array_type_name_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                this->__check_empty(this->element_type_name, this,
                                    __c_t::type_name_missing, _T("array"));
                if (__super_t::on_walk(context, step, tag))
                {
                    this->__delay(context, walk_step_t::confirm);
                    return true;
                }

                return false;

            case walk_step_t::confirm:
                return __walk_confirm(context);

            default: return true;
        }
    }

    // Resolves the type now.
    void array_type_name_ast_node_t::resolve(ast_walk_context_t & context)
    {
        if (this->type != nullptr)
            return;

        if (this->element_type_name != nullptr)
            this->element_type_name->resolve(context);

        this->__walk_confirm(context);
    }

    // Int32[4][8]: the brackets that follow each other are the lengths of one type, written as in C: the first ones are the outermost (4 rows
    // of 8 items). The tree of the type name has the last brackets as its outermost node. Returns false when it is not an inline array;
    // the lengths are in the order that they are written, and the type name is the one of the items.
    static bool __split_inline_type_name(type_name_t * type_name, type_name_t *& item_type_name, std::vector<expression_t *> & exps)
    {
        array_type_name_t * node = dynamic_cast<array_type_name_t *>(type_name);
        if (!is_inline_array_type_name(node))
            return false;

        exps.clear();

        while (true)
        {
            exps.push_back(node->dimensions[0]);

            array_type_name_t * inner = dynamic_cast<array_type_name_t *>(node->element_type_name);
            if (inner == nullptr || !is_inline_array_type_name(inner))
                break;

            node = inner;
        }

        std::reverse(exps.begin(), exps.end());
        item_type_name = node->element_type_name;

        return item_type_name != nullptr;
    }

    // Walks confirm step.
    bool array_type_name_ast_node_t::__walk_confirm(ast_walk_context_t & context)
    {
        if (this->element_type_name == nullptr || this->type != nullptr)
            return true;

        // Int32[4]: the brackets have a length, the type is an inline array (see __make_inline_array_type).
        type_name_t * item_type_name = nullptr;
        std::vector<expression_t *> exps;

        if (__split_inline_type_name(this, item_type_name, exps))
        {
            item_type_name->resolve(context);
            type_t * item = to_type(item_type_name);

            std::vector<type_t *> lengths;
            if (item == nullptr || item->this_gtype() == gtype_t::unknown
                    || !this->__eval_inline_length_args(context, exps, lengths, this, _str(item_type_name), true))
            {
                this->type = unknown_type_t::instance();
                return true;
            }

            type_t * array_type = this->__make_inline_array_type(context, item, lengths, this, _str(item_type_name));
            this->type = array_type != nullptr? array_type : unknown_type_t::instance();

            return true;
        }

        this->type = __ascertain_type(context, (array_type_name_t *)this);
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // uncertain_type_name

    // Commits the node.
    void uncertain_type_name_ast_node_t::on_commit() { }

    // Returns this eobject.
    type_name_t * uncertain_type_name_ast_node_t::to_eobject()
    {
        return __new_obj<type_name_t>(uncertain_type_t::instance());
    }

    // Walks this node.
    bool uncertain_type_name_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // type_def_param

    // Sets name.
    void type_def_param_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__assign_name(this->name, name, el, _T("typedef param"));
    }

    // Sets if it's a extends type.
    void type_def_param_ast_node_t::set_extends(bool extends)
    {
        this->extends = extends;
    }

    // Commits this node.
    void type_def_param_ast_node_t::on_commit()
    {
        // Empty.
    }

    // Returns this eobject.
    type_def_param_t * type_def_param_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool type_def_param_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_name_empty(this->name, _T("typedef param"));

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // type_def_params

    // Commits this node.
    void type_def_params_ast_node_t::on_commit()
    {
        this->transform_child_to(__params__, *this);
    }

    // Returns this eobject.
    type_def_params_t * type_def_params_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool type_def_params_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // type_def

    // Sets name.
    void type_def_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__name_el = el;
        this->__assign_name(this->name, name, el, _T("typedef"));
    }

    // Commits this node.
    void type_def_ast_node_t::on_commit()
    {
        this->decorate   = __to_eobject<decorate_t *>(__decorate__);
        this->attributes = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                        (type_def_t *)this);
        this->type_name  = __to_eobject<type_name_t *>(__type_name__);
        this->params     = __to_eobject<type_def_params_t *>(__params__);
    }

    // Returns this eobject.
    type_def_t * type_def_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool type_def_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                if (__walk_default(context, step, tag))
                {
                    this->__delay(context, walk_step_t::analysis);
                    return true;
                }

                return false;

            case walk_step_t::analysis:
                return __walk_analysis(context);

            default: return true;
        }
    }

    // Walks default step.
    bool type_def_ast_node_t::__walk_default(ast_walk_context_t & context, int step, void * tag)
    {
        context.push(to_eobject());
        this->__layer = context.current_layer();

        this->namespace_ = context.current_namespace();

        this->__check_empty(this->name, this, __c_t::type_name_missing, _T("typedef"));

        const mname_t * ns = ns_to_full_name(context.current_namespace());

        type_def_t * type_def = to_eobject();
        bool in_type = context.current_type() != nullptr, in_method = context.current_method() != nullptr;

        // A typedef takes the access only.
        if (this->decorate != nullptr && !in_method)
        {
            const decorate_t & d = *this->decorate;
            const char_t * other = d.is_static? _T("static") : d.is_sealed? _T("sealed") : d.is_override? _T("override")
                : d.is_virtual? _T("virtual") : d.is_abstract? _T("abstract") : d.is_new? _T("new")
                : d.is_const? _T("const") : d.is_readonly? _T("readonly") : d.is_extern? _T("extern")
                : d.is_partial? _T("partial") : nullptr;

            if (other != nullptr)
            {
                this->__log(this, __c_t::type_def_modifier_invalid, other);
            }
            else if (!in_type && !al::in(d.access, access_value_t::public_, access_value_t::internal))
            {
                this->__log(this, __c_t::type_def_access_invalid);
            }
        }

        // A typedef in a method is the one of its block: it is not a member of anything.
        variable_region_t * region = in_method? context.current_region() : nullptr;
        if (region != nullptr)
        {
            if (region->find_same_type_def(type_def) != nullptr)
                this->__log(this, __c_t::type_def_defination_duplicate, type_def);
            else
                region->add_type_def(type_def);
        }
        else if (!context.assembly.types.append_type_def(to_sid(ns), type_def))
        {
            this->__log(this, __c_t::type_def_defination_duplicate, type_def);
        }

        if (in_method) // in a method, typedef statement.
        {
            if (this->decorate != nullptr)
                this->__log(this, __c_t::unexpected_type_def_decorate);

            if (this->attributes != nullptr)
                this->__log(this, __c_t::unexpected_type_def_attribute);
        }

        bool r = __super_t::on_walk(context, step, tag);
        context.pop();

        return r;
    }

    // Resolves the type that it names now, in the place where it is declared (the other names that it uses are
    // those of that place): the code that needs it before the walk gets to it, the base types of a class.
    type_t * type_def_ast_node_t::ensure_type(ast_walk_context_t & context)
    {
        if (this->type_name == nullptr)
            return nullptr;

        if (this->type_name->type != nullptr)
            return this->type_name->type;

        // Not walked yet: the place is not known.
        if (this->__layer == nullptr)
            return nullptr;

        // The alias is needed to know what it is.
        if (this->__resolving)
        {
            this->__log(__name_el != nullptr? (code_element_t *)__name_el : (code_element_t *)this,
                                                __c_t::type_def_circular, this->name);
            return nullptr;
        }

        this->__resolving = true;
        ast_walk_context_layer_t * saved = context.enter_layer(this->__layer);

        try
        {
            this->type_name->resolve(context);
        }
        catch (...)
        {
            context.leave_type_level(saved);
            this->__resolving = false;
            throw;
        }

        context.leave_type_level(saved);
        this->__resolving = false;

        return this->type_name->type;
    }

    // Returns whether the type is made of the param.
    static bool __type_uses_param(type_t * type, type_def_param_t * param)
    {
        for (; type != nullptr; type = type->host_type)
        {
            if (type == param)
                return true;

            switch (type->this_gtype())
            {
                case gtype_t::array:
                    if (__type_uses_param(((array_type_t *)type)->element_type, param))
                        return true;
                    break;

                case gtype_t::generic:
                    for (type_t * arg : ((generic_type_t *)type)->args)
                    {
                        if (__type_uses_param(arg, param))
                            return true;
                    }
                    break;

                default:
                    break;
            }
        }

        return false;
    }

    // What the places where a param of an alias is used ask of it: the constraints of the generic params that it is the
    // argument of, and where they come from.
    struct __param_requirement_t
    {
        uint32_t                                flags = 0;      // generic_constraint_ttype_t.
        std::map<uint32_t, string_t>            flag_origins;
        std::vector<std::pair<type_t *, string_t>>
                                                bases;          // The classes and the interfaces that it derives from.
    };

    typedef std::map<type_def_param_t *, __param_requirement_t> __param_requirements_t;

    // Collects the requirements of the params of an alias: for each generic type that the type is made of, the
    // constraints of its generic params whose arguments are params of the alias.
    static void __collect_param_requirements(type_t * type, __param_requirements_t & requirements)
    {
        typedef generic_constraint_ttype_t __f_t;

        for (; type != nullptr; type = type->host_type)
        {
            if (type->this_gtype() == gtype_t::array)
            {
                __collect_param_requirements(((array_type_t *)type)->element_type, requirements);
                continue;
            }

            if (type->this_gtype() != gtype_t::generic)
                continue;

            generic_type_t * generic = (generic_type_t *)type;
            general_type_t * template_ = generic->template_;

            for (type_t * arg : generic->args)
                __collect_param_requirements(arg, requirements);

            if (template_ == nullptr || template_->params == nullptr || template_->constraints == nullptr)
                continue;

            for (size_t index = 0; index < generic->args.size() && index < template_->params->size(); index++)
            {
                type_t * arg = generic->args[index];
                if (arg == nullptr || arg->this_gtype() != gtype_t::type_def_param)
                    continue;

                generic_param_t * param = (*template_->params)[index];
                string_t origin = _F(_T("%1%.%2%"), _str(template_->name), _str(param->name));

                for (generic_constraint_t * constraint : *template_->constraints)
                {
                    if (constraint->value_expression != nullptr)     // A condition on values: not about a type.
                        continue;

                    if (constraint->param_name != param->name)
                        continue;

                    __param_requirement_t & r = requirements[(type_def_param_t *)arg];

                    for (__f_t flag : { __f_t::class_, __f_t::struct_, __f_t::new_, __f_t::notnull_,
                                        __f_t::nullable_, __f_t::unmanaged_ })
                    {
                        if (bit_has_flag(constraint->cttype, flag) && (r.flags & (uint32_t)flag) == 0)
                        {
                            r.flags |= (uint32_t)flag;
                            r.flag_origins[(uint32_t)flag] = origin;
                        }
                    }

                    // The types of the constraint, with the arguments in place of the params: where T2 : T1.
                    for (type_name_t * type_name : constraint->type_names)
                    {
                        type_t * base = transform_type(type_name->type, [&](name_t name) -> type_t * {
                            for (size_t k = 0; k < generic->args.size() && k < template_->params->size(); k++)
                            {
                                if ((*template_->params)[k]->name == name)
                                    return generic->args[k];
                            }

                            return nullptr;
                        });

                        if (base != nullptr)
                            r.bases.push_back({ base, origin });
                    }
                }
            }
        }
    }

    // Returns what makes the requirements impossible to satisfy, an empty text if some type satisfies them.
    static string_t __requirement_conflict(const __param_requirement_t & r)
    {
        typedef generic_constraint_ttype_t __f_t;

        auto origin_of = [&](__f_t flag) {
            auto it = r.flag_origins.find((uint32_t)flag);
            return it == r.flag_origins.end()? string_t() : it->second;
        };

        bool is_value = (r.flags & ((uint32_t)__f_t::struct_ | (uint32_t)__f_t::unmanaged_)) != 0;
        bool is_ref   = (r.flags & (uint32_t)__f_t::class_) != 0;

        __f_t value_flag = (r.flags & (uint32_t)__f_t::struct_) != 0? __f_t::struct_ : __f_t::unmanaged_;
        const char_t * value_word = value_flag == __f_t::struct_? _T("struct") : _T("unmanaged");

        // A value type is not a reference.
        if (is_value && is_ref)
        {
            return _F(_T("it must be a value type (%1%, by %2%) and a reference type (class, by %3%)"),
                      value_word, origin_of(value_flag), origin_of(__f_t::class_));
        }

        // The classes that it must derive from: the most derived one is the class that it is, if the others are its bases.
        std::pair<type_t *, string_t> most(nullptr, string_t());

        for (const auto & base : r.bases)
        {
            type_t * type = base.first;
            if (type == nullptr || !is_class(type) || type == __XPool.get_object_type()
                    || type == __XPool.get_enum_type())
                continue;

            if (is_value)
            {
                return _F(_T("it must be a value type (%1%, by %2%) and derive from the class \"%3%\" (by %4%)"),
                          value_word, origin_of(value_flag), _str(type), base.second);
            }

            if (most.first == nullptr || is_type_compatible(type, most.first))
            {
                most = base;
            }
            else if (!is_type_compatible(most.first, type))
            {
                return _F(_T("no type derives from both the classes \"%1%\" (by %2%) and \"%3%\" (by %4%)"),
                          _str(most.first), most.second, _str(type), base.second);
            }
        }

        // A class that is sealed is the only type that can be it: what else it must be has to be true of it.
        general_type_t * sealed = most.first != nullptr? _M(general_type_t *, to_general(most.first)) : nullptr;
        if (sealed != nullptr && sealed->is_sealed())
        {
            for (const auto & base : r.bases)
            {
                if (base.first != nullptr && base.first != most.first
                        && !is_type_compatible(most.first, base.first))
                {
                    return _F(_T("the class \"%1%\" (by %2%) is sealed and does not derive from \"%3%\" (by %4%)"),
                              _str(most.first), most.second, _str(base.first), base.second);
                }
            }

            if ((r.flags & (uint32_t)__f_t::new_) != 0 && !has_public_default_constructor(most.first))
            {
                return _F(_T("the class \"%1%\" (by %2%) is sealed and has no public parameterless constructor (by %3%)"),
                          _str(most.first), most.second, origin_of(__f_t::new_));
            }
        }

        return string_t();
    }

    // Walks analysis step.
    bool type_def_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        this->__check_member(context.current_type(), (type_def_t *)this, __name_el);

        code_element_t * name_el = __name_el != nullptr? (code_element_t *)__name_el : (code_element_t *)this;

        // Only the last param is a pack.
        if (this->params != nullptr)
        {
            for (size_t i = 0; i + 1 < this->params->size(); i++)
            {
                if ((*this->params)[i]->extends)
                {
                    this->__log(name_el, __c_t::type_def_pack_not_last, (*this->params)[i]->name, this->name);
                    break;
                }
            }
        }

        // The params have different names.
        if (this->params != nullptr)
        {
            for (size_t i = 0; i < this->params->size(); i++)
            {
                for (size_t j = 0; j < i; j++)
                {
                    if ((*this->params)[i]->name == (*this->params)[j]->name)
                    {
                        this->__log(name_el, __c_t::type_def_param_duplicate, this->name, (*this->params)[i]->name);
                        break;
                    }
                }
            }
        }

        // It has the name of a type that is declared in the same place.
        if (context.current_method() == nullptr)
        {
            const mname_t * ns = ns_to_full_name(context.current_namespace());
            type_t * host = context.current_type();

            if (type_t * clash = context.assembly.types.get_general_type(to_sid(ns), (sid_t)this->name,
                                                                         this->param_count(), host))
            {
                this->__log(name_el, __c_t::type_def_conflicts_with_type, this->name, clash);
            }
        }

        type_t * type = to_type(this->type_name);
        if (type == nullptr)
            return true;

        // The alias of a param is not a type that anyone can name.
        if (is_type_def_param(type))
        {
            this->__log(name_el, __c_t::type_def_target_is_param, ((type_def_param_t *)type)->name);
            return true;
        }

        // The params that the type that it names does not use.
        if (this->params != nullptr)
        {
            for (type_def_param_t * param : *this->params)
            {
                if (!__type_uses_param(type, param))
                    this->__log(name_el, __c_t::type_def_param_unused, param->name, this->name);
            }
        }

        // A param has the constraints of the places where it is used: they must not be in conflict.
        if (this->params != nullptr && this->params->size() > 0)
        {
            __param_requirements_t requirements;
            __collect_param_requirements(type, requirements);

            for (type_def_param_t * param : *this->params)
            {
                auto it = requirements.find(param);
                if (it == requirements.end())
                    continue;

                string_t conflict = __requirement_conflict(it->second);
                if (!conflict.empty())
                    this->__log(name_el, __c_t::type_def_constraint_conflict, param->name, this->name, conflict);
            }
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // type_of

    // Commits this node.
    void type_of_ast_node_t::on_commit()
    {
        this->type_name = __to_eobject<type_name_t *>(__type_name__);
    }

    // Returns this eobject.
    expression_t * type_of_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool type_of_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_empty(this->type_name, (ast_node_t *)this, __c_t::type_name_missing,
                                                                 _T("typeof"));
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // argument

    // Sets name.
    void argument_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__assign_name(this->name, name, el, _T("argument"));
    }

    // Sets argument type.
    void argument_ast_node_t::set_argument_type(param_type_t atype, __el_t * el)
    {
        this->__assign(this->atype, atype, el, _T("argument type"));
    }

    // Commits this node.
    void argument_ast_node_t::on_commit()
    {
        this->expression = __to_eobject<expression_t *>(__expression__);
        this->attributes = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                            (argument_t *)this);
    }

    // The argument was read as an assignment (Pack = 1 in an attribute): it is the named argument that has the value.
    void argument_ast_node_t::set_named_value(name_t name, expression_t * value)
    {
        this->name = name;
        this->name_type = argument_name_type_t::field;
        this->expression = value;

        // The node of the expression walks the value: the name of the field is not a variable.
        if (expression_ast_node_t * node = dynamic_cast<expression_ast_node_t *>(this->child_at(__expression__)))
            node->set_expression(value);
    }

    // Returns this eobject.
    argument_t * argument_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool argument_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (!__super_t::on_walk(context, step, tag))
            return false;

        this->__check_empty(this->expression, this, __c_t::argument_missing);

        typedef param_type_t t;
        if (this->atype == t::ref || this->atype == t::out)
        {
            // A variable, a field of an object (o.f), an element (a[i]), the result of a method that returns ref T (M()).
            bool is_member = this->expression != nullptr
                && this->expression->this_family() == expression_family_t::binary
                && ((binary_expression_t *)this->expression)->op() == operator_t::member_point;

            if (this->expression != nullptr
                    && this->expression->this_family() != expression_family_t::name
                    && this->expression->this_family() != expression_family_t::index
                    && this->expression->this_family() != expression_family_t::function
                    && !is_member)
            {
                this->__log(this, __c_t::argument_type_error, _title(this->atype));
            }
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // arguments

    // Commits this node.
    void arguments_ast_node_t::on_commit()
    {
        this->transform_child_to(__arguments__, *this);
    }

    // Walks this node.
    bool arguments_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    // Returns this eobject.
    arguments_t * arguments_ast_node_t::to_eobject()
    {
        return this;
    }

    ////////// ////////// ////////// ////////// //////////
    // cvalue

    // Walks this node.
    bool cvalue_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    // Returns this eobject.
    cvalue_t * cvalue_ast_node_t::to_eobject()
    {
        return this;
    }

    // Sets value.
    void cvalue_ast_node_t::set_value(const cvalue_t & value)
    {
        *(cvalue_t *)this = value;
    }

    // Sets value.
    void cvalue_ast_node_t::set_value(const token_data_t & data)
    {
        switch (data.value_type)
        {
            case cvalue_type_t::number:
                set_value(cvalue_t(*(tvalue_t *)data.value));
                break;

            case cvalue_type_t::string:
                set_value(cvalue_t((const char_t *)data.value, data.string_length != (size_t)-1?
                                data.string_length : al::strlen((const char_t *)data.value)));
                break;

            case cvalue_type_t::null:
                set_value(cvalue_t::null);
                break;
            
            default:
                break;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // decorate

    // Bit field wrapper.
    template<typename _getf_t, typename _setf_t>
    struct __bit_field_wrap_t
    {
        __bit_field_wrap_t(_getf_t getf, _setf_t setf) : __getf(getf), __setf(setf) { }

        _getf_t __getf;
        _setf_t __setf;

        typedef decltype(__getf()) __value_t;

        operator __value_t() const { return __getf(); }
        __value_t operator = (const __value_t & value) { __setf(value); return value; }
        bool operator == (const __value_t & value) const { return (__value_t)*this == value; }
        bool operator != (const __value_t & value) const { return !operator == (value); }
    };

    #define __BitField(obj, field)                                                      \
        __bit_field_wrap_t(                                                             \
                [this]() { return (obj)->field; },                                      \
                [this](auto value) { (obj)->field = value; }                            \
        )

    // Walks this node.
    bool decorate_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    // Sets access.
    void decorate_ast_node_t::set_access(access_value_t value, __el_t * el)
    {
        this->__assign(__BitField(this, access), value, el, _T("access"), true);
    }

    // Get access.
    access_value_t decorate_ast_node_t::get_access()
    {
        return this->access;
    }

    // Sets static.
    void decorate_ast_node_t::set_static(__el_t * el)
    {
        this->__assign(__BitField(this, is_static), true, el, _T("static"), true);
    }

    // Sets sealed.
    void decorate_ast_node_t::set_sealed(__el_t * el)
    {
        this->__assign(__BitField(this, is_sealed), true, el, _T("sealed"), true);
    }

    // Sets override.
    void decorate_ast_node_t::set_override(__el_t * el)
    {
        this->__assign(__BitField(this, is_override), true, el, _T("override"), true);
    }

    // Sets virtual.
    void decorate_ast_node_t::set_virtual(__el_t * el)
    {
        this->__assign(__BitField(this, is_virtual), true, el, _T("virtual"), true);
    }

    // Sets abstract.
    void decorate_ast_node_t::set_abstract(__el_t * el)
    {
        this->__assign(__BitField(this, is_abstract), true, el, _T("abstract"), true);
    }

    // Sets new.
    void decorate_ast_node_t::set_new(__el_t * el)
    {
        this->__assign(__BitField(this, is_new), true, el, _T("new"), true);
    }

    // Sets readonly.
    void decorate_ast_node_t::set_readonly(__el_t * el)
    {
        this->__assign(__BitField(this, is_readonly), true, el, _T("readonly"), true);
    }

    // Sets ref (ref struct).
    void decorate_ast_node_t::set_ref(__el_t * el)
    {
        this->__assign(__BitField(this, is_ref), true, el, _T("ref"), true);
    }

    // Sets required.
    void decorate_ast_node_t::set_required(__el_t * el)
    {
        this->__assign(__BitField(this, is_required), true, el, _T("required"), true);
    }

    // Sets constant.
    void decorate_ast_node_t::set_const(__el_t * el)
    {
        this->__assign(__BitField(this, is_const), true, el, _T("const"), true);
    }

    // Sets extern.
    void decorate_ast_node_t::set_extern(__el_t * el)
    {
        this->__assign(__BitField(this, is_extern), true, el, _T("extern"), true);
    }

    // Sets partial.
    void decorate_ast_node_t::set_partial(__el_t * el)
    {
        this->__assign(__BitField(this, is_partial), true, el, _T("partial"), true);
    }

    // Get decorate value.
    decorate_value_t decorate_ast_node_t::get_decorate()
    {
        return (decorate_value_t)*(decorate_t *)this;
    }

    // Commits this node.
    void decorate_ast_node_t::on_commit()
    {
        // Empty.
    }

    // Returns this eobject.
    decorate_t * decorate_ast_node_t::to_eobject()
    {
        return this;
    }

    ////////// ////////// ////////// ////////// //////////
    // statements

    // Commits this node.
    void statements_ast_node_t::on_commit()
    {
        this->transform_child_to(__statements__, *this);
    }

    // Returns this eobject.
    statements_t * statements_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool statements_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // method_body

    // Commits this node.
    void method_body_ast_node_t::on_commit()
    {
        this->transform_child_to(__statements__, this->statements);
    }

    // Returns this eobject.
    method_body_t * method_body_ast_node_t::to_eobject()
    {
        return this;
    }

    // The local functions of a block are defined before its statements are walked: a call before the declaration sees them.
    static void __predefine_local_functions(ast_walk_context_t & context, ast_node_t * node, int depth = 0)
    {
        if (node == nullptr || depth > 3)
            return;

        for (size_t index = 0, count = node->child_count(); index < count; index++)
        {
            ast_node_t * child = node->child_at(index);
            defination_st_ast_node_t * definition = dynamic_cast<defination_st_ast_node_t *>(child);

            if (definition != nullptr)
            {
                if (definition->is_local_function)
                    definition->predefine_local_function(context);
            }
            else if (child != nullptr && dynamic_cast<statement_t *>(child) == nullptr)
                __predefine_local_functions(context, child, depth + 1);
        }
    }

    // Walks this node.
    bool method_body_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                this->variable_region = context.current_region();
                __predefine_local_functions(context, this);
                if (__super_t::on_walk(context, step, tag))
                {
                    this->__delay(context, walk_step_t::post_analysis);
                    return true;
                }

                return false;

            case walk_step_t::post_analysis:
                return __walk_post_analysis(context);

            default: return true;
        }
    }

    // Walks post analysis step.
    bool method_body_ast_node_t::__walk_post_analysis(ast_walk_context_t & context)
    {
        typedef statement_exit_type_t       __exit_type_t;
        typedef enum_t<__exit_type_t>       __e_exit_type_t;

        statement_exit_type_context_t ctx;
        __e_exit_type_t exit_type = exit_type_of(ctx, &this->statements);

        // method_t * method = context.current_method();
        // _PF(_T("%1%: %2%"), method, _eflags(exit_type));

        if (exit_type.has(__exit_type_t::pass) || exit_type == __exit_type_t::none)
        {
            method_t * method = context.current_method();
            _A(method != nullptr);

            // A lambda that is not converted to a delegate, with no value to return, is void.
            if (method->is_lambda && method->lambda_no_value && method->type_name != nullptr
                    && method->type_name->type == uncertain_type_t::instance())
            {
                method->type_name->type = __XPool.get_internal_type(vtype_t::void_);
                if (method->variable != nullptr)
                    method->variable->reset_type();
            }

            if (method->type_name == nullptr || method->type_name->type == nullptr
                                             || is_void_type(method->type_name->type))
            {
                this->push_back(__new_obj<return_statement_t>());
            }
            else
            {
                this->__log(this, __c_t::method_no_return, method);
            }
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // expression

    // Appends token.
    void expression_ast_node_t::append_token(token_t * token)
    {
        _A(token != nullptr);

        __es.push_back(__el_t(token));
    }

    // Appends name.
    void expression_ast_node_t::append_name(name_t name, token_t * token)
    {
        __es.push_back(__el_t(token, name));
    }

    // Appends name unit.
    void expression_ast_node_t::append_name_unit(name_unit_ast_node_t * node)
    {
        _A(node != nullptr);

        name_unit_t * name_unit = node->to_eobject();

        auto exp = __new_wexp<name_unit_expression_t>(name_unit->name, name_unit->args);
        exp->code_unit = this->code_unit;

        __el_t element(exp);
        element.unit = node->code_unit;
        __es.push_back(element);

        if (node != nullptr)
            this->append_child(__nodes__, node);
    }

    // Appends expression.
    void expression_ast_node_t::append_expression(ast_node_t * node)
    {
        _A(node != nullptr);

        expression_t * expression = _M(expression_ast_t *, node)->to_eobject();

        // Number: 1: the item of a tuple that has a name.
        if (__named_item)
        {
            __named_item = false;

            auto * name_exp = __new_wexp<name_expression_t>(__named_name);
            if (__named_token != nullptr)
                name_exp->code_unit = (const code_unit_t *)*__named_token;

            auto * item = __new_wexp<binary_expression_t>(operator_t::assign, name_exp, expression);
            item->named_item = true;
            item->code_unit = name_exp->code_unit;
            expression = item;
        }

        __el_t element(expression);
        element.unit = node->code_unit;
        __es.push_back(element);

        this->append_child(__nodes__, node);
    }

    // The colon after a name: the name and the expression that follows are one item of a tuple.
    void expression_ast_node_t::begin_named_item()
    {
        if (__es.empty() || __es[__es.size() - 1].type != analyze_stack_element_type_t::name)
        {
            // The grammar has a name before the colon.
            return;
        }

        __named_name  = __es[__es.size() - 1].name;
        __named_token = __es[__es.size() - 1].token;
        __named_item  = true;
        __es.pop_back();
    }

    static expression_t * __system_member(ast_context_t & context, const char_t * type_name, const char_t * member_name);

    // Appends constant value.
    void expression_ast_node_t::append_cvalue(ast_node_t * node)
    {
        _A(node != nullptr);

        cvalue_t * value = _M(cvalue_ast_t *, node)->to_eobject();

        // A decimal (1.5m): the lexer gives its text, with the character 1 before it. It is the call DecimalLiteral.Of("1.5").
        if (value->value_type == cvalue_type_t::string && value->string != nullptr && value->string[0] == (char_t)1)
        {
            auto * call = __new_obj<system_expression_t<function_expression_t>>();
            call->set_namex(__system_member(this->__context, _T("DecimalLiteral"), _T("Of")));

            cvalue_t * text = __new_obj<cvalue_t>(__SPool.to_sid(string_t(value->string + 1)).c_str());

            argument_t * argument = __new_obj<argument_t>();
            argument->expression = to_sys_exp(__get_memory(), __get_lang(), nullptr, text);

            arguments_t * arguments = __new_obj<arguments_t>();
            arguments->push_back(argument);
            call->set_arguments(arguments);

            if (node->code_unit != nullptr)
                call->code_unit = node->code_unit;

            __el_t element((expression_t *)call);
            element.unit = node->code_unit;
            __es.push_back(element);
            this->append_child(__nodes__, node);
            return;
        }

        // A literal of the language literals ("abc"u8, 1.5f16, 123n): the lexer gives the character 2, the suffix, the character 2 and the value.
        // It is the call of a method of StringLiteral or NumberLiteral (core_lib/System/Literals.cs).
        if (value->value_type == cvalue_type_t::string && value->string != nullptr && value->string[0] == (char_t)2)
        {
            enum { text_argument, number_argument, halves_argument };
            static const struct { const char_t * suffix; const char_t * type; const char_t * method; int argument; } forms[] = {
                { _T("u8"),   _T("StringLiteral"), _T("OfUtf8"),       text_argument },
                { _T("d"),    _T("StringLiteral"), _T("OfDate"),       text_argument },
                { _T("t"),    _T("StringLiteral"), _T("OfTime"),       text_argument },
                { _T("ts"),   _T("StringLiteral"), _T("OfTimeSpan"),   text_argument },
                { _T("dt"),   _T("StringLiteral"), _T("OfDateTime"),   text_argument },
                { _T("guid"), _T("StringLiteral"), _T("OfGuid"),       text_argument },
                { _T("v"),    _T("StringLiteral"), _T("OfVersion"),    text_argument },
                { _T("uri"),  _T("StringLiteral"), _T("OfUri"),        text_argument },
                { _T("hex"),  _T("StringLiteral"), _T("OfHex"),        text_argument },
                { _T("b64"),  _T("StringLiteral"), _T("OfBase64"),     text_argument },
                { _T("re"),   _T("StringLiteral"), _T("OfRegex"),      text_argument },
                { _T("f16"),  _T("NumberLiteral"), _T("OfHalf"),       number_argument },
                { _T("i"),    _T("NumberLiteral"), _T("OfImaginary"),  number_argument },
                { _T("i128"), _T("NumberLiteral"), _T("OfInt128"),     halves_argument },
                { _T("u128"), _T("NumberLiteral"), _T("OfUInt128"),    halves_argument },
                { _T("n"),    _T("NumberLiteral"), _T("OfBigInteger"), text_argument },
            };

            string_t all = value->get_string().substr(1);
            size_t mark = all.find((char_t)2);

            if (mark != string_t::npos)
            {
                string_t suffix = all.substr(0, mark), text = all.substr(mark + 1);

                for (const auto & form : forms)
                {
                    if (suffix != form.suffix)
                        continue;

                    arguments_t * arguments = __new_obj<arguments_t>();
                    auto add = [&](cvalue_t * cvalue) {
                        argument_t * argument = __new_obj<argument_t>();
                        argument->expression = to_sys_exp(__get_memory(), __get_lang(), nullptr, cvalue);
                        arguments->push_back(argument);
                    };

                    std::string narrow(text.begin(), text.end());

                    switch (form.argument)
                    {
                        case number_argument:
                            add(__new_obj<cvalue_t>(std::strtod(narrow.c_str(), nullptr)));
                            break;

                        case halves_argument: {
                            size_t comma = narrow.find(',');
                            add(__new_obj<cvalue_t>((uint64_t)std::strtoull(narrow.substr(0, comma).c_str(), nullptr, 10)));
                            add(__new_obj<cvalue_t>((uint64_t)std::strtoull(narrow.substr(comma + 1).c_str(), nullptr, 10)));
                        }   break;

                        default:
                            add(__new_obj<cvalue_t>(__SPool.to_sid(text).c_str(), text.length()));
                            break;
                    }

                    auto * call = __new_obj<system_expression_t<function_expression_t>>();
                    call->set_namex(__system_member(this->__context, form.type, form.method));
                    call->set_arguments(arguments);

                    if (node->code_unit != nullptr)
                        call->code_unit = node->code_unit;

                    __el_t element((expression_t *)call);
                    element.unit = node->code_unit;
                    __es.push_back(element);
                    this->append_child(__nodes__, node);
                    return;
                }
            }
        }

        expression_t * exp = to_sys_exp(__get_memory(), __get_lang(), nullptr, value);

        // The position of the value in the code.
        if (node->code_unit != nullptr)
            exp->code_unit = node->code_unit;

        __el_t element(exp);
        element.unit = node->code_unit;
        __es.push_back(element);

        this->append_child(__nodes__, node);
    }

    template<typename _es_t>
    string_t __join_es(const _es_t & es)
    {
        return al::join_str(
            std::begin(es), std::end(es), _T(""), [](auto && it) { return _str(it); }
        );
    }

    // 1..^k: the operator ^ after a range that has no end is the position that the end of the range is counted from (the grammar can read it as
    // (1..) ^ k, the operator of the bits, and a range is never an operand of it).
    void expression_ast_node_t::__join_range_ends()
    {
        bool found = false;
        for (size_t index = 0; index + 2 < __es.size() && !found; index++)
        {
            auto * range = __es[index].type == analyze_stack_element_type_t::expression?
                                dynamic_cast<index_range_ast_node_t *>(__es[index].expression) : nullptr;

            found = range != nullptr && range->dots && !range->has_end()
                    && __es[index + 1].type == analyze_stack_element_type_t::token && _str(__es[index + 1].token) == _T("^");
        }

        if (!found)
            return;

        std::vector<__el_t> joined;
        for (size_t index = 0; index < __es.size(); index++)
        {
            auto * range = __es[index].type == analyze_stack_element_type_t::expression?
                                dynamic_cast<index_range_ast_node_t *>(__es[index].expression) : nullptr;

            if (range != nullptr && range->dots && !range->has_end() && index + 2 < __es.size()
                    && __es[index + 1].type == analyze_stack_element_type_t::token && _str(__es[index + 1].token) == _T("^"))
            {
                __el_t & operand = __es[index + 2];
                expression_t * end = nullptr;

                if (operand.type == analyze_stack_element_type_t::expression)
                {
                    end = operand.expression;
                }
                else if (operand.type == analyze_stack_element_type_t::name)
                {
                    end = __new_wexp<name_expression_t>(operand.name);
                    end->code_unit = (const code_unit_t *)*operand.token;
                }

                if (end != nullptr)
                {
                    range->set_end(end, true);
                    joined.push_back(__es[index]);
                    index += 2;
                    continue;
                }
            }

            joined.push_back(__es[index]);
        }

        while (__es.size() > 0)
            __es.pop_back();

        for (const __el_t & element : joined)
            __es.push_back(element);
    }

    // Commits this node.
    void expression_ast_node_t::on_commit()
    {
        __join_range_ends();

        // Prints this expression.
        // _PP( __join_es(__es) );

        // The code of a file that has languages: the operators of them are entries (they are told where they are, and what the language makes of them is kept).
        auto * lang = __context.entries == nullptr? nullptr : dynamic_cast<lang_base_t *>(__context.lang);
        lang_service_base_t * service = lang == nullptr? nullptr : lang->get_base_service();

        if (service != nullptr)
        {
            std::function<void (const analyze_operator_site_t &)> on_operator = [this, service](const analyze_operator_site_t & site) {
                analyze_entry_record_t record;
                ast_node_t * node = service->build_operator_entry(this->__context, site, record.lang, record.kind);

                if (node != nullptr)
                {
                    record.s = site.begin;
                    record.length = (size_t)(site.end - site.begin);
                    record.node = node;

                    this->__context.entries->push_back(record);
                }
            };

            __expression = parse_expression(__get_memory(), __context.lang, std::begin(__es), std::end(__es), &on_operator);
        }
        else
        {
            __expression = __parse_expression(__es);
        }

        // _ = expression; : the value is discarded, the expression is the one that is assigned.
        if (__expression != nullptr && __expression->this_family() == expression_family_t::binary)
        {
            binary_expression_t * assign = (binary_expression_t *)__expression;
            name_expression_t * target = dynamic_cast<name_expression_t *>(assign->exp1());

            // The name is a name expression, or a name unit (a name that can have generic arguments).
            if (assign->op() == operator_t::assign && target != nullptr
                    && target->declare_type_name == nullptr && target->name == __to_name(_T("_")))
            {
                __expression = assign->exp2();
                __expression->parent = nullptr;
            }
        }
    }

    // Replaces the expression: it is not walked, the one that takes its place is.
    void expression_ast_node_t::set_expression(expression_t * expression)
    {
        __expression = expression;

        if (__expression != nullptr)
            __expression->parent = nullptr;
    }

    // Returns this eobject.
    expression_t * expression_ast_node_t::to_eobject()
    {
        // The names of the expression are compared as the language of the node says.
        if (__expression != nullptr && __expression->case_mode == 0)
            __expression->case_mode = case_mode;

        return __expression;
    }

    // Finds an expression of an operator (binary or unary, not the point of a member) that has no type, inside an expression.
    static expression_t * __find_untyped_operator(expression_t * exp)
    {
        if (exp == nullptr)
            return nullptr;

        for (size_t index = 0, count = exp->expression_count(); index < count; index++)
        {
            if (expression_t * found = __find_untyped_operator(exp->expression_at(index)); found != nullptr)
                return found;
        }

        switch (exp->this_family())
        {
            case expression_family_t::binary:
                if (((binary_expression_t *)exp)->op() == operator_t::member_point)
                    return nullptr;

                // fall through
            case expression_family_t::unitary:
                return exp->get_type() == nullptr? exp : nullptr;

            default:
                return nullptr;
        }
    }

    // Finds the conditions of the expressions a ? b : c inside an expression, and tells the ones that are not a Boolean.
    template<typename check_t>
    static void __each_condition(expression_t * exp, check_t && check)
    {
        if (exp == nullptr)
            return;

        for (size_t index = 0, count = exp->expression_count(); index < count; index++)
            __each_condition(exp->expression_at(index), check);

        if (exp->is_condition() && exp->expression_count() == 3)
            check(exp->expression_at(0));
    }

    // Returns whether the expression is a collection expression ([1, 2]) that is not made for a type: it has no type of its own.
    static bool __is_collection_without_type(expression_t * exp)
    {
        return exp != nullptr && exp->this_family() == expression_family_t::tuple
                && ((tuple_expression_t *)exp)->is_collection && ((tuple_expression_t *)exp)->lowered == nullptr;
    }

    // Warns of the members that the expression uses and that are marked [Obsolete] (an error when it says so).
    void expression_ast_node_t::__check_obsolete(expression_t * exp)
    {
        if (__XPool.get_obsolete_attribute_type() == nullptr)
            return;

        auto report = [this](expression_t * at, const string_t & name, const __obsolete_t & info) {
            code_element_t * element = as<code_element_t *>(at);
            if (element == nullptr)
                element = this;

            string_t text = info.message.empty()? string_t() : (string_t(_T(": ")) + info.message);

            if (info.error)
                this->__log(element, __c_t::obsolete_error, name, text);
            else
                this->__log(element, __c_t::obsolete_used, name, text);
        };

        auto check = [&](expression_t * e) {
            if (e == nullptr)
                return;

            member_t * member = nullptr;
            string_t name;

            if (auto * call = as<function_expression_t *>(e))
            {
                method_t * method = call->get_ftype() == function_expression_type_t::method? __raw_method_of(call->get_method()) : nullptr;
                if (method != nullptr)
                {
                    __obsolete_t info = __obsolete_of(method);
                    if (info.found)
                        report(e, __method_display(method), info);
                }

                return;
            }

            if (auto * name_exp = as<name_expression_t *>(e))
            {
                if (name_exp->expression_type == name_expression_type_t::variable && name_exp->variable != nullptr)
                    member = name_exp->variable->get_relation_member();
            }

            member = __raw_member_of(member);
            if (member == nullptr)
                return;

            if (auto * field = dynamic_cast<field_t *>(member))
            {
                name = _F(_T("%1%"), field->name);
                __obsolete_t info = __obsolete_of(field);
                if (info.found) report(e, name, info);
            }
            else if (auto * property = dynamic_cast<property_t *>(member))
            {
                name = _F(_T("%1%"), property->name);
                __obsolete_t info = __obsolete_of(property);
                if (info.found) report(e, name, info);
            }
            else if (auto * event = dynamic_cast<event_t *>(member))
            {
                name = _F(_T("%1%"), event->name);
                __obsolete_t info = __obsolete_of(event);
                if (info.found) report(e, name, info);
            }
        };

        check(exp);
        each_expression(exp, [&](expression_t * sub) { check(sub); return true; }, true);
    }

    // Walks this node.
    bool expression_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                if (is_top_expression(__expression))
                    this->__delay(context, walk_step_t::analysis);
                return __super_t::on_walk(context, step, tag);

            case walk_step_t::analysis: {
                expression_t * exp = this->to_eobject();
                if (!exp->walked)
                {
                    walk_expression(this->__context, context, exp);
                    type_t * type = exp->get_type();

                    if (type == nullptr && __is_collection_without_type(exp))
                    {
                        // [1, 2] has the type that its context wants, a return, an argument, ... tell it later: it is an error if nothing did (the end step).
                        this->__delay(context, walk_step_t::end);
                    }
                    else if (type == nullptr)
                    {
                        // It follows the error that was told when the expression was analyzed.
                        if (this->__context.compile_context.error_count() == 0)
                            this->__log(this, __c_t::invalid_expression, exp);
                    }
                    else if (this->__context.compile_context.error_count() == 0)
                    {
                        // The expression has a type, but an operator inside it has none ((x == 1 || 2) ? a : b, F(x == 1 || 2)): nothing told it.
                        if (expression_t * untyped = __find_untyped_operator(exp); untyped != nullptr)
                            this->__log(this, __c_t::invalid_expression, untyped);
                        else
                            __each_condition(exp, [this](expression_t * condition) { this->__check_condition(condition, this); });

                        __check_obsolete(exp);
                    }
                }

                return true;
            }

            case walk_step_t::end: {
                // A collection expression that no type was told for.
                expression_t * exp = this->to_eobject();
                if (__is_collection_without_type(exp) && this->__context.compile_context.error_count() == 0
                        && !settle_collection_as_array(this->__context, context, exp))
                    this->__log(this, __c_t::collection_untyped);

                return true;
            }

            default: return true;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // statement

    // Commits this node.
    void statement_ast_node_t::on_commit()
    {
        if (this->child_at(__underlying__) == nullptr)
            this->__log(this, __c_t::statement_missing);
    }

    // Returns this eobject.
    statement_t * statement_ast_node_t::to_eobject()
    {
        return __to_eobject<statement_t *>(__underlying__);
    }

    // Walks this node.
    bool statement_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // import

    // Sets alias.
    void import_ast_node_t::set_alias(name_t alias, __el_t * el)
    {
        this->__assign_name(this->alias, alias, el, _T("import alias"));
    }

    // Commits this node.
    void import_ast_node_t::on_commit()
    {
        this->package  = __to_eobject<emname_t *>(__package__);
        this->assembly = __to_eobject<emname_t *>(__assembly__);
    }

    // Returns this eobject.
    import_t * import_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool import_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        import_t * import = to_eobject();

        if (!this->assembly)
        {
            this->__log(this, __c_t::assembly_name_missing);
        }
        else
        {
            document_t * document = context.current_document();
            if (document == nullptr)
            {
                this->__log(this, __c_t::unexpected_import, _str(import));
            }
            else
            {
                #define __LogAssembly(code) \
                    this->__log(this, __c_t::code, _str(import->assembly))
                    
                if (!import->package && context.assembly.name == to_mname(import->assembly))
                {
                    __LogAssembly(assembly_reference_itself);
                }
                else
                {
                    document->add_import(import);

                    try
                    {
                        assembly_t * assembly = context.load_assembly(
                            to_mname(import->package), to_mname(import->assembly)
                        );

                        _A(assembly != nullptr);
                        context.assembly.references.add_reference(
                            to_mname(import->package), assembly
                        );
                    }
                    catch (const logic_error_t<compile_error_code_t> & e)
                    {
                        switch (e.code)
                        {
                            case compile_error_code_t::assembly_circular_reference:
                                __LogAssembly(assembly_circular_reference);
                                break;

                            case compile_error_code_t::assembly_not_found:
                                __LogAssembly(assembly_not_found);
                                break;

                            default:
                                break;
                        }
                    }
                }

                #undef __LogAssembly
            }
        }

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // using

    // Sets alias.
    void using_ast_node_t::set_alias(name_t name, __el_t * el)
    {
        // using lang xx = Full.Name; has two names before the =.
        if (!this->alias.empty())
        {
            // (using language xx = Full.Name; too, the language that a file says: `Language` of vb is written with a capital.)
            string_t first = fold_case(string_t(this->alias));
            if ((first != _T("lang") && first != _T("language")) || this->is_language)
            {
                this->__log(el, __c_t::unexpected_using_namespace, string_t(this->alias) + _T(" ") + string_t(name));
                return;
            }

            this->is_language = true;
        }

        this->__validate_name(name, el);
        this->alias = name;
    }

    // Commits this node.
    void using_ast_node_t::on_commit()
    {
        this->ns = __to_eobject<emname_t *>(__ns__);
    }

    // Returns this eobject.
    using_namespace_t * using_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool using_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        // using Name = A.B; is the alias of a namespace: when A.B is a type, it is a typedef.
        if ((walk_step_t)step == walk_step_t::pre_confirm)
        {
            __check_alias_is_namespace(context);
            return true;
        }

        // The name of a language: the file chose it at the head of its code, there is nothing to do here.
        if (this->is_language)
            return __super_t::on_walk(context, step, tag);

        if (!this->ns)
        {
            this->__log(this, __c_t::namespace_name_missing);
        }
        else
        {
            document_t * document = context.current_document();
            if (document == nullptr)
            {
                this->__log(this, __c_t::unexpected_using_namespace, _str(this->to_eobject()));
            }
            else
            {
                document->add_using(this->to_eobject());

                if (!this->alias.empty())
                    this->__delay(context, walk_step_t::pre_confirm);
            }
        }

        return __super_t::on_walk(context, step, tag);
    }

    // The alias of a namespace names a namespace: a type has a typedef.
    void using_ast_node_t::__check_alias_is_namespace(ast_walk_context_t & context)
    {
        const mname_t * mname = to_mname(this->ns);
        if (mname == nullptr)
            return;

        general_type_name_t type_name;
        std::vector<name_unit_t> units;
        units.reserve(mname->part_count());

        for (size_t k = 0; k < mname->part_count(); k++)
            units.emplace_back(name_t((*mname)[k]));

        for (name_unit_t & unit : units)
            type_name.units.push_back(&unit);

        try
        {
            if (ascertain_type(this->__context, context, &type_name) != nullptr)
                this->__log(this, __c_t::using_alias_of_type, this->alias, _str(this->ns));
        }
        catch (const logic_error_t<ascertain_type_error_t> &)
        {
            // It is not a type: it is a namespace.
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // namespace

    // Appends a member of the namespace.
    bool namespace_ast_node_t::append_member(ast_node_t * node)
    {
        switch ((element_value_t)node->value())
        {
            case (element_value_t)__cvalue_t::type:
                this->append_child(__types__, node);
                return true;

            case (element_value_t)__xcvalue_t::namespace_:
                this->append_child(__namespaces__, node);
                return true;

            case (element_value_t)__xcvalue_t::type_def:
                this->append_child(__type_defs__, node);
                return true;

            default:
                return false;
        }
    }

    // Commits this node.
    void namespace_ast_node_t::on_commit()
    {
        this->name = __to_eobject<emname_t *>(__name__);

        this->transform_child_to(__types__,      this->types);
        this->transform_child_to(__namespaces__, this->namespaces);
        this->transform_child_to(__type_defs__,  this->type_defs);
    }

    // Returns this eobject.
    namespace_t * namespace_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool namespace_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        context.push(this->to_eobject());
        bool r = __super_t::on_walk(context, step, tag);
        context.pop();

        return r;
    }

    ////////// ////////// ////////// ////////// //////////

    // Method utils.
    class __method_utils_t : public __utils_t
    {
        typedef __utils_t __super_t;
        typedef al::svector_t<statement_t *, 16> __statements_t;

    public:

        // Constructor.
        __method_utils_t(ast_context_t & ctx, ast_walk_context_t & wctx)
            : __super_t(ctx), __wctx(wctx)
        { }

        // Revise constructor.
        void revise_constructor(method_t & method, arguments_t * args, __el_t * node = nullptr,
                                                               bool call_this = false)
        {
            // : this(...): another constructor of the type does all the construction.
            if (call_this)
            {
                type_t * type = __wctx.current_type();
                bool ambiguous = false;
                method_t * ctor = this->__find_constructor_logged(node, type, args, ambiguous);

                if (ctor == nullptr && ambiguous)
                {
                    // Told.
                }
                else if (ctor == nullptr)
                    this->__log(node, __c_t::constructor_method_not_found, type, args);
                else if (ctor == &method)
                    this->__log(node, __c_t::constructor_calls_itself, type);
                else
                {
                    convert_arguments(args, ctor);

                    __statements_t statements;
                    statements.push_back(__new_expression_statement<function_expression_t>(
                        ctor, args
                    ));

                    if (method.body == nullptr)
                        method.body = __new_obj<method_body_t>(__new_body_region(method));

                    method.body->push_front(statements);
                }

                return;
            }

            method_t * base_ctor = __get_base_contructor(args, node);
            __statements_t statements;

            // super ctor
            if (base_ctor != nullptr)
            {
                statements.push_back(__new_expression_statement<function_expression_t>(
                    base_ctor, args
                ));
            }

            // Initialize fields.
            __init_fields(statements, method, false);

            // Appends to method body (after the assignments of the parameters of a primary constructor).
            if (statements.size() > 0)
            {
                if (method.body == nullptr)
                    method.body = __new_obj<method_body_t>(__new_body_region(method));

                method.body->push_after(statements, method.primary_assign_count);
            }

            /*  // Prints all statements.
            _P(_T("--method"), method, method.body->statements.size());
            if (method.body->statements.size() > 0)
            {
                for (statement_t * st : method.body->statements)
                {
                    _PP(st);
                }
            }
            */
        }

        // Revise static constructor: initializes the static fields.
        void revise_static_constructor(method_t & method)
        {
            __statements_t statements;
            __init_fields(statements, method, true);

            if (statements.size() > 0)
            {
                if (method.body == nullptr)
                    method.body = __new_obj<method_body_t>(__new_body_region(method));

                method.body->push_front(statements);
            }
        }

    private:
        ast_walk_context_t & __wctx;

        // The variable region of the body that is made for a constructor: the root of the method, so that the local variables that the compiler
        // defines in the code that it adds (a temporary of the conversion of an array to an inline array) belong to the method.
        variable_region_t * __new_body_region(method_t & method)
        {
            return __new_obj<variable_region_t>(__wctx.current_region(), (variable_type_t)0xFF, &method);
        }

        // Returns base constructor.
        method_t * __get_base_contructor(arguments_t * args, __el_t * node)
        {
            type_t * type = __wctx.current_type();
            _A(type != nullptr);

            type_t * base_type = type->get_base_type();

            if (base_type == nullptr)
            {
                if (!is_empty(args))
                    this->__log(node, __c_t::constructor_method_not_found, _T(">"), args);

                return nullptr;
            }

            bool ambiguous = false;
            method_t * ctor = this->__find_constructor_logged(node, base_type, args, ambiguous);
            if (ctor == nullptr && !ambiguous)
                this->__log(node, __c_t::constructor_method_not_found, base_type, args);
            else
                convert_arguments(args, ctor);

            return ctor;
        }

        // Initialize fields.
        void __init_fields(__statements_t & statements, method_t & method, bool is_static)
        {
            // fields initialize
            type_t * type = __wctx.current_type();
            _A(type != nullptr);

            analyze_members_args_t members_args(member_type_t::field, name_t::null);
            type->get_members(members_args);

            for (member_t * member : members_args.out_members)
            {
                field_t * field = (field_t *)member;

                // Static fields are initialized by the static constructor, constants
                // have no storage to initialize.
                if (field->is_static() != is_static || field->is_const())
                    continue;

                expression_t * init_exp = field->init_value;
                type_t * field_type = to_type(field->type_name);

                // A default literal, or a tuple literal, is made for the type of the field.
                if (field_type != nullptr && init_exp != nullptr)
                {
                    // A collection expression ([1, 2]) has no type until it is made for the one of the field.
                    if (!init_exp->walked && init_exp->this_family() == expression_family_t::tuple
                            && ((tuple_expression_t *)init_exp)->is_collection)
                        walk_expression(this->__context, __wctx, init_exp);

                    retarget_tuple(this->__context, __wctx, init_exp, field_type);
                }

                if (field_type != nullptr && __check_default_value(field_type, init_exp))
                {
                    // A struct that a conversion makes of the value (Half h = 1.5f; Byte buf[4] = { 1, 2 }, where the array is converted by
                    // FromArray): the conversion is called, its result is assigned (a struct is not assigned a value of another type).
                    type_t * init_type = init_exp->get_type();
                    if (is_custom_struct(field_type) && !is_generic_param(field_type) && init_type != nullptr
                            && !is_custom_struct(init_type) && init_type != field_type)
                    {
                        method_t * make = find_user_conversion(init_type, field_type, false, false);

                        // An array to an inline array (Byte buf[4] = { 1, 2 }): the items are copied by the cast that the compiler makes.
                        if (make == nullptr && inline_array_conversion_kind(init_type, field_type) != 0)
                        {
                            auto * cast = __new_system_expression<type_cast_expression_t>(__XPool.to_type_name(field_type), init_exp);
                            cast->is_implicit = true;
                            init_exp = cast;
                            walk_expression(this->__context, __wctx, init_exp);
                        }
                        else if (make != nullptr)
                        {
                            argument_t * argument = __new_obj<argument_t>();
                            argument->expression = init_exp;

                            arguments_t * arguments = __new_obj<arguments_t>();
                            arguments->push_back(argument);

                            init_exp = __new_system_expression<function_expression_t>(make, arguments);
                            walk_expression(this->__context, __wctx, init_exp);
                        }
                        else
                        {
                            // (Half h = 1.5f, where the conversion is explicit.)
                            this->__log(field, __c_t::invalid_type_cast, init_type, field_type);
                            continue;
                        }
                    }

                    // The value of a type that the field does not accept (Int32 x = "a").
                    type_t * value_type = init_exp->get_type();
                    if (value_type != nullptr && !is_type_compatible(value_type, field_type)
                            && !is_constant_compatible(init_exp, field_type))
                    {
                        this->__log(field, __c_t::invalid_type_cast, value_type->to_prototype(), field_type->to_prototype());
                        continue;
                    }

                    statements.push_back(__new_expression_statement<binary_expression_t>(
                        operator_t::assign, __new_field_expression(field), init_exp
                    ));
                }
            }
        }

        // Returns whether it's a default value of specified type.
        bool __check_default_value(type_t * type, expression_t * exp)
        {
            _A(type != nullptr);

            if (exp == nullptr)
                return false;

            // A value that is not a constant (new Int32[] { 1, 2 }, new Box(), F()) is made by the
            // constructor, as the constants are.
            cvalue_t cv = this->__execute_expression(exp);
            if (is_nan(cv))
                return true;

            cvalue_t def_cv = default_value_of(type->this_vtype());
            return cv != def_cv;
        }
    };

    // Tag of the delayed analysis of a synthesized static constructor.
    class __static_ctor_tag_t : public object_t
    {
    public:
        __static_ctor_tag_t(method_t * method) : method(method) { }

        method_t * method;
    };

    ////////// ////////// ////////// ////////// //////////
    // type

    // Returns whether the node has a yield statement, the lambdas are other methods.
    static bool __has_yield(ast_node_t * node)
    {
        if (node == nullptr)
            return false;

        ast_value_t value = node->value();
        if (value == (ast_value_t)__xcvalue_t::yield_st)
            return true;

        if (value == (ast_value_t)__xcvalue_t::lambda)
            return false;

        for (size_t index = 0, count = node->child_count(); index < count; index++)
        {
            if (__has_yield(node->child_at(index)))
                return true;
        }

        return false;
    }

    // Returns whether the node is an await expression, or an await foreach statement.
    static bool __is_await_node(ast_node_t * node)
    {
        ast_value_t value = node->value();
        if (value == (ast_value_t)__xcvalue_t::await_exp)
            return true;

        if (value == (ast_value_t)__xcvalue_t::for_each_st)
        {
            for_each_st_ast_node_t * each = dynamic_cast<for_each_st_ast_node_t *>(node);
            return each != nullptr && each->is_await;
        }

        return false;
    }

    // Returns whether the node has an await expression, the lambdas are other methods.
    static bool __has_await(ast_node_t * node)
    {
        if (node == nullptr)
            return false;

        ast_value_t value = node->value();
        if (__is_await_node(node))
            return true;

        if (value == (ast_value_t)__xcvalue_t::lambda)
            return false;

        for (size_t index = 0, count = node->child_count(); index < count; index++)
        {
            if (__has_await(node->child_at(index)))
                return true;
        }

        return false;
    }

    // Returns why an await of the node cannot be made by a state machine (null if all can): the method cannot go on inside the
    // handlers of the exceptions, and the lock belongs to the thread.
    static const char_t * __await_problem(ast_node_t * node, bool in_handler)
    {
        if (node == nullptr)
            return nullptr;

        ast_value_t value = node->value();
        if (value == (ast_value_t)__xcvalue_t::lambda)
            return nullptr;

        if (__is_await_node(node) && in_handler)
            return _T("it is in a catch or finally block");

        bool lock_body = false;
        if (value == (ast_value_t)__xcvalue_t::using_st)
        {
            using_st_ast_node_t * using_node = dynamic_cast<using_st_ast_node_t *>(node);
            lock_body = using_node != nullptr && using_node->is_lock();
        }

        for (size_t index = 0, count = node->child_count(); index < count; index++)
        {
            ast_node_t * child = node->child_at(index);
            bool handler = in_handler;

            if (value == (ast_value_t)__xcvalue_t::try_st
                    && (index == (size_t)try_st_ast_node_t::__catches__
                        || index == (size_t)try_st_ast_node_t::__finally__))
            {
                handler = true;
            }

            if (lock_body && __has_await(child))
                return _T("it is in a lock statement (use a SemaphoreSlim: using (await semaphore.LockAsync()))");

            const char_t * problem = __await_problem(child, handler);
            if (problem != nullptr)
                return problem;
        }

        return nullptr;
    }

    // Returns whether the text of a type is Task or Task<T>.
    static bool __is_task_text(const string_t & text)
    {
        auto lt = text.find(_T('<'));
        string_t head = lt == string_t::npos? text : text.substr(0, lt);

        if (head.size() < 4 || head.compare(head.size() - 4, 4, _T("Task")) != 0)
            return false;

        return head.size() == 4 || head[head.size() - 5] == _T('.');
    }

    // Returns whether the text of a type is IAsyncEnumerable<T> or IAsyncEnumerator<T>.
    static bool __is_async_enumerable_text(const string_t & text)
    {
        auto lt = text.find(_T('<'));
        if (lt == string_t::npos)
            return false;

        string_t head = text.substr(0, lt);
        for (const char_t * name : { _T("IAsyncEnumerable"), _T("IAsyncEnumerator") })
        {
            size_t length = string_t(name).size();
            if (head.size() >= length && head.compare(head.size() - length, length, name) == 0)
                return true;
        }

        return false;
    }

    // Sets name.
    void type_ast_node_t::set_name(const name_t & name, __el_t * el)
    {
        __name_el = el;
        this->__assign_name(this->name, name, el, _T("type name"));
    }

    // Sets ttype.
    void type_ast_node_t::set_ttype(ttype_t ttype, __el_t * el)
    {
        this->ttype = ttype;
    }

    // Appends member.
    void type_ast_node_t::append_member(member_t * member)
    {
        this->append_member(member);
    }


    // The constraints of the generic params are set to them, to find the members of a generic param.
    static void __link_constraints(generic_params_t * params, generic_constraints_t * constraints)
    {
        if (params == nullptr || constraints == nullptr)
            return;

        for (generic_constraint_t * constraint : *constraints)
        {
            if (constraint->value_expression != nullptr)     // A condition on values: not about a type.
                continue;

            for (generic_param_t * param : *params)
            {
                if (param->name == constraint->param_name)
                    param->constraints.push_back(constraint);
            }
        }
    }

    // Commits this node.
    void type_ast_node_t::on_commit()
    {
        this->params      = __to_eobject<generic_params_t *>(__generic_params__);
        this->decorate    = __to_eobject<decorate_t *>(__decorate__);
        this->attributes  = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                                (general_type_t *)this);
        this->constraints = __to_eobject<generic_constraints_t *>(__generic_constraints__);
        if (auto constraints_node = dynamic_cast<generic_constraints_ast_node_t *>(this->constraints))
            constraints_node->owner_params = this->params;
        __link_constraints(this->params, this->constraints);

        // The node can be committed again (a module of vb gets its static after it was built): a member that is in the list is not added twice.
        auto transform = [this](auto index, auto & container) {
            typedef typename std::remove_reference_t<decltype(container)>::value_type item_t;

            std::vector<item_t> items;
            this->transform_child_to(index, items);

            for (item_t item : items)
            {
                if (std::find(container.begin(), container.end(), item) == container.end())
                    container.push_back(item);
            }
        };

        transform(__methods__,           this->methods);
        transform(__properties__,        this->properties);
        transform(__fields__,            this->fields);
        transform(__events__,            this->events);
        transform(__nest_types__,        this->nest_types);
        transform(__type_defs__,         this->type_defs);
        transform(__super_type_names__,  this->super_type_names);
    }

    // Returns this eobject.
    general_type_t * type_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool type_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (step == (int)walk_step_t::default_ && doc_collecting())
            doc_note_type(this, this->get_code_unit());

        if (step == (int)walk_step_t::default_ && symbol_query_enabled())
            symbol_query_define(static_cast<type_t *>(this), this->get_code_unit(), this->name);

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_: {
                // The parts of a partial type are walked as the first part, with its region.
                type_ast_node_t * first = __merged_first != nullptr? __merged_first : this;

                if (first->__type_region == nullptr)
                {
                    context.push(first->to_eobject());
                    first->__type_region = context.current_region();
                }
                else
                {
                    context.push(first->to_eobject(), first->__type_region);
                }

                bool r = __walk_default(context, step, tag);
                context.pop();
                return r;
            }

            case walk_step_t::analysis:
                return __walk_analysis(context, (method_t *)tag);

            default: return true;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // partial types

    namespace {

        typedef std::map<string_t, type_ast_node_t *> __partial_firsts_t;

        // Returns whether the type is declared partial.
        bool __is_partial(type_ast_node_t * type)
        {
            return type->decorate != nullptr && type->decorate->is_partial;
        }

        // Returns the access of a type, or default.
        access_value_t __access_of(type_ast_node_t * type)
        {
            return type->decorate == nullptr? access_value_t::__default__ : type->decorate->access;
        }

        // Returns the key of a type: the namespace or the host type, the name and the generic
        // params count.
        string_t __partial_key(const string_t & scope, type_ast_node_t * type)
        {
            size_t count = type->params == nullptr? 0 : type->params->size();
            return _F(_T("%1%/%2%`%3%"), scope, _str(type->name), count);
        }

        // Collects the type nodes: the namespaces make the scope of the types.
        void __collect_types(ast_node_t * node, const string_t & scope,
                                                    std::vector<std::pair<string_t, type_ast_node_t *>> & types)
        {
            if (node == nullptr)
                return;

            if (type_ast_node_t * type = dynamic_cast<type_ast_node_t *>(node))
            {
                types.push_back(std::make_pair(scope, type));
                return;
            }

            string_t child_scope = scope;
            if (namespace_ast_node_t * ns = dynamic_cast<namespace_ast_node_t *>(node))
            {
                if (ns->name != nullptr)
                    child_scope = scope.empty()? _str(ns->name) : scope + _T(".") + _str(ns->name);
            }

            for (size_t k = 0, count = node->child_count(); k < count; k++)
                __collect_types(node->child_at(k), child_scope, types);
        }

        // Appends the items that are not in the list.
        template<typename list_t, typename items_t>
        void __append_new_type_names(list_t & list, items_t & items)
        {
            for (type_name_t * item : items)
            {
                bool found = false;
                for (type_name_t * exist : list)
                    found = found || _str(exist) == _str(item);

                if (!found)
                    list.push_back(item);
            }
        }

        // Merges the part into the first one.
        void __merge_part(type_ast_node_t * first, type_ast_node_t * part, logger_t & logger)
        {
            typedef common_log_code_t __c_t;

            if (first->ttype != part->ttype)
                ast_log(logger, part, __c_t::partial_conflict, _str(first->name), _T("kinds"));

            access_value_t a1 = __access_of(first), a2 = __access_of(part);
            if (a1 != access_value_t::__default__ && a2 != access_value_t::__default__ && a1 != a2)
                ast_log(logger, part, __c_t::partial_conflict, _str(first->name), _T("accessibility"));

            // abstract, sealed and static of a part are those of the type.
            if (part->decorate != nullptr)
            {
                if (a1 == access_value_t::__default__)
                    first->decorate->access = a2;

                first->decorate->is_abstract = first->decorate->is_abstract || part->decorate->is_abstract;
                first->decorate->is_sealed   = first->decorate->is_sealed   || part->decorate->is_sealed;
                first->decorate->is_static   = first->decorate->is_static   || part->decorate->is_static;
            }

            // The generic params have the same names.
            size_t n1 = first->params == nullptr? 0 : first->params->size();
            for (size_t k = 0; k < n1; k++)
            {
                if ((*first->params)[k]->name != (*part->params)[k]->name)
                {
                    ast_log(logger, part, __c_t::partial_conflict, _str(first->name),
                                                                   _T("type parameter names"));
                    break;
                }
            }

            // The constraints of a part are those of the type.
            if (part->constraints != nullptr)
            {
                for (generic_constraint_t * constraint : *part->constraints)
                {
                    if (constraint->value_expression != nullptr)     // A condition on values: not about a type.
                        continue;

                    for (size_t k = 0; k < n1; k++)
                    {
                        generic_param_t * param = (*first->params)[k];
                        if (param->name == constraint->param_name)
                            param->constraints.push_back(constraint);
                    }

                    if (first->constraints != nullptr)
                        first->constraints->push_back(constraint);
                }
            }

            // The attributes.
            if (part->attributes != nullptr)
            {
                if (first->attributes == nullptr)
                {
                    first->attributes = part->attributes;
                    first->attributes->set_owner((general_type_t *)first);
                }
                else
                {
                    for (attribute_t * attribute : *part->attributes)
                    {
                        attribute->set_owner((general_type_t *)first);
                        first->attributes->push_back(attribute);
                    }
                }
            }

            __append_new_type_names(first->super_type_names, part->super_type_names);

            // The members: the owner of a member is set when it is appended.
            for (method_t * m : part->methods)          first->methods.push_back(m);
            for (property_t * m : part->properties)     first->properties.push_back(m);
            for (field_t * m : part->fields)            first->fields.push_back(m);
            for (event_t * m : part->events)            first->events.push_back(m);
            for (type_t * m : part->nest_types)         first->nest_types.push_back(m);
            for (type_def_t * m : part->type_defs)      first->type_defs.push_back(m);

            part->methods.clear();
            part->properties.clear();
            part->fields.clear();
            part->events.clear();
            part->nest_types.clear();
            part->type_defs.clear();

            part->set_merged_into(first);
            first->set_parts_count(first->parts_count() + 1);
        }

        // The partial methods of a type: a declaration (no body) that has an implementation in
        // another part is dropped, the others without an implementation do nothing.
        void __merge_partial_methods(type_ast_node_t * type)
        {
            std::map<string_t, std::vector<method_ast_node_t *>> groups;

            for (method_t * method : type->methods)
            {
                method_ast_node_t * node = dynamic_cast<method_ast_node_t *>(method);
                if (node == nullptr || node->decorate == nullptr || !node->decorate->is_partial)
                    continue;

                string_t key = _str(node->name);
                if (node->params != nullptr)
                {
                    for (param_t * param : *node->params)
                        key += _T("|") + _str(param->type_name);
                }

                groups[key].push_back(node);
            }

            std::set<method_t *> dropped;

            for (auto & it : groups)
            {
                method_ast_node_t * declaration = nullptr, * implementation = nullptr;

                for (method_ast_node_t * node : it.second)
                {
                    if (node->body == nullptr)
                        declaration = node;
                    else
                        implementation = node;
                }

                if (declaration == nullptr)
                    continue;

                if (implementation != nullptr)
                {
                    declaration->set_partial_skipped();
                    dropped.insert(declaration);
                }
                else
                {
                    declaration->set_partial_empty();
                }
            }

            for (auto & it : groups)
            {
                for (method_ast_node_t * node : it.second)
                    node->decorate->is_partial = false;
            }

            if (dropped.empty())
                return;

            std::vector<method_t *> kept;
            for (method_t * method : type->methods)
            {
                if (dropped.find(method) == dropped.end())
                    kept.push_back(method);
            }

            type->methods.clear();
            for (method_t * method : kept)
                type->methods.push_back(method);
        }

        // Merges the parts of the types that are in the same scope.
        void __merge_scope(std::vector<std::pair<string_t, type_ast_node_t *>> & types,
                                                                        logger_t & logger)
        {
            typedef common_log_code_t __c_t;

            std::map<string_t, std::vector<type_ast_node_t *>> groups;
            std::vector<string_t> order;

            for (auto & it : types)
            {
                string_t key = __partial_key(it.first, it.second);
                if (groups.find(key) == groups.end())
                    order.push_back(key);

                groups[key].push_back(it.second);
            }

            for (const string_t & key : order)
            {
                std::vector<type_ast_node_t *> & parts = groups[key];

                bool any = false, all = true;
                for (type_ast_node_t * part : parts)
                {
                    any = any || __is_partial(part);
                    all = all && __is_partial(part);
                }

                bool merged = false;

                if (!any)
                {
                    // A type that is not partial: the duplicate is logged later.
                }
                else if (!all)
                {
                    for (type_ast_node_t * part : parts)
                    {
                        if (!__is_partial(part))
                            ast_log(logger, part, __c_t::partial_modifier_missing, _str(part->name));
                    }
                }
                else
                {
                    for (size_t k = 1; k < parts.size(); k++)
                        __merge_part(parts[0], parts[k], logger);

                    merged = true;
                }

                if (any && all)
                    __merge_partial_methods(parts[0]);

                // The nest types of the type: the parts of them are merged too.
                std::vector<std::pair<string_t, type_ast_node_t *>> nest_types;

                for (size_t k = 0; k < (merged? 1 : parts.size()); k++)
                {
                    for (type_t * nest_type : parts[k]->nest_types)
                    {
                        if (type_ast_node_t * node = dynamic_cast<type_ast_node_t *>(nest_type))
                            nest_types.push_back(std::make_pair(key, node));
                    }
                }

                if (!nest_types.empty())
                {
                    __merge_scope(nest_types, logger);

                    // The parts that are merged are not types of the host.
                    for (size_t k = 0; k < (merged? 1 : parts.size()); k++)
                    {
                        std::vector<type_t *> kept;
                        for (type_t * nest_type : parts[k]->nest_types)
                        {
                            type_ast_node_t * node = dynamic_cast<type_ast_node_t *>(nest_type);
                            if (node == nullptr || !node->is_merged_part())
                                kept.push_back(nest_type);
                        }

                        if (kept.size() != parts[k]->nest_types.size())
                        {
                            parts[k]->nest_types.clear();
                            for (type_t * nest_type : kept)
                                parts[k]->nest_types.push_back(nest_type);
                        }
                    }
                }
            }

            // The decorate of the partial types is that of the other types.
            for (auto & it : types)
            {
                if (it.second->decorate != nullptr)
                    it.second->decorate->is_partial = false;
            }
        }
    }

    // Merges the parts of the partial types.
    void merge_partial_types(const std::vector<ast_node_t *> & roots, logger_t & logger)
    {
        std::vector<std::pair<string_t, type_ast_node_t *>> types;

        for (ast_node_t * root : roots)
            __collect_types(root, string_t(), types);

        if (types.empty())
            return;

        __merge_scope(types, logger);
    }

    static string_t __compact_lower(const string_t & text);

    // Adds the attributes of a node to the method.
    void method_ast_node_t::add_attributes(ast_node_t * attributes_node)
    {
        auto * existing = dynamic_cast<attributes_ast_node_t *>(this->child_at(__attributes__));
        if (existing == nullptr)
        {
            this->set_child(__attributes__, attributes_node);
        }
        else
        {
            // The children are the groups of attributes ([A, B]), or attributes: they are walked as the ones of the method, the attributes are in its list.
            std::function<void (ast_node_t *)> collect = [&](ast_node_t * node) {
                if (auto * attribute = dynamic_cast<attribute_ast_node_t *>(node))
                {
                    existing->push_back((attribute_t *)attribute);
                    return;
                }

                for (size_t k = 0, count = node == nullptr? 0 : node->child_count(); k < count; k++)
                    collect(node->child_at(k));
            };

            for (size_t k = 0, count = attributes_node->child_count(); k < count; k++)
            {
                ast_node_t * child = attributes_node->child_at(k);
                existing->append_child(attributes_ast_node_t::__attributes__, child);
                collect(child);
            }
        }

        this->attributes = __to_eobject_with_owner<attributes_t *>(__attributes__, (method_t *)this);
    }

    // Gives the attribute EntryPoint to the method: the snippet has it.
    void type_ast_node_t::mark_entry_point(method_ast_node_t * method)
    {
        ast_node_t * root = __parse_snippet(_T("public class __Snippet { [System.EntryPoint] public static void Main() { } }"));
        if (root == nullptr || root->child_count() == 0)
            return;

        auto * snippet = dynamic_cast<type_ast_node_t *>(root->child_at(0));
        ast_node_t * methods_node = snippet == nullptr? nullptr : snippet->child_at(__methods__);
        if (methods_node == nullptr || methods_node->child_count() == 0)
            return;

        auto * source = (method_ast_node_t *)methods_node->child_at(0);
        ast_node_t * attributes_node = source->child_at(method_ast_node_t::__attributes__);
        if (attributes_node == nullptr)
            return;

        method->add_attributes(attributes_node);

        // The runtime calls it: a method of the program that is private (static void Main() of C#) is public.
        if (method->decorate != nullptr)
            ((decorate_ast_node_t *)method->decorate)->access = access_value_t::public_;
    }

    namespace
    {
        // Whether the type name is one of the types of the entry point (void, Int32, Task, Task<Int32>), in lower case without spaces.
        bool __is_entry_result(const string_t & text)
        {
            return text == _T("void") || text == _T("system.void") || text == _T("int") || text == _T("int32") || text == _T("system.int32")
                || text == _T("task") || text == _T("system.threading.tasks.task") || text.compare(0, 5, _T("task<")) == 0
                || text.compare(0, 28, _T("system.threading.tasks.task<")) == 0;
        }

        // Whether the method is a Main that can be the entry point: static, not generic, no params or one String[].
        bool __is_main_method(method_ast_node_t * method)
        {
            if (_str(method->name) != _T("Main") || !method->is_static() || method->type_name == nullptr)
                return false;

            if (method->generic_params != nullptr && method->generic_params->size() > 0)
                return false;

            if (!__is_entry_result(__compact_lower(_str(method->type_name))))
                return false;

            size_t count = method->params == nullptr? 0 : method->params->size();
            if (count > 1)
                return false;

            if (count == 1)
            {
                string_t param = __compact_lower(_str((*method->params)[0]->type_name));
                return param == _T("string[]") || param == _T("system.string[]");
            }

            return true;
        }

        // Whether the method has the attribute EntryPoint.
        bool __has_entry_attribute(method_ast_node_t * method)
        {
            if (method->attributes == nullptr)
                return false;

            for (attribute_t * attribute : *method->attributes)
            {
                if (attribute->type_name != nullptr && _str(attribute->type_name).find(_T("EntryPoint")) != string_t::npos)
                    return true;
            }

            return false;
        }

        // The types, and the types that they have.
        void __all_types(type_ast_node_t * type, std::vector<type_ast_node_t *> & types)
        {
            types.push_back(type);

            ast_node_t * nest = type->child_at(type_ast_node_t::__nest_types__);
            for (size_t k = 0, count = nest == nullptr? 0 : nest->child_count(); k < count; k++)
            {
                if (auto * nested = dynamic_cast<type_ast_node_t *>(nest->child_at(k)))
                    __all_types(nested, types);
            }
        }
    }

    // Gives the attribute EntryPoint to the Main of a program that has no entry point.
    void mark_default_entry_point(const std::vector<ast_node_t *> & roots)
    {
        std::vector<std::pair<string_t, type_ast_node_t *>> roots_types;
        for (ast_node_t * root : roots)
            __collect_types(root, string_t(), roots_types);

        std::vector<type_ast_node_t *> types;
        for (auto & item : roots_types)
            __all_types(item.second, types);

        method_ast_node_t * main_method = nullptr;
        type_ast_node_t * main_type = nullptr;

        for (type_ast_node_t * type : types)
        {
            bool has_entry = false;
            type->each_child_node<method_ast_node_t>(type_ast_node_t::__methods__, [&](method_ast_node_t * method) {
                if (method == nullptr)
                    return;

                has_entry = has_entry || __has_entry_attribute(method);
                if (main_method == nullptr && __is_main_method(method))
                    main_method = method, main_type = type;
            });

            // The program has the entry point that its author marked.
            if (has_entry)
                return;
        }

        if (main_method != nullptr)
            main_type->mark_entry_point(main_method);
    }

    // Walks default step.
    bool type_ast_node_t::__walk_default(ast_walk_context_t & context, int step, void * tag)
    {
        general_type_t * type = (general_type_t *)to_eobject();
        mname_operate_context_t mctx = to_mname_operate_context();

        // A part of a partial type: its members are walked here (the namespace and the usings of
        // this file), but they belong to the first part.
        if (__merged_first != nullptr)
        {
            // The methods of this part that have yield statements: the new members are those
            // of the type.
            __lower_iterators(context);

            for (method_t * method : this->methods)
                __merged_first->methods.push_back(method);

            this->methods.clear();

            bool r = __super_t::on_walk(context, step, tag);

            type_ast_node_t * first = __merged_first;
            if (++first->__parts_walked >= first->__parts_count)
                r = first->__walk_default_end(context) && r;

            return r;
        }

        type->namespace_ = context.current_namespace();

        // System.InlineArray<T, N> repeats its field N times (the runtime reads the value of the 2nd param, see rt_generic_type_t::inline_count).
        if (type->params_count() == 2 && type->name == __to_name(_T("InlineArray")) && __XPool.is_core_assembly(&context.assembly))
            type->inline_length = 2;

        // An enum that a generic type has: the runtime does not make the enums of the instances of a generic type.
        if (is_enum(type) && type->host_type != nullptr && is_general(type->host_type)
                && ((general_type_t *)type->host_type)->params_count() > 0)
        {
            this->__log(this, __c_t::enum_in_generic_type, type->name);
        }

        if (!context.assembly.types.append_type(type))
            this->__log(this, __c_t::type_defination_duplicate, type);

        __XPool.append_new_type(type);

        // Set type for enum fields.
        if (is_enum(type))
        {
            // An enum is its integer: no event, no constructor.
            for (event_t * event : type->events)
                this->__log(this, __c_t::enum_instance_member_error, type->name, event->name);

            for (field_t * field : type->fields)
            {
                // A member that is not an item: a const field.
                if (!field->is_enum_item)
                {
                    if (field->decorate == nullptr || !field->decorate->is_const)
                        this->__log(this, __c_t::enum_instance_member_error, type->name, field->name);
                    else
                        field->decorate->is_static = true;      // All const fields are static.

                    continue;
                }

                if (field->type_name != nullptr)
                    this->__log(this, __c_t::unexpected_enum_type, field->type_name, field->name);

                field->type_name = __XPool.to_type_name(type);

                if (field->decorate != nullptr)
                {
                    decorate_value_t dv(*(decorate_value_t *)field->decorate);

                    if (dv != decorate_value_t::default_value)
                        this->__log(this, __c_t::unexpected_enum_decorate, dv, field->name);

                    if (!field->decorate->is_static || !field->decorate->is_const)
                        this->__log(this, __c_t::enum_field_prototype_error, field->name);
                }
                else
                {
                    field->decorate = __new_obj<decorate_t>(decorate_t::default_value);
                    field->decorate->is_static = true;
                    field->decorate->is_const  = true;
                    field->decorate->access    = access_value_t::public_;
                }
            }
        }
        else
        {
            for (field_t * field : type->fields)
            {
                if (field->decorate != nullptr)
                {
                    if (field->decorate->is_const)      // All const fields should be static.
                        field->decorate->is_static = true;
                }
            }
        }

        // The methods that have yield statements.
        __lower_iterators(context);

        // Walk members.
        __super_t::on_walk(context, step, tag);

        // The parts of a partial type end together, after all of them are walked.
        __parts_walked++;
        if (__parts_walked < __parts_count)
            return true;

        return __walk_default_end(context);
    }

    // Ends the default walk of the type: the default constructors, the static constructor.
    bool type_ast_node_t::__walk_default_end(ast_walk_context_t & context)
    {
        general_type_t * type = (general_type_t *)to_eobject();

        // An enum has no constructor.
        if (is_enum(type))
        {
            for (method_t * method : this->methods)
            {
                if (method->trait == method_trait_t::constructor)
                    this->__log(this, __c_t::enum_constructor_error, type->name);
            }
        }

        // Check default constructors.
        method_t * new_default_constructor = nullptr;

        if (al::in(type->this_ttype(), ttype_t::class_, ttype_t::struct_))
        {
            auto it = al::find_if(this->methods, [](method_t * m) {
                return m->trait == method_trait_t::constructor;
            });

            if (it == std::end(this->methods))  // no constructor
            {
                // The tag is read back as an object_t: convert before it becomes a void *.
                method_t * method = __append_default_constructor(context);
                this->__delay(context, walk_step_t::analysis, (object_t *)method);
            }
            else
            {
                // struct type do not need a default constructor.
                method_t * constructor = *it;
                if (type->this_ttype() == ttype_t::struct_)
                {
                    // A parameterless constructor of a struct is the one that `new S()` calls; a struct that has not one gets the generated one.
                    bool has_default = al::any_of(this->methods, [](method_t * m) {
                        return m->trait == method_trait_t::constructor && m->param_count() == 0;
                    });

                    if (!has_default)
                        new_default_constructor = __append_default_constructor(context);
                }
            }
        }

        this->__delay(context, walk_step_t::analysis, (object_t *)new_default_constructor);

        // Static fields with initial values need a static constructor.
        if (al::in(type->this_ttype(), ttype_t::class_, ttype_t::struct_, ttype_t::interface_))
        {
            bool has_static_ctor = al::any_of(this->methods, [](method_t * m) {
                return m->trait == method_trait_t::static_constructor;
            });

            bool has_static_init = al::any_of(this->fields, [](field_t * f) {
                return f->is_static() && !f->is_const() && f->init_value != nullptr;
            });

            // The static constructor is called when the program starts, with the code of the
            // types that are not generic: a generic type has a copy of the static fields for each
            // of its instances, and nothing runs the initial values of them.
            if (has_static_init && type->is_generic())
            {
                for (field_t * f : this->fields)
                {
                    if (f->is_static() && !f->is_const() && f->init_value != nullptr)
                    {
                        code_element_t * ce = dynamic_cast<code_element_t *>(f);
                        this->__log(ce != nullptr? ce : (code_element_t *)(ast_node_t *)this,
                            __c_t::static_init_in_generic_type, f->name, type);
                    }
                }

                has_static_init = false;
            }

            if (!has_static_ctor && has_static_init)
            {
                method_t * method = __new_obj<method_t>();

                method->name     = this->name;
                method->decorate = __new_obj<decorate_t>();
                method->decorate->access    = access_value_t::private_;
                method->decorate->is_static = true;
                method->trait    = method_trait_t::static_constructor;
                method->body     = __new_obj<method_body_t>(__new_obj<variable_region_t>(context.current_region(), (variable_type_t)0xFF, method));
                method->body->push_back(__new_obj<return_statement_t>());

                this->methods.push_back(method);
                this->__mark_generated(context, method, method);
                this->__delay(context, walk_step_t::analysis,
                                    (object_t *)__new_obj<__static_ctor_tag_t>(method));
            }
        }

        return true;
    }

    class type_ast_node_t::__fields_init_stub_t : public object_t
    {
    public:
        __fields_init_stub_t(type_ast_node_t * owner, general_type_t * type)
            : __owner(owner), __type(type) { }

        bool continue_()
        {
            int index = __break_index;
            __break_index = -1;

            for (int count = __type->fields.size(); index < count; index++)
            {
                field_t * field = __type->fields[index];
                if (!is_static_const(field) || !__accepts(field))
                    continue;

                switch (__fill_value(field))
                {
                    case __fill_ret_t::error:
                        field->init_value = __get_default_value(field);
                        break;

                    case __fill_ret_t::break_:
                        if (__break_index == -1)
                            __break_index = index;

                        // Skip next non-value enum fields.
                        for (; index < count - 1; index++)
                        {
                            if (__type->fields[index + 1]->init_value != nullptr)
                                break;
                        }
                        break;

                    case __fill_ret_t::succeed:
                    default:
                        break;
                }
            }

            return __break_index == -1;
        }

    protected:
        type_ast_node_t *   __owner;
        general_type_t  *   __type;

        int __break_index = 0;

        enum class __fill_ret_t { succeed, error, break_ };

        virtual __fill_ret_t __fill_value(field_t * field) = 0;
        virtual expression_t * __get_default_value(field_t * field) = 0;

        // Whether the stub fills the field: the items of an enum have their own values.
        virtual bool __accepts(field_t * field) = 0;

        bool __is_all_fields_initialized(field_t * field)
        {
            std::vector<field_t *> fields;

            bool r = __deep_each_field(field, [&](field_t * field0) {

                fields.push_back(field0);

                if (field0->init_value == nullptr)
                    return false;

                return field0->init_value->execute() != cvalue_t::nan;

            });

            return r;
        }

        bool __is_circular_defination(field_t * field)
        {
            __fields_t fields;
            return __is_circular_defination(fields, field);
        }

        template<typename ... _args_t> void __log(_args_t && ... args)
        {
            __owner->__log(__owner, std::forward<_args_t>(args) ...);
        }

    private:

        typedef al::svector_t<field_t *> __fields_t;

        template<typename _f_t>
        bool __deep_each_field(field_t * field, _f_t f)
        {
             std::function<bool (field_t *)> callback = [&](field_t * field0) {

                if (!f(field0))
                    return false;

                if (field0->init_value != nullptr && !__deep_each_field(field0, callback))
                    return false;

                return true;
            }; 

            return __each_field(field->init_value, callback);
        }

        template<typename _f_t> bool __each_field(expression_t * expression, _f_t f)
        {
            if (expression == nullptr)
                return true;

            field_variable_t * field_var;

            if (is_field_variable_expression(expression, &field_var))
            {
                field_t * field = field_var->field;
                _A(field != nullptr);

                if (!f(field))
                    return false;
            }

            return each_expression(expression, [&](expression_t * exp) {
                return __each_field(exp, f);
            }, true);
        }

        bool __is_circular_defination(__fields_t & fields, field_t * field)
        {
            size_t size = fields.size();
            if (al::contains(fields, field))
                return true;

            fields.push_back(field);

            if (__do_is_circular_defination(fields, field))
                return true;

            fields.truncate(size);

            return false;
        }

        bool __do_is_circular_defination(__fields_t & fields, field_t * field)
        {
            field_t * prev_field;
            if (field->init_value == nullptr
                && (prev_field = __get_enum_previous_field(field)) != nullptr)
            {
                if (__is_circular_defination(fields, prev_field))
                    return true;
            }

            return !__each_field(field->init_value, [&](field_t * field0) {
                return !__is_circular_defination(fields, field0);
            });
        }

        field_t * __get_enum_previous_field(field_t * field)
        {
            type_t * host_type = field->host_type;
            _A(host_type != nullptr);

            if (host_type->this_ttype() == ttype_t::enum_)
            {
                auto & fields = ((general_type_t *)host_type)->fields;
                auto it = al::find(fields, field);
                _A(it != std::end(fields));

                if (it != std::begin(fields))
                    return *(it - 1);
            }

            return nullptr;
        }
    };

    // __enum_fields_init_stub_t
    template<vtype_t _vtype>
    class type_ast_node_t::__enum_fields_init_stub_t : public __fields_init_stub_t
    {
        typedef __fields_init_stub_t __super_t;
        typedef vnum_t<_vtype> __integer_type_t;

    public:
        using __super_t::__super_t;

    protected:

        virtual bool __accepts(field_t * field) override { return field->is_enum_item; }

        virtual __fill_ret_t __fill_value(field_t * field) override
        {
            #define __Exp(_v)  _F(_T("'%1% = %2%'"), field->name, _v)

            if (field->init_value != nullptr)
            {
                if (__is_circular_defination(field))
                {
                    __log(__c_t::enum_field_circular_definition, field->name);
                    return __fill_ret_t::error;
                }

                cvalue_t v = field->init_value->execute();

                if (v == cvalue_t::nan)
                {
                    if (__is_all_fields_initialized(field))
                    {
                        __log(__c_t::expect_constant_value, field->init_value, field->name);
                        return __fill_ret_t::error;
                    }

                    return __fill_ret_t::break_;
                }

                if (v > __cvalue_max)
                {
                    __log(__c_t::enum_value_too_large, __Exp(v), _vtype);
                    return __fill_ret_t::error;
                }

                if (v < __cvalue_min)
                {
                    __log(__c_t::enum_value_too_small, __Exp(v), _vtype);
                    return __fill_ret_t::error;
                }

                cvalue_t v2 = v.change_type(_vtype);
                field->init_value = __XPool.get_cvalue_expression(v2);

                __value = (__integer_type_t)v.number;
                __is_next_value = false;

                return __fill_ret_t::succeed;
            }
            else
            {
                if (__is_next_value)
                {
                    field->init_value = __XPool.get_cvalue_expression((cvalue_t)__value);
                    __is_next_value = false;
                    return __fill_ret_t::succeed;
                }

                if (__value == __max)
                {
                    __log(__c_t::enum_value_too_large, __Exp(__value), _vtype);
                    return __fill_ret_t::error;
                }

                field->init_value = __XPool.get_cvalue_expression((cvalue_t)(++__value));
                return __fill_ret_t::succeed;
            }

            #undef __Exp
        }

        virtual expression_t * __get_default_value(field_t * field) override
        {
            return __XPool.get_cvalue_expression(default_value_of(_vtype));
        }

    private:
        __integer_type_t __value = 0;

        bool __is_next_value = true;

        static constexpr __integer_type_t __min = min_value<__integer_type_t>();
        static constexpr __integer_type_t __max = max_value<__integer_type_t>();

        static const cvalue_t __cvalue_min;
        static const cvalue_t __cvalue_max;
    };

    template<vtype_t _vtype>
    const cvalue_t type_ast_node_t::__enum_fields_init_stub_t<_vtype>::__cvalue_min(__min);

    template<vtype_t _vtype>
    const cvalue_t type_ast_node_t::__enum_fields_init_stub_t<_vtype>::__cvalue_max(__max);

    class type_ast_node_t::__general_fields_init_stub_t : public __fields_init_stub_t
    {
        typedef __fields_init_stub_t __super_t;

    public:
        using __super_t::__super_t;

        virtual bool __accepts(field_t * field) override { return !field->is_enum_item; }

        virtual __fill_ret_t __fill_value(field_t * field) override
        {
            if (field->init_value == nullptr)
            {
                field->init_value = __get_default_value(field);
                return __fill_ret_t::succeed;
            }

            if (__is_circular_defination(field))
            {
                __log(__c_t::enum_field_circular_definition, field->name);
                return __fill_ret_t::error;
            }

            cvalue_t v = field->init_value->execute();
            if (v == cvalue_t::nan)
            {
                if (__is_all_fields_initialized(field))
                {
                    __log(__c_t::expect_constant_value, field->init_value, field->name);
                    return __fill_ret_t::error;
                }

                return __fill_ret_t::break_;
            }
            else
            {
                field->init_value = __XPool.get_cvalue_expression(v);
                return __fill_ret_t::succeed;
            }
        }

        virtual expression_t * __get_default_value(field_t * field) override
        {
            return __XPool.get_cvalue_expression(
                default_value_of(field->get_vtype())
            );
        }
    };

    template<typename _entity_t, typename _code_element_t>
    class __check_generic_template_constraints_t
    {
        typedef generic_constraint_ttype_t __f_t;

    public:

        __check_generic_template_constraints_t(ast_context_t & cctx, _entity_t * entity,
                                                _code_element_t * code_element)
            : __cctx(cctx), __entity(entity), __code_element(code_element)
        {
            _A(entity != nullptr);
        }

        #define __LogAndRet(_code, _element, _args ...)    do {                         \
                this->__log(__c_t::_code, _element, ##_args);                           \
                return false;                                                           \
            } while (false)

        bool check()
        {
            generic_constraints_t * constraints = __entity->constraints;
            if (constraints == nullptr)
                return true;

            // __param_types.fill_by_general(__entity);

            bool ret = true;
            std::set<name_t> names;

            for (generic_constraint_t * constraint : *constraints)
            {
                if (constraint->value_expression != nullptr)     // A condition on values: not about a type.
                    continue;

                if (!set_insert(names, constraint->param_name))
                {
                    __LogAndRet(constraint_duplicate_specified, constraint, constraint->param_name);
                    continue;
                }

                if (!__check(constraint))
                    ret = false;
            }

            // Circle dependency checking.
            __check_circle_dependency();

            return ret;
        }

    private:

        ast_context_t &         __cctx;
        _entity_t *             __entity;
        _code_element_t *       __code_element;

        // __generic_param_types_t     __param_types;
        typedef std::list<name_t>   __names_t;

        struct __dependency_t
        {
            generic_constraint_t *  constraint;
            __names_t               names;
        };

        std::vector<name_t> __param_dependency_names;
        std::map<name_t, __dependency_t> __param_dependencies;

        bool __check(generic_constraint_t * constraint)
        {
            std::set<type_t *> types;

            // Check types.
            {
                int index = 0;

                for (type_name_t * type_name : constraint->type_names)
                {
                    type_t * type0 = to_type(type_name);
                    _A(type0 != nullptr);

                    // Duplicate?
                    if (!al::set_insert(types, type0))
                        __LogAndRet(constraint_duplicate_types, type_name, type0,
                                                                constraint->param_name);

                    if (is_class(type0) && type0 != __XPool.get_enum_type() &&
                        bit_has_flag(constraint->cttype, __f_t::class_, __f_t::struct_))
                        __LogAndRet(constraint_unexpected_class_or_struct, type_name, type0);

                    // Cannot be specified types.
                    if (type0 == __XPool.get_object_type())
                        __LogAndRet(constraint_cannot_be_special_type, type_name, type0);
                    
                    // Should not be sealed types.
                    if (type0->is_sealed())
                        __LogAndRet(constraint_invalid_type, type_name, type0);

                    // Class types position.
                    if (is_class(type0))
                    {
                        if (index >= 1)
                            __LogAndRet(constraint_type_position_error, type_name, type0);
                    }

                    // Circle dependency checking.
                    if (is_generic_param(type0))
                    {
                        __append_dependency(constraint->param_name,
                            ((generic_param_t *)type0)->name, constraint
                        );
                    }

                    index++;
                }
            }

            // Duplicate?
            {
                int c = 0;
                #define __HasFlag(_flag) bit_has_flag(constraint->cttype, __f_t::_flag)

                #define __ValidateFlag(_flag) do { if (__HasFlag(_flag)) c++; } while (false)

                __ValidateFlag(class_);
                __ValidateFlag(struct_);

                if (c > 1)
                    __LogAndRet(constraint_combined_or_duplicated, constraint);

                if (__HasFlag(struct_) && __HasFlag(new_))
                    __LogAndRet(constraint_new_cannot_be_used_with_struct, constraint);

                #undef __ValidateFlag
                #undef __HasFlag
            }

            return true;
        }

        void __append_dependency(name_t name, name_t dependency_name,
                                                    generic_constraint_t * constraint)
        {
            bool created_new;
            __dependency_t & dependency = al::map_get(__param_dependencies, name, &created_new);

            if (created_new)
                __param_dependency_names.push_back(name);

            dependency.constraint = constraint;
            dependency.names.push_back(dependency_name);
        }

        struct __check_circle_dependency_context_t
        {
            std::set<name_t>    walked_names;
            std::list<name_t>   path;
        };

        void __check_circle_dependency()
        {
            for (name_t name : __param_dependency_names)
            {
                __dependency_t & dependency = __param_dependencies[name];

                __check_circle_dependency_context_t context;
                context.walked_names.insert(name);
                context.path.push_back(name);

                if (!__check_circle_dependency(context, dependency.names))
                {
                    auto & path = context.path;
                    string_t s_path = al::join_str(std::begin(path), std::end(path), _T("->"),
                        [](auto && it) { return (string_t)it; }
                    );
                    __log(__c_t::constraint_circular_dependency, dependency.constraint, s_path);
                    return;
                }
            }
        }

        bool __check_circle_dependency(__check_circle_dependency_context_t & ctx,
                                        __names_t & dependency_names)
        {
            for (name_t dependency_name : dependency_names)
            {
                if (!__check_circle_dependency(ctx, dependency_name))
                    return false;
            }

            return true;
        }

        bool __check_circle_dependency(__check_circle_dependency_context_t & ctx,
                                        name_t dependency_name)
        {
            ctx.path.push_back(dependency_name);

            if (!al::set_insert(ctx.walked_names, dependency_name))
                return false;

            auto it = __param_dependencies.find(dependency_name);
            if (it != std::end(__param_dependencies))
            {
                __dependency_t & dependency = it->second;
                if (!__check_circle_dependency(ctx, dependency.names))
                    return false;
            }

            return true;
        }

        template<typename _element_t, typename ... _args_t>
        void __log(common_log_code_t code, _element_t * element, _args_t ... args)
        {
            ast_log(__cctx, element, code, std::forward<_args_t>(args) ...);
        }

        #undef __LogAndRet
    };

    template<typename _entity_t, typename _code_element_t>
    bool __check_generic_template_constraints(ast_context_t & cctx, _entity_t * entity,
                                     _code_element_t * code_element)
    {
        __check_generic_template_constraints_t c(cctx, entity, code_element);
        return c.check();
    }

    namespace
    {
        // Whether two methods have the same signature. The types that depend on generic
        // arguments are not compared (they are equal as far as it is known).
        bool __same_signature(method_t * m1, method_t * m2, bool compare_name = true)
        {
            if ((compare_name && m1->name != m2->name) || m1->generic_param_count() != m2->generic_param_count())
                return false;

            size_t count = m1->param_count();
            if (count != m2->param_count())
                return false;

            for (size_t index = 0; index < count; index++)
            {
                param_t * p1 = m1->param_at(index), * p2 = m2->param_at(index);
                type_t * t1 = p1->get_type(), * t2 = p2->get_type();

                if (t1 == nullptr || t2 == nullptr)
                    continue;

                if (t1 == t2)
                {
                    if (p1->ptype != p2->ptype)
                        return false;

                    continue;
                }

                if (!is_general(t1) || !is_general(t2))
                    continue;

                return false;
            }

            return true;
        }

        // Whether the method m has the binding to the method of the interface (Implements IShape.Area):
        // the name of the method may differ.
        bool __is_bound_to(method_t * m, method_t * method, type_t * interface_type)
        {
            for (size_t k = 0; k < m->implements_type_names.size() && k < m->implements_names.size(); k++)
            {
                if (to_type(m->implements_type_names[k]) == interface_type && m->implements_names[k] == method->name
                        && __same_signature(m, method, false))
                    return true;
            }

            return false;
        }

        // Whether a method has a body: the method of an instance of a generic interface has not its own, the one of its template does.
        bool __has_body(method_t * method)
        {
            while (auto * impl = dynamic_cast<impl_method_t *>(method))
            {
                if (impl->raw == nullptr)
                    break;

                method = impl->raw;
            }

            // A static virtual method of an interface has the body (the one of an imported type is not loaded).
            if (method->is_static() && method->is_virtual())
                return true;

            return method->body != nullptr;
        }

        // Whether the method m can implement the method of an interface: it is not a constructor (a constructor is named
        // as its class: Both() implements nothing of IPair.Both()), and it returns the same type.
        bool __can_implement(method_t * m, method_t * method)
        {
            if (is_constructor_or_destructor(m))
                return false;

            type_t * r1 = m->get_type(), * r2 = method->get_type();
            return r1 == nullptr || r2 == nullptr || r1 == r2 || !is_general(r1) || !is_general(r2);
        }

        // The override of the method that is found in the type or its base types: the nearest one from the type
        // to the type that declares the method.
        method_t * __overridden_by(type_t * type, type_t * declarer, method_t * method)
        {
            if (!method->is_virtual() && !method->is_abstract() && !method->is_override())
                return method;

            for (type_t * t = type; t != nullptr && t != declarer; t = t->get_base_type())
            {
                auto * like = dynamic_cast<__general_type_like_base_t *>(t);
                if (like == nullptr)
                    break;

                for (method_t * m : like->methods)
                {
                    if (m != method && m->is_override() && m->get_owner_type() == nullptr
                                                        && __same_signature(m, method) && __can_implement(m, method))
                        return m;
                }
            }

            return method;
        }

        // Finds the method of the type or its base types that implements the method of the interface.
        // The derived one wins; an explicit implementation (its owner is the interface) wins in a type;
        // the implementation that is virtual is replaced by its nearest override.
        // judged is false when a type is not known (the result is not meaningful).
        method_t * __find_implementation(type_t * type, method_t * method, type_t * interface_type,
                                         bool * out_explicit, bool & judged)
        {
            judged = true;
            bool want_static = method->is_static();

            for (type_t * t = type; t != nullptr; t = t->get_base_type())
            {
                auto * like = dynamic_cast<__general_type_like_base_t *>(t);
                if (like == nullptr)
                {
                    judged = false;
                    return nullptr;
                }

                method_t * explicit_method = nullptr, * implicit_method = nullptr;

                for (method_t * m : like->methods)
                {
                    if (m == method || m->is_static() != want_static)
                        continue;

                    if (want_static && m->is_abstract())
                        continue;

                    // Bound by the clause Implements: the name may differ, it is explicit.
                    if (__is_bound_to(m, method, interface_type))
                    {
                        explicit_method = m;
                        continue;
                    }

                    // A method that is bound to other interface members (Implements, void IShape.Area() of a library) is not found by its name.
                    if (!m->implements_type_names.empty())
                        continue;

                    // The ToString of an enum that hides the one of System.Enum is not the implementation (the interface has the one of System.Enum).
                    if (m->is_new() && t->this_ttype() == ttype_t::enum_)
                        continue;

                    type_t * owner = m->get_owner_type();
                    if (owner != nullptr && owner != interface_type)
                        continue;

                    if (!__same_signature(m, method) || !__can_implement(m, method))
                        continue;

                    (owner != nullptr? explicit_method : implicit_method) = m;
                }

                if (explicit_method != nullptr)
                {
                    *out_explicit = true;
                    return explicit_method;
                }

                if (implicit_method != nullptr)
                {
                    *out_explicit = false;
                    return __overridden_by(type, t, implicit_method);
                }
            }

            return nullptr;
        }
    }

    // Checks that the abstract members and the interface members are implemented.
    // [StructLayout(kind, Pack = n, Size = n)] and [FieldOffset(n)]: the checks of the runtime (rt/struct_layout.cpp), made when the code is compiled.
    void type_ast_node_t::__check_struct_layout()
    {
        general_type_t * type = (general_type_t *)this;

        // The attribute with the name (StructLayout, FieldOffset) among those of an object.
        auto find_attribute = [](attributes_t * attributes, const char_t * name) -> attribute_t * {
            if (attributes == nullptr)
                return nullptr;

            string_t full = string_t(name) + _T("Attribute");
            for (attribute_t * attribute : *attributes)
            {
                if (attribute->type_name == nullptr)
                    continue;

                string_t text = _str(attribute->type_name);
                size_t dot = text.rfind(_T('.'));
                if (dot != string_t::npos)
                    text = text.substr(dot + 1);

                if (text == name || text == full)
                    return attribute;
            }

            return nullptr;
        };

        // The number that an argument has, false when it is not a number that is known.
        auto number_of = [](argument_t * argument, int64_t & value) -> bool {
            expression_t * exp = argument->expression;
            if (binary_expression_t * assign = as<binary_expression_t *>(exp))
            {
                if (assign->op() == operator_t::assign)
                    exp = assign->exp2();
            }

            if (exp == nullptr)
                return false;

            try
            {
                cvalue_t result = exp->execute();
                if (result.value_type != cvalue_type_t::number)
                    return false;

                value = (int64_t)result.number;
                return true;
            }
            catch (const error_t &)
            {
                return false;
            }
        };

        attribute_t * layout = find_attribute(this->attributes, _T("StructLayout"));
        bool is_explicit = false;

        if (layout != nullptr)
        {
            if (type->is_generic())
                this->__log(__name_el, __c_t::layout_generic_type, this->to_full_name());

            if (layout->arguments != nullptr)
            {
                size_t index = 0;
                for (argument_t * argument : *layout->arguments)
                {
                    int64_t value;
                    bool named = argument->name_type == argument_name_type_t::field;

                    if (!named && index == 0)
                    {
                        // The kind: LayoutKind.Auto, Sequential, Explicit (0, 1, 2).
                        if (number_of(argument, value))
                        {
                            is_explicit = value == 2;
                            if (value < 0 || value > 2)
                                this->__log(__name_el, __c_t::layout_argument_invalid, this->to_full_name(), _T("the kind of [StructLayout] is Auto, Sequential or Explicit"));
                        }
                    }
                    else if (named && number_of(argument, value))
                    {
                        string_t name = string_t(argument->name);
                        if (name == _T("Pack") && value != 0 && value != 1 && value != 2 && value != 4 && value != 8 && value != 16)
                            this->__log(__name_el, __c_t::layout_argument_invalid, this->to_full_name(), _T("Pack of [StructLayout] is 0, 1, 2, 4, 8 or 16"));
                        else if (name == _T("Size") && value < 0)
                            this->__log(__name_el, __c_t::layout_argument_invalid, this->to_full_name(), _T("Size of [StructLayout] is not negative"));
                    }

                    if (!named)
                        index++;
                }
            }
        }

        for (field_t * field : type->fields)
        {
            attribute_t * offset = find_attribute(field->attributes, _T("FieldOffset"));

            if (offset != nullptr && (layout == nullptr || !is_explicit || field->is_static()))
            {
                this->__log(offset, __c_t::layout_field_offset_misplaced, field->name);
                continue;
            }

            if (layout == nullptr || field->is_static() || field->is_const())
                continue;

            if (is_explicit)
            {
                if (offset == nullptr)
                {
                    this->__log(__name_el, __c_t::layout_field_offset_missing, field->name);
                }
                else if (offset->arguments != nullptr && offset->arguments->size() > 0)
                {
                    int64_t value;
                    if (number_of(*offset->arguments->begin(), value) && value < 0)
                        this->__log(offset, __c_t::layout_argument_invalid, field->name, _T("the offset of [FieldOffset] is not negative"));
                }
            }

            // No references: a class, an interface, a string or an array. (A struct that has some is told by the runtime.)
            type_t * field_type = nullptr;
            try
            {
                field_type = to_type(field->type_name);
            }
            catch (const logic_error_t<ascertain_type_error_t> &)
            {
            }

            if (field_type != nullptr && (is_ref_type(field_type) || field_type->this_gtype() == gtype_t::array))
                this->__log(__name_el, __c_t::layout_field_has_references, field->name, this->to_full_name());
        }
    }

    void type_ast_node_t::__check_members_implemented()
    {
        general_type_t * type = (general_type_t *)this;

        if (!al::in(type->this_ttype(), ttype_t::class_, ttype_t::struct_, ttype_t::enum_))
            return;


        // The methods get_Item1 ... of the interface of a tuple are not virtual: the tuples read them by their own.
        auto is_tuple_item = [](type_t * interface_type, method_t * method) {
            return core::is_generic(interface_type) && is_tuple(((generic_type_t *)interface_type)->template_)
                    && string_t(method->name).compare(0, 8, _T("get_Item")) == 0;
        };

        // The abstract members of the base types: an abstract type needs not implement them.
        for (type_t * base = this->is_abstract()? nullptr : type->get_base_type();
                                            base != nullptr; base = base->get_base_type())
        {
            auto * like = dynamic_cast<__general_type_like_base_t *>(base);
            if (like == nullptr)
                break;

            for (method_t * method : like->methods)
            {
                if (!method->is_abstract())
                    continue;

                // It is overridden in the type, or in a type between.
                bool found = false;
                for (type_t * t = type; t != base && t != nullptr && !found; t = t->get_base_type())
                {
                    auto * like1 = dynamic_cast<__general_type_like_base_t *>(t);
                    if (like1 == nullptr)
                        break;

                    for (method_t * m : like1->methods)
                    {
                        if (m->is_override() && __same_signature(m, method))
                        {
                            found = true;
                            break;
                        }
                    }
                }

                if (!found)
                {
                    this->__log(__name_el, __c_t::abstract_member_not_implemented,
                        type->to_full_name(), method->to_prototype());

                    return;
                }
            }
        }

        // The interface members: the interfaces of the type, and of its base types. An abstract
        // type declares them abstract if it does not implement them.
        std::set<type_t *> walked;
        bool failed = false;

        std::function<bool (type_t *)> check_interface = [&](type_t * interface_type) -> bool {

            if (interface_type == nullptr || interface_type->this_ttype() != ttype_t::interface_
                    || !walked.insert(interface_type).second)
                return true;

            if (auto * like = dynamic_cast<__general_type_like_base_t *>(interface_type))
            {
                for (method_t * method : like->methods)
                {
                    // A static method of an interface that is not abstract (static, static virtual)
                    // needs not to be implemented.
                    if (method->is_static() && !method->is_abstract())
                        continue;

                    if (is_tuple_item(interface_type, method))
                        continue;

                    // The default method of an interface (it has a body): a type that does not implement it has it.
                    if (!method->is_static() && __has_body(method))
                        continue;

                    bool judged = true, is_explicit = false;
                    if (__find_implementation(type, method, interface_type, &is_explicit, judged) == nullptr && judged)
                    {
                        this->__log(__name_el, __c_t::interface_member_not_implemented,
                            type->to_full_name(), method->to_prototype());

                        failed = true;
                        return false;
                    }
                }
            }

            interface_type->each_super_type(check_interface);
            return !failed;
        };

        for (type_t * t = type; t != nullptr && !failed; t = t->get_base_type())
            t->each_super_type(check_interface);

        if (failed)
        {
            return;
        }

        // The table of the implementations: all the slots of all the interfaces, in the order that the
        // virtual table is built (the base type first, the super interfaces before the interface, the
        // methods in the order of the interface).
        type->interface_impls.clear();

        std::set<type_t *> seen;
        bool incomplete = false;    // A slot that has no implementation (it is not known): the table is not kept, the runtime finds them by the names.

        std::function<bool (type_t *)> visit = [&](type_t * interface_type) -> bool {

            if (interface_type == nullptr || interface_type->this_ttype() != ttype_t::interface_)
                return true;

            interface_type->each_super_type(visit);

            if (!seen.insert(interface_type).second)
                return true;

            auto * like = dynamic_cast<__general_type_like_base_t *>(interface_type);
            if (like == nullptr)
                return true;

            for (method_t * method : like->methods)
            {
                // A static method that is not abstract or virtual has no implementation to find; the others have a row (the virtual table skips it).
                if ((method->is_static() && !method->is_abstract() && !method->is_virtual()) || is_tuple_item(interface_type, method))
                    continue;

                bool judged = true, is_explicit = false;
                method_t * impl = __find_implementation(type, method, interface_type, &is_explicit, judged);
                if (!judged)
                {
                    incomplete = true;
                    continue;
                }

                interface_impl_t row;
                row.interface_type   = interface_type;
                row.interface_method = method;
                row.impl_method      = impl;
                row.is_explicit      = is_explicit;

                if (impl == nullptr && __has_body(method))
                {
                    row.impl_method = method;
                    row.is_default  = true;
                }

                if (row.impl_method == nullptr)
                    incomplete = true;

                type->interface_impls.push_back(row);
            }

            return true;
        };

        std::function<void (type_t *)> collect = [&](type_t * t) {

            if (type_t * base = t->get_base_type())
                collect(base);

            t->each_super_type([&](type_t * super_type) -> bool {
                return visit(super_type);
            });
        };

        collect(type);

        if (incomplete)
        {
            type->interface_impls.clear();
        }
    }

    // Walks analysis step.
    bool type_ast_node_t::__walk_analysis(ast_walk_context_t & context, void * tag)
    {
        // The checks are made once: a type that has a tag (a default constructor to make, fields to initialize) is walked with the tag only.
        if (!__analysis_checked)
        {
            __analysis_checked = true;

            // Check circle base types.
            type_t * circle_type = __check_circle_base_types();
            if (circle_type != nullptr)
            {
                this->__log(__name_el, __c_t::circle_base_type_dependency,
                    this->to_full_name(), circle_type->to_full_name()
                );
            }

            // Check the abstract members and the interface members are implemented.
            if (circle_type == nullptr)
                __check_members_implemented();

            __check_struct_layout();

            // ref struct: only a struct is one.
            if (this->decorate != nullptr && this->decorate->is_ref && this->this_ttype() != ttype_t::struct_)
                this->__log(__name_el, __c_t::ref_modifier_not_struct, this->to_full_name());

            // Check constraints.
            if (this->constraints != nullptr && this->constraints->size() > 0)
            {
                __check_generic_template_constraints(this->__context, this, this);
                __value_constraint_of(this->__context, context, (general_type_t *)this);
            }
        }

        object_t * tag_obj = (object_t *)tag;
        method_t * new_default_constructor = nullptr;
        __fields_init_stub_t * fields_init_stub = nullptr;

        __static_ctor_tag_t * static_ctor_tag = nullptr;

        dynamic_cast_tie(tag_obj, &new_default_constructor, &fields_init_stub,
                                                            &static_ctor_tag);

        if (static_ctor_tag != nullptr)
        {
            __method_utils_t(__context, context).revise_static_constructor(
                                                            *static_ctor_tag->method);
            return true;
        }

        // Revise constructor.
        if (new_default_constructor != nullptr)
        {
            __method_utils_t(__context, context).revise_constructor(*new_default_constructor,
                                                                    nullptr);
        }

        // Init field constant values.
        if (fields_init_stub != nullptr)
        {
            if (!fields_init_stub->continue_())
            {
                this->__delay(context, walk_step_t::analysis, fields_init_stub);
            }
        }
        else
        {
            return __walk_analysis_init_fields(context);
        }

        return true;
    }

    // Walks init fields.
    bool type_ast_node_t::__walk_analysis_init_fields(ast_walk_context_t & context)
    {
        general_type_t * type = (general_type_t *)to_eobject();

        // Sets enum values.
        if (is_enum(type))
        {
            vtype_t underlying_vtype = type->get_underlying_vtype();

            if (!is_integer(underlying_vtype))
            {
                this->__log(this, __c_t::unexpected_underlying_type);
                underlying_vtype = default_enum_underlying_vtype;
            }

            type->vtype = underlying_vtype;
            __fields_init_stub_t * stub_ = nullptr;

            switch (underlying_vtype)
            {
                #define __Case(_type)                                                   \
                    case vtype_t::_type##_: {                                           \
                        typedef __enum_fields_init_stub_t<vtype_t::_type##_> stub_t;    \
                        stub_t stub(this, type);                                        \
                        if (!stub.continue_())                                          \
                            stub_ = __new_obj<stub_t>(stub);                            \
                    }  break;

                __Case(int8)
                __Case(uint8)
                __Case(int16)
                __Case(uint16)
                __Case(int32)
                __Case(uint32)
                __Case(int64)
                __Case(uint64)

                #undef __Case

                default:
                    X_UNEXPECTED();
            }

            if (stub_ != nullptr)
                this->__delay(context, walk_step_t::analysis, stub_);

            // The static const fields that are not items.
            typedef __general_fields_init_stub_t member_stub_t;
            member_stub_t member_stub(this, type);

            if (!member_stub.continue_())
                this->__delay(context, walk_step_t::analysis, __new_obj<member_stub_t>(member_stub));
        }
        else
        {
            typedef __general_fields_init_stub_t stub_t;
            stub_t stub(this, type);

            if (!stub.continue_())
                this->__delay(context, walk_step_t::analysis, __new_obj<stub_t>(stub));
        }

        return true;
    }

    // Returns whether a string ends with another.
    static bool __ends_with(const string_t & s, const char_t * end)
    {
        size_t length = std::char_traits<char_t>::length(end);
        return s.length() >= length && s.compare(s.length() - length, length, end) == 0;
    }

    // The owner of what the compiler makes: the type, the method, and the types of its params.
    static string_t __generated_owner(const string_t & type_name, method_t * method)
    {
        string_t text = type_name + _T(".") + _str(method->name) + _T("(");

        if (method->params != nullptr)
        {
            bool first = true;
            for (param_t * param : *method->params)
            {
                text += (first? _T("") : _T(", "));
                text += param->type_name != nullptr? string_t(_str(param->type_name)) : string_t();
                first = false;
            }
        }

        return text + _T(")");
    }

    // The name of what the compiler makes: __ap_<usage>_<detail>_<hash> (the detail can be empty).
    // The detail is the serial among those of the same usage that the method has, or the name of
    // what the member is made for. The hash is made of the usage, the owner and the detail: it is
    // the same every time the code is compiled.
    static string_t __generated_name(const char_t * usage, const string_t & detail,
                                     const string_t & owner)
    {
        return to_generated_name(usage, detail, owner);
    }

    // The name of a type or a method that has a serial.
    static string_t __generated_name(const char_t * usage, int serial, const string_t & owner)
    {
        return __generated_name(usage, _F(_T("%1%"), serial), owner);
    }

    // Replaces the marks of a text with the names that are made.
    static void __replace_marks(string_t & text, const char_t * mark, const string_t & name)
    {
        auto length = string_t(mark).size();

        for (auto pos = text.find(mark); pos != string_t::npos; pos = text.find(mark, pos))
        {
            text.replace(pos, length, name);
            pos += name.size();
        }
    }

    // Returns whether the attributes have CompilerGenerated.
    static bool __has_generated_attribute(attributes_t * attributes)
    {
        if (attributes == nullptr)
            return false;

        for (attribute_t * attribute : *attributes)
        {
            if (attribute->type_name != nullptr
                    && _str(attribute->type_name).find(_T("CompilerGenerated")) != string_t::npos)
                return true;
        }

        return false;
    }

    // The text of a type without the spaces, in lower case.
    static string_t __compact_lower(const string_t & text)
    {
        string_t result;
        for (char_t c : text)
        {
            if (c != _T(' '))
                result += (c >= _T('A') && c <= _T('Z'))? (char_t)(c - _T('A') + _T('a')) : c;
        }

        return result;
    }

    // Returns whether the method is an entry point that has the param String[] args, or returns Int32 (see __lower_entry_point).
    static bool __is_entry_to_lower(method_ast_node_t * method, bool & has_args, bool & returns_int)
    {
        has_args = returns_int = false;

        if (method->attributes == nullptr || method->type_name == nullptr || !method->is_static())
            return false;

        if (method->generic_params != nullptr && method->generic_params->size() > 0)
            return false;

        bool entry = false;
        for (attribute_t * attribute : *method->attributes)
        {
            if (attribute->type_name != nullptr && _str(attribute->type_name).find(_T("EntryPoint")) != string_t::npos)
                entry = true;
        }

        if (!entry)
            return false;

        string_t result = __compact_lower(_str(method->type_name));
        if (result == _T("int32") || result == _T("int") || result == _T("system.int32"))
            returns_int = true;
        else if (result != _T("void") && result != _T("system.void"))
            return false;

        size_t count = method->params == nullptr? 0 : method->params->size();
        if (count > 1)
            return false;

        if (count == 1)
        {
            param_t * param = (*method->params)[0];
            if (param->ptype == param_type_t::ref || param->ptype == param_type_t::out || param->ptype == param_type_t::extends
                    || param->type_name == nullptr)
                return false;

            string_t type = __compact_lower(_str(param->type_name));
            if (type != _T("string[]") && type != _T("system.string[]"))
                return false;

            has_args = true;
        }

        return has_args || returns_int;
    }

    static void __collect_expressions(ast_node_t * node, std::vector<expression_t *> & expressions, bool deep);

    // A statement of a local function that has type params, with the blocks that have it (the outermost first).
    struct __generic_local_t
    {
        defination_st_ast_node_t *  statement;
        std::vector<ast_node_t *>   blocks;
    };

    // The variables that the blocks declare (the statements of the blocks, not those of a for or a foreach).
    struct __block_variable_t
    {
        ast_node_t *    block;
        name_t          name;
    };

    // Finds the statements of the local functions that have type params (they are in the lambdas too). `in_block` is true when the node is a statement
    // of a block (the statements are in nodes that only hold them).
    static void __find_generic_local_functions(ast_node_t * node, std::vector<ast_node_t *> & blocks, std::vector<__generic_local_t> & found,
                                               std::vector<__block_variable_t> & variables, bool in_block = false)
    {
        if (node == nullptr)
            return;

        ast_value_t value = node->value();

        if (value == (ast_value_t)__xcvalue_t::defination_st)
        {
            auto * statement = dynamic_cast<defination_st_ast_node_t *>(node);
            if (statement != nullptr && statement->generic_local_method != nullptr)
            {
                found.push_back(__generic_local_t { statement, blocks });
            }
            else if (statement != nullptr && in_block && !blocks.empty())
            {
                for (defination_statement_item_t * item : statement->items)
                    variables.push_back(__block_variable_t { blocks.back(), item->name });
            }
        }

        bool block = value == (ast_value_t)__xcvalue_t::statement_group_st || value == (ast_value_t)__xcvalue_t::method_body;
        if (block)
            blocks.push_back(node);

        // The nodes that only hold the statements of the block.
        bool holder = value == (ast_value_t)__cvalue_t::statement || value == (ast_value_t)__xcvalue_t::asts;

        for (size_t index = 0, count = node->child_count(); index < count; index++)
            __find_generic_local_functions(node->child_at(index), blocks, found, variables, block || (holder && in_block));

        if (block)
            blocks.pop_back();
    }

    // The names of the calls of a local function that has type params are the name of its method (what the function is called in the code is its name
    // in the block that has it).
    static void __rename_local_function(ast_node_t * node, name_t from, name_t to)
    {
        std::vector<expression_t *> exps;
        __collect_expressions(node, exps, true);

        for (expression_t * exp : exps)
        {
            if (exp->this_family() != expression_family_t::name)
                continue;

            auto * name_exp = (name_expression_t *)exp;
            if (name_exp->name != from)
                continue;

            // x.F is a member of x.
            binary_expression_t * binary = dynamic_cast<binary_expression_t *>(exp->parent);
            if (binary != nullptr && binary->op() == operator_t::member_point && binary->exp2() == exp)
                continue;

            name_exp->name = to;
        }
    }

    // The local functions that have type params, T Id<T>(T x) => x; , are static generic methods of the type that has the method: the builder
    // keeps the method (the statement has nothing), the type takes it with a name that is made for it, and the names of its calls (in the block that has it,
    // and in the functions of the block) are the name of the method. It has no variable of the method: the names that it uses are those of the type.
    void type_ast_node_t::__lower_generic_local_functions(ast_walk_context_t & context)
    {
        std::vector<method_ast_node_t *> work;
        this->each_child_node<method_ast_node_t>(__methods__, [&](method_ast_node_t * method) {
            if (method != nullptr)
                work.push_back(method);
        });

        // (The methods that are made are walked too: a function in a function.)
        for (size_t index = 0; index < work.size(); index++)
        {
            method_ast_node_t * owner = work[index];

            std::vector<__generic_local_t> found;
            std::vector<ast_node_t *> blocks;
            std::vector<__block_variable_t> variables;
            __find_generic_local_functions(owner->child_at(method_ast_node_t::__body__), blocks, found, variables);

            if (found.empty())
                continue;

            string_t owner_text = __generated_owner(this->to_full_name(), (method_t *)owner);
            std::vector<method_ast_node_t *> hoisted;

            for (size_t k = 0; k < found.size(); k++)
            {
                auto * method = (method_ast_node_t *)found[k].statement->generic_local_method;
                hoisted.push_back(method);

                name_t local_name = method->name;
                name_t method_name = __to_name(__generated_name(_T("local_function"), string_t(_str(local_name)) + _T("_") + _F(_T("%1%"), (int)k), owner_text));

                // The block that has the function, and the functions of that block that are made (they call it too).
                ast_node_t * scope = found[k].blocks.empty()? owner->child_at(method_ast_node_t::__body__) : found[k].blocks.back();
                __rename_local_function(scope, local_name, method_name);

                for (size_t j = 0; j < found.size(); j++)
                {
                    if (std::find(found[j].blocks.begin(), found[j].blocks.end(), scope) != found[j].blocks.end())
                        __rename_local_function(found[j].statement->generic_local_method, local_name, method_name);
                }

                method->name = method_name;

                // The names that the function does not see: the params of the method, the variables of the blocks that have the function.
                auto * outer_names = new std::vector<name_t>();
                if (((method_t *)owner)->params != nullptr)
                {
                    for (param_t * param : *((method_t *)owner)->params)
                        outer_names->push_back(param->name);
                }

                for (const __block_variable_t & variable : variables)
                {
                    if (std::find(found[k].blocks.begin(), found[k].blocks.end(), variable.block) != found[k].blocks.end())
                        outer_names->push_back(variable.name);
                }

                ((method_t *)method)->generic_local_name = local_name;
                ((method_t *)method)->generic_local_outer = outer_names;
            }

            for (size_t k = 0; k < found.size(); k++)
            {
                method_ast_node_t * method = hoisted[k];
                found[k].statement->generic_local_method = nullptr;

                method->on_commit();
                method->trait = method_trait_t::normal;

                decorate_value_t dv = decorate_value_t::default_value;
                dv.is_static = true;
                dv.access = access_value_t::private_;
                method->decorate = __new_obj<decorate_t>(dv);

                this->append_child(__methods__, method);
                this->methods.push_back((method_t *)method);

                this->__mark_generated(context, (method_t *)method, (method_t *)method);
                work.push_back(method);
            }
        }
    }

    // Makes the iterators of the methods that have yield statements.
    void type_ast_node_t::__lower_iterators(ast_walk_context_t & context)
    {
        // The local functions that have type params.
        __lower_generic_local_functions(context);

        static int iterator_count = 0;

        // The methods are found first: the iterators change the members.
        std::vector<method_ast_node_t *> methods, async_methods, entry_methods;
        this->each_child_node<method_ast_node_t>(__methods__, [&](method_ast_node_t * method) {
            if (method == nullptr)
                return;

            bool has_args, returns_int;
            if (__is_entry_to_lower(method, has_args, returns_int))
            {
                entry_methods.push_back(method);
                return;
            }

            ast_node_t * body = method->child_at(method_ast_node_t::__body__);
            if (__has_yield(body))
            {
                // yield and await in a method that returns IAsyncEnumerable<T>.
                if (method->type_name != nullptr && __is_async_enumerable_text(string_t(_str(method->type_name))))
                    async_methods.push_back(method);
                else
                    methods.push_back(method);
            }
            else if (__has_await(body) && method->type_name != nullptr
                        && __is_task_text(string_t(_str(method->type_name))))
            {
                async_methods.push_back(method);
            }
        });

        for (method_ast_node_t * method : methods)
        {
            __lower_iterator(context, method, ++iterator_count);
        }

        for (method_ast_node_t * method : async_methods)
        {
            __lower_async(context, method, ++iterator_count);
        }

        for (method_ast_node_t * method : entry_methods)
        {
            __lower_entry_point(context, method);
        }
    }

    // Makes the entry point that the runtime calls: it has no params and no result. The method of the user (with the params
    // String[] args, and/or Int32 as the result) is called by it, with the arguments of the program; the result is the exit code.
    void type_ast_node_t::__lower_entry_point(ast_walk_context_t & context, method_ast_node_t * method)
    {
        bool has_args, returns_int;
        if (!__is_entry_to_lower(method, has_args, returns_int))
            return;

        string_t name = _str(method->name);
        string_t owner_text = __generated_owner(this->to_full_name(), (method_t *)method);
        string_t work_name = __generated_name(_T("entry"), 0, owner_text);

        string_t return_type = _str(method->type_name);
        string_t params_text = has_args? string_t(_str((*method->params)[0]->type_name)) + _T(" ") + string_t(_str((*method->params)[0]->name))
                                       : string_t();

        string_t call = work_name + _T("(") + (has_args? string_t(_T("System.Environment.GetProgramArguments()")) : string_t()) + _T(")");
        string_t statement = returns_int? _T("System.Environment.ExitCode = ") + call + _T(";") : call + _T(";");

        string_t text = string_t(_T("public class __Snippet { public static void ")) + name + _T("() { ") + statement + _T(" }")
                        + _T(" private static ") + return_type + _T(" ") + work_name + _T("(") + params_text + _T(") { } }");

        ast_node_t * root = __parse_snippet(text);
        if (root == nullptr || root->child_count() == 0)
            return;

        type_ast_node_t * snippet = (type_ast_node_t *)root->child_at(0);
        ast_node_t * methods_node = snippet == nullptr? nullptr : snippet->child_at(__methods__);
        if (methods_node == nullptr || methods_node->child_count() < 2)
            return;

        method_ast_node_t * new_method = (method_ast_node_t *)methods_node->child_at(0);
        method_ast_node_t * work_method = (method_ast_node_t *)methods_node->child_at(1);

        // The body and the params of the method of the user go to the method that does the work; the method of the user
        // (it has the attribute EntryPoint) has the body that calls it.
        ast_node_t * old_body = method->child_at(method_ast_node_t::__body__);
        method_body_t * old_body_object = method->body;

        method->set_child(method_ast_node_t::__body__, new_method->child_at(method_ast_node_t::__body__));
        method->body = new_method->body;

        if (has_args)
        {
            work_method->set_child(method_ast_node_t::__params__, method->child_at(method_ast_node_t::__params__));
            work_method->params = method->params;

            // The entry point of the runtime has no params: an empty node.
            params_ast_node_t * empty = __new_obj<params_ast_node_t>(this->__context);
            empty->on_commit();

            method->set_child(method_ast_node_t::__params__, empty);
            method->params = empty;
        }

        if (returns_int)
        {
            method->set_child(method_ast_node_t::__type_name__, new_method->child_at(method_ast_node_t::__type_name__));
            method->type_name = new_method->type_name;
        }

        work_method->set_child(method_ast_node_t::__body__, old_body);
        work_method->body = old_body_object;

        this->append_child(__methods__, work_method);
        this->methods.push_back((method_t *)work_method);

        this->__mark_generated(context, (method_t *)work_method, (method_t *)work_method);
    }

    // The type, with the generic params of a list changed to those that are at the same place of
    // another list (T of a method to T of the class of the state object of an iterator).
    static type_t * __remap_generic_params(type_t * type, generic_params_t * from,
                                                         generic_params_t * to)
    {
        if (type == nullptr || from == nullptr || to == nullptr)
            return type;

        if (is_generic_param(type))
        {
            for (size_t k = 0, count = std::min(from->size(), to->size()); k < count; k++)
            {
                if ((*from)[k] == (generic_param_t *)type)
                    return (*to)[k];
            }

            return type;
        }

        if (is_generic(type))
        {
            generic_type_t * generic_type = (generic_type_t *)type;

            type_collection_t args;
            for (typex_t arg : generic_type->args)
                args.push_back(__remap_generic_params((type_t *)arg, from, to));

            return __XPool.new_generic_type(generic_type->template_, args, generic_type->host_type);
        }

        if (type->this_gtype() == gtype_t::array)
        {
            array_type_t * array_type = (array_type_t *)type;
            type_t * element = __remap_generic_params(array_type->element_type, from, to);

            return element == array_type->element_type? type
                        : __XPool.new_array_type(element, array_type->dimension);
        }

        return type;
    }

    // Makes the iterator of a method. The method that has yield statements makes an object of
    // a class that is made here, the state, that has the params of the method, and is an
    // IEnumerator<T> and an IEnumerable<T> that calls a delegate to go to the next item. The
    // body of the method goes to a new method that is that delegate: its first param is the state
    // object, its local variables are fields of it, and the yield statements are the places
    // where it goes on (see method_ast_node_t::__walk_iterator_end).
    void type_ast_node_t::__lower_iterator(ast_walk_context_t & context,
                                           method_ast_node_t * method, int id)
    {
        #define __Fail(_reason)                                                         \
            do {                                                                        \
                this->__log((ast_node_t *)method, __c_t::iterator_not_supported,        \
                                                    _str(method->name), _T(_reason));   \
                return;                                                                 \
            } while (false)

        // A generic method: the state object is a generic class that has the generic params of
        // the method, the method that does the work is a generic method of the same class (it
        // is called by the state object, a delegate cannot take the generic params).
        bool generic_method = method->generic_params != nullptr && method->generic_params->size() > 0;
        string_t generic_text;

        // The constraints of the params: where T : class, new(), IFoo. The state class and the method
        // that does the work have the same ones.
        string_t constraints_text;

        if (generic_method)
        {
            if (method->constraints != nullptr)
            {
                for (generic_constraint_t * constraint : *method->constraints)
                {
                    if (constraint->value_expression != nullptr)     // A condition on values: not about a type.
                        continue;

                    string_t items;
                    auto add = [&](const string_t & item) {
                        items += (items.empty()? _T("") : _T(", ")) + item;
                    };

                    if (bit_has_flag(constraint->cttype, generic_constraint_ttype_t::class_))
                        add(_T("class"));

                    if (bit_has_flag(constraint->cttype, generic_constraint_ttype_t::struct_))
                        add(_T("struct"));

                    for (type_name_t * type_name : constraint->type_names)
                        add(_str(type_name));

                    if (bit_has_flag(constraint->cttype, generic_constraint_ttype_t::new_))
                        add(_T("new()"));

                    if (!items.empty())
                    {
                        constraints_text += _T(" where ") + string_t(_str(constraint->param_name))
                                                                                + _T(" : ") + items;
                    }
                }
            }

            for (generic_param_t * gp : *method->generic_params)
            {
                // The items of a params generic param (T ...) are the last ones of the params.
                bool is_pack = gp->param_type == generic_param_type_t::params;
                if (gp->param_type != generic_param_type_t::__default__ && !is_pack)
                    __Fail("a generic method that has an out generic param");

                generic_text += generic_text.empty()? _T("<") : _T(", ");
                generic_text += _str(gp->name);

                if (is_pack)
                    generic_text += _T(" ...");
            }

            generic_text += _T(">");
        }

        // IEnumerable<T> or IEnumerator<T>.
        string_t return_type = method->type_name != nullptr?
                                        string_t(_str(method->type_name)) : string_t();

        auto lt = return_type.find(_T('<')), gt = return_type.rfind(_T('>'));
        if (lt == string_t::npos || gt == string_t::npos || gt < lt)
        {
            this->__log((ast_node_t *)method, __c_t::iterator_return_type_invalid,
                                                            (method_t *)method);
            return;
        }

        string_t head = return_type.substr(0, lt);
        string_t element = return_type.substr(lt + 1, gt - lt - 1);

        if (!__ends_with(head, _T("IEnumerable")) && !__ends_with(head, _T("IEnumerator")))
        {
            this->__log((ast_node_t *)method, __c_t::iterator_return_type_invalid,
                                                            (method_t *)method);
            return;
        }

        // The params.
        string_t params_text, ctor_params, ctor_assigns, fields_text, args_text;

        // The values of the params, that a new state object takes when the iterator is enumerated again.
        string_t copy_args;

        // The items of a params generic param (T ... items): the state object keeps them as a tuple,
        // the method that does the work takes them again.
        string_t pack_param_text, pack_tuple_text;

        if (method->params != nullptr)
        {
            for (param_t * param : *method->params)
            {
                // A params array is an array like any other: the state object keeps it.
                if (param->ptype == param_type_t::ref || param->ptype == param_type_t::out)
                    __Fail("a ref or out param");

                string_t type_text = _str(param->type_name);
                string_t name_text = _str(param->name);

                if (param->ptype == param_type_t::extends)
                {
                    if (!pack_param_text.empty())
                        __Fail("more than one params generic param");

                    pack_tuple_text = _T("ITuple<") + type_text + _T(" ...>");
                    pack_param_text = type_text + _T(" ... ") + name_text;

                    if (!params_text.empty())
                    {
                        params_text += _T(", ");
                        args_text += _T(", ");
                    }

                    params_text += pack_param_text;
                    args_text += _T("ITuple.Create(") + name_text + _T(" ...)");

                    copy_args += (copy_args.empty()? string_t() : string_t(_T(", "))) + _T("this.@PACK@");

                    ctor_params += _T(", ") + pack_tuple_text + _T(" p_") + name_text;
                    ctor_assigns += _T(" this.@PACK@ = p_") + name_text + _T(";");
                    fields_text += string_t(_T(" public ")) + pack_tuple_text + _T(" @PACK@;");

                    continue;
                }

                if (!params_text.empty())
                {
                    params_text += _T(", ");
                    args_text += _T(", ");
                }

                params_text += type_text + _T(" ") + name_text;
                args_text += name_text;
                copy_args += (copy_args.empty()? string_t() : string_t(_T(", "))) + _T("this.") + name_text;

                ctor_params += _T(", ") + type_text + _T(" p_") + name_text;
                ctor_assigns += _T(" this.") + name_text + _T(" = p_") + name_text + _T(";");
                fields_text += string_t(_T(" public "))
                                + type_text + _T(" ") + name_text + _T(";");
            }
        }

        string_t name = _str(method->name);
        string_t owner_text = __generated_owner(this->to_full_name(), (method_t *)method);
        string_t state_name = __generated_name(_T("iterator"), 0, owner_text);
        string_t move_name = __generated_name(_T("move"), 0, owner_text);
        bool is_static = method->is_static();
        string_t G;

        string_t state_head = G + _T("public class ") + state_name + generic_text
            + _T(" : IEnumerator<") + element + _T(">, IEnumerable<") + element + _T(">")
            + constraints_text + _T(" {");

        string_t state_tail =
            _T(" ") + G + _T("public ") + element + _T(" Current { get { return @CURRENT@; } }");

        string_t state_end =
            _T(" ") + G + _T("public Void Reset() { throw new InvalidOperationException(")
            + _T("\"The iterator cannot be reset.\"); }")
            + _T(" ") + G + _T("public Void Dispose() { }")
            + _T(" ") + G + _T("public Void @FINISH@() { @STATE@ = -1; }")
            + _T(" ") + G + _T("public IEnumerator<") + element
            + _T("> GetEnumerator() { if (!@TAKEN@) { @TAKEN@ = true; return this; } return new @FRESH@; }")
            + _T(" }");

        // The first enumeration is done by the object itself; the next ones get a new object that starts again.
        string_t fresh_text;

        string_t state_text, methods_text;

        if (generic_method)
        {
            // The method that does the work is a method of the object that has the method of the
            // user, when it is not static: the state object has it, to call it.
            string_t host_text = _str(this->name);
            if (this->params != nullptr && this->params->size() > 0)
            {
                host_text += _T("<");
                for (size_t k = 0; k < this->params->size(); k++)
                    host_text += (k > 0? _T(", ") : _T("")) + string_t(_str((*this->params)[k]->name));

                host_text += _T(">");
            }

            string_t owner_field = is_static? string_t() : _T(" ") + G + _T("public ") + host_text
                                                            + _T(" @HOST@;");
            string_t owner_param = is_static? string_t() : host_text + _T(" host");
            string_t owner_assign = is_static? string_t() : _T(" this.@HOST@ = host;");
            string_t owner_call = is_static? host_text : string_t(_T("@HOST@"));

            // The state class, it calls the method that does the work.
            fresh_text = state_name + generic_text + _T("(") + (is_static? string_t() : string_t(_T("this.@HOST@")))
                + (is_static || copy_args.empty()? string_t() : string_t(_T(", "))) + copy_args + _T(")");

            state_text = state_head
                + _T(" ") + G + _T("public Boolean @TAKEN@;")
                + _T(" ") + G + _T("public Int32 @STATE@; ") + G + _T("public ") + element
                + _T(" @CURRENT@;") + owner_field + fields_text
                + _T(" ") + G + _T("public ") + state_name + _T("(") + owner_param
                + (owner_param.empty() || ctor_params.empty()? string_t() : string_t(_T(", ")))
                + (ctor_params.empty()? string_t() : ctor_params.substr(2))
                + _T(") {") + owner_assign + ctor_assigns + _T(" }")
                + state_tail
                + _T(" ") + G + _T("public Boolean MoveNext() { return ") + owner_call
                + _T(".") + move_name + generic_text + _T("(this")
                + (pack_param_text.empty()? string_t() : string_t(_T(", this.@PACK@ ...")))
                + _T("); }")
                + state_end;

            // The method of the user, that makes the state object, and the method that does the
            // work.
            methods_text =
                string_t(_T("public class __Snippet { public ")) + return_type + _T(" ") + name
                + generic_text + _T("(") + params_text + _T(")") + constraints_text + _T(" {")
                + _T(" return new ") + state_name + generic_text + _T("(")
                + (is_static? string_t() : string_t(_T("this")))
                + (is_static || args_text.empty()? string_t() : string_t(_T(", "))) + args_text
                + _T("); }")
                + _T(" ") + G + _T("public ") + string_t(is_static? _T("static ") : _T(""))
                + _T("Boolean ") + move_name + generic_text
                + _T("(Object @SOURCE@")
                + (pack_param_text.empty()? string_t() : _T(", ") + pack_param_text)
                + _T(")") + constraints_text + _T(" {")
                + _T(" ((") + state_name + generic_text + _T(")@SOURCE@).@FINISH@();")
                + _T(" return false; } }");
        }
        else
        {
            // The state class.
            fresh_text = state_name + _T("(this.@DELEGATE@") + (copy_args.empty()? string_t() : _T(", ") + copy_args) + _T(")");

            state_text = state_head
                + _T(" ") + G + _T("public Boolean @TAKEN@;")
                + _T(" ") + G + _T("public Int32 @STATE@; ") + G + _T("public ") + element
                + _T(" @CURRENT@;")
                + _T(" ") + G + _T("public Delegate<Boolean, Object> @DELEGATE@;") + fields_text
                + _T(" ") + G + _T("public ") + state_name
                + _T("(Delegate<Boolean, Object> move") + ctor_params
                + _T(") { @DELEGATE@ = move;") + ctor_assigns + _T(" }")
                + state_tail
                + _T(" ") + G + _T("public Boolean MoveNext() { return @DELEGATE@(this); }")
                + state_end;

            // The method of the user, that makes the state object, and the method that does the
            // work.
            methods_text =
                string_t(_T("public class __Snippet { public ")) + return_type + _T(" ") + name + _T("(") + params_text + _T(") {")
                + _T(" Delegate<Boolean, Object> @DELEGATE@ = ") + move_name + _T(";")
                + _T(" return new ") + state_name + _T("(@DELEGATE@")
                + (args_text.empty()? string_t() : _T(", ") + args_text) + _T("); }")
                + _T(" ") + G + _T("private ") + string_t(is_static? _T("static ") : _T(""))
                + _T("Boolean ") + move_name + _T("(Object @SOURCE@) {")
                + _T(" ((") + state_name + _T(")@SOURCE@).@FINISH@(); return false; } }");
        }

        string_t state_field = __generated_name(_T("state"), string_t(), state_name);
        string_t current_field = __generated_name(_T("current"), string_t(), state_name);
        string_t delegate_field = __generated_name(_T("delegate"), string_t(), state_name);
        string_t finish_name = __generated_name(_T("finish"), string_t(), state_name);
        string_t source_name = __generated_name(_T("source"), string_t(), state_name);
        string_t host_field = __generated_name(_T("host"), string_t(), state_name);
        string_t pack_field = __generated_name(_T("pack"), string_t(), state_name);

        string_t taken_field = __generated_name(_T("taken"), string_t(), state_name);

        for (string_t * text : { &state_text, &methods_text })
        {
            __replace_marks(*text, _T("@FRESH@"), fresh_text);
            __replace_marks(*text, _T("@TAKEN@"), taken_field);
            __replace_marks(*text, _T("@STATE@"), state_field);
            __replace_marks(*text, _T("@CURRENT@"), current_field);
            __replace_marks(*text, _T("@DELEGATE@"), delegate_field);
            __replace_marks(*text, _T("@FINISH@"), finish_name);
            __replace_marks(*text, _T("@SOURCE@"), source_name);
            __replace_marks(*text, _T("@HOST@"), host_field);
            __replace_marks(*text, _T("@PACK@"), pack_field);
        }

        ast_node_t * state_root = __parse_snippet(state_text);
        ast_node_t * methods_root = __parse_snippet(methods_text);

        if (state_root == nullptr || methods_root == nullptr
                    || state_root->child_count() == 0 || methods_root->child_count() == 0)
        {
            __Fail("its code cannot be made");
        }

        type_ast_node_t * state_node = (type_ast_node_t *)state_root->child_at(0);
        type_ast_node_t * snippet = (type_ast_node_t *)methods_root->child_at(0);

        ast_node_t * methods_node = snippet->child_at(__methods__);
        if (state_node == nullptr || methods_node == nullptr || methods_node->child_count() < 2)
            __Fail("its code cannot be made");

        method_ast_node_t * new_method = (method_ast_node_t *)methods_node->child_at(0);
        method_ast_node_t * move_method = (method_ast_node_t *)methods_node->child_at(1);

        // The body of the method of the user goes to the method that does the work, and
        // the method of the user has the body that makes the state object.
        ast_node_t * old_body = method->child_at(method_ast_node_t::__body__);
        method_body_t * old_body_object = method->body;

        method->set_child(method_ast_node_t::__body__,
                                    new_method->child_at(method_ast_node_t::__body__));
        method->body = new_method->body;

        // The end of the method that does the work: the iterator is finished.
        method_body_ast_node_t * tail_node =
                    (method_body_ast_node_t *)move_method->child_at(method_ast_node_t::__body__);
        method_body_ast_node_t * old_body_node = (method_body_ast_node_t *)old_body;

        tail_node->each_child_node<ast_node_t>(method_body_ast_node_t::__statements__,
            [&](ast_node_t * statement) {
                old_body_node->append_child(method_body_ast_node_t::__statements__, statement);
            }
        );

        for (statement_t * statement : move_method->body->statements)
        {
            old_body_object->statements.push_back(statement);
        }

        move_method->set_child(method_ast_node_t::__body__, old_body);
        move_method->body = old_body_object;

        iterator_info_t * info = __new_obj<iterator_info_t>();
        info->params = method->params;
        info->user_method = (method_t *)method;
        info->state_type = state_node;
        move_method->iterator_info = info;

        this->append_child(__methods__, move_method);
        this->methods.push_back((method_t *)move_method);

        this->__mark_generated_type(context, (general_type_t *)state_node);
        this->__mark_generated(context, (method_t *)move_method, (method_t *)move_method);

        // The state class is a nest type of this type: it is walked with the members of the type.
        // (A part of a partial type has its own nodes: the type is the first part.)
        this->append_child(__nest_types__, state_node);
        (__merged_first != nullptr? __merged_first : this)->nest_types.push_back((type_t *)state_node);

        #undef __Fail
    }

    // Makes the state machine of a method that returns Task or Task<T> and has await expressions. Like an iterator: the
    // method makes an object of a class that is made here (the state), that has the params of the method and the builder of the
    // task, and runs the method that does the work (the body of the method) until the first await that waits. That await
    // keeps the state, asks the awaiter to queue the method again to the thread pool, and returns. The method that does the work
    // is called by another one that gives the exception that it throws to the task. See method_ast_node_t::__walk_iterator_end.
    void type_ast_node_t::__lower_async(ast_walk_context_t & context,
                                        method_ast_node_t * method, int id)
    {
        #define __Fail(_reason)                                                         \
            do {                                                                        \
                this->__log((ast_node_t *)method, __c_t::await_not_supported,           \
                                                    _str(method->name), _T(_reason));   \
                return;                                                                 \
            } while (false)

        // A generic method: the state object is a generic class that has the generic params of the method, the methods that do the work are
        // generic methods of the same class (the state object calls them: a delegate cannot take the generic params, see __lower_iterator).
        bool generic_method = method->generic_params != nullptr && method->generic_params->size() > 0;
        string_t generic_text, constraints_text;

        if (generic_method)
        {
            if (method->constraints != nullptr)
            {
                for (generic_constraint_t * constraint : *method->constraints)
                {
                    if (constraint->value_expression != nullptr)     // A condition on values: not about a type.
                        continue;

                    string_t items;
                    auto add = [&](const string_t & item) {
                        items += (items.empty()? _T("") : _T(", ")) + item;
                    };

                    if (bit_has_flag(constraint->cttype, generic_constraint_ttype_t::class_))
                        add(_T("class"));

                    if (bit_has_flag(constraint->cttype, generic_constraint_ttype_t::struct_))
                        add(_T("struct"));

                    for (type_name_t * type_name : constraint->type_names)
                        add(_str(type_name));

                    if (bit_has_flag(constraint->cttype, generic_constraint_ttype_t::new_))
                        add(_T("new()"));

                    if (!items.empty())
                    {
                        constraints_text += _T(" where ") + string_t(_str(constraint->param_name)) + _T(" : ") + items;
                    }
                }
            }

            for (generic_param_t * gp : *method->generic_params)
            {
                if (gp->param_type != generic_param_type_t::__default__)
                    __Fail("a generic method that has an out generic param or a params one");

                generic_text += generic_text.empty()? _T("<") : _T(", ");
                generic_text += _str(gp->name);
            }

            generic_text += _T(">");
        }

        // The problems of the awaits.
        const char_t * problem = __await_problem(method->child_at(method_ast_node_t::__body__), false);
        if (problem != nullptr)
        {
            this->__log((ast_node_t *)method, __c_t::await_not_supported, _str(method->name), problem);
            return;
        }

        // Task or Task<T>, or IAsyncEnumerable<T> (an iterator: each MoveNextAsync runs the method until the next yield).
        string_t return_type = _str(method->type_name);
        auto lt = return_type.find(_T('<')), gt = return_type.rfind(_T('>'));

        bool has_result = lt != string_t::npos && gt != string_t::npos && gt > lt;
        string_t result = has_result? return_type.substr(lt + 1, gt - lt - 1) : string_t();

        bool iterator_mode = __is_async_enumerable_text(return_type);
        string_t element = iterator_mode? result : string_t();

        string_t builder_type = iterator_mode? string_t(_T("AsyncTaskBuilder<Boolean>"))
                                : string_t(_T("AsyncTaskBuilder"))
                                    + (has_result? _T("<") + result + _T(">") : string_t());

        // The params.
        string_t params_text, ctor_params, ctor_assigns, fields_text, args_text;

        if (method->params != nullptr)
        {
            for (param_t * param : *method->params)
            {
                if (param->ptype == param_type_t::ref || param->ptype == param_type_t::out)
                    __Fail("a ref or out param");

                if (param->ptype == param_type_t::extends)
                    __Fail("a params generic param");

                string_t type_text = _str(param->type_name);
                string_t name_text = _str(param->name);

                if (!params_text.empty())
                {
                    params_text += _T(", ");
                    args_text += _T(", ");
                }

                params_text += type_text + _T(" ") + name_text;
                args_text += name_text;

                ctor_params += _T(", ") + type_text + _T(" p_") + name_text;
                ctor_assigns += _T(" this.") + name_text + _T(" = p_") + name_text + _T(";");
                fields_text += string_t(_T(" public "))
                                + type_text + _T(" ") + name_text + _T(";");
            }
        }

        string_t name = _str(method->name);
        string_t owner_text = __generated_owner(this->to_full_name(), (method_t *)method);
        string_t state_name = __generated_name(_T("async"), 0, owner_text);
        string_t move_name = __generated_name(_T("move"), 0, owner_text);
        string_t work_name = __generated_name(_T("work"), 0, owner_text);
        string_t static_text = method->is_static()? _T("static ") : _T("");
        string_t G;

        // Task Main(): the program ends when the task does.
        bool entry_main = !iterator_mode && method->is_static() && name == _T("Main")
                            && (method->params == nullptr || method->params->size() == 0);

        // The state class.
        string_t state_text, methods_text;

        // A generic method: the state object has the object of the method (not static), and calls the method that does the work itself.
        string_t host_text = _str(this->name);
        if (this->params != nullptr && this->params->size() > 0)
        {
            host_text += _T("<");
            for (size_t k = 0; k < this->params->size(); k++)
                host_text += (k > 0? _T(", ") : _T("")) + string_t(_str((*this->params)[k]->name));

            host_text += _T(">");
        }

        bool is_static = method->is_static();
        string_t owner_field = !generic_method || is_static? string_t() : _T(" public ") + host_text + _T(" @HOST@;");

        // The params of the constructor of the state object: the delegate of the method that does the work (a method that is not
        // generic), the object of the method (a generic one that is not static), and the params of the method of the user.
        string_t owner_param = generic_method? (is_static? string_t() : host_text + _T(" host")) : string_t(_T("Delegate<Void, Object> move"));
        string_t constructor_params = owner_param + (owner_param.empty() && !ctor_params.empty()? ctor_params.substr(2) : ctor_params);
        string_t owner_assign = !generic_method || is_static? string_t() : string_t(_T(" this.@HOST@ = host;"));
        string_t owner_call = is_static? host_text : string_t(_T("@HOST@"));

        string_t run_text = generic_method? owner_call + _T(".") + move_name + generic_text + _T("(this);")
                                          : string_t(_T("@DELEGATE@(this);"));

        // What the method of the user passes to the constructor: the object (a generic method that is not static), or the delegate, and the params.
        string_t new_args = generic_method? (is_static? args_text : string_t(_T("this")) + (args_text.empty()? string_t() : _T(", ") + args_text))
                                          : string_t(_T("@DELEGATE@")) + (args_text.empty()? string_t() : _T(", ") + args_text);

        if (!iterator_mode)
        {
            state_text = G + _T("public class ") + state_name + generic_text + constraints_text + _T(" {")
                + _T(" public Int32 @STATE@; public ") + builder_type + _T(" @BUILDER@;")
                + _T(" public Delegate<Void, Object> @DELEGATE@;")
                + _T(" public Delegate<Void> @CONT@; public Delegate<Void> @RUNDEL@;") + owner_field + fields_text
                + _T(" public ") + state_name + _T("(") + constructor_params + _T(") {")
                + (generic_method? string_t() : string_t(_T(" @DELEGATE@ = move;"))) + _T(" @BUILDER@ = new ") + builder_type + _T("();")
                + _T(" @RUNDEL@ = @RUN@; @CONT@ = @QUEUE@;") + owner_assign + ctor_assigns + _T(" }")
                + _T(" public Void @RUN@() { ") + run_text + _T(" }")
                + _T(" public Void @QUEUE@() { AsyncTaskBuilder.Schedule(@RUNDEL@); }")
                + _T(" }");

            // The method of the user (it makes the state object and runs it), the method that calls the one that does the
            // work, and the method that does the work (its body is the one of the method of the user).
            methods_text =
                string_t(_T("public class __Snippet { public ")) + return_type + _T(" ") + name + generic_text + _T("(") + params_text + _T(")")
                + constraints_text + _T(" {")
                + (generic_method? string_t() : _T(" Delegate<Void, Object> @DELEGATE@ = ") + move_name + _T(";"))
                + _T(" ") + state_name + generic_text + _T(" @MACHINE@ = new ") + state_name + generic_text + _T("(")
                + new_args
                + _T(");")
                + _T(" @MACHINE@.@RUN@();")
                + (entry_main? _T(" @MACHINE@.@BUILDER@.Task.Wait();") : _T(""))
                + _T(" return @MACHINE@.@BUILDER@.Task; }")
                + _T(" private ") + static_text + _T("Void ") + move_name + generic_text + _T("(Object @SOURCE@)") + constraints_text + _T(" {")
                + _T(" try { ") + work_name + generic_text + _T("(@SOURCE@); }")
                + _T(" catch (Exception @ERROR@) { ((") + state_name + generic_text + _T(")@SOURCE@).@BUILDER@.SetException(@ERROR@); } }")
                + _T(" private ") + static_text + _T("Void ") + work_name + generic_text + _T("(Object @SOURCE@)") + constraints_text + _T(" {")
                + _T(" ((") + state_name + generic_text + _T(")@SOURCE@).@BUILDER@.SetResult(")
                + (has_result? _T("default(") + result + _T(")") : string_t()) + _T("); } }");
        }
        else
        {
            // An async iterator: MoveNextAsync makes the task of the next item, and runs the method until it gives the item (yield
            // return: the task ends with true), or ends (false).
            string_t task_type = _T("Task");

            state_text = G + _T("public class ") + state_name + generic_text + _T(" : IAsyncEnumerator<") + element
                + _T(">, IAsyncEnumerable<") + element + _T(">") + constraints_text + _T(" {")
                + _T(" public Int32 @STATE@; public ") + element + _T(" @CURRENT@; public ") + builder_type + _T(" @BUILDER@;")
                + _T(" public Delegate<Void, Object> @DELEGATE@;")
                + _T(" public Delegate<Void> @CONT@; public Delegate<Void> @RUNDEL@;") + owner_field + fields_text
                + _T(" public ") + state_name + _T("(") + constructor_params + _T(") {")
                + (generic_method? string_t() : string_t(_T(" @DELEGATE@ = move;"))) + _T(" @RUNDEL@ = @RUN@; @CONT@ = @QUEUE@;")
                + owner_assign + ctor_assigns + _T(" }")
                + _T(" public ") + element + _T(" Current { get { return @CURRENT@; } }")
                + _T(" public ") + task_type + _T("<Boolean> MoveNextAsync() {")
                + _T(" if (@STATE@ == -1) return ") + task_type + _T(".FromResult<Boolean>(false);")
                + _T(" ") + builder_type + _T(" next = new ") + builder_type + _T("(); @BUILDER@ = next;")
                + _T(" @RUN@(); return next.Task; }")
                + _T(" public ") + task_type + _T(" DisposeAsync() { @STATE@ = -1; return ") + task_type + _T(".CompletedTask; }")
                + _T(" public IAsyncEnumerator<") + element + _T("> GetAsyncEnumerator() { return this; }")
                + _T(" public Void @FINISH@() { @STATE@ = -1; }")
                + _T(" public Void @RUN@() { ") + run_text + _T(" }")
                + _T(" public Void @QUEUE@() { AsyncTaskBuilder.Schedule(@RUNDEL@); }")
                + _T(" }");

            methods_text =
                string_t(_T("public class __Snippet { public ")) + return_type + _T(" ") + name + generic_text + _T("(") + params_text + _T(")")
                + constraints_text + _T(" {")
                + (generic_method? string_t() : _T(" Delegate<Void, Object> @DELEGATE@ = ") + move_name + _T(";"))
                + _T(" return new ") + state_name + generic_text + _T("(") + new_args + _T("); }")
                + _T(" private ") + static_text + _T("Void ") + move_name + generic_text + _T("(Object @SOURCE@)") + constraints_text + _T(" {")
                + _T(" try { ") + work_name + generic_text + _T("(@SOURCE@); }")
                + _T(" catch (Exception @ERROR@) { ((") + state_name + generic_text + _T(")@SOURCE@).@FINISH@();")
                + _T(" ((") + state_name + generic_text + _T(")@SOURCE@).@BUILDER@.SetException(@ERROR@); } }")
                + _T(" private ") + static_text + _T("Void ") + work_name + generic_text + _T("(Object @SOURCE@)") + constraints_text + _T(" {")
                + _T(" ((") + state_name + generic_text + _T(")@SOURCE@).@FINISH@();")
                + _T(" ((") + state_name + generic_text + _T(")@SOURCE@).@BUILDER@.SetResult(false); } }");
        }

        string_t state_field = __generated_name(_T("state"), string_t(), state_name);
        string_t current_field = __generated_name(_T("current"), string_t(), state_name);
        string_t finish_name = __generated_name(_T("finish"), string_t(), state_name);
        string_t builder_field = __generated_name(_T("builder"), string_t(), state_name);
        string_t delegate_field = __generated_name(_T("delegate"), string_t(), state_name);
        string_t cont_field = __generated_name(_T("cont"), string_t(), state_name);
        string_t run_delegate_field = __generated_name(_T("rundelegate"), string_t(), state_name);
        string_t run_name = __generated_name(_T("run"), string_t(), state_name);
        string_t queue_name = __generated_name(_T("queue"), string_t(), state_name);
        string_t machine_name = __generated_name(_T("machine"), string_t(), state_name);
        string_t error_name = __generated_name(_T("error"), string_t(), state_name);
        string_t source_name = __generated_name(_T("source"), string_t(), state_name);
        string_t host_field = __generated_name(_T("host"), string_t(), state_name);

        for (string_t * text : { &state_text, &methods_text })
        {
            __replace_marks(*text, _T("@STATE@"), state_field);
            __replace_marks(*text, _T("@HOST@"), host_field);
            __replace_marks(*text, _T("@CURRENT@"), current_field);
            __replace_marks(*text, _T("@FINISH@"), finish_name);
            __replace_marks(*text, _T("@BUILDER@"), builder_field);
            __replace_marks(*text, _T("@DELEGATE@"), delegate_field);
            __replace_marks(*text, _T("@CONT@"), cont_field);
            __replace_marks(*text, _T("@RUNDEL@"), run_delegate_field);
            __replace_marks(*text, _T("@RUN@"), run_name);
            __replace_marks(*text, _T("@QUEUE@"), queue_name);
            __replace_marks(*text, _T("@MACHINE@"), machine_name);
            __replace_marks(*text, _T("@ERROR@"), error_name);
            __replace_marks(*text, _T("@SOURCE@"), source_name);
        }

        ast_node_t * state_root = __parse_snippet(state_text);
        ast_node_t * methods_root = __parse_snippet(methods_text);

        if (state_root == nullptr || methods_root == nullptr
                    || state_root->child_count() == 0 || methods_root->child_count() == 0)
        {
            __Fail("its code cannot be made");
        }

        type_ast_node_t * state_node = (type_ast_node_t *)state_root->child_at(0);
        type_ast_node_t * snippet = (type_ast_node_t *)methods_root->child_at(0);

        ast_node_t * methods_node = snippet->child_at(__methods__);
        if (state_node == nullptr || methods_node == nullptr || methods_node->child_count() < 3)
            __Fail("its code cannot be made");

        method_ast_node_t * new_method = (method_ast_node_t *)methods_node->child_at(0);
        method_ast_node_t * move_method = (method_ast_node_t *)methods_node->child_at(1);
        method_ast_node_t * work_method = (method_ast_node_t *)methods_node->child_at(2);

        // The body of the method of the user goes to the method that does the work, and the method of the user has the body
        // that makes the state object.
        ast_node_t * old_body = method->child_at(method_ast_node_t::__body__);
        method_body_t * old_body_object = method->body;

        method->set_child(method_ast_node_t::__body__,
                                    new_method->child_at(method_ast_node_t::__body__));
        method->body = new_method->body;

        // The end of the method that does the work: the task ends when the body does.
        method_body_ast_node_t * tail_node =
                    (method_body_ast_node_t *)work_method->child_at(method_ast_node_t::__body__);
        method_body_ast_node_t * old_body_node = (method_body_ast_node_t *)old_body;

        tail_node->each_child_node<ast_node_t>(method_body_ast_node_t::__statements__,
            [&](ast_node_t * statement) {
                old_body_node->append_child(method_body_ast_node_t::__statements__, statement);
            }
        );

        for (statement_t * statement : work_method->body->statements)
        {
            old_body_object->statements.push_back(statement);
        }

        work_method->set_child(method_ast_node_t::__body__, old_body);
        work_method->body = old_body_object;

        iterator_info_t * info = __new_obj<iterator_info_t>();
        info->params = method->params;
        info->user_method = (method_t *)method;
        info->state_type = state_node;
        info->is_async = true;
        info->async_iterator = iterator_mode;
        work_method->iterator_info = info;

        this->append_child(__methods__, move_method);
        this->methods.push_back((method_t *)move_method);

        this->append_child(__methods__, work_method);
        this->methods.push_back((method_t *)work_method);

        this->__mark_generated_type(context, (general_type_t *)state_node);
        this->__mark_generated(context, (method_t *)move_method, (method_t *)move_method);
        this->__mark_generated(context, (method_t *)work_method, (method_t *)work_method);

        this->append_child(__nest_types__, state_node);
        (__merged_first != nullptr? __merged_first : this)->nest_types.push_back((type_t *)state_node);

        #undef __Fail
    }

    // Appends default constructor.
    method_t * type_ast_node_t::__append_default_constructor(ast_walk_context_t & context)
    {
        method_t * method = __new_obj<method_t>();

        method->name     = this->name;
        method->decorate = __new_obj<decorate_t>();
        method->decorate->access = access_value_t::public_;
        method->trait    = method_trait_t::constructor;

        // The region of the method is its own: the local variables that the compiler defines in the code that it adds (the initial values of
        // the fields) belong to the method.
        method->body     = __new_obj<method_body_t>(__new_obj<variable_region_t>(context.current_region(), (variable_type_t)0xFF, method));

        method->body->push_back(__new_obj<return_statement_t>());

        this->methods.push_back(method);
        this->__mark_generated(context, method, method);

        return method;
    }

    // Check circle base types.
    type_t * type_ast_node_t::__check_circle_base_types()
    {
        return this->each_super_type([this](type_t * super_type) {

            std::set<type_t *> walked_types;
            return !__check_circle_base_types(walked_types, super_type);

        });
    }

    // Check circle base types.
    bool type_ast_node_t::__check_circle_base_types(std::set<type_t *> & walked_types,
                                                    type_t * super_type)
    {
        super_type = to_general(super_type);

        if (!walked_types.insert(super_type).second)
            return false;

        if (super_type == this)
            return true;

        // Super types.
        type_t * circle_type = super_type->each_super_type([&, this](type_t * super_type1) {

            if (__check_circle_base_types(walked_types, super_type1))
                return false;

            return true;

        });

        if (circle_type != nullptr)
            return true;

        /*
        // Nest types.
        if (super_type->this_gtype() == gtype_t::general)
        {
            general_type_t * general_type = (general_type_t *)super_type;
            for (type_t * nest_type : general_type->nest_types)
            {
                _PP(nest_type);
                if (__check_circle_base_types(walked_types, nest_type))
                    return true;
            }
        }
        */

        return false;
    }

    ////////// ////////// ////////// ////////// //////////
    // generic_param

    // Sets name.
    void generic_param_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__assign_name(this->name, name, el, _T("generic param"));
    }

    // Sets param type.
    void generic_param_ast_node_t::set_param_type(generic_param_type_t type, __el_t * el)
    {
        // in TArgs ... : the pack has a variance.
        if (type == generic_param_type_t::params && (this->param_type == generic_param_type_t::in
                                                    || this->param_type == generic_param_type_t::out))
        {
            this->pack_variance = this->param_type;
            this->param_type = generic_param_type_t::params;
            return;
        }

        this->__assign(this->param_type, type, el, _T("generic param type"));
    }

    // Commits this node.
    void generic_param_ast_node_t::on_commit()
    {
       this->attributes = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                            (generic_param_t *)this);
       this->value_type_name = __to_eobject<type_name_t *>(__value_type_name__);
    }

    // Returns this eobject.
    generic_param_t * generic_param_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool generic_param_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_name_empty(this->name, _T("template param"));

        bool ret = __super_t::on_walk(context, step, tag);

        // The type of a param that is a constant (Int32 N) is known when the declaration is kept in an assembly, used or not.
        if (this->value_type_name != nullptr && to_type(this->value_type_name) == nullptr)
            this->value_type_name->resolve(context);

        return ret;
    }

    ////////// ////////// ////////// ////////// //////////
    // generic_params

    // Commits this node.
    void generic_params_ast_node_t::on_commit()
    {
        this->transform_child_to(__params__, *this);
    }

    // Returns this eobject.
    generic_params_t * generic_params_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool generic_params_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // generic_constraint

    // Sets constraint.
    void generic_constraint_ast_node_t::set_constraint(generic_constraint_ttype_t cttype,
                                                            __el_t * el)
    {
        this->__assign_bit(this->cttype, cttype, el, _T("constraint type"), true);

        switch (cttype)
        {
            case generic_constraint_ttype_t::class_:
            case generic_constraint_ttype_t::struct_:
                if (this->has_child(__type_names__))
                    this->__log(el, __c_t::constraint_must_be_first);
                break;

            case generic_constraint_ttype_t::new_:
            default:
                break;
        }
    }

    // Sets name.
    void generic_constraint_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__assign_name(this->param_name, name, el, _T("generic param"));
    }

    // Commits this node.
    void generic_constraint_ast_node_t::on_commit()
    {
        this->transform_child_to(__type_names__, this->type_names);
        this->value_expression = __to_eobject<expression_t *>(__expression__);

        // notnull is not a type: the argument cannot be null. unmanaged is not either: the argument
        // has no references.
        name_t notnull = __to_name(_T("notnull"));
        name_t unmanaged = __to_name(_T("unmanaged"));

        std::vector<type_name_t *> kept;

        for (type_name_t * item : this->type_names)
        {
            general_type_name_t * type_name = dynamic_cast<general_type_name_t *>(item);

            if (type_name != nullptr && type_name->units.size() == 1
                    && type_name->units[0] != nullptr && !type_name->units[0]->is_generic()
                    && (type_name->units[0]->name == notnull || type_name->units[0]->name == unmanaged))
            {
                // The name is not resolved as a type.
                type_name->type = uncertain_type_t::instance();

                this->cttype = (generic_constraint_ttype_t)(
                    (int)this->cttype | (int)(type_name->units[0]->name == notnull?
                        generic_constraint_ttype_t::notnull_ : generic_constraint_ttype_t::unmanaged_)
                );

                continue;
            }

            kept.push_back(item);
        }

        if (kept.size() != this->type_names.size())
        {
            this->type_names.clear();
            for (type_name_t * item : kept)
                this->type_names.push_back(item);
        }
    }

    // Returns this eobject.
    generic_constraint_t * generic_constraint_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    // Whether the expression has a call (a named condition: where Rules.Small(N)).
    static bool __has_call_expression(expression_t * exp)
    {
        if (exp == nullptr)
            return false;

        if (exp->this_family() == expression_family_t::name_unit && ((name_unit_expression_t *)exp)->generic_args_count() > 0)
            return true;

        for (size_t k = 0, count = exp->expression_count(); k < count; k++)
        {
            if (__has_call_expression(exp->expression_at(k)))
                return true;
        }

        return false;
    }

    bool generic_constraint_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        // The calls of a condition are the names of conditions, the compiler reads them where the condition is built: they are not walked as calls.
        if (this->value_expression != nullptr && __has_call_expression(this->value_expression))
            return true;

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // generic_constraints

    // Commits this node.
    void generic_constraints_ast_node_t::on_commit()
    {
        this->transform_child_to(__constraints__, *this);
    }

    // Returns this eobject.
    generic_constraints_t * generic_constraints_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    // Whether the type name uses one of the params (a name of the params, or in the arguments of a type).
    static bool __type_name_uses_param(type_name_t * type_name, generic_params_t * params)
    {
        if (type_name == nullptr || params == nullptr)
            return false;

        general_type_name_t * general = dynamic_cast<general_type_name_t *>(type_name);
        if (general != nullptr)
        {
            for (name_unit_t * unit : general->units)
            {
                if (unit == nullptr)
                    continue;

                if (!unit->is_generic())
                {
                    for (generic_param_t * param : *params)
                    {
                        if (param->name == unit->name)
                            return true;
                    }
                }
                else
                {
                    for (generic_arg_t * arg : *unit->args)
                    {
                        if (arg != nullptr && __type_name_uses_param(arg->type_name, params))
                            return true;
                    }
                }
            }

            return false;
        }

        for (size_t k = 0, count = type_name->arg_name_count(); k < count; k++)
        {
            if (__type_name_uses_param(type_name->arg_name_at(k), params))
                return true;
        }

        return false;
    }

    // A name of a condition that has constraints of types (where Rule1<T, Base>, Rule1<X, Y> where X : Y) is written as the constraints that the
    // definition has (where T : Base), with its params replaced by the arguments: the others (the metadata, the check) see the constraints as they are written.
    void generic_constraints_ast_node_t::__expand_named(ast_walk_context_t & context)
    {
        std::vector<generic_constraint_t *> added;

        for (generic_constraint_t * constraint : *(generic_constraints_t *)this)
        {
            if (constraint == nullptr || constraint->value_expression == nullptr)
                continue;

            std::vector<name_t> qualifier;
            name_unit_expression_t * last = nullptr;
            generic_args_t * outer_args = nullptr;
            if (!__value_constraint_builder_t::condition_name_of(constraint->value_expression, qualifier, last, &outer_args))
                continue;

            size_t count = last->generic_args_count();
            condition_definition_t found = find_condition_definition(this->__context, context, qualifier, last->name, count, outer_args != nullptr? outer_args->size() : 0);
            if (found.count != 1)
                continue;     // (It is told where the condition is built.)

            generic_params_t * own_params = found.method != nullptr? found.method->generic_params : found.type->params;
            generic_constraints_t * constraints = found.method != nullptr? found.method->constraints : found.type->constraints;
            if (constraints == nullptr || own_params == nullptr)
                continue;

            // The params are those of the host (when it is generic), then the own ones; the arguments are the same.
            generic_params_t host_params_copy;
            std::vector<generic_arg_t *> all_args;
            type_t * host = found.method != nullptr? found.method->get_host_type() : found.type->host_type;
            general_type_t * host_general = dynamic_cast<general_type_t *>(host);
            generic_params_t * params = own_params;
            size_t outer_count = 0;
            if (host_general != nullptr && host_general->params != nullptr && !host_general->params->empty())
            {
                outer_count = host_general->params->size();
                if (outer_args != nullptr && outer_args->size() == outer_count)
                {
                    for (generic_param_t * param : *host_general->params)
                        host_params_copy.push_back(param);

                    for (generic_param_t * param : *own_params)
                        host_params_copy.push_back(param);

                    params = &host_params_copy;
                    for (generic_arg_t * arg : *outer_args)
                        all_args.push_back(arg);
                }
                else
                    outer_count = 0;     // (Inside the host, the params of the host are the same names.)
            }

            for (size_t k = 0; k < count; k++)
                all_args.push_back((*last->generic_args)[k]);

            size_t total = all_args.size();

            for (generic_constraint_t * source : *constraints)
            {
                if (source->value_expression != nullptr)
                    continue;

                auto param_index = [&](name_t name) -> int {
                    for (size_t k = 0; k < params->size(); k++)
                    {
                        if ((*params)[k]->name == name)
                            return (int)k;
                    }

                    return -1;
                };

                auto tell = [&](const char_t * reason) {
                    ast_log(this->__context, constraint, __c_t::generic_condition_unknown, _str(constraint->value_expression), string_t(reason));
                };

                // The param that has the constraint is a param of the declaration that has the where clause: the argument is its name.
                int index = param_index(source->param_name);
                if (index < 0 || (size_t)index >= total)
                    continue;

                general_type_name_t * subject = dynamic_cast<general_type_name_t *>(all_args[index]->type_name);
                if (subject == nullptr || subject->units.size() != 1 || subject->units[0] == nullptr || subject->units[0]->is_generic())
                {
                    tell(_T("the argument of a param that has constraints of types must be a generic param of the declaration"));
                    continue;
                }

                generic_constraint_t * made = __XPool.new_obj<generic_constraint_t>();
                made->param_name = subject->units[0]->name;
                made->cttype = source->cttype;

                bool failed = false;
                for (type_name_t * type_name : source->type_names)
                {
                    general_type_name_t * general = dynamic_cast<general_type_name_t *>(type_name);
                    int direct = general != nullptr && general->units.size() == 1 && general->units[0] != nullptr && !general->units[0]->is_generic()?
                                    param_index(general->units[0]->name) : -1;

                    if (direct >= 0)
                    {
                        if ((size_t)direct >= total)
                        {
                            failed = true;
                            break;
                        }

                        type_name_t * arg = all_args[direct]->type_name;
                        if (arg == nullptr)
                        {
                            failed = true;
                            break;
                        }

                        arg->resolve(context);
                        made->append(arg);
                    }
                    else if (__type_name_uses_param(type_name, params))
                    {
                        tell(_T("a type that is made of the params of the definition is not supported in a condition of types"));
                        failed = true;
                        break;
                    }
                    else
                    {
                        if (type_name->type == nullptr)
                            type_name->resolve(context);

                        made->append(type_name);
                    }
                }

                if (!failed)
                    added.push_back(made);
            }
        }

        for (generic_constraint_t * made : added)
        {
            ((generic_constraints_t *)this)->push_back(made);

            // The param finds its members in its constraints.
            if (owner_params != nullptr)
            {
                for (generic_param_t * param : *owner_params)
                {
                    if (param->name == made->param_name)
                        param->constraints.push_back(made);
                }
            }
        }
    }

    // Walks this node.
    bool generic_constraints_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        bool ret = __super_t::on_walk(context, step, tag);

        if (!__expanded)
        {
            __expanded = true;
            this->__expand_named(context);
        }

        return ret;
    }

    ////////// ////////// ////////// ////////// //////////
    // generic_arg

    // Set param type, ref, out, params ...
    void generic_arg_ast_node_t::set_atype(generic_arg_type_t type)
    {
        this->atype = type;
    }

    // The argument is a constant.
    void generic_arg_ast_node_t::set_constant(const cvalue_t & value)
    {
        __constant = value;
        __has_constant = true;
    }

    // Commits this node.
    void generic_arg_ast_node_t::on_commit()
    {
        if (__has_constant)
        {
            // The type of a constant is made for its value (the param that it is for converts it to its own type).
            if (is_number(__constant))
            {
                vtype_t vtype = (vtype_t)__constant.number.type;
                int64_t value = (int64_t)__constant;

                // A minus on a number that is unsigned makes an Int64 of it (-1 is an Int32 as in the expressions).
                if (__negative)
                {
                    value = -value;
                    if (is_unsigned_vtype(vtype))
                        vtype = vtype_t::int64_;
                }

                al::concurrent_lock_t<std::recursive_mutex> lock(__XPool.mutex);
                this->type_name = __XPool.to_type_name(__XPool.new_const_value_type(vtype, value));
            }

            return;
        }

        this->type_name = __to_eobject<type_name_t *>(__type_name__);
        __value_exp = __to_eobject<expression_t *>(__expression__);
        this->value_expression = __value_exp;
        this->default_value = __to_eobject<expression_t *>(__default_value__);
    }

    // Returns this eobject.
    generic_arg_t * generic_arg_ast_node_t::to_eobject()
    {
        return this;
    }

    // Foo<Limit>, Foo<Color.Red>: a name that is not a type but a constant (a constant field or variable, an item of an enum).
    expression_t * generic_arg_ast_node_t::__constant_of_type_name(ast_walk_context_t & context)
    {
        general_type_name_t * name = dynamic_cast<general_type_name_t *>(this->type_name);
        if (name == nullptr || name->units.empty() || name->global_type != global_type_t::__default__ || name->nullable)
            return nullptr;

        for (name_unit_t * unit : name->units)
        {
            if (unit == nullptr || unit->args != nullptr)
                return nullptr;
        }

        // The first name is a variable that is a constant (a constant of the method, of the type), or a type that the others are members of.
        expression_t * exp = nullptr;

        if (name->units.size() == 1)
        {
            variable_region_t * region = context.current_region();
            variable_t * variable = region != nullptr? region->get(name->units[0]->name) : nullptr;

            if (variable == nullptr || is_nan(variable->execute()))
                return nullptr;

            return __new_system_expression<name_expression_t>(name->units[0]->name);
        }

        // Color.Red, Config.Limit: the first name is a type that has the constant as a field (a nest type is a type, not a constant).
        try
        {
            type_t * host = ascertain_type(this->__context, context, name->units[0]->name);
            if (host == nullptr || name->units.size() != 2)
                return nullptr;

            analyze_member_args_t member_args(member_type_t::field, name->units[1]->name);
            if (host->get_member(member_args) == nullptr)
                return nullptr;
        }
        catch (const logic_error_t<ascertain_type_error_t> &)
        {
            return nullptr;
        }

        exp = __new_system_expression<name_expression_t>(name->units[0]->name);

        for (size_t k = 1; k < name->units.size(); k++)
        {
            expression_t * member = __new_system_expression<name_expression_t>(name->units[k]->name);
            exp = __new_system_expression<binary_expression_t>(operator_t::member_point, exp, member);
        }

        return exp;
    }

    // The param of the declaration (that is a constant) that the name is; null for the others.
    static type_t * __value_param_named(ast_context_t & cctx, ast_walk_context_t & context, name_t name)
    {
        try
        {
            type_t * type = ascertain_type(cctx, context, name);
            if (type != nullptr && type->this_gtype() == gtype_t::generic_param && ((generic_param_t *)type)->is_value())
                return type;
        }
        catch (const logic_error_t<ascertain_type_error_t> &)
        { }

        return nullptr;
    }

    // Returns whether the expression has a param of the declaration that is a constant.
    static bool __has_value_param_in(ast_context_t & cctx, ast_walk_context_t & context, expression_t * exp)
    {
        if (exp == nullptr)
            return false;

        if (exp->this_family() == expression_family_t::name)
        {
            name_expression_t * name_exp = (name_expression_t *)exp;
            if (name_exp->expression_type == name_expression_type_t::generic_value)
                return true;

            return __value_param_named(cctx, context, name_exp->name) != nullptr;
        }

        switch (exp->this_family())
        {
            case expression_family_t::expressions: case expression_family_t::unitary: case expression_family_t::binary:
                for (size_t k = 0, count = exp->expression_count(); k < count; k++)
                {
                    if (__has_value_param_in(cctx, context, exp->expression_at(k)))
                        return true;
                }
                return false;

            default:
                return false;
        }
    }

    // The value of the expression that has params: the canonical form; null when it is not one (report is called once).
    static const_expr_value_t __value_of_expression(ast_context_t & cctx, ast_walk_context_t & context, expression_t * exp,
                                                    const std::function<void ()> & report, bool & told)
    {
        auto invalid = [&]() -> const_expr_value_t {
            if (!told)
                report();

            told = true;
            return nullptr;
        };

        if (exp == nullptr)
            return invalid();

        switch (exp->this_family())
        {
            case expression_family_t::expressions:
                return exp->expression_count() == 1? __value_of_expression(cctx, context, exp->expression_at(0), report, told) : invalid();

            case expression_family_t::name: {
                name_expression_t * name_exp = (name_expression_t *)exp;
                if (name_exp->expression_type == name_expression_type_t::generic_value && name_exp->type != nullptr)
                    return const_expr::param(name_exp->type);

                if (type_t * param = __value_param_named(cctx, context, name_exp->name))
                    return const_expr::param(param);

                break;
            }

            case expression_family_t::unitary: {
                unitary_expression_t * unitary = (unitary_expression_t *)exp;
                operator_t op = unitary->op();

                if (op != operator_t::minus && op != operator_t::positive && op != operator_t::bit_not)
                    return invalid();

                const_expr_value_t operand = __value_of_expression(cctx, context, unitary->exp(), report, told);
                const_expr_value_t result = const_expr::unary(op, operand);
                return result != nullptr? result : (operand != nullptr? invalid() : nullptr);
            }

            case expression_family_t::binary: {
                binary_expression_t * binary = (binary_expression_t *)exp;
                operator_t op = binary->op();

                switch (op)
                {
                    case operator_t::add: case operator_t::sub: case operator_t::mul: case operator_t::div: case operator_t::mod:
                    case operator_t::left_shift: case operator_t::right_shift:
                    case operator_t::bit_and: case operator_t::bit_or: case operator_t::bit_xor: {
                        const_expr_value_t left = __value_of_expression(cctx, context, binary->expression_at(0), report, told);
                        const_expr_value_t right = __value_of_expression(cctx, context, binary->expression_at(1), report, told);
                        const_expr_value_t result = const_expr::binary(op, left, right);
                        return result != nullptr? result : (left != nullptr && right != nullptr? invalid() : nullptr);
                    }

                    default:
                        break;
                }
            }   break;

            default:
                break;
        }

        // An operator that is not of numbers (N < 3), or a name that is not a param, with params in it.
        if (__has_value_param_in(cctx, context, exp))
            return invalid();

        // A constant: the compiler calculates it.
        if (!exp->walked)
            walk_expression(cctx, context, exp);

        cvalue_t value = exp->execute();
        if (is_nan(value) || !is_number(value))
            return invalid();

        return const_expr::constant((int64_t)value);
    }

    type_t * generic_arg_ast_node_t::__value_param_of_name(ast_walk_context_t & context, name_t name)
    {
        return __value_param_named(this->__context, context, name);
    }

    bool generic_arg_ast_node_t::__has_value_param(ast_walk_context_t & context, expression_t * exp)
    {
        return __has_value_param_in(this->__context, context, exp);
    }

    const_expr_value_t generic_arg_ast_node_t::__expr_value(ast_walk_context_t & context, expression_t * exp, bool & told)
    {
        return __value_of_expression(this->__context, context, exp, [&]() {
            this->__log(this, __c_t::generic_value_expected, _str(exp));
        }, told);
    }

    // The value of the expression is the type of the argument (the constant).
    void generic_arg_ast_node_t::__make_constant_type(ast_walk_context_t & context)
    {
        expression_t * exp = __value_exp;
        __value_exp = nullptr;

        // An expression of the params of the declaration (N + 1): a constant that is calculated when the declaration is instantiated.
        if (__has_value_param(context, exp))
        {
            bool told = false;
            const_expr_value_t value = __expr_value(context, exp, told);

            // An argument that has an error is a constant that is 0 (the compiler goes on).
            type_t * type = value == nullptr? nullptr : const_expr::to_type(value, vtype_t::int32_);
            if (value != nullptr && type == nullptr)
                this->__log(this, __c_t::generic_value_out_of_range, _str(exp));

            if (type == nullptr)
                type = __XPool.new_const_value_type(vtype_t::int32_, 0);

            this->type_name = __XPool.to_type_name(type);
            this->set_child(__type_name__, __new_obj<uncertain_type_name_ast_node_t>(this->__context));
            return;
        }

        if (!exp->walked)
            walk_expression(this->__context, context, exp);

        cvalue_t value = exp->execute();
        if (is_nan(value) || !is_number(value))
        {
            this->__log(this, __c_t::generic_value_expected, _str(exp));
            this->type_name = __XPool.to_type_name(__XPool.new_const_value_type(vtype_t::int32_, 0));
            this->set_child(__type_name__, __new_obj<uncertain_type_name_ast_node_t>(this->__context));
            return;
        }

        // An item of an enum is the constant of that enum: Box<Color.Red>.
        type_t * type = exp->get_type();
        type_t * enum_type = type != nullptr && is_enum(type)? type : nullptr;
        vtype_t vtype = enum_type != nullptr? enum_type->this_vtype() : (vtype_t)value.number.type;

        this->type_name = __XPool.to_type_name(__XPool.new_const_value_type(vtype, (int64_t)value, enum_type));

        // The names that were the type are not walked as a type.
        this->set_child(__type_name__, __new_obj<uncertain_type_name_ast_node_t>(this->__context));
    }

    // Walks this node.
    bool generic_arg_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if ((walk_step_t)step == walk_step_t::default_)
        {
            if (__value_exp == nullptr && this->type_name != nullptr)
                __value_exp = __constant_of_type_name(context);

            if (__value_exp != nullptr)
                __make_constant_type(context);
        }

        this->__check_empty(this->type_name, this, __c_t::type_name_missing, _T("generic argument"));

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // generic_args

    // Commits this node.
    void generic_args_ast_node_t::on_commit()
    {
        this->transform_child_to(__generic_args__, *this);
    }

    // Returns this eobject.
    generic_args_t * generic_args_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool generic_args_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (this->empty())
            this->__log(this, __c_t::type_name_missing, _T("generic arguments"));

        if (__is_partial_specialization(*this))
            this->__log(this, __c_t::partial_specialization_not_supported);

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // param

    // Sets name.
    void param_ast_node_t::set_name(const name_t & name, __el_t * el)
    {
        this->__assign_name(this->name, name, el, _T("param"));
    }

    // Sets param type.
    void param_ast_node_t::set_param_type(param_type_t ptype, __el_t * el)
    {
        this->__assign(this->ptype, ptype, el, _T("param type"));
    }

    // Sets this: the first param of an extension method.
    void param_ast_node_t::set_this(__el_t * el)
    {
        this->__assign(this->is_this, true, el, _T("this"));
    }

    // Commits this node.
    void param_ast_node_t::on_commit()
    {
        this->type_name     = __to_eobject<type_name_t *>(__type_name__);
        this->default_value = __to_eobject<expression_t *>(__default_value__);
        this->attributes    = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                                 (param_t *)this);
    }

    // Returns this eobject.
    param_t * param_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool param_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (step == (int)walk_step_t::default_ && symbol_query_enabled())
            symbol_query_define(static_cast<param_t *>(this), this->get_code_unit(), this->name);

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                this->__check_name_empty(this->name, _T("param"));
                this->__check_empty(this->type_name, this, __c_t::type_name_missing, _T("param"));

                this->__delay(context, walk_step_t::pre_analysis);
                return __super_t::on_walk(context, step, tag);

            case walk_step_t::pre_analysis:
                if (this->default_value != nullptr)
                {
                    expression_t * exp = this->default_value;

                    // void F(int a = default): the default literal is default(int).
                    if (exp->this_family() == expression_family_t::default_value
                            && ((default_value_expression_t *)exp)->type_name == nullptr
                            && this->type_name != nullptr && this->type_name->type != nullptr)
                    {
                        ((default_value_expression_t *)exp)->type_name =
                                                    __new_obj<type_name_t>(this->type_name->type);
                    }

                    try
                    {
                        cvalue_t cv = this->__execute_expression(exp);

                        if (is_nan(cv))
                        {
                            this->__log(exp, __c_t::unexpected_param_default_value,
                                                _T("unexpected constant expression"));
                        }
                    }
                    catch (logic_error_t<expression_execute_error_code_t> & e)
                    {
                        this->__log(exp, __c_t::unexpected_param_default_value, e.get_message());
                    }
                }

                return true;

            default: return true;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // params

    // Commits this node.
    void params_ast_node_t::on_commit()
    {
        this->transform_child_to(__params__, *this);

        // The second _ of (Int32 _, Int32 _) is a discard: it has a name that nothing reads.
        name_t discard = __to_name(_T("_"));
        bool found = false;

        for (param_t * param : *this)
        {
            if (param == nullptr || param->name != discard)
                continue;

            if (found)
            {
                param->name = __to_name(_F(_T("__discard_param%1%"),
                    this->__context.compile_context.next_serial(compile_context_t::serial_t::discard)));
            }

            found = true;
        }
    }

    // Returns this eobject.
    params_t * params_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool params_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // attribute

    // Commits this node.
    void attribute_ast_node_t::on_commit()
    {
        this->type_name = __to_eobject<type_name_t *>(__type_name__);
        this->arguments = __to_eobject<arguments_t *>(__arguments__);

        // The named arguments follow the others: they assign the fields and the properties of the
        // attribute.
        this->each_child<argument_t *>(__assigns__, [this](argument_t * argument) {
            if (this->arguments == nullptr)
                this->arguments = __new_obj<arguments_t>();

            this->arguments->push_back(argument);
        });

        // A name = value that the grammar took for a positional argument (Lib, CharSet = CharSet.Utf16: after an argument that is a name, the
        // rest of the list is read as arguments, and an assignment is an expression) is a named argument.
        if (this->arguments != nullptr)
        {
            for (argument_t * argument : *this->arguments)
            {
                if (argument->name_type == argument_name_type_t::field || argument->expression == nullptr)
                    continue;

                if (argument->expression->this_family() != expression_family_t::binary)
                    continue;

                binary_expression_t * assign = (binary_expression_t *)argument->expression;
                name_expression_t * left = as<name_expression_t *>(assign->exp1());

                if (assign->op() != operator_t::assign || left == nullptr || left->name == name_t::null)
                    continue;

                // The node of the argument walks the value, not the assignment: the name of the field is not a variable (Pack = 1).
                if (argument_ast_node_t * node = dynamic_cast<argument_ast_node_t *>(argument))
                {
                    node->set_named_value(left->name, assign->exp2());
                    continue;
                }

                argument->name = left->name;
                argument->name_type = argument_name_type_t::field;
                argument->expression = assign->exp2();
            }
        }
    }

    // Returns this eobject.
    attribute_t * attribute_ast_node_t::to_eobject()
    {
        if (__is_compile_time_attribute(this))
            return __get_compile_time_attribute();

        return this;
    }

    // Walks this node.
    bool attribute_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                context.current_module()->register_commit(this->to_eobject());
                this->__delay(context, walk_step_t::post_confirm);
                return __super_t::on_walk(context, step, tag);

            case walk_step_t::post_confirm:
                if (__is_compile_time_attribute(this))
                    __get_compile_time_attribute()->type_name = this->type_name;

                this->__delay(context, walk_step_t::analysis);
                return true;

            case walk_step_t::analysis: {
                bool analyzed = __analyze_attribute_constructor();
                if (this->to_eobject()->constructor != nullptr)
                    __check_attribute_usage(context, this->type_name != nullptr? this->type_name->type : nullptr);
                __mark_language_class(context);
                return analyzed;
            }

            default: return true;
        }
    }

    // A class that has LanguageAttribute marks its assembly with LanguageClassAttribute(typeof(the class)): it is quick to know that
    // an assembly has languages, and which classes, without looking at all its types (the compiler of the blocks of the languages does so).
    void attribute_ast_node_t::__mark_language_class(ast_walk_context_t & context)
    {
        attribute_t * attribute = this->to_eobject();
        general_type_t * language_type = __get_xpool().get_language_attribute_type();

        if (language_type == nullptr || attribute->constructor == nullptr || attribute->type_name == nullptr
                || attribute->type_name->type != (type_t *)language_type)
        {
            return;
        }

        general_type_t * owner = dynamic_cast<general_type_t *>(attribute->bind_object);
        general_type_t * mark_type = __get_xpool().get_language_class_attribute_type();
        if (owner == nullptr || mark_type == nullptr)
            return;

        method_t * constructor = nullptr;
        for (method_t * method : mark_type->methods)
        {
            if (method->trait == method_trait_t::constructor && method->param_count() == 1)
                constructor = method;
        }

        if (constructor == nullptr)
            return;

        // The argument is typeof(the class): the code that finds the languages of an assembly gets the Type.
        type_of_expression_t * type_of = __new_obj<type_of_expression_t>();
        type_of->type_name = __new_obj<type_name_t>((type_t *)owner);

        argument_t * argument = __new_obj<argument_t>();
        argument->expression = type_of;

        arguments_t * arguments = __new_obj<arguments_t>();
        arguments->push_back(argument);

        attribute_t * mark = __new_obj<attribute_t>();
        mark->type_name    = __new_obj<type_name_t>((type_t *)mark_type);
        mark->constructor  = constructor;
        mark->arguments    = arguments;

        if (context.assembly.attributes == nullptr)
            context.assembly.attributes = __new_obj<attributes_t>();

        context.assembly.attributes->push_back(mark);
    }

    // Returns compile time attribute.
    attribute_t * attribute_ast_node_t::__get_compile_time_attribute()
    {
        return __get_xpool().get_compile_time_attribute();
    }

    // Analyze attribute constructor.
    bool attribute_ast_node_t::__analyze_attribute_constructor()
    {
        type_name_t * type_name = this->type_name;
        type_t * type;

        if (type_name == nullptr || (type = type_name->type) == nullptr || is_unknown(type))
            return true;

        // The constructor takes the arguments that are not named.
        arguments_t * positional = nullptr;
        if (this->arguments != nullptr)
        {
            positional = __new_obj<arguments_t>();

            for (argument_t * argument : *this->arguments)
            {
                if (argument->name_type != argument_name_type_t::field)
                    positional->push_back(argument);
            }

            // Only named arguments ([Prop(Visible = false)]): the constructor has no arguments.
            if (positional->empty())
                positional = nullptr;
        }

        method_t * method = find_constructor(this->__context, type, positional);
        if (method == nullptr)
        {
            __log(this, __c_t::attribute_constructor_not_match, type,
                to_arg_types_str(this->__context, positional)
            );

            return true;
        }

        // The params that the attribute leaves out have their default values ([Prop] for Prop(String? text = null)): the assembly keeps all
        // the arguments of the constructor, so the reflection can call it.
        {
            size_t given = positional == nullptr? 0 : positional->size();
            size_t param_count = method->param_count();

            if (given < param_count)
            {
                if (this->arguments == nullptr)
                    this->arguments = __new_obj<arguments_t>();

                for (size_t index = given; index < param_count; index++)
                {
                    param_t * param = method->param_object_at(index);
                    if (param == nullptr || param->default_value == nullptr)
                        break;

                    argument_t * argument = __new_obj<argument_t>();
                    argument->expression = param->default_value;
                    argument->is_default = true;
                    this->arguments->push_back(argument);
                }
            }
        }

        // The named arguments are fields or properties of the attribute.
        if (this->arguments != nullptr)
        {
            for (argument_t * argument : *this->arguments)
            {
                if (argument->name_type != argument_name_type_t::field)
                    continue;

                analyze_member_args_t field_args(member_type_t::field, argument->name);
                analyze_member_args_t property_args(member_type_t::property, argument->name);

                if (type->get_member(field_args, true) == nullptr
                        && type->get_member(property_args, true) == nullptr)
                {
                    __log(this, __c_t::attribute_named_argument_not_found, type, argument->name);
                    return true;
                }
            }
        }

        if (this->arguments != nullptr)
        {
            for (argument_t * argument : *this->arguments)
            {
                expression_t * exp = argument->expression;

                // typeof(A) is a type, it is not executed (the right side of a named argument too).
                expression_t * value_exp = exp;
                if (binary_expression_t * assign = as<binary_expression_t *>(exp))
                {
                    if (assign->op() == operator_t::assign)
                        value_exp = assign->exp2();
                }

                if (as<type_of_expression_t *>(value_exp) != nullptr)
                    continue;

                if (exp != nullptr)
                {
                    try
                    {
                        exp->execute();
                    }
                    catch (const error_t & e)
                    {
                        _PP(e);
                    }

                    // The value is written in the assembly: it must be known now.
                    try
                    {
                        if (value_exp != nullptr && al::in(value_exp->this_family(), expression_family_t::name, expression_family_t::function,
                                expression_family_t::binary, expression_family_t::unitary, expression_family_t::index)
                                && is_nan(value_exp->execute()))
                        {
                            __log(argument->expression != nullptr? (code_element_t *)as<code_element_t *>(argument->expression) : (code_element_t *)this,
                                    __c_t::attribute_argument_not_constant, type);
                            return true;
                        }
                    }
                    catch (const error_t &)
                    {
                    }
                }
            }
        }

        this->to_eobject()->constructor = method;

        return true;
    }

    // What an AttributeUsage says: the targets (AttributeTargets), whether the attribute can be repeated, whether it is inherited.
    namespace
    {
        enum { __target_assembly = 1, __target_class = 4, __target_struct = 8, __target_enum = 16, __target_constructor = 32, __target_method = 64,
               __target_property = 128, __target_field = 256, __target_event = 512, __target_interface = 1024, __target_parameter = 2048,
               __target_delegate = 4096, __target_generic_param = 16384, __target_all = 32767 };

        struct __attribute_usage_t
        {
            int64_t valid_on        = __target_all;
            bool    allow_multiple  = false;
            bool    inherited       = true;
            bool    found           = false;
        };

        // The value that an argument of an attribute is (the right side of Name = value).
        bool __argument_number(argument_t * argument, int64_t & value)
        {
            expression_t * exp = argument->expression;
            if (binary_expression_t * assign = as<binary_expression_t *>(exp))
            {
                if (assign->op() == operator_t::assign)
                    exp = assign->exp2();
            }

            if (exp == nullptr)
                return false;

            try
            {
                cvalue_t result = exp->execute();
                if (result.value_type != cvalue_type_t::number)
                    return false;

                value = (int64_t)result.number;
                return true;
            }
            catch (const error_t &)
            {
                return false;
            }
        }

        // The AttributeUsage of an attribute class: its own, or the one of the nearest class that it derives from.
        __attribute_usage_t __usage_of(type_t * attribute_type)
        {
            __attribute_usage_t usage;
            general_type_t * usage_type = __XPool.get_attribute_usage_type();
            if (usage_type == nullptr)
                return usage;

            name_t allow_multiple = __XPool.to_name(_T("AllowMultiple"));
            name_t inherited      = __XPool.to_name(_T("Inherited"));

            general_type_t * type = __general_of(attribute_type);
            for (int depth = 0; type != nullptr && depth < 64; depth++)
            {
                attribute_t * attribute = type->get_attribute(usage_type);
                if (attribute != nullptr)
                {
                    usage.found = true;

                    if (attribute->arguments != nullptr)
                    {
                        for (argument_t * argument : *attribute->arguments)
                        {
                            int64_t value;

                            if (argument->name_type != argument_name_type_t::field)
                            {
                                if (__argument_number(argument, value))
                                    usage.valid_on = value;
                            }
                            else if (argument->name == allow_multiple)
                            {
                                if (__argument_number(argument, value))
                                    usage.allow_multiple = value != 0;
                            }
                            else if (argument->name == inherited)
                            {
                                if (__argument_number(argument, value))
                                    usage.inherited = value != 0;
                            }
                        }
                    }

                    return usage;
                }

                type = __general_of(type->get_base_type());
            }

            return usage;
        }

        // The AttributeTargets bit of what an attribute is put on, and the noun that names it: 0 when it is not known.
        int64_t __target_of(eobject_t * owner, string_t & noun)
        {
            if (general_type_t * type = dynamic_cast<general_type_t *>(owner))
            {
                switch (type->this_ttype())
                {
                    case ttype_t::struct_:      noun = _T("struct");        return __target_struct;
                    case ttype_t::interface_:   noun = _T("interface");     return __target_interface;
                    case ttype_t::enum_:        noun = _T("enum");          return __target_enum;
                    default:
                        noun = _T("class");
                        return is_delegate_value(type)? (__target_class | __target_delegate) : __target_class;
                }
            }

            if (method_t * method = dynamic_cast<method_t *>(owner))
            {
                if (method->trait == method_trait_t::constructor || method->trait == method_trait_t::static_constructor)
                {
                    noun = _T("constructor");
                    return __target_constructor;
                }

                noun = _T("method");
                return __target_method;
            }

            if (dynamic_cast<property_t *>(owner))      { noun = _T("property");        return __target_property; }
            if (dynamic_cast<field_t *>(owner))         { noun = _T("field");           return __target_field; }
            if (dynamic_cast<event_t *>(owner))         { noun = _T("event");           return __target_event; }
            if (dynamic_cast<param_t *>(owner))         { noun = _T("parameter");       return __target_parameter; }
            if (dynamic_cast<generic_param_t *>(owner)) { noun = _T("generic param");   return __target_generic_param; }

            return 0;
        }

        // "a class", "an enum".
        string_t __with_article(const string_t & noun)
        {
            bool vowel = !noun.empty() && (noun[0] == _T('a') || noun[0] == _T('e') || noun[0] == _T('i') || noun[0] == _T('o') || noun[0] == _T('u'));
            return string_t(vowel? _T("an ") : _T("a ")) + noun;
        }

        // The names of the targets that a mask has.
        string_t __target_names(int64_t mask)
        {
            static const struct { int64_t bit; const char_t * name; } items[] = {
                { __target_assembly, _T("assemblies") }, { __target_class, _T("classes") }, { __target_struct, _T("structs") },
                { __target_enum, _T("enums") }, { __target_constructor, _T("constructors") }, { __target_method, _T("methods") },
                { __target_property, _T("properties") }, { __target_field, _T("fields") }, { __target_event, _T("events") },
                { __target_interface, _T("interfaces") }, { __target_parameter, _T("parameters") }, { __target_delegate, _T("delegates") },
                { __target_generic_param, _T("generic params") },
            };

            string_t text;
            for (auto & item : items)
            {
                if ((mask & item.bit) == 0)
                    continue;

                if (!text.empty())
                    text += _T(", ");

                text += item.name;
            }

            return text.empty()? string_t(_T("nothing")) : text;
        }
    }

    // Checks the attribute against the AttributeUsage of its class: where it is put, and that it is not repeated.
    void attribute_ast_node_t::__check_attribute_usage(ast_walk_context_t & context, type_t * attribute_type)
    {
        if (attribute_type == nullptr || __is_compile_time_attribute(this))
            return;

        __attribute_usage_t usage = __usage_of(attribute_type);
        if (!usage.found)
            return;

        // The target.
        string_t noun = _T("assembly");
        int64_t target = this->assembly_target? (int64_t)__target_assembly : 0;

        if (!this->assembly_target && this->bind_object != nullptr)
            target = __target_of(this->bind_object, noun);

        if (target != 0 && (usage.valid_on & target) == 0)
        {
            __log(this, __c_t::attribute_target_invalid, attribute_type, __with_article(noun), __target_names(usage.valid_on));
            return;
        }

        // Repeated.
        if (usage.allow_multiple)
            return;

        attributes_t * siblings = nullptr;
        if (this->assembly_target)
            siblings = context.assembly.attributes;
        else if (with_attributes_object_t * owner = dynamic_cast<with_attributes_object_t *>(this->bind_object))
            siblings = owner->attributes;

        if (siblings == nullptr)
            return;

        attribute_t * self = this->to_eobject();
        for (attribute_t * other : *siblings)
        {
            if (other == self)
                return;

            if (other->type_name != nullptr && other->type_name->type == attribute_type)
            {
                __log(this, __c_t::attribute_duplicated, attribute_type, target != 0? __with_article(noun) : string_t(_T("the same thing")));
                return;
            }
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // attributes

    // Commits this node.
    void attributes_ast_node_t::on_commit()
    {
        this->transform_child_to(__attributes__, *this);
    }

    // Returns this eobject.
    attributes_t * attributes_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool attributes_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // expression_st

    // Walks this node.
    void expression_st_ast_node_t::on_commit()
    {
        this->expression = __to_eobject<expression_t *>(__expression__);
    }

    // Returns this eobject.
    statement_t * expression_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool expression_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_empty(this->expression, this, __c_t::expression_missing,
                                                          _T("statement"));
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // type_def_st

    // Commits this node.
    void type_def_st_ast_node_t::on_commit()
    {
        this->type_def = __to_eobject<type_def_t *>(__type_def__);
    }

    // Returns this eobject.
    statement_t * type_def_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool type_def_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_empty(this->type_def, this, __c_t::statement_missing);

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // defination_st

    // Commits this node.
    void defination_st_ast_node_t::on_commit()
    {
        this->type_name = __to_eobject<type_name_t *>(__type_name__);

        // A language that sets the type after the node is built commits it again: the items are the same ones, not added again.
        this->items.clear();
        this->transform_child_to(__items__, *this);
    }

    // Returns this eobject.
    statement_t * defination_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Set constant.
    void defination_st_ast_node_t::set_constant(bool constant)
    {
        this->constant = constant;
    }

    // Walks this node.
    bool defination_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        // The local function that has type params is a method of the type, the statement has nothing.
        if (this->generic_local)
            return true;

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                // Int32[2][3] m: the brackets of the type are the lengths of the variable, as in Int32 m[2][3] (the lengths of the variable
                // are the outermost ones: Int32[4] m[2] is Int32 m[2][4]).
                for (int index = 0, count = this->items.size(); index < count; index++)
                {
                    defination_statement_item_t * var_item = this->items[index];
                    type_name_t * declared = var_item->type_name != nullptr?
                            var_item->type_name : __to_eobject<type_name_t *>(__type_name__);

                    type_name_t * item_type_name;
                    std::vector<expression_t *> exps;

                    if (__split_inline_type_name(declared, item_type_name, exps))
                    {
                        var_item->type_name = item_type_name;
                        var_item->length_exps.insert(var_item->length_exps.end(), exps.begin(), exps.end());
                    }
                }

                // Int32 buf[] = { 1, 2, 3 }: the length is the count of the items of the initializer.
                for (defination_statement_item_t * var_item : this->items)
                {
                    if (!var_item->infer_length || !var_item->length_exps.empty())
                        continue;

                    new_array_ast_node_t * init_array = dynamic_cast<new_array_ast_node_t *>(var_item->expression);
                    array_initializer_t * initializer = init_array == nullptr? nullptr : init_array->initializer();

                    if (initializer == nullptr)
                    {
                        this->__log(this, __c_t::array_lengths_missing, _str(var_item->name));
                        continue;
                    }

                    var_item->length_exps.push_back(
                        to_sys_exp(__get_memory(), __get_lang(), nullptr, __new_obj<cvalue_t>((int32_t)initializer->size()))
                    );
                }

                // Byte buf[4] = { 1, 2 }: the array of the initializer has the type of the items.
                for (int index = 0, count = this->items.size(); index < count; index++)
                {
                    defination_statement_item_t * var_item = this->items[index];
                    new_array_ast_node_t * init_array = dynamic_cast<new_array_ast_node_t *>(var_item->expression);

                    // JsonNode?[] a = { 1, "x" }: the items are of the type of the elements of the array that the variable is.
                    if (var_item->length_exps.empty() && init_array != nullptr && init_array->type_name == nullptr)
                    {
                        type_name_t * declared = var_item->type_name != nullptr?
                                var_item->type_name : __to_eobject<type_name_t *>(__type_name__);
                        array_type_name_t * array_declared = dynamic_cast<array_type_name_t *>(declared);

                        if (array_declared != nullptr && array_declared->element_type_name != nullptr)
                            init_array->type_name = array_declared->element_type_name;
                    }

                    if (!var_item->length_exps.empty() && init_array != nullptr && init_array->type_name == nullptr)
                    {
                        init_array->type_name = var_item->type_name != nullptr?
                                var_item->type_name : __to_eobject<type_name_t *>(__type_name__);

                        // Int32 m[2][3] = { {1, 2, 3}, {4, 5, 6} }: the items are listed in the order of the memory.
                        std::vector<int64_t> lengths;
                        if (var_item->length_exps.size() > 1)
                        {
                            if (this->__eval_inline_lengths(context, var_item->length_exps, lengths, this, _str(var_item->name), false))
                            {
                                this->__flatten_inline_initializer(
                                    init_array->initializer(), lengths, init_array->type_name, this, _str(var_item->name)
                                );
                            }
                        }
                    }
                }

                // A local function: its variable is defined before its lambda is walked, so that the lambda sees it (a function may call
                // itself). The lambda shares the variable with the statement (the variable has a cell: the lambda is made before it has a value).
                if (this->is_local_function)
                {
                    this->predefine_local_function(context);

                    // The declaration is reached: the calls after it are the calls of the delegate.
                    for (defination_statement_item_t * var_item : this->items)
                    {
                        if (var_item->variable != nullptr)
                            var_item->variable->function_pending = false;
                    }
                }

                __super_t::on_walk(context, step, tag);
                if (__walk_default(context))
                {
                    this->__delay(context, walk_step_t::analysis);
                    return true;
                }

                return false;

            case walk_step_t::analysis:
                return __walk_analysis(context);

            default: return true;
        }
    }

    static bool __is_uncertain(type_name_t * type_name)
    {
        return type_name->type != nullptr
            && type_name->type->this_gtype() == gtype_t::uncertain;
    }

    static bool __method_has_lambda(method_t * method);

    // Defines the variables of a local function, once.
    void defination_st_ast_node_t::predefine_local_function(ast_walk_context_t & context)
    {
        variable_defination_t vd(this->__context, context, (defination_statement_t *)this);

        for (defination_statement_item_t * var_item : this->items)
        {
            var_item->is_local_function = true;
            if (var_item->variable != nullptr)
                continue;

            type_name_t * declared = var_item->type_name != nullptr?
                    var_item->type_name : __to_eobject<type_name_t *>(__type_name__);

            __define_variable(context, vd, var_item, declared);

            if (var_item->variable != nullptr)
            {
                var_item->variable->function_pending = true;
                var_item->variable->function_unanalyzed = true;
                var_item->variable->function_position = this->code_unit != nullptr? this->code_unit->s : nullptr;

                lambda_ast_node_t * lambda = dynamic_cast<lambda_ast_node_t *>(var_item->expression);
                if (lambda != nullptr)
                    lambda->set_function_variable(var_item->variable);
            }
        }
    }

    // Defines the variable of an item.
    void defination_st_ast_node_t::__define_variable(ast_walk_context_t & context, variable_defination_t & vd,
                                                     defination_statement_item_t * var_item, type_name_t * type_name)
    {
        var_item->variable = vd.define_local(
            type_name, var_item->name, this->constant,
            var_item->expression, var_item
        );

        // The variable may be a field of the state object of an iterator.
        method_t * current_method = context.current_method();
        if (var_item->variable != nullptr)
        {
            if (symbol_query_enabled())
                symbol_query_define(static_cast<variable_t *>(var_item->variable), this->get_code_unit(), var_item->name);

            var_item->variable->definition = var_item;
            var_item->variable->owner_method = current_method;

            // A variable of a method that has lambdas may be shared with them (see lambda_ast_node_t): the slot of its
            // cell is made here, in the region of the variable (it holds an object, the type is that of the cell).
            // (In a state machine the slot is a field of the state object too: the variable keeps its own cell for each time the statement
            // runs, across the yields and the awaits.)
            if (!this->constant && current_method != nullptr && __method_has_lambda(current_method))
            {
                var_item->variable->cell_local = vd.define_local(
                    __new_obj<type_name_t>(__XPool.get_object_type()),
                    __to_name(_T("__cell_") + _str(var_item->name)), false, nullptr, var_item
                );
            }
        }

        if (current_method != nullptr && current_method->iterator_info != nullptr)
            ((iterator_info_t *)current_method->iterator_info)->defs.push_back(var_item);
    }

    // Walks default step.
    bool defination_st_ast_node_t::__walk_default(ast_walk_context_t & context)
    {
        this->__check_empty(this->type_name, this, __c_t::type_name_missing,
                                                        _T("variable definition"));

        variable_defination_t vd(this->__context, context, (defination_statement_t *)this);

        for (defination_statement_item_t * var_item : this->items)
        {
            // The variable of an item of a tuple has a name.
            if (var_item->tuple_index >= 0 && var_item->name == name_t::null)
            {
                this->__log(this, __c_t::name_empty, _T("deconstructed variable"));
                var_item->variable = nullptr;
                continue;
            }

            type_name_t * type_name = var_item->type_name != nullptr?
                    var_item->type_name : __to_eobject<type_name_t *>(__type_name__);

            // Byte buf[16]: the type of the variable is a struct that has the 16 bytes.
            std::vector<type_t *> inline_lengths;
            if (!var_item->length_exps.empty() && type_name != nullptr
                    && !this->__eval_inline_length_args(context, var_item->length_exps, inline_lengths, this, _str(var_item->name), true))
            {
                // The length is not valid, it is told: the variable has the type of its items.
                inline_lengths.clear();
            }

            if (!inline_lengths.empty())
            {
                type_name->resolve(context);
                type_t * array_type = this->__make_inline_array_type(
                    context, to_type(type_name), inline_lengths, this, _str(var_item->name)
                );

                // The error is told: the variable is defined with the type of its items, the code that follows has no more errors of it.
                if (array_type != nullptr)
                {
                    type_name_t * array_type_name = __new_obj<type_name_t>(array_type);
                    type_name = var_item->type_name = array_type_name;

                    // The items are zero each time the statement runs (a variable that has no value is not defined in the language, but the
                    // memory of an array that was the one of another variable is not seen).
                    if (var_item->expression == nullptr)
                    {
                        var_item->expression = this->__new_system_expression<default_value_expression_t>(array_type_name);
                        walk_expression(this->__context, context, var_item->expression);
                    }
                }
            }

            // (The variable of a local function was defined before its lambda was walked.)
            if (var_item->variable == nullptr)
                __define_variable(context, vd, var_item, type_name);

            if (var_item->expression != nullptr && !__is_uncertain(type_name))
            {
                var_item->expression->parent = __new_obj<system_expression_t<type_cast_expression_t>>(
                    type_name, var_item->expression
                );
            }
        }

        return true;
    }

    // The value of the item that is an item of a tuple: variable.Item<N>.
    void defination_st_ast_node_t::__make_tuple_item(ast_walk_context_t & context,
                                                     defination_statement_item_t * var_item)
    {
        typedef system_expression_t<name_expression_t> __name_t;

        // A value that is not a tuple and has the method Deconstruct (a record, a type of the user): var (a, b) = value; is
        //   value.Deconstruct(out var t0, out var t1); a = t0; b = t1;
        // The first item makes the call (its value is t0), the others read the variables.
        {
            type_t * source_type = nullptr;
            int count = 0;

            for (defination_statement_item_t * item : this->items)
            {
                if (item->name == var_item->tuple_source && item->variable != nullptr && item->variable->type_name != nullptr)
                    source_type = item->variable->type_name->type;

                if (item->tuple_source == var_item->tuple_source && item->tuple_index >= 0)
                    count++;
            }

            bool tuple_like = source_type == nullptr || is_tuple(source_type)
                    || (is_generic(source_type) && is_tuple(((generic_type_t *)source_type)->template_));

            bool user_type = !tuple_like && source_type->this_gtype() != gtype_t::uncertain
                    && (source_type->this_ttype() == ttype_t::class_ || source_type->this_ttype() == ttype_t::struct_);

            if (user_type)
            {
                auto hidden = [&](int index) -> name_t {
                    return __to_name(_F(_T("%1%_d%2%"), _str(var_item->tuple_source), index));
                };

                expression_t * value;

                if (var_item->tuple_index == 0)
                {
                    auto * function = __new_obj<system_expression_t<function_expression_t>>();
                    function->set_namex(__new_obj<__name_t>(__to_name(_T("Deconstruct"))));

                    auto * arguments = __new_obj<arguments_t>();
                    for (int k = 0; k < count; k++)
                    {
                        auto * declared = __new_obj<__name_t>(hidden(k));
                        declared->declare_type_name = __new_obj<type_name_t>(uncertain_type_t::instance());

                        auto * argument = __new_obj<argument_t>();
                        argument->atype = param_type_t::out;
                        argument->expression = declared;
                        arguments->push_back(argument);
                    }

                    function->set_arguments(arguments);

                    auto * call = __new_obj<system_expression_t<binary_expression_t>>(
                        operator_t::member_point, __new_obj<__name_t>(var_item->tuple_source), function
                    );

                    auto * sequence = __new_obj<system_expression_t<expressions_t>>();
                    sequence->append(call);
                    sequence->append(__new_obj<__name_t>(hidden(0)));
                    value = sequence;
                }
                else
                    value = __new_obj<__name_t>(hidden(var_item->tuple_index));

                value->code_unit = this->code_unit;
                var_item->expression = value;
                walk_expression(this->__context, context, value);

                type_name_t * type_name = var_item->variable->type_name;
                if (!__is_uncertain(type_name))
                {
                    value->parent = __new_obj<system_expression_t<type_cast_expression_t>>(
                        type_name, (expression_t *)value
                    );
                }

                return;
            }
        }

        auto * source = __new_obj<__name_t>(var_item->tuple_source);
        auto * member = __new_obj<__name_t>(__to_name(_F(_T("Item%1%"), var_item->tuple_index + 1)));
        auto * access = __new_obj<system_expression_t<binary_expression_t>>(
            operator_t::member_point, source, member
        );

        source->code_unit = member->code_unit = access->code_unit = this->code_unit;

        var_item->expression = access;
        walk_expression(this->__context, context, access);

        type_name_t * type_name = var_item->variable->type_name;
        if (!__is_uncertain(type_name))
        {
            access->parent = __new_obj<system_expression_t<type_cast_expression_t>>(
                type_name, (expression_t *)access
            );
        }
    }

    // Walks analysis step.
    bool defination_st_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        #define __L(_code, _args...)                                                    \
            this->__log(this->child_at(__items__, index), __c_t::_code, ##_args)

        for (int index = 0, count = this->items.size(); index < count; ++index)
        {
            defination_statement_item_t * var_item = this->items[index];

            // The variable that is defined twice has been reported.
            if (var_item->variable == nullptr)
                continue;

            var_item->variable->function_unanalyzed = false;

            // ref Int32 r = ref x; : r is another name of the variable x, nothing is assigned.
            if (this->is_ref)
            {
                expression_t * target = var_item->expression;
                if (target != nullptr && !target->walked)
                    walk_expression(this->__context, context, target);

                name_expression_t * target_name = dynamic_cast<name_expression_t *>(target);
                variable_t * aliased = target_name != nullptr && target_name->expression_type == name_expression_type_t::variable?
                                                                                    target_name->variable : nullptr;

                variable_type_t vt = aliased != nullptr? aliased->this_type() : variable_type_t::__default__;
                bool alias = aliased != nullptr && (vt == variable_type_t::local || vt == variable_type_t::param
                                                                                 || vt == variable_type_t::field);

                // ref Int32 r = ref a[i]; ref Int32 r = ref o.f; ref Int32 r = ref M(); : r keeps the address.
                if (!alias)
                {
                    expression_family_t family = target != nullptr? target->this_family() : expression_family_t::__unknown__;
                    bool addressable = family == expression_family_t::index || family == expression_family_t::function
                            || (family == expression_family_t::binary
                                && ((binary_expression_t *)target)->op() == operator_t::member_point)
                            || (family == expression_family_t::name && aliased != nullptr);

                    if (!addressable)
                    {
                        __L(ref_local_not_variable);
                        var_item->expression = nullptr;
                        continue;
                    }

                    if (__is_uncertain(var_item->variable->type_name))
                        var_item->variable->type_name->type = target->get_type();

                    set_ref_init(var_item->variable);
                    continue;
                }

                if (__is_uncertain(var_item->variable->type_name))
                    var_item->variable->type_name->type = aliased->get_type();

                set_ref_alias(var_item->variable, aliased);
                var_item->expression = nullptr;
                continue;
            }

            // An item of a tuple: the variable that holds it has its type now.
            if (var_item->tuple_index >= 0 && var_item->expression == nullptr)
                __make_tuple_item(context, var_item);

            if (__is_uncertain(var_item->variable->type_name))
            {
                type_t * type = nullptr;
                if (var_item->expression != nullptr)
                {
                    // The type of a lambda is that of the delegate that has the type of its body.
                    analyze_lambda_now(context, var_item->expression);

                    type = var_item->expression->get_type();

                    // var a = [1, 2]: a collection expression that nothing tells the type of is an array.
                    if (type == nullptr && settle_collection_as_array(this->__context, context, var_item->expression))
                        type = var_item->expression->get_type();
                }

                if (type == nullptr)
                {
                    // An error that is told inside of the expression is the cause: it is not told again here.
                    if (!ast_has_poison_inside(as<code_element_t *>(this)))
                        __Log(cannot_determine_local_variable_type, var_item->name);

                    ast_poison(as<code_element_t *>(this));
                }
                else
                    var_item->variable->type_name->type = type;

                // var t = (Number: 1, Str: "2"); the items of t have the names.
                if (var_item->expression != nullptr
                        && var_item->expression->this_family() == expression_family_t::tuple)
                {
                    tuple_expression_t * literal = (tuple_expression_t *)var_item->expression;

                    bool named = false;
                    for (name_t item_name : literal->item_names)
                        named = named || item_name != name_t::null;

                    if (named)
                        var_item->variable->type_name->item_names = literal->item_names;
                }
                else if (var_item->expression != nullptr
                        && !al::starts_with(_str(var_item->name).c_str(), _T("__tuple")))
                {
                    // var t2 = t; var item = list[0]; the names are those of the declarations. The variable that a
                    // deconstruction makes (__tuple1) is read by Item1, Item2: it has not them.
                    take_item_names(this->__context, context, var_item->variable->type_name,
                                                                        var_item->expression);
                }

                // The type of var can be null, as its value.
                var_item->variable->type_name->nullable = true;

                /*
                _PF(_T("%1% %2% (%3%)"), var_item->variable->type_name->type, var_item->name,
                                                                    var_item->expression);
                */
            }

            if (var_item->expression != nullptr)
            {
                type_t * type1 = var_item->variable->type_name->type;
                bind_lambda_to_type(var_item->expression, type1);

                // An implicit operator of the types converts the initial value.
                var_item->expression = insert_user_conversion(var_item->expression, type1);
                type_t * type2 = var_item->expression->get_type();

                if (!is_type_compatible(type2, type1)
                        && !is_constant_compatible(var_item->expression, type1))
                {
                    __L(invalid_type_cast, type2->to_prototype(), type1->to_prototype());
                }
            }
        }

        if (this->constant)
        {
            for (int index = 0, count = this->items.size(); index < count; ++index)
            {
                defination_statement_item_t * var_item = this->items[index];

                if (var_item->expression == nullptr)
                    __L(constant_variable_initialize_missing, var_item->name);
                else if (__execute_expression(var_item->expression) == cvalue_t::nan)
                    __L(constant_variable_required_constant_value, var_item->name);
            }
        }

        return true;

        #undef __L
    }

    ////////// ////////// ////////// ////////// //////////
    // break_st

    // Returns this eobject.
    statement_t * break_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool break_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // continue_st

    // Returns this eobject.
    statement_t * continue_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node. 
    bool continue_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // throw_st

    // Commits this node.
    void throw_st_ast_node_t::on_commit()
    {
        this->expression = __to_eobject<expression_t *>(__expression__);
    }

    // Returns this eobject.
    statement_t * throw_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool throw_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // goto_st

    // Sets label.
    void goto_st_ast_node_t::set_label(const name_t & label, __el_t * el)
    {
        this->__assign_name(this->label, label, el, _T("label"));
    }

    // The labels of the methods: where they are defined, and where goto jumps to.
    static std::map<method_t *, std::set<string_t>> __method_labels;

    // Commits this node.
    void goto_st_ast_node_t::on_commit()
    {
        this->case_expression = __to_eobject<expression_t *>(__expression__);
        this->statement = __to_eobject<statement_t *>(__statement__);
    }

    // Returns this eobject.
    statement_t * goto_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool goto_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        method_t * method = context.current_method();
        string_t name = (string_t)(sid_t)this->label;

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                // label: statement : the label is defined once in a method.
                if (this->is_definition && method != nullptr
                        && !__method_labels[method].insert(name).second)
                    this->__log(this, __c_t::goto_label_duplicate, this->label);

                if (!this->is_definition && !this->is_case && !this->is_default)
                    this->__delay(context, walk_step_t::end);

                return __super_t::on_walk(context, step, tag);

            // goto label; : the label is defined in the method.
            case walk_step_t::end:
                if (method != nullptr && __method_labels[method].find(name) == __method_labels[method].end())
                    this->__log(this, __c_t::goto_label_undefined, this->label);

                return true;

            default:
                return __super_t::on_walk(context, step, tag);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // return_st

    // Commits this node.
    void return_st_ast_node_t::on_commit()
    {
        this->expression = __to_eobject<expression_t *>(__expression__);
    }

    // Returns this eobject.
    statement_t * return_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Wallks this node.
    bool return_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                if (this->is_ref)
                    mark_ref_return(static_cast<return_statement_t *>(this->to_eobject()));

                // A method that is a state machine gives the value to the task (see method_ast_node_t::__walk_iterator_end).
                if (!__async_registered)
                {
                    __async_registered = true;

                    method_t * method = context.current_method();
                    if (method != nullptr && method->iterator_info != nullptr
                            && ((iterator_info_t *)method->iterator_info)->is_async)
                    {
                        ((iterator_info_t *)method->iterator_info)->returns.push_back((return_statement_t *)this);
                    }
                }

                if (__super_t::on_walk(context, step, tag))
                {
                    this->__delay(context, walk_step_t::analysis);
                    this->__delay(context, walk_step_t::post_analysis);
                    return true;
                }

                return false;

            case walk_step_t::analysis: {
                // return (int x) => x; : the lambda is converted to the return type.
                method_t * method = context.current_method();
                if (method != nullptr && this->expression != nullptr && method->type_name != nullptr)
                    bind_lambda_to_type(this->expression, method->type_name->type);

                // void F() => G(); : the value is not returned.
                if (this->is_arrow && method != nullptr && (method->type_name == nullptr
                        || method->type_name->type == nullptr
                        || is_void_type(method->type_name->type)))
                    this->discard_value = true;

                return true;
            }

            case walk_step_t::post_analysis:
                return __walk_post_analysis(context);

            default: return true;
        }
    }

    // Walks post analysis step.
    bool return_st_ast_node_t::__walk_post_analysis(ast_walk_context_t & context)
    {
        method_t * method = context.current_method();
        _A(method != nullptr);

        // A method that is a state machine returns the value of the task: Task<T> returns T, Task returns nothing.
        iterator_info_t * async_info = method->iterator_info != nullptr?
                                            (iterator_info_t *)method->iterator_info : nullptr;
        if (async_info != nullptr && async_info->is_async && async_info->user_method != nullptr)
        {
            method_t * user_method = async_info->user_method;
            type_t * user_type = user_method->type_name != nullptr? user_method->type_name->type : nullptr;

            type_t * result_type = nullptr;
            if (user_type != nullptr && is_generic(user_type)
                    && ((generic_type_t *)user_type)->args.size() == 1)
            {
                result_type = (type_t *)((generic_type_t *)user_type)->args[0];
            }

            if (result_type == nullptr)
            {
                if (this->expression != nullptr)
                    this->__log(this, __c_t::method_unexpected_return_value, user_method);
            }
            else if (this->expression == nullptr)
            {
                this->__log(this, __c_t::method_return_value_missing, user_method);
            }
            else
            {
                // A tuple literal is made for the type that is returned.
                retarget_tuple(this->__context, context, this->expression, result_type);

                type_t * return_type = this->expression->get_type();

                if (return_type != nullptr && !is_type_compatible(return_type, result_type))
                {
                    this->expression = insert_user_conversion(this->expression, result_type);
                    return_type = this->expression->get_type();
                }

                if (return_type != nullptr && !is_type_compatible(return_type, result_type))
                    this->__log(this, __c_t::method_incompatible_return_value, user_method);
            }

            return true;
        }

        if (method->type_name == nullptr || method->type_name->type == nullptr
                                         || is_void_type(method->type_name->type))
        {
            if (this->expression != nullptr && !this->discard_value)
                this->__log(this, __c_t::method_unexpected_return_value, method);
        }
        else
        {
            if (this->expression == nullptr)
            {
                this->__log(this, __c_t::method_return_value_missing, method);
            }
            else
            {
                type_t * return_type = this->expression->get_type();
                type_t * method_type = method->type_name->type;

                // A method that returns ref T: return ref x; is the address of x, that is a T.
                if (type_t * element = ref_element_type(method_type))
                {
                    if (!this->is_ref)
                    {
                        this->__log(this, __c_t::method_ref_return_mismatch, method);
                        return true;
                    }

                    method_type = element;
                }
                else if (this->is_ref)
                {
                    this->__log(this, __c_t::method_ref_return_mismatch, method);
                    return true;
                }

                // The type of a lambda that is not converted to a delegate: the type that all the
                // values that it returns are converted to (null and String: String, int and long:
                // long). The type of null alone is object, when the body is walked.
                if (method->is_lambda && return_type != nullptr
                        && return_type != uncertain_type_t::instance()
                        && (method_type == uncertain_type_t::instance()
                                || method->lambda_return_inferred))
                {
                    type_t * common = method_type == uncertain_type_t::instance()?
                                return_type : get_compatible_type(method_type, return_type);

                    if (common == nullptr)
                    {
                        this->__log(this, __c_t::method_incompatible_return_value, method);
                        return true;
                    }

                    method->lambda_return_inferred = true;

                    if (common != method_type)
                    {
                        method->type_name->type = method_type = common;
                        if (method->variable != nullptr)
                            method->variable->reset_type();

                        // The type that is made (T? of null and a number).
                        context.commit_types();
                    }
                }

                // A tuple literal is made for the type that is returned.
                if (method_type != uncertain_type_t::instance())
                {
                    retarget_tuple(this->__context, context, this->expression, method_type);
                    return_type = this->expression->get_type();
                }

                // An implicit operator of the types converts the value that is returned.
                if (return_type != nullptr && !is_type_compatible(return_type, method_type))
                {
                    this->expression = insert_user_conversion(this->expression, method_type);
                    return_type = this->expression->get_type();
                }

                if (return_type != nullptr && !is_type_compatible(return_type, method_type))
                    this->__log(this, __c_t::method_incompatible_return_value, method);
            }
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // yield_st

    // Commits this node.
    void yield_st_ast_node_t::on_commit()
    {
        this->expression = __to_eobject<expression_t *>(__expression__);
    }

    // Returns this eobject.
    statement_t * yield_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node: it is a statement of the method that does the work of an iterator, the
    // method lists it, to make it when the types are known.
    bool yield_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if ((walk_step_t)step != walk_step_t::default_)
            return true;

        if (!this->is_break)
            this->__check_empty(this->expression, this, __c_t::expression_missing, "yield");

        method_t * method = context.current_method();
        if (method == nullptr || method->iterator_info == nullptr)
            this->__log(this, __c_t::yield_outside_iterator);
        else
            ((iterator_info_t *)method->iterator_info)->yields.push_back((yield_statement_t *)this);

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // do_while_st

    // Commits this node.
    void do_while_st_ast_node_t::on_commit()
    {
        this->condition = __to_eobject<expression_t *>(__condition__);
        this->body      = __to_eobject<statement_t *>(__body__);
    }

    // Returns this eobject.
    statement_t * do_while_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool do_while_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::post_analysis:
                this->__check_condition(this->condition, this, &context);
                return true;

            case walk_step_t::default_:
                this->__delay(context, walk_step_t::post_analysis);
                break;

            default:
                break;
        }

        this->__check_empty(this->condition, this, __c_t::condition_missing, _T("do while"));
        this->__check_empty(this->body, this, __c_t::body_missing, _T("do while"));

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // loop_until_st

    // Commits this node.
    void loop_until_st_ast_node_t::on_commit()
    {
        this->condition = __to_eobject<expression_t *>(__condition__);
        this->body      = __to_eobject<statement_t *>(__body__);
    }

    // Returns this eobject.
    statement_t * loop_until_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool loop_until_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_empty(this->condition, this, __c_t::condition_missing, _T("loop until"));
        this->__check_empty(this->body, this, __c_t::body_missing, _T("loop until"));

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // while_st

    // Commits this node.
    void while_st_ast_node_t::on_commit()
    {
        this->condition = __to_eobject<expression_t *>(__condition__);
        this->body      = __to_eobject<statement_t *>(__body__);
    }

    // Returns this eobject.
    statement_t * while_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool while_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::post_analysis:
                this->__check_condition(this->condition, this, &context);
                return true;

            case walk_step_t::default_:
                this->__delay(context, walk_step_t::post_analysis);
                break;

            default:
                break;
        }

        this->__check_empty(this->condition, this, __c_t::condition_missing, _T("while"));
        this->__check_empty(this->body, this, __c_t::body_missing, _T("while"));

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // for_st

    // Commits this node.
    void for_st_ast_node_t::on_commit()
    {
        auto init_statement = __try_to_eobject<statement_t *>(__initialize__);
        if (init_statement != nullptr)
            this->defination_initialize = _M(defination_statement_t *, init_statement);
        else
            this->initialize = __to_eobject<expression_t *>(__initialize__);

        this->condition  = __to_eobject<expression_t *>(__condition__);
        this->increase   = __to_eobject<expression_t *>(__increase__);
        this->body       = __to_eobject<statement_t *>(__body__);
    }

    // Returns this eobject.
    statement_t * for_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool for_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::post_analysis:
                this->__check_condition(this->condition, this, &context);
                return true;

            case walk_step_t::default_:
                this->__delay(context, walk_step_t::post_analysis);
                break;

            default:
                break;
        }

        this->__check_empty(this->body, this, __c_t::body_missing, _T("while"));

        if (this->defination_initialize != nullptr)
        {
            context.push_new_region();
            bool r = __super_t::on_walk(context, step, tag);
            context.pop();

            return r;
        }
        else
        {
            return __super_t::on_walk(context, step, tag);
        }
    }

    // Finds the constructor of the arguments.
    method_t * __utils_t::__find_constructor_logged(__el_t * element, type_t * type, arguments_t * arguments, bool & ambiguous)
    {
        ambiguous = false;

        try
        {
            return find_constructor(this->__context, type, arguments);
        }
        catch (const method_compare_error_t &)
        {
            ambiguous = true;
            this->__log(element, __c_t::constructor_call_ambiguous, type, to_arg_types_str(this->__context, arguments));
            return nullptr;
        }
    }

    // Returns whether the language of the code has the fall through of the cases of a switch.
    bool __utils_t::__switch_fall_through()
    {
        lang_t * lang = __get_lang();
        if (lang == nullptr)
            return false;

        if (lang->switch_fall_through())
            return true;

        global_context_t & global_context = __global_context();
        if (const std::vector<lang_id_t> * members = global_context.merged_members_of(lang->get_id()); members != nullptr)
        {
            for (lang_id_t member : *members)
            {
                if (lang_t * member_lang = global_context.lang_of(member); member_lang != nullptr && member_lang->switch_fall_through())
                    return true;
            }
        }

        return false;
    }

    // Returns whether the language of the code takes a number as a condition.
    bool __utils_t::__integer_conditions()
    {
        lang_t * lang = __get_lang();
        if (lang == nullptr)
            return false;

        if (lang->integer_conditions())
            return true;

        global_context_t & global_context = __global_context();
        if (const std::vector<lang_id_t> * members = global_context.merged_members_of(lang->get_id()); members != nullptr)
        {
            for (lang_id_t member : *members)
            {
                if (lang_t * member_lang = global_context.lang_of(member); member_lang != nullptr && member_lang->integer_conditions())
                    return true;
            }
        }

        return false;
    }

    // Checks that a condition is a Boolean.
    void __utils_t::__check_condition(expression_t *& condition, __el_t * el, ast_walk_context_t * context)
    {
        if (condition == nullptr)
            return;

        type_t * type = condition->get_type();
        if (type == nullptr || type->this_vtype() == vtype_t::bool_ || type == uncertain_type_t::instance())
            return;

        // The type has operator true: the condition is T.op_True(condition).
        if (context != nullptr)
        {
            if (expression_t * test = make_user_true_test(this->__context, *context, condition))
            {
                condition = test;
                return;
            }
        }

        if (__integer_conditions())
            return;

        this->__log(el, __c_t::condition_not_boolean, type);
    }

    // Parses a source text, returns the root node.
    ast_node_t * __utils_t::__parse_snippet(const string_t & text)
    {
        global_context_t & global_context = __global_context();
        lang_id_t lang = global_context.lang_id_of(_T("cs"));

        code_t * code = __context.compile_context.new_obj<code_t>(
            global_context, string_t(text), lang, (const code_file_t *)nullptr
        );

        return code->build_ast(__context.compile_context);
    }

    // Evaluates the lengths of an inline array: constants (a constant of a type is walked first: const Int32 N = 8; Byte buf[N];).
    bool __utils_t::__eval_inline_lengths(ast_walk_context_t & context, const std::vector<expression_t *> & exps,
            std::vector<int64_t> & lengths, __el_t * element, const string_t & display_name, bool report)
    {
        lengths.clear();
        int64_t total = 1;

        for (expression_t * exp : exps)
        {
            if (exp == nullptr)
                return false;

            cvalue_t length_value = exp->execute();

            if (length_value == cvalue_t::nan && !exp->walked)
            {
                walk_expression(this->__context, context, exp);
                length_value = exp->execute();
            }

            if (length_value == cvalue_t::nan || !is_number(length_value) || !is_integer_vtype((vtype_t)length_value.number.type))
            {
                if (report)
                    this->__log(element, __c_t::inline_array_length_invalid, display_name);

                return false;
            }

            int64_t length = (int64_t)length_value;
            total *= length > 0? length : 1;

            // The length can be 0: the array has no size.
            if (length < 0 || length > 1048576 || total > 1048576)
            {
                if (report)
                    this->__log(element, __c_t::inline_array_length_invalid, display_name);

                return false;
            }

            lengths.push_back(length);
        }

        return !lengths.empty();
    }

    // Int32 m[2][3] = { {1, 2, 3}, {4} }: makes the initializer flat, in the order of the memory.
    void __utils_t::__flatten_inline_initializer(array_initializer_t * initializer, const std::vector<int64_t> & lengths,
            type_name_t * item_type_name, __el_t * element, const string_t & display_name)
    {
        if (initializer == nullptr || lengths.size() < 2)
            return;

        std::vector<array_initialize_element_t> flat;
        int64_t pending = 0;        // The items that are not given yet: they are made only when one that follows them is.
        bool ok = true;

        // The items that the dimensions after the level hold.
        auto inner_count = [&](size_t level) -> int64_t {
            int64_t count = 1;
            for (size_t k = level + 1; k < lengths.size(); k++)
                count *= lengths[k];

            return count;
        };

        std::function<void(array_initializer_t *, size_t)> fill = [&](array_initializer_t * list, size_t level) {
            if ((int64_t)list->size() > lengths[level])
            {
                ok = false;
                return;
            }

            bool last = level + 1 == lengths.size();

            for (int64_t k = 0; k < lengths[level] && ok; k++)
            {
                if (k >= (int64_t)list->size())
                {
                    pending += inner_count(level);
                    continue;
                }

                array_initialize_element_t & item = (*list)[(size_t)k];

                if (last)
                {
                    if (item.type != array_initialize_element_type_t::expression)
                    {
                        ok = false;
                        return;
                    }

                    for (; pending > 0; pending--)
                    {
                        expression_t * pad = this->__new_system_expression<default_value_expression_t>(item_type_name);
                        pad->parent = item.expression->parent;
                        flat.push_back(array_initialize_element_t(pad));
                    }

                    flat.push_back(item);
                }
                else
                {
                    if (item.type != array_initialize_element_type_t::initializer)
                    {
                        ok = false;
                        return;
                    }

                    fill(item.initializer, level + 1);
                }
            }
        };

        fill(initializer, 0);

        if (!ok)
        {
            this->__log(element, __c_t::inline_array_initializer_shape, display_name);
            flat.clear();
        }

        initializer->elements.clear();
        for (array_initialize_element_t & item : flat)
            initializer->elements.push_back(item);
    }

    // The lengths of an inline array as the arguments of its type.
    bool __utils_t::__eval_inline_length_args(ast_walk_context_t & context, const std::vector<expression_t *> & exps,
            std::vector<type_t *> & args, __el_t * element, const string_t & display_name, bool report)
    {
        args.clear();
        int64_t total = 1;

        for (expression_t * exp : exps)
        {
            // Int32 data[N]: N is a param that is a constant, of the type that has the array or of the method.
            type_t * param = nullptr;
            if (exp != nullptr && exp->this_family() == expression_family_t::name)
            {
                name_expression_t * name_exp = (name_expression_t *)exp;

                if (name_exp->expression_type == name_expression_type_t::generic_value)
                {
                    param = name_exp->type;
                }
                else if (name_exp->expression_type == name_expression_type_t::__default__ && name_exp->declare_type_name == nullptr)
                {
                    try
                    {
                        type_t * type = ascertain_type(this->__context, context, name_exp->name);
                        if (type != nullptr && type->this_gtype() == gtype_t::generic_param && ((generic_param_t *)type)->is_value())
                            param = type;
                    }
                    catch (const logic_error_t<ascertain_type_error_t> &)
                    {
                    }
                }
            }

            if (param != nullptr)
            {
                args.push_back(param);
                continue;
            }

            // Byte limbs[(Size + 63) / 64]: an expression of the params that are constants: the length is calculated when the type is instantiated.
            if (__has_value_param_in(this->__context, context, exp))
            {
                bool told = false;
                const_expr_value_t value = __value_of_expression(this->__context, context, exp, [&]() {
                    if (report)
                        this->__log(element, __c_t::inline_array_length_invalid, display_name);
                }, told);

                type_t * type = value == nullptr? nullptr : const_expr::to_type(value, vtype_t::int32_);
                if (type == nullptr)
                {
                    if (value != nullptr && report)
                        this->__log(element, __c_t::inline_array_length_invalid, display_name);

                    return false;
                }

                args.push_back(type);
                continue;
            }

            std::vector<expression_t *> one_exp { exp };
            std::vector<int64_t> one;

            if (!this->__eval_inline_lengths(context, one_exp, one, element, display_name, report))
                return false;

            total *= one[0];
            if (total > 1048576)
            {
                if (report)
                    this->__log(element, __c_t::inline_array_length_invalid, display_name);

                return false;
            }

            args.push_back(__XPool.new_const_value_type(vtype_t::int32_, one[0]));
        }

        return !args.empty();
    }

    // Makes the type of an inline array: the instance of System.InlineArray<T, Int32 N> that has the type of the items and the length
    // (Int32[4] is InlineArray<Int32, 4>); the dimensions are nested, Int32[4][8] is the instance of the length 4 that has the instance of the length 8
    // as its item. The type is the same where it is written, as any generic type is, and the runtime makes it (see System/InlineArray.cs).
    type_t * __utils_t::__make_inline_array_type(ast_walk_context_t & context, type_t * item_type,
            const std::vector<type_t *> & lengths, __el_t * element, const string_t & display_name)
    {
        if (item_type == nullptr || lengths.empty())
            return nullptr;

        general_type_t * template_ = __XPool.get_inline_array_type();
        type_t * type = item_type;

        for (size_t level = lengths.size(); level-- > 0; )
        {
            type_collection_t args;
            args.push_back(type);
            args.push_back(lengths[level]);

            type = (type_t *)__XPool.new_generic_type(template_, args, nullptr);
        }

        return type;
    }

    // Gives the attribute CompilerGenerated to a member that the compiler makes.
    void __utils_t::__mark_generated(ast_walk_context_t & context,
                                     with_attributes_object_t * target, eobject_t * owner)
    {
        general_type_t * type = __get_xpool().get_compiler_generated_attribute_type();

        // The assembly System is compiled: its types are not known by the pool yet.
        if (type == nullptr)
        {
            context.assembly.types.each_general_types([&](general_type_t * type0) {
                if (type == nullptr && type0->name == __to_name(_T("CompilerGeneratedAttribute"))
                        && type0->namespace_ != nullptr && type0->namespace_->full_name != nullptr
                        && (string_t)*type0->namespace_->full_name == _T("Runtime.CompilerServices"))
                {
                    type = type0;
                }
            });
        }

        if (type == nullptr || target->has_attribute(type))
            return;

        method_t * constructor = find_default_constructor(type);
        if (constructor == nullptr)
            return;

        attribute_t * attribute = __new_obj<attribute_t>();
        attribute->type_name    = __new_obj<type_name_t>((type_t *)type);
        attribute->constructor  = constructor;

        if (owner != nullptr)
            attribute->set_owner(owner);

        if (target->attributes == nullptr)
            target->attributes = __new_obj<attributes_t>();

        target->attributes->push_back(attribute);
    }

    // Gives the attribute CompilerGenerated to a type that the compiler makes, and to its members.
    void __utils_t::__mark_generated_type(ast_walk_context_t & context, general_type_t * type)
    {
        this->__mark_generated(context, type, type);

        for (field_t * field : type->fields)
            this->__mark_generated(context, field, field);

        for (method_t * method : type->methods)
            this->__mark_generated(context, method, method);

        for (property_t * property : type->properties)
            this->__mark_generated(context, property, property);

        for (event_t * event : type->events)
            this->__mark_generated(context, event, event);
    }

    // Makes: try { body } finally { if (variable != null) variable.Dispose(); }
    // Returns null if the type has no Dispose().
    statement_t * __utils_t::__make_dispose_try(ast_walk_context_t & context,
                    local_variable_t * variable, type_t * type, statement_t * body,
                    bool async_dispose)
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        atypes_t no_atypes;
        analyze_member_args_t dispose_args(
            member_type_t::method, __to_name(async_dispose? _T("DisposeAsync") : _T("Dispose")), &no_atypes
        );

        if (type == nullptr || type->get_member(dispose_args, true) == nullptr)
            return nullptr;

        auto name_of = [&]() -> expression_t * {
            return __new_obj<system_expression_t<name_expression_t>>(variable->get_name());
        };

        auto * function = __new_obj<system_expression_t<function_expression_t>>();
        function->set_namex(__new_obj<system_expression_t<name_expression_t>>(
            __to_name(async_dispose? _T("DisposeAsync") : _T("Dispose"))
        ));

        expression_t * call = __new_obj<__binary_t>(
            operator_t::member_point, name_of(), function
        );

        // DisposeAsync() returns a task: it is waited for here (the finally block cannot wait for it, the method cannot go on
        // inside it).
        if (async_dispose)
        {
            auto * wait = __new_obj<system_expression_t<function_expression_t>>();
            wait->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name(_T("Wait"))));

            call = __new_obj<__binary_t>(operator_t::member_point, call, wait);
        }

        walk_expression(this->__context, context, call);
        statement_t * dispose = __new_obj<expression_statement_t>(call);

        ttype_t ttype = type->this_ttype();
        if (ttype == ttype_t::class_ || ttype == ttype_t::interface_)
        {
            expression_t * condition = __new_obj<__binary_t>(
                operator_t::not_equal, name_of(),
                __new_obj<system_expression_t<cvalue_expression_t>>(
                    __new_obj<cvalue_t>(nullptr)
                )
            );

            walk_expression(this->__context, context, condition);
            dispose = __new_obj<if_statement_t>(condition, dispose, nullptr);
        }

        return __new_obj<try_statement_t>(body, dispose);
    }

    ////////// ////////// ////////// ////////// //////////
    // for_each_st

    // Set variables.
    void for_each_st_ast_node_t::set_variable(name_t name, __el_t * el)
    {
        this->__assign_name(this->variable, name, el, _T("var"));
    }

    // Commits this node.
    void for_each_st_ast_node_t::on_commit()
    {
        this->iterator   = __to_eobject<expression_t *>(__iterator__);
        this->type_name  = __to_eobject<type_name_t *>(__type_name__);
        this->body       = __to_eobject<statement_t *>(__body__);
    }

    // Returns this eobject.
    statement_t * for_each_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool for_each_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if ((walk_step_t)step == walk_step_t::analysis)
            return __walk_analysis(context);

        this->__check_name_empty(this->variable, _T("variable"));
        this->__check_empty(this->iterator, this, __c_t::iterator_missing, "for each");
        this->__check_empty(this->body, this, __c_t::body_missing, _T("for each"));

        // The variables are those of the statement: the element, and the array and the
        // index it goes through.
        static int for_each_count = 0;
        int number = ++for_each_count;

        context.push_new_region();
        __region = context.current_region();

        variable_defination_t vd(this->__context, context, (object_t *)(ast_node_t *)this);

        __variable = vd.define_local(this->type_name, this->variable, false, nullptr,
                                                                    (object_t *)(ast_node_t *)this);

        __array = vd.define_local(
            __new_obj<type_name_t>(uncertain_type_t::instance()),
            __to_name(__generated_name(_T("foreach_array"), _F(_T("%1%"), number), string_t())), false, nullptr, (object_t *)(ast_node_t *)this
        );

        __index = vd.define_local(
            __new_obj<type_name_t>(__XPool.get_internal_type(vtype_t::int32_)),
            __to_name(__generated_name(_T("foreach_index"), _F(_T("%1%"), number), string_t())), false, nullptr, (object_t *)(ast_node_t *)this
        );

        // The analysis is delayed before the children are walked: it comes before the analysis
        // of the body, that needs the type of the variable (var).
        this->__delay(context, walk_step_t::analysis);

        bool r = __super_t::on_walk(context, step, tag);

        context.pop();
        return r;
    }

    // Walks the analysis step of an iterator that has GetEnumerator(): the enumerator has
    // MoveNext() and Current.
    //   { enumerator = iterator.GetEnumerator();
    //     for (; enumerator.MoveNext(); ) { variable = enumerator.Current; body } }
    bool for_each_st_ast_node_t::__walk_analysis_enumerator(ast_walk_context_t & context,
                                                            type_t * iterator_type)
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        // The members of the type that foreach uses.
        atypes_t no_atypes;
        analyze_member_args_t get_enumerator_args(
            member_type_t::method, __to_name(this->is_await? _T("GetAsyncEnumerator") : _T("GetEnumerator")), &no_atypes
        );

        method_t * get_enumerator = (method_t *)iterator_type->get_member(get_enumerator_args, true);
        type_t * enumerator_type = get_enumerator != nullptr? get_enumerator->get_type() : nullptr;

        analyze_member_args_t move_next_args(
            member_type_t::method, __to_name(this->is_await? _T("MoveNextAsync") : _T("MoveNext")), &no_atypes
        );

        analyze_member_args_t current_args(member_type_t::property, __to_name(_T("Current")));

        method_t * move_next = nullptr;
        property_t * current = nullptr;

        if (enumerator_type != nullptr)
        {
            move_next = (method_t *)enumerator_type->get_member(move_next_args, true);
            current = (property_t *)enumerator_type->get_member(current_args, true);
        }

        if (get_enumerator == nullptr || move_next == nullptr || current == nullptr)
        {
            // The type of the iterator is lost by an error that is told: it is not told again.
            if (iterator_type->this_gtype() != gtype_t::uncertain)
                this->__log(this, __c_t::for_each_type_not_supported, iterator_type);
            return true;
        }

        type_t * element_type = to_type(current->type_name);

        __array->type_name->type = enumerator_type;     // The enumerator.
        if (__is_uncertain(__variable->type_name))
        {
            __variable->type_name->type = element_type;

            // The type of var can be null, as its value.
            __variable->type_name->nullable = true;

            // The names of the items of the tuples that the elements are.
            take_element_item_names(this->__context, context, __variable->type_name, this->iterator, element_type);
        }

        auto name_of = [this](variable_t * variable) -> expression_t * {
            return __new_obj<system_expression_t<name_expression_t>>(variable->get_name());
        };

        auto call_of = [this](const char_t * name) -> expression_t * {
            auto * function = __new_obj<system_expression_t<function_expression_t>>();
            function->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name(name)));
            return function;
        };

        // enumerator = iterator.GetEnumerator()
        expression_t * assign_enumerator = __new_obj<__binary_t>(
            operator_t::assign, name_of(__array),
            __new_obj<__binary_t>(
                operator_t::member_point, this->iterator,
                call_of(this->is_await? _T("GetAsyncEnumerator") : _T("GetEnumerator"))
            )
        );

        // enumerator.MoveNext()
        expression_t * condition = __new_obj<__binary_t>(
            operator_t::member_point, name_of(__array), call_of(this->is_await? _T("MoveNextAsync") : _T("MoveNext"))
        );

        // await foreach: the condition waits for the task: await enumerator.MoveNextAsync()
        checked_expression_t * await_condition = nullptr;
        if (this->is_await)
        {
            expression_t * awaiter = __new_obj<__binary_t>(operator_t::member_point, condition, call_of(_T("GetAwaiter")));
            expression_t * result = __new_obj<__binary_t>(operator_t::member_point, awaiter, call_of(_T("GetResult")));

            auto * wrapper = __new_obj<system_expression_t<checked_expression_t>>(false, result);
            wrapper->is_await = true;

            await_condition = wrapper;
            condition = wrapper;
        }

        // variable = enumerator.Current
        expression_t * assign_variable = __new_obj<__binary_t>(
            operator_t::assign, name_of(__variable),
            __new_obj<__binary_t>(
                operator_t::member_point, name_of(__array),
                __new_obj<system_expression_t<name_expression_t>>(__to_name(_T("Current")))
            )
        );

        for (expression_t * exp : { assign_enumerator, condition, assign_variable })
            walk_expression(this->__context, context, exp);

        // In a method that is a state machine the method goes on after the wait.
        if (await_condition != nullptr)
        {
            method_t * current_method = context.current_method();
            if (current_method != nullptr && current_method->iterator_info != nullptr
                    && ((iterator_info_t *)current_method->iterator_info)->is_async)
            {
                ((iterator_info_t *)current_method->iterator_info)->awaits.push_back(await_condition);
            }
        }

        statement_group_t * loop_body = __new_obj<statement_group_t>();
        expression_statement_t * assign_statement = __new_obj<expression_statement_t>(assign_variable);
        assign_statement->debug_unit = this->item_unit;
        loop_body->push_back(assign_statement);
        loop_body->push_back(this->body);

        for_statement_t * for_statement = __new_obj<for_statement_t>(
            nullptr, nullptr, condition, nullptr, loop_body
        );

        // The enumerator is disposed when the loop exits.
        statement_t * loop = this->__make_dispose_try(context, __array, enumerator_type,
                                                                            for_statement, this->is_await);
        if (loop == nullptr)
            loop = for_statement;

        statement_group_t * lowered = __new_obj<statement_group_t>();
        lowered->variable_region = __region;
        lowered->push_back(__new_obj<expression_statement_t>(assign_enumerator));
        lowered->push_back(loop);

        this->lowered = lowered;
        return true;
    }

    // Walks the analysis step: a for statement that goes through an array by an index.
    //   { array = iterator; index = 0;
    //     for (; index < array.Length; index = index + 1) { variable = array[index]; body } }
    bool for_each_st_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        // The type of the index, when the core types did not exist (the code of System is
        // analyzed): its place is a field when the foreach is in an iterator.
        if (__index != nullptr && __index->type_name != nullptr && __index->type_name->type == nullptr)
            __index->type_name->type = __XPool.get_internal_type(vtype_t::int32_);

        if (this->iterator == nullptr || this->body == nullptr || __variable == nullptr)
            return true;

        if (!this->iterator->walked)
            walk_expression(this->__context, context, this->iterator);

        type_t * iterator_type = this->iterator->get_type();
        if (iterator_type == nullptr && settle_collection_as_array(this->__context, context, this->iterator))
            iterator_type = this->iterator->get_type();

        if (iterator_type == nullptr)
        {
            // It follows the error that was told when the expression was analyzed.
            if (this->__context.compile_context.error_count() == 0)
                this->__log(this, __c_t::invalid_expression, this->iterator);
            return true;
        }

        // An Array<T> is walked as the arrays are (the code of System has not its enumerator yet).
        bool is_array = iterator_type->this_gtype() == gtype_t::array;
        if ((!is_array && !is_tarray(iterator_type)) || this->is_await)
            return __walk_analysis_enumerator(context, iterator_type);

        // An array of any dimension is one-dimensional for the loop, like for its base type
        // Array<T>: array.Length is the number of the items, array[index] is the item.
        type_t * element_type = is_array? ((array_type_t *)iterator_type)->element_type
                                        : ((generic_type_t *)iterator_type)->type_at(0);

        __array->type_name->type = iterator_type;
        if (__is_uncertain(__variable->type_name))
        {
            __variable->type_name->type = element_type;

            // The type of var can be null, as its value.
            __variable->type_name->nullable = true;

            // The names of the items of the tuples that the elements are.
            take_element_item_names(this->__context, context, __variable->type_name, this->iterator, element_type);
        }

        // The names are resolved like the names of the programs.
        auto name_of = [this](variable_t * variable) -> expression_t * {
            return __new_obj<system_expression_t<name_expression_t>>(variable->get_name());
        };

        typedef system_expression_t<binary_expression_t> __binary_t;

        // array = iterator
        expression_t * assign_array = __new_obj<__binary_t>(
            operator_t::assign, name_of(__array), this->iterator
        );

        // index = 0
        expression_t * assign_index = __new_obj<__binary_t>(
            operator_t::assign, name_of(__index), __to_value_expression((int32_t)0)
        );

        // index < array.Length
        expression_t * condition = __new_obj<__binary_t>(
            operator_t::less, name_of(__index),
            __new_obj<__binary_t>(
                operator_t::member_point, name_of(__array),
                __new_obj<system_expression_t<name_expression_t>>(__to_name(_T("Length")))
            )
        );

        // index = index + 1
        expression_t * increase = __new_obj<__binary_t>(
            operator_t::assign, name_of(__index),
            __new_obj<__binary_t>(
                operator_t::add, name_of(__index), __to_value_expression((int32_t)1)
            )
        );

        // variable = array[index]
        arguments_t * arguments = __new_obj<arguments_t>();
        argument_t * argument = __new_obj<argument_t>();
        argument->expression = name_of(__index);
        arguments->push_back(argument);

        auto * element = __new_obj<system_expression_t<index_expression_t>>();
        element->set_namex(name_of(__array));
        element->set_arguments(arguments);

        expression_t * assign_variable = __new_obj<__binary_t>(
            operator_t::assign, name_of(__variable), element
        );

        for (expression_t * exp : { assign_array, assign_index, condition, increase,
                                    assign_variable })
        {
            walk_expression(this->__context, context, exp);
        }

        // The body of the loop, one element at a time.
        statement_group_t * loop_body = __new_obj<statement_group_t>();
        expression_statement_t * assign_statement = __new_obj<expression_statement_t>(assign_variable);
        assign_statement->debug_unit = this->item_unit;
        loop_body->push_back(assign_statement);
        loop_body->push_back(this->body);

        for_statement_t * for_statement = __new_obj<for_statement_t>(
            nullptr, nullptr, condition, increase, loop_body
        );

        statement_group_t * lowered = __new_obj<statement_group_t>();
        lowered->variable_region = __region;
        lowered->push_back(__new_obj<expression_statement_t>(assign_array));
        lowered->push_back(__new_obj<expression_statement_t>(assign_index));
        lowered->push_back(for_statement);

        this->lowered = lowered;
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // using_st

    // Set variables.
    void using_st_ast_node_t::set_variable(name_t name, __el_t * el)
    {
        this->__assign_name(this->variable, name, el, _T("var"));
    }

    // Makes this a using declaration.
    void using_st_ast_node_t::set_declaration(ast_node_t * group)
    {
        __declaration_group = group;
        this->set_child(__body__, group);
    }

    // Commits this node.
    void using_st_ast_node_t::on_commit()
    {
        this->initializer = __to_eobject<expression_t *>(__initializer__);
        this->type_name   = __to_eobject<type_name_t *>(__type_name__);
        this->body        = __to_eobject<statement_t *>(__body__);

        // The object has no variable: using new DisposableObject(); , a name that nothing else
        // has is its variable.
        if (this->type_name == nullptr && this->variable == name_t::null)
        {
            int count = this->__context.compile_context.next_serial(compile_context_t::serial_t::using_);

            this->variable  = __to_name(__generated_name(_T("using"), _F(_T("%1%"), count), string_t()));
            this->type_name = __new_obj<type_name_t>(uncertain_type_t::instance());
        }
    }

    // Returns this eobject.
    statement_t * using_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool using_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if ((walk_step_t)step == walk_step_t::analysis)
            return __walk_analysis(context);

        // The statements of the group were appended after this node was committed.
        if (__declaration_group != nullptr)
            __declaration_group->on_commit();

        this->__check_name_empty(this->variable, _T("variable"));
        this->__check_empty(this->initializer, this, __c_t::expression_missing, _T("using"));
        this->__check_empty(this->body, this, __c_t::body_missing, _T("using"));

        context.push_new_region();
        __region = context.current_region();

        variable_defination_t vd(this->__context, context, (object_t *)(ast_node_t *)this);

        __variable = vd.define_local(this->type_name, this->variable, false, nullptr,
                                                                    (object_t *)(ast_node_t *)this);

        // The analysis is delayed before the children are walked.
        this->__delay(context, walk_step_t::analysis);

        bool r = __super_t::on_walk(context, step, tag);

        context.pop();
        return r;
    }

    // Walks the analysis step:
    //   { variable = initializer; try { body } finally { if (variable != null) variable.Dispose(); } }
    bool using_st_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        if (this->initializer == nullptr || this->body == nullptr || __variable == nullptr)
            return true;

        if (!this->initializer->walked)
            walk_expression(this->__context, context, this->initializer);

        type_t * initializer_type = this->initializer->get_type();
        if (initializer_type == nullptr)
        {
            // It follows the error that was told when the expression was analyzed.
            if (this->__context.compile_context.error_count() == 0)
                this->__log(this, __c_t::invalid_expression, this->initializer);
            return true;
        }

        if (__is_uncertain(__variable->type_name))
            __variable->type_name->type = initializer_type;

        type_t * variable_type = to_type(__variable->type_name);

        expression_t * assign = __new_obj<__binary_t>(
            operator_t::assign,
            __new_obj<system_expression_t<name_expression_t>>(__variable->get_name()),
            this->initializer
        );

        walk_expression(this->__context, context, assign);

        // lock (obj) body: { variable = obj; Monitor.Enter(variable); try { body } finally { Monitor.Exit(variable); } }
        if (__is_lock)
            return __walk_analysis_lock(context, assign, variable_type);

        statement_t * protected_body = this->__make_dispose_try(context, __variable,
                                                                variable_type, this->body, this->is_await);
        if (protected_body == nullptr)
        {
            this->__log(this, __c_t::using_type_not_disposable, variable_type);
            return true;
        }

        statement_group_t * lowered = __new_obj<statement_group_t>();
        lowered->variable_region = __region;
        lowered->push_back(__new_obj<expression_statement_t>(assign));
        lowered->push_back(protected_body);

        this->lowered = lowered;
        return true;
    }

    // Walks the analysis step of a lock statement.
    bool using_st_ast_node_t::__walk_analysis_lock(ast_walk_context_t & context, expression_t * assign,
                                                   type_t * variable_type)
    {
        if (!is_ref_type(variable_type) || variable_type->this_gtype() == gtype_t::null)
        {
            this->__log(this, __c_t::lock_type_not_reference, variable_type);
            return true;
        }

        general_type_t * monitor = __XPool.get_monitor_type();
        method_t * enter = nullptr, * exit = nullptr;

        for (method_t * m : monitor->methods)
        {
            if (m->name == __to_name(_T("Enter")) && m->param_count() == 1)
                enter = m;
            else if (m->name == __to_name(_T("Exit")) && m->param_count() == 1)
                exit = m;
        }

        if (enter == nullptr || exit == nullptr)
        {
            this->__log(this, __c_t::invalid_expression, this->initializer);
            return true;
        }

        auto make_call = [&](method_t * method) -> statement_t * {
            argument_t * argument = __new_obj<argument_t>();
            argument->expression = __new_obj<system_expression_t<name_expression_t>>(__variable->get_name());
            walk_expression(this->__context, context, argument->expression);

            arguments_t * arguments = __new_obj<arguments_t>();
            arguments->push_back(argument);

            expression_t * call = __new_system_expression<function_expression_t>(method, arguments);
            walk_expression(this->__context, context, call);

            return __new_obj<expression_statement_t>(call);
        };

        statement_t * enter_statement = make_call(enter);
        statement_t * protected_body = __new_obj<try_statement_t>(this->body, make_call(exit));

        statement_group_t * lowered = __new_obj<statement_group_t>();
        lowered->variable_region = __region;
        lowered->push_back(__new_obj<expression_statement_t>(assign));
        lowered->push_back(enter_statement);
        lowered->push_back(protected_body);

        this->lowered = lowered;
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // if_st

    // Commits this node.
    void if_st_ast_node_t::on_commit()
    {
        this->condition   = __to_eobject<expression_t *>(__condition__);
        this->if_body     = __to_eobject<statement_t *>(__if_body__);
        this->else_body   = __to_eobject<statement_t *>(__else_body__);

        this->__check_empty(this->condition, this, __c_t::condition_missing, "if");
        this->__check_empty(this->if_body, this, __c_t::body_missing, _T("if"));
    }

    // Returns this eobject.
    statement_t * if_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool if_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::post_analysis:
                this->__check_condition(this->condition, this, &context);
                return true;

            case walk_step_t::default_:
                this->__delay(context, walk_step_t::post_analysis);
                break;

            default:
                break;
        }

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // switch_st

    // Commits this node.
    void switch_st_ast_node_t::on_commit()
    {
        this->expression = __to_eobject<expression_t *>(__expression__);
        this->transform_child_to(__cases__, this->cases);
    }

    // Returns this eobject.
    statement_t * switch_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // The context that a pattern of a label uses to lower itself.
    struct __pattern_lower_context_t : lang_expression_build_context_t
    {
        using lang_expression_build_context_t::lang_expression_build_context_t;

        virtual expression_t * create_default_expression(const lang_expression_build_args_t & args) override
        {
            throw _E(__c_t::invalid_expression, _T("unexpected expression of a pattern"));
        }
    };

    // Walks this node.
    bool switch_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->allow_fall_through = this->__switch_fall_through();

        if ((walk_step_t)step == walk_step_t::post_analysis)
            return __walk_analysis(context);

        this->__check_empty(this->expression, this, __c_t::expression_missing, _T("switch"));

        if (this->expression == nullptr || !__needs_lowering())
            return __super_t::on_walk(context, step, tag);

        // A switch that compares strings, or has patterns and conditions: the value and the index of the case are
        // variables of the statement.
        static int switch_count = 0;
        int number = ++switch_count;

        context.push_new_region();
        __region = context.current_region();

        variable_defination_t vd(this->__context, context, (object_t *)(ast_node_t *)this);

        __value = vd.define_local(
            __new_obj<type_name_t>(uncertain_type_t::instance()),
            __to_name(__generated_name(_T("switch_value"), _F(_T("%1%"), number), string_t())), false, nullptr,
            (object_t *)(ast_node_t *)this
        );

        __index = vd.define_local(
            __new_obj<type_name_t>(__XPool.get_internal_type(vtype_t::int32_)),
            __to_name(__generated_name(_T("switch_index"), _F(_T("%1%"), number), string_t())), false, nullptr,
            (object_t *)(ast_node_t *)this
        );

        // The labels that are patterns lower themselves when their cases are walked: they need the value, and the
        // type of it.
        bool has_patterns = false;
        for (case_t * c : this->cases)
        {
            for (expression_t * exp : c->constants)
            {
                if (dynamic_cast<pattern_expression_t *>(exp) != nullptr)
                    has_patterns = true;
            }
        }

        if (has_patterns)
        {
            for (case_t * c : this->cases)
            {
                c->switch_value = __value->get_name();
                c->switch_expression = this->expression;
                c->switch_type = __value->type_name;
            }
        }

        // The statements are made after all the expressions of the cases are analyzed: they use the variables that
        // the labels declare, and the types of them.
        this->__delay(context, walk_step_t::post_analysis);

        bool r = __super_t::on_walk(context, step, tag);

        context.pop();
        return r;
    }

    // Returns whether the switch is not made by a table of the values: a label is a string, a declaration of a
    // variable (case String s:), or has a condition (case 1 when a > b:).
    bool switch_st_ast_node_t::__needs_lowering()
    {
        for (case_t * c : this->cases)
        {
            if (!c->guards.empty())
                return true;

            for (expression_t * exp : c->constants)
            {
                if (exp == nullptr)
                    continue;

                if (dynamic_cast<pattern_expression_t *>(exp) != nullptr)
                    return true;

                if (exp->this_family() == expression_family_t::name
                        && ((name_expression_t *)exp)->declare_type_name != nullptr)
                    return true;

                if (exp->this_family() == expression_family_t::cvalue
                        && execute_expression(exp).value_type == cvalue_type_t::string)
                    return true;

                // A name can be the one of a type (case String:), that is known when the label is analyzed. The value can be
                // a 64 bit integer, that the table of the switch (Int32) cannot hold: it is known when the value is analyzed.
                this->__weak_lowering = true;
            }
        }

        return this->__weak_lowering;
    }

    // Walks the post analysis step: the statements that make a switch of strings, patterns and conditions are
    //   { value = expression;
    //     if (value == "a") index = 0; else if (value is String s && s.Length > 1) index = 1; else index = -1;
    //     switch (index) { case 0: ... case 1: ... default: ... } }
    bool switch_st_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        if (__value == nullptr || __index == nullptr || this->expression == nullptr)
            return true;

        // The type of the index, when the core types did not exist (the code of System is analyzed).
        if (__index->type_name != nullptr && __index->type_name->type == nullptr)
            __index->type_name->type = __XPool.get_internal_type(vtype_t::int32_);

        if (!this->expression->walked)
            walk_expression(this->__context, context, this->expression);

        type_t * type = this->expression->get_type();

        // (A dynamic value stays dynamic: the labels are tests about it, `value is Int32 n` tests the value that it holds, `value > 3` is its operator.)

        if (type == nullptr)
        {
            // It follows the error that was told when the expression was analyzed.
            if (this->__context.compile_context.error_count() == 0)
                this->__log(this, __c_t::invalid_expression, this->expression);
            return true;
        }

        // The labels that are strings need a string.
        bool has_string = false;
        for (case_t * c : this->cases)
        {
            for (expression_t * exp : c->constants)
            {
                if (exp != nullptr && exp->this_family() == expression_family_t::cvalue
                        && execute_expression(exp).value_type == cvalue_type_t::string)
                    has_string = true;
            }
        }

        if (has_string && type->this_vtype() != vtype_t::string_)
        {
            this->__log(this, __c_t::switch_string_expected, type);
            return true;
        }

        __value->type_name->type = type;

        // Only the names of the labels asked for the lowering: a switch that has no name of a type is the table of the values.
        if (__weak_lowering)
        {
            // The table of the switch holds Int32 values: the value that is wider is compared by the statements.
            vtype_t value_vtype = type->this_vtype();
            bool strong = al::in(value_vtype, vtype_t::int64_, vtype_t::uint64_, vtype_t::arch_int_, vtype_t::arch_uint_);
            bool has_type = false;
            for (case_t * c : this->cases)
            {
                if (!c->guards.empty())
                    strong = true;

                for (expression_t * exp : c->constants)
                {
                    if (exp == nullptr)
                        continue;

                    if (dynamic_cast<pattern_expression_t *>(exp) != nullptr)
                        strong = true;
                    else if (exp->this_family() == expression_family_t::name)
                    {
                        if (((name_expression_t *)exp)->declare_type_name != nullptr)
                            strong = true;
                        else
                        {
                            if (!exp->walked)
                                walk_expression(this->__context, context, exp);

                            if (((name_expression_t *)exp)->expression_type == name_expression_type_t::type)
                                has_type = true;
                        }
                    }
                    else if (exp->this_family() == expression_family_t::cvalue
                            && execute_expression(exp).value_type == cvalue_type_t::string)
                        strong = true;
                }
            }

            // The table of the values: the switch of the statements is made again to keep the variables of the lowering out of the way.
            if (!strong && !has_type)
            {
                switch_statement_t * table = __new_obj<switch_statement_t>(this->expression);
                table->allow_fall_through = this->allow_fall_through;
                for (case_t * c : this->cases)
                    table->cases.push_back(c);

                statement_group_t * group = __new_obj<statement_group_t>();
                group->variable_region = __region;
                group->push_back(table);

                this->lowered = group;
                this->lowered_switch = table;
                return true;
            }
        }

        auto name_of = [this](variable_t * variable) -> expression_t * {
            return __new_obj<system_expression_t<name_expression_t>>(variable->get_name());
        };

        auto number_of = [this](int32_t value) -> expression_t * {
            return __new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(value));
        };

        // value = expression
        expression_t * assign_value = __new_obj<__binary_t>(operator_t::assign, name_of(__value), this->expression);
        walk_expression(this->__context, context, assign_value);

        // The test and the index of each label, in the order that they are written.
        struct __test_t { expression_t * condition; expression_t * assign; };
        std::vector<__test_t> tests;
        std::vector<cvalue_t> values;
        std::vector<cvalue_t> index_values;     // The value of each index (goto case "a";), nan when it is a pattern.

        int32_t index = 0;
        for (case_t * c : this->cases)
        {
            for (size_t label = 0; label < c->constants.size(); label++)
            {
                expression_t *& exp = c->constants[label];
                if (exp == nullptr)     // default
                    continue;

                // A pattern of a language (case > 5:, case { Size: 3 }:) is the test that it makes about the value (the nodes that it has are walked
                // as the nodes of the label).
                pattern_expression_t * pattern = dynamic_cast<pattern_expression_t *>(exp);

                if (pattern == nullptr && !exp->walked)
                    walk_expression(this->__context, context, exp);

                bool declares = pattern == nullptr && exp->this_family() == expression_family_t::name
                                    && ((name_expression_t *)exp)->declare_type_name != nullptr;

                // case String: is the test of the type, as case String s: without the variable.
                bool is_type = pattern == nullptr && !declares && exp->this_family() == expression_family_t::name
                                    && ((name_expression_t *)exp)->expression_type == name_expression_type_t::type;

                cvalue_t label_value = cvalue_t::nan;

                // value is String s: the variable is assigned when the value is one.
                // value == "a": the same value is not twice a case.
                expression_t * condition;
                if (pattern != nullptr)
                {
                    if (label < c->lowered.size() && c->lowered[label] != nullptr)
                    {
                        condition = c->lowered[label];
                    }
                    else
                    {
                        __pattern_lower_context_t pattern_context(this->__context.get_memory());
                        condition = pattern->lower(pattern_context, name_of(__value), nullptr);
                    }
                }
                else if (declares || is_type)
                {
                    condition = __new_obj<__binary_t>(operator_t::is, name_of(__value), exp);
                }
                else
                {
                    // A label that has a condition can be twice (case 1 when a: case 1 when b:).
                    bool has_guard = label < c->guards.size() && c->guards[label] != nullptr;

                    cvalue_t value = execute_expression(exp);
                    label_value = value;

                    if (value != cvalue_t::nan && !has_guard)
                    {
                        if (al::any_of(values, [&](const cvalue_t & v) { return v == value; }))
                        {
                            this->__log(this, __c_t::duplicate, _T("case"),
                                value.value_type == cvalue_type_t::string? string_t(value.string)
                                                                          : _str(exp));
                            return true;
                        }

                        values.push_back(value);
                    }

                    condition = __new_obj<__binary_t>(operator_t::equal, name_of(__value), exp);
                }

                // case ... when condition: the condition is tested when the label matches.
                if (label < c->guards.size() && c->guards[label] != nullptr)
                {
                    expression_t * guard = c->guards[label];

                    // (The variables of a pattern are declared by the test, the condition is walked after it.)
                    if (!guard->walked && pattern == nullptr)
                        walk_expression(this->__context, context, guard);

                    condition = __new_obj<__binary_t>(operator_t::logic_and, condition, guard);
                }

                walk_expression(this->__context, context, condition);

                if (condition->get_type() == nullptr)
                {
                    // It follows the error that was told when the expression was analyzed.
                    if (this->__context.compile_context.error_count() == 0)
                        this->__log(this, __c_t::invalid_expression,
                                (label < c->guards.size() && c->guards[label] != nullptr)? c->guards[label] : condition);
                    return true;
                }

                // index = 0
                expression_t * assign = __new_obj<__binary_t>(operator_t::assign, name_of(__index), number_of(index));
                walk_expression(this->__context, context, assign);

                tests.push_back({ condition, assign });
                index_values.push_back(label_value);

                // The switch that follows is of the indexes.
                expression_t * number = number_of(index);
                walk_expression(this->__context, context, number);

                exp = number;
                index++;
            }
        }

        // index = -1: no case, the default one.
        expression_t * assign_none = __new_obj<__binary_t>(operator_t::assign, name_of(__index), number_of(-1));
        walk_expression(this->__context, context, assign_none);

        statement_t * chain = __new_obj<expression_statement_t>(assign_none);
        for (size_t k = tests.size(); k > 0; k--)
        {
            chain = __new_obj<if_statement_t>(tests[k - 1].condition,
                __new_obj<expression_statement_t>(tests[k - 1].assign), chain);
        }

        expression_t * index_exp = name_of(__index);
        walk_expression(this->__context, context, index_exp);

        // The statements of a case that declares variables have their region.
        switch_statement_t * indexes = __new_obj<switch_statement_t>(index_exp);
        indexes->allow_fall_through = this->allow_fall_through;
        indexes->lowered_values = index_values;
        for (case_t * c : this->cases)
        {
            if (c->region != nullptr && c->statements != nullptr)
            {
                statement_group_t * body = __new_obj<statement_group_t>();
                body->variable_region = c->region;

                for (statement_t * statement : *c->statements)
                    body->push_back(statement);

                statements_t * statements = __new_obj<statements_t>();
                statements->push_back(body);
                c->statements = statements;
            }

            indexes->cases.push_back(c);
        }

        statement_group_t * lowered = __new_obj<statement_group_t>();
        lowered->variable_region = __region;
        lowered->push_back(__new_obj<expression_statement_t>(assign_value));
        lowered->push_back(chain);
        lowered->push_back(indexes);

        this->lowered = lowered;
        this->lowered_switch = indexes;
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // case

    // Appends default expression.
    void case_ast_node_t::append_default(__el_t * el)
    {
        auto * exp_node = to_fake_ast<(__value_t)__cvalue_t::expression>(
            (expression_t *)nullptr, __get_memory(), el->get_code_unit()
        );

        this->append_child(__constants__, exp_node);
        __label_count++;
    }

    // Appends the constant, or the declaration, of a label.
    void case_ast_node_t::append_constant(ast_node_t * node)
    {
        this->append_child(__constants__, node);
        __label_count++;
    }

    // Appends the condition (when) of the last label.
    void case_ast_node_t::append_guard(ast_node_t * node)
    {
        this->append_child(__guards__, node);
        __guard_labels.push_back(__label_count - 1);
    }

    // Commits this node.
    void case_ast_node_t::on_commit()
    {
        this->transform_child_to(__constants__, this->constants);
        this->statements = __to_eobject<statements_t *>(__statements__);

        if (!__guard_labels.empty())
        {
            std::vector<expression_t *> guards;
            this->transform_child_to(__guards__, guards);

            this->guards.assign(this->constants.size(), nullptr);
            for (size_t index = 0; index < guards.size() && index < __guard_labels.size(); index++)
            {
                if (__guard_labels[index] >= 0 && (size_t)__guard_labels[index] < this->guards.size())
                    this->guards[__guard_labels[index]] = guards[index];
            }
        }
    }

    // Returns this eobject.
    case_t * case_ast_node_t::to_eobject()
    {
        return this;
    }

    // Makes the tests of the labels that are patterns, and walks them: the variables that they declare are defined.
    void case_ast_node_t::__lower_patterns(ast_walk_context_t & context)
    {
        if (this->switch_expression == nullptr || this->switch_type == nullptr)
            return;

        if (!this->switch_expression->walked)
            walk_expression(this->__context, context, this->switch_expression);

        type_t * value_type = this->switch_expression->get_type();
        if (value_type == nullptr)
            return;

        this->switch_type->type = value_type;
        this->lowered.assign(this->constants.size(), nullptr);

        for (size_t k = 0; k < this->constants.size(); k++)
        {
            pattern_expression_t * pattern = dynamic_cast<pattern_expression_t *>(this->constants[k]);
            if (pattern == nullptr)
                continue;

            __pattern_lower_context_t pattern_context(this->__context.get_memory());
            expression_t * value = __new_obj<system_expression_t<name_expression_t>>(this->switch_value);
            expression_t * test = pattern->lower(pattern_context, value, nullptr);

            walk_expression(this->__context, context, test);
            this->lowered[k] = test;
        }
    }

    // Walks this node.
    bool case_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_empty(this->constants, this, __c_t::expression_missing, _T("case"));

        // The variables that the labels declare (case String s:) are those of the case: the name of one can be the
        // name of a variable of another case.
        bool declares = false, patterns = false;
        for (expression_t * exp : this->constants)
        {
            if (exp == nullptr)
                continue;

            if (dynamic_cast<pattern_expression_t *>(exp) != nullptr)
                patterns = true;
            else if (exp->this_family() == expression_family_t::name
                    && ((name_expression_t *)exp)->declare_type_name != nullptr)
                declares = true;
        }

        // The tests of the patterns are made and walked when the type of the value is known (after the analysis of the
        // expression of the switch), before the conditions and the statements of the case: they declare the variables
        // that these use.
        if ((walk_step_t)step == walk_step_t::analysis && tag != nullptr)
        {
            __lower_patterns(context);
            return true;
        }

        if ((!declares && !patterns) || (walk_step_t)step != walk_step_t::default_)
            return __super_t::on_walk(context, step, tag);

        context.push_new_region();
        this->region = context.current_region();

        if (patterns && this->switch_value != name_t::null)
            this->__delay(context, walk_step_t::analysis, (void *)this);

        bool r = __super_t::on_walk(context, step, tag);

        // The variables are defined now: the conditions and the statements of the case use them.
        for (expression_t * exp : this->constants)
        {
            if (exp != nullptr && exp->this_family() == expression_family_t::name
                    && ((name_expression_t *)exp)->declare_type_name != nullptr && !exp->walked)
                walk_expression(this->__context, context, exp);
        }

        context.pop();
        return r;
    }

    ////////// ////////// ////////// ////////// //////////
    // try_st

    // Commits this node.
    void try_st_ast_node_t::on_commit()
    {
        this->try_statement     = __to_eobject<statement_t *>(__try__);
        this->finally_statement = __to_eobject<statement_t *>(__finally__);

        this->transform_child_to(__catches__, this->catches);
    }

    // Returns this eobject.
    statement_t * try_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool try_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if ((walk_step_t)step == walk_step_t::post_analysis)
            return __walk_filters(context);

        if (this->catches.empty() && this->finally_statement == nullptr)
        {
            this->__log(this, __c_t::catch_or_finally_missing);
        }

        if (!__has_filter())
            return __super_t::on_walk(context, step, tag);

        // The exception that is caught, and whether a catch has run, are variables of the statement.
        static int try_count = 0;
        int number = ++try_count;

        context.push_new_region();
        __region = context.current_region();

        variable_defination_t vd(this->__context, context, (object_t *)(ast_node_t *)this);

        __exception = vd.define_local(
            __XPool.get_object_type_name(),
            __to_name(__generated_name(_T("catch_exception"), _F(_T("%1%"), number), string_t())), false, nullptr,
            (object_t *)(ast_node_t *)this
        );

        if (__exception != nullptr && __exception->this_type() == variable_type_t::local)
            ((local_variable_t *)__exception)->no_hoist = true;

        // The statements are made after the expressions of the filters are analyzed.
        this->__delay(context, walk_step_t::post_analysis);

        bool r = __super_t::on_walk(context, step, tag);

        context.pop();
        return r;
    }

    // Returns whether a catch has a filter.
    bool try_st_ast_node_t::__has_filter()
    {
        for (catch_t * c : this->catches)
        {
            if (c->filter != nullptr)
                return true;
        }

        return false;
    }

    // Walks the post analysis step: the catches of a try that has filters are one catch of the exceptions, that tries them
    // in the order that they are written (the filter of a catch is tested when the exception is of its type):
    //   catch (Object ex) {
    //     v1 = ex as T1; if (v1 != null && filter1) { body1 }
    //     else { v2 = ex as T2; if (v2 != null && filter2) { body2 } else { throw; } } }
    bool try_st_ast_node_t::__walk_filters(ast_walk_context_t & context)
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        if (__exception == nullptr || this->catches.empty())
            return true;

        auto name_of = [this](variable_t * variable) -> expression_t * {
            return __new_obj<system_expression_t<name_expression_t>>(variable);
        };

        // The exception that no catch takes goes on.
        statement_t * rest = __new_obj<throw_statement_t>();

        for (size_t index = this->catches.size(); index > 0; index--)
        {
            catch_t * c = this->catches[index - 1];
            if (c->variable == nullptr || to_type(c->type_name) == nullptr)
                continue;

            // variable = exception as Type;
            auto * type_exp = __new_obj<system_expression_t<type_name_expression_t>>(c->type_name);
            expression_t * cast = __new_obj<__binary_t>(operator_t::as, name_of(__exception), type_exp);
            expression_t * assign = __new_obj<__binary_t>(operator_t::assign, name_of(c->variable), cast);
            walk_expression(this->__context, context, assign);

            // variable != null && filter
            expression_t * condition = __new_obj<__binary_t>(operator_t::not_equal, name_of(c->variable),
                __new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(nullptr)));
            walk_expression(this->__context, context, condition);

            if (c->filter != nullptr)
            {
                if (!c->filter->walked)
                    walk_expression(this->__context, context, c->filter);

                condition = __new_obj<__binary_t>(operator_t::logic_and, condition, c->filter);
                walk_expression(this->__context, context, condition);
            }

            // The body of the catch has the variables of it.
            statement_group_t * run = __new_obj<statement_group_t>();
            run->variable_region = c->region;
            if (c->body != nullptr)
                run->push_back(c->body);

            statement_group_t * clause = __new_obj<statement_group_t>();
            clause->push_back(__new_obj<expression_statement_t>(assign));
            clause->push_back(__new_obj<if_statement_t>(condition, run, rest));

            rest = clause;
        }

        statement_group_t * catch_body = __new_obj<statement_group_t>();
        catch_body->variable_region = __region;
        catch_body->push_back(rest);

        catch_t * only = __new_obj<catch_t>(__XPool.get_object_type_name(), __exception->get_name(), catch_body);
        only->variable = __exception;
        only->region = __region;

        this->catches.clear();
        this->catches.push_back(only);

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // catch

    // Sets variable.
    void catch_ast_node_t::set_variable(name_t name, __el_t * el)
    {
        this->__assign_name(this->name, name, el, _T("variable"));
        __variable_el = el;
    }

    // Commits this node.
    void catch_ast_node_t::on_commit()
    {
        this->type_name = __to_eobject<type_name_t *>(__type_name__);
        this->body      = __to_eobject<statement_t *>(__body__);
        this->filter    = __to_eobject<expression_t *>(__filter__);
    }

    // Returns this eobject.
    catch_t * catch_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool catch_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (this->type_name == nullptr)
            this->type_name = __XPool.get_object_type_name();

        if (this->name.empty())
            this->name = __XPool.to_name(__generated_name(_T("catch"), string_t(), string_t()));

        context.push_new_region();
        this->region = context.current_region();

        variable_defination_t vd(this->__context, context, __variable_el);
        this->variable = vd.define_local(this->type_name, this->name);
        if (this->variable != nullptr && this->variable->this_type() == variable_type_t::local)
            ((local_variable_t *)this->variable)->no_hoist = true;

        bool r = __super_t::on_walk(context, step, tag);

        context.pop();

        return r;
    }

    ////////// ////////// ////////// ////////// //////////
    // empty_st

    // Returns this eobject.
    statement_t * empty_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool empty_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // statement_group_st

    // Commits this node.
    void statement_group_st_ast_node_t::on_commit()
    {
        this->transform_child_to(__statements__, *this);
    }

    // Returns this eobject.
    statement_t * statement_group_st_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool statement_group_st_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        context.push_new_region();

        // The lambdas in checked { ... } are checked, or not.
        int saved = context.checked_mode;
        if (this->has_checked)
            context.checked_mode = this->checked? 1 : 2;

        this->variable_region = context.current_region();
        if ((walk_step_t)step == walk_step_t::default_)
            __predefine_local_functions(context, this);

        bool r = __super_t::on_walk(context, step, tag);

        context.checked_mode = saved;
        context.pop();

        return r;
    }

    ////////// ////////// ////////// ////////// //////////
    // type_name_exp

    // Commits this node.
    void type_name_exp_ast_node_t::on_commit()
    {
        this->type_name = __to_eobject<type_name_t *>(__type_name__);
    }

    // Returns this eobject.
    expression_t * type_name_exp_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool type_name_exp_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // declaration_exp

    // Commits this node.
    void declaration_exp_ast_node_t::on_commit()
    {
        this->declare_type_name = __to_eobject<type_name_t *>(__type_name__);
    }

    // Returns this eobject.
    expression_t * declaration_exp_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool declaration_exp_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // type_cast_exp

    // Commits this node.
    void type_cast_exp_ast_node_t::on_commit()
    {
        this->type_name  = __to_eobject<type_name_t *>(__type_name__);
        this->set_expression(__to_eobject<expression_t *>(__expression__));
    }

    // Returns this eobject.
    expression_t * type_cast_exp_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool type_cast_exp_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // checked_exp

    // Commits this node.
    void checked_exp_ast_node_t::on_commit()
    {
        this->set_expression(__to_eobject<expression_t *>(__expression__));
    }

    // Returns this eobject.
    expression_t * checked_exp_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool checked_exp_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        // The lambdas in it are checked, or not.
        int saved = context.checked_mode;
        context.checked_mode = this->checked? 1 : 2;

        bool r = __super_t::on_walk(context, step, tag);

        context.checked_mode = saved;
        return r;
    }

    ////////// ////////// ////////// ////////// //////////
    // index_range

    // The member of a type: RangeHelper.Slice (the type is found by the name, as the types of the code are).
    static expression_t * __system_member(ast_context_t & context, const char_t * type_name, const char_t * member_name)
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        expression_t * type = context.compile_context.new_obj<system_expression_t<name_unit_expression_t>>(
            name_t(__SPool.to_sid(type_name)), (generic_args_t *)nullptr
        );

        expression_t * member = context.compile_context.new_obj<system_expression_t<name_expression_t>>(
            name_t(__SPool.to_sid(member_name))
        );

        return context.compile_context.new_obj<__binary_t>(operator_t::member_point, type, member);
    }

    // Commits this node: it is the call that makes the range (System.Range.Of(start, startFromEnd, end, endFromEnd)), or the index
    // (System.Index.FromEnd(value)).
    void index_range_ast_node_t::on_commit()
    {
        auto flag_of = [this](bool value) -> expression_t * {
            return __new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(tvalue_t(value)));
        };

        expression_t * from = __to_eobject<expression_t *>(__from__);
        expression_t * to   = __end != nullptr? __end : __to_eobject<expression_t *>(__to__);

        arguments_t * arguments = __new_obj<arguments_t>();
        auto add = [&](expression_t * exp) {
            argument_t * argument = __new_obj<argument_t>();
            argument->expression = exp;
            arguments->push_back(argument);
        };

        if (!this->dots)
        {
            this->set_namex(__system_member(this->__context, _T("RangeHelper"), _T("FromEnd")));
            add(from);
        }
        else
        {
            this->set_namex(__system_member(this->__context, _T("RangeHelper"), _T("Of")));

            // A start that is not written is 0; an end that is not written is the end: ^0.
            add(from != nullptr? from : (expression_t *)__new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(0)));
            add(flag_of(this->from_hat));
            add(to != nullptr? to : (expression_t *)__new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(0)));
            add(flag_of(to == nullptr || this->to_hat));
        }

        this->set_arguments(arguments);
    }

    // Whether the end is written (1..3, ..^1), or not (1.., ..).
    bool index_range_ast_node_t::has_end() const
    {
        return __end != nullptr || this->child_at(__to__) != nullptr;
    }

    // Sets the end that is written after the range: 1..^k is read by the grammar as (1..) ^ k, the operator ^ of the bits.
    void index_range_ast_node_t::set_end(expression_t * end, bool hat)
    {
        __end = end;
        this->to_hat = hat;

        this->on_commit();
    }

    // Returns this eobject.
    expression_t * index_range_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool index_range_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // throw_exp

    // Commits this node.
    void throw_exp_ast_node_t::on_commit()
    {
        this->is_throw = true;
        this->set_expression(__to_eobject<expression_t *>(__expression__));
    }

    // Returns this eobject.
    expression_t * throw_exp_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool throw_exp_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_empty(this->expression(), (ast_node_t *)this, __c_t::expression_missing, _T("throw"));

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // await_exp

    // Commits this node: the operand is x.GetAwaiter().GetResult(), that waits for the end of x in the methods that are not
    // asynchronous (the others make a state machine of the method, and change it).
    void await_exp_ast_node_t::on_commit()
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        expression_t * operand = __to_eobject<expression_t *>(__expression__);

        auto call_of = [this](const char_t * name) -> expression_t * {
            auto * function = __new_obj<system_expression_t<function_expression_t>>();
            function->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name(name)));
            return function;
        };

        expression_t * awaiter = __new_obj<__binary_t>(operator_t::member_point, operand, call_of(_T("GetAwaiter")));
        expression_t * result = __new_obj<__binary_t>(operator_t::member_point, awaiter, call_of(_T("GetResult")));

        this->is_await = true;
        this->set_expression(result);
    }

    // Returns this eobject.
    expression_t * await_exp_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node: in a method that is a state machine the await is registered, it is changed when the types are known.
    bool await_exp_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (!__registered && step == (int)walk_step_t::default_)
        {
            __registered = true;

            method_t * method = context.current_method();
            if (method != nullptr && method->iterator_info != nullptr
                    && ((iterator_info_t *)method->iterator_info)->is_async)
            {
                ((iterator_info_t *)method->iterator_info)->awaits.push_back((checked_expression_t *)this);
            }
        }

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // function

    // Commits this node.
    void function_ast_node_t::on_commit()
    {
        this->set_namex(__to_eobject<expression_t *>(__namex__));
        this->generic_args  = __to_eobject<generic_args_t *>(__generic_args__);

        this->set_arguments(__to_eobject<arguments_t *>(__arguments__));

        __nameof = __make_nameof();
    }

    // The name of the last member of the expression: x of x, c of a.b.c.
    static name_t __last_name_of(expression_t * exp)
    {
        if (exp == nullptr)
            return name_t::null;

        if (exp->this_family() == expression_family_t::name)
        {
            name_expression_t * name_exp = (name_expression_t *)exp;
            return name_exp->declare_type_name == nullptr? name_exp->name : name_t::null;
        }

        if (exp->this_family() == expression_family_t::binary
                && ((binary_expression_t *)exp)->op() == operator_t::member_point)
            return __last_name_of(((binary_expression_t *)exp)->exp2());

        return name_t::null;
    }

    // nameof(x): the name of what x is, a string that is a constant: nameof(a.b.c) is "c". Null when it is not a nameof.
    expression_t * function_ast_node_t::__make_nameof()
    {
        expression_t * namex = this->namex;
        if (namex == nullptr || namex->this_family() != expression_family_t::name
                || ((name_expression_t *)namex)->name != __to_name(_T("nameof"))
                || this->generic_args != nullptr)
            return nullptr;

        arguments_t * arguments = this->arguments();
        if (arguments == nullptr || arguments->size() != 1 || (*arguments)[0]->expression == nullptr
                || (*arguments)[0]->atype != param_type_t::__default__)
            return nullptr;

        name_t name = __last_name_of((*arguments)[0]->expression);
        if (name == name_t::null)
            return nullptr;

        return __new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(name.c_str()));
    }

    // Returns this eobject.
    expression_t * function_ast_node_t::to_eobject()
    {
        return __nameof != nullptr? __nameof : (expression_t *)this;
    }

    // Walks this node.
    bool function_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        // nameof(x) is a constant: nothing is called.
        if (__nameof != nullptr)
            return true;

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                this->__delay(context, walk_step_t::analysis);
                __walk_default(context);

                return __super_t::on_walk(context, step, tag);

            case walk_step_t::analysis:
                return __walk_analysis(context);

            default:
                return true;
        }
    }

    // Walks default step.
    bool function_ast_node_t::__walk_default(ast_walk_context_t & context)
    {
        this->__check_name_empty(this->namex, _T("function"));

        if (this->generic_args != nullptr && this->get_name() == name_t::null)
        {
            this->__log(this->child_at(__generic_args__), __c_t::function_generic_args_redundance);
        }

        return true;
    }

    // Walks analysis step.
    bool function_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        // Check permissions.
        if (this->get_ftype() != function_expression_type_t::method)
            return true;

        method_base_t * method = this->get_method();
        if (method == nullptr)
            return true;

        this->__check_access(context, method, this->child_at(__namex__));

        if (method->this_family() == member_family_t::generic)
        {
            generic_method_t * generic_method = (generic_method_t *)method;
            method_t * template_ = generic_method->template_;
            _A(template_ != nullptr);

            // (A method of another assembly keeps the condition on the values of its params, not the constraints that are written.)
            if ((template_->constraints != nullptr && template_->constraints->size() > 0) || template_->value_constraint != nullptr)
                __check_generic_constraints(this->__context, context, generic_method,
                                                                    (ast_node_t *)this);
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // index

    // Commits this node.
    void index_ast_node_t::on_commit()
    {
        this->set_namex(__to_eobject<expression_t *>(__namex__));
        this->set_arguments(__to_eobject<arguments_t *>(__arguments__));
    }

    // Returns this eobject.
    expression_t * index_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool index_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_name_empty(this->namex(), _T("index"));

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // new

    // Commits this node.
    void new_ast_node_t::on_commit()
    {
        this->type_name = __to_eobject<type_name_t *>(__type_name__);
        this->set_arguments(__to_eobject<arguments_t *>(__arguments__));

        // s with { Name = value }: the source is the operand of the expression.
        this->source = __to_eobject<expression_t *>(__source__);
        if (this->source != nullptr)
            this->source->parent = this;

        // The members that are set: new T { Name = value }.
        this->each_child_node<argument_ast_t>(__inits__, [this](argument_ast_t * init) {
            this->inits.push_back(init->to_eobject());
        });
    }

    // Returns this eobject.
    expression_t * new_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool new_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        // new(...): the type is that of the context, it is told by the expression that has it (retarget_type).
        if (this->type_name == nullptr && !this->is_with && !(this->has_parentheses || !this->inits.empty()))
        {
            this->__check_empty(this->type_name, (ast_node_t *)this, __c_t::type_name_missing,
                                                            _T("object creation"));
        }

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                this->__delay(context, walk_step_t::analysis);

                if (this->type_name == nullptr && !this->is_with)
                    this->__delay(context, walk_step_t::end);

                return __super_t::on_walk(context, step, tag);

            case walk_step_t::end:
                if (this->type_name == nullptr && !this->is_with)
                {
                    if (this->has_parentheses)
                        this->__log((ast_node_t *)this, __c_t::target_new_untyped);
                    else
                        this->__log((ast_node_t *)this, __c_t::anonymous_type_not_supported);
                }

                return true;

            case walk_step_t::analysis: {
                // The names of the arguments are bound before the constructor is found by the types of them: the new
                // expression that is an element of an array initializer is analyzed before the array binds its elements.
                if (this->arguments() != nullptr)
                {
                    for (argument_t * argument : *this->arguments())
                    {
                        if (argument != nullptr && argument->expression != nullptr)
                            walk_expression(this->__context, context, argument->expression);
                    }
                }

                __analysis_passed = true;

                if (this->type_name != nullptr && !this->is_with && this->lowered == nullptr)
                    this->__analyze(context);

                return true;
            }

            default: return true;
        }
    }

    // The type that the context wants: List<Int32> list = new();
    void new_ast_node_t::retarget_type(ast_walk_context_t & context, type_t * type)
    {
        if (this->type_name != nullptr || type == nullptr || type->this_gtype() == gtype_t::uncertain)
            return;

        this->type_name = __new_obj<type_name_t>(type);

        // The analysis of the node was before: the constructor is found now.
        if (__analysis_passed)
            this->__analyze(context);
    }

    // The members that are required (required Int32 Number;) must be set by the object initializer.
    void new_ast_node_t::__check_required(type_t * type)
    {
        for (member_type_t member_type : { member_type_t::field, member_type_t::property })
        {
            analyze_members_args_t members_args(member_type, name_t::null);
            type->get_members(members_args);

            for (member_t * member : members_args.out_members)
            {
                if (member == nullptr || member->decorate == nullptr || !member->decorate->is_required)
                    continue;

                bool set = false;
                for (argument_t * init : this->inits)
                    set = set || (init->name_type == argument_name_type_t::field && init->name == member->get_name());

                if (!set)
                    this->__log((ast_node_t *)this, __c_t::required_member_not_set, member->get_name(), type);
            }
        }
    }

    // Walks the analysis step of a new that has its type: finds the constructor, and makes the initializers.
    void new_ast_node_t::__analyze(ast_walk_context_t & context)
    {
        __analyzed = true;

        {
            {
                type_t * type = to_type(this->type_name);
                if (type != nullptr && !is_generic_param(type))
                {
                    bool ambiguous = false;
                    this->constructor = this->__find_constructor_logged(
                        (ast_node_t *)this, type, this->arguments(), ambiguous
                    );

                    // A dynamic argument that no constructor takes: the constructor is found when the program runs.
                    if (this->constructor == nullptr && !ambiguous
                            && lower_new_with_dynamic_arguments(this->__context, context, this, type))
                    {
                        return;
                    }

                    if (this->constructor == nullptr && !ambiguous)
                    {
                        __log((ast_node_t *)this, __c_t::type_constructor_not_match, type,
                            to_arg_types_str(this->__context, this->arguments())
                        );
                    }
                    else
                    {
                        // The arguments that an implicit operator converts to the types of the params.
                        if (this->arguments() == nullptr && method_has_caller_params(this->constructor))
                            this->set_arguments(__new_obj<arguments_t>());

                        convert_arguments(this->__context, context, this->arguments(),
                                                                    this->constructor, this);

                        // The lambdas that are arguments are converted to the types of the params (new Progress<Int32>(v => ...)).
                        if (this->arguments() != nullptr)
                        {
                            for (size_t index = 0, count = std::min((size_t)this->arguments()->size(),
                                                    (size_t)this->constructor->param_count()); index < count; index++)
                            {
                                type_t * param_type = this->constructor->param_type_at(index).type();
                                if (param_type != nullptr && !is_generic_param(param_type) && !has_generic_params(param_type))
                                    bind_lambda_to_type(this->arguments()->at(index)->expression, param_type);
                            }
                        }
                    }
                }

                // new T(): the object is made by System.Activator.CreateInstance<T>().
                else if (type != nullptr && is_generic_param(type))
                {
                    const char_t * why = lower_new_of_generic_param(this->__context, context, this,
                                                                                (generic_param_t *)type);
                    if (why != nullptr)
                        __log((ast_node_t *)this, __c_t::generic_param_new_invalid, type, why);

                    return;
                }

                if (type != nullptr && !is_generic_param(type) && this->constructor != nullptr)
                    __check_required(type);

                // [Obsolete] constructor.
                if (this->constructor != nullptr && __XPool.get_obsolete_attribute_type() != nullptr)
                {
                    method_t * raw = __raw_method_of(this->constructor);
                    __obsolete_t info = raw == nullptr? __obsolete_t() : __obsolete_of(raw);

                    if (info.found)
                    {
                        string_t text = info.message.empty()? string_t() : (string_t(_T(": ")) + info.message);
                        __log((ast_node_t *)this, info.error? __c_t::obsolete_error : __c_t::obsolete_used, __method_display(raw), text);
                    }
                }

                if (type != nullptr && !this->inits.empty())
                    __walk_inits(context, type);
            }
        }
    }

    // Walks the members that an object initializer sets: each is the assignment of the member of the
    // object that is on the top of the stack (the target) to its value.
    void new_ast_node_t::__walk_inits(ast_walk_context_t & context, type_t * type)
    {
        if (type->this_ttype() != ttype_t::class_ && type->this_ttype() != ttype_t::struct_)
        {
            this->__log((ast_node_t *)this, __c_t::object_initializer_not_supported, type);
            return;
        }

        auto make_target = [this, type]() -> expression_t * {
            auto * target = __new_obj<system_expression_t<this_expression_t>>();
            target->set_new_target(type);
            return target;
        };

        for (argument_t * init : this->inits)
            __walk_init(context, init, make_target);
    }

    // Walks an initializer of the object (or of a member of it): the target is made again for each use.
    void new_ast_node_t::__walk_init(ast_walk_context_t & context, argument_t * init,
                                                        const std::function<expression_t * ()> & make_target)
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        // A value of a collection initializer (new List<Int32> { 1, 2 }, { k, v }) is the argument of Add.
        if (init->name_type == argument_name_type_t::item)
        {
            auto * function = __new_obj<system_expression_t<function_expression_t>>();
            function->set_namex(__new_obj<system_expression_t<name_expression_t>>(__to_name(_T("Add"))));

            arguments_t * arguments = __new_obj<arguments_t>();
            expression_t * value = init->expression;

            // { k, v }: the values are the arguments.
            if (value != nullptr && value->this_family() == expression_family_t::tuple)
            {
                for (expression_t * item : *(tuple_expression_t *)value)
                {
                    argument_t * argument = __new_obj<argument_t>();
                    argument->expression = item;
                    arguments->push_back(argument);
                }
            }
            else
            {
                argument_t * argument = __new_obj<argument_t>();
                argument->expression = value;
                arguments->push_back(argument);
            }

            function->set_arguments(arguments);

            expression_t * call = __new_obj<__binary_t>(operator_t::member_point, make_target(), function);
            walk_expression(this->__context, context, call);
            this->init_assigns.push_back(call);
            return;
        }

        // [key] = value: the element of the object (the indexer).
        if (init->name_type == argument_name_type_t::index)
        {
            arguments_t * arguments = __new_obj<arguments_t>();
            for (expression_t * key : init->keys)
            {
                argument_t * argument = __new_obj<argument_t>();
                argument->expression = key;
                arguments->push_back(argument);
            }

            auto * element = __new_obj<system_expression_t<index_expression_t>>();
            element->set_namex(make_target());
            element->set_arguments(arguments);

            expression_t * assign = __new_obj<__binary_t>(operator_t::assign, element, init->expression);
            walk_expression(this->__context, context, assign);
            this->init_assigns.push_back(assign);
            return;
        }

        expression_t * member = __new_obj<system_expression_t<name_expression_t>>(init->name);

        // Name = { A = 1, 2 }: the members of the member are set (it is not made again).
        if (init->name_type == argument_name_type_t::nested)
        {
            auto make_member = [this, make_target, init]() -> expression_t * {
                expression_t * member = __new_obj<system_expression_t<name_expression_t>>(init->name);
                return __new_obj<__binary_t>(operator_t::member_point, make_target(), member);
            };

            for (argument_t * nested : init->nested_inits)
                __walk_init(context, nested, make_member);

            return;
        }

        expression_t * access = __new_obj<__binary_t>(operator_t::member_point, make_target(), member);
        expression_t * assign = __new_obj<__binary_t>(operator_t::assign, access, init->expression);

        walk_expression(this->__context, context, assign);
        this->init_assigns.push_back(assign);
    }

    ////////// ////////// ////////// ////////// //////////
    // new_array

    // Commits this node.
    void new_array_ast_node_t::on_commit()
    {
        this->type_name = __to_eobject<type_name_t *>(__type_name__);

        // new String?[2]
        if (this->element_nullable && this->type_name != nullptr)
            this->type_name->nullable = true;

        this->set_lengths(__to_eobject<array_lengths_t *>(__lengths__));
        this->set_initializer(__to_eobject<array_initializer_t *>(__initializer__));
    }

    // Returns this eobject.
    expression_t * new_array_ast_node_t::to_eobject()
    {
        return this;
    }

    const array_length_t unkown_array_length = -1;

    // Walks this eobject.
    bool new_array_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        switch ((walk_step_t)step)
        {
            case walk_step_t::default_: {
                // new[] { ... }: the type of the elements is known when the types of its elements are (the confirm step).
                if (this->type_name != nullptr || this->initializer() == nullptr)
                    __walk_default(context);

                if (__super_t::on_walk(context, step, tag))
                {
                    this->__delay(context, walk_step_t::confirm);

                    if (this->initializer() != nullptr)
                        this->__delay(context, walk_step_t::analysis);

                    return true;
                }

                return false;
            }

            case walk_step_t::confirm:
                return __walk_confirm(context);

            case walk_step_t::analysis:
                return __walk_analysis(context);

            default:
                return true;
        }
    }

    // new[] { 1, 2, 3 }: the type of the elements is the one of the elements that all the others are converted to (new[] { 1, 2L } is
    // an array of Int64, new[] { 1, 2.5 } of Double, new[] { "a", null } of String).
    void new_array_ast_node_t::__infer_element_type(ast_walk_context_t & context)
    {
        std::vector<expression_t *> elements;
        std::vector<type_t *> types;
        bool failed = false;

        array_initializer_t * initializer = this->initializer();
        if (initializer != nullptr)
        {
            initializer->each_element([&](expression_t * exp) -> bool {
                walk_expression(this->__context, context, exp);

                type_t * type = exp->get_type();
                if (type == nullptr)
                    failed = true;

                elements.push_back(exp);
                types.push_back(type);
                return true;
            });
        }

        // A type that was not found has been told.
        if (failed)
        {
            this->type_name = __XPool.to_type_name(__XPool.get_object_type());
            return;
        }

        auto pick = [&](bool with_constants) -> type_t * {
            for (type_t * candidate : types)
            {
                if (candidate == nullptr || candidate->this_gtype() == gtype_t::null)
                    continue;

                bool all = true;
                for (size_t k = 0; k < elements.size() && all; k++)
                {
                    all = is_type_compatible(types[k], candidate)
                            || (with_constants && is_constant_compatible(elements[k], candidate));
                }

                if (all)
                    return candidate;
            }

            return nullptr;
        };

        type_t * type = pick(false);
        if (type == nullptr)
            type = pick(true);

        if (type == nullptr)
        {
            this->__log((ast_node_t *)this, __c_t::array_element_type_unknown);
            type = __XPool.get_object_type();
        }

        this->type_name = __XPool.to_type_name(type);
    }

    // Walks default step.
    bool new_array_ast_node_t::__walk_default(ast_walk_context_t & context)
    {
        this->__check_empty(this->type_name, (ast_node_t *)this, __c_t::type_name_missing,
                                                            _T("array creation"));
        this->__check_empty(this->lengths(), (ast_node_t *)this, __c_t::array_lengths_missing);

        // dimension
        array_lengths_t * p_lengths = this->__to_eobject<array_lengths_t *>(__lengths__);
        if (p_lengths != nullptr)
        {
            array_lengths_t & lengths = *p_lengths;
            for (int dimension = 0, dimensions = lengths.size(); dimension < dimensions;
                                                                  dimension++)
            {
                expression_t * exp = lengths[dimension];
                if (exp == nullptr)
                {
                    array_length_t length = __get_length(dimension);
                    if (length != unkown_array_length)
                        this->set_length(dimension, __to_value_expression(length));
                    else
                        this->__log((ast_node_t *)this, __c_t::expected_array_length);
                }
            }
        }

        return true;
    }

    // Walks confirm step.
    bool new_array_ast_node_t::__walk_confirm(ast_walk_context_t & context)
    {
        if (this->type_name == nullptr && this->initializer() != nullptr)
        {
            this->__infer_element_type(context);
            __walk_default(context);
        }

        // To ensure the array type be pushed into xpool before execute xpool_t::commit_types().
        // Then used by some expressions, like (new int[10]).Length;
        // Otherwise, An error of 'type not found' will be occued.
        this->to_array_type();
        return true;
    }

    // The items of an initializer that a conversion of the user makes of the type of the elements (new JsonNode[] { 1, "a" }).
    static void __convert_initializer_items(array_initializer_t * initializer, type_t * element_type)
    {
        for (array_initialize_element_t & item : initializer->elements)
        {
            if (item.type == array_initialize_element_type_t::initializer)
            {
                __convert_initializer_items(item.initializer, element_type);
                continue;
            }

            expression_t * converted = insert_user_conversion(item.expression, element_type);
            if (converted != item.expression)
                item.expression = converted;
        }
    }

    // Walks analysis step.
    bool new_array_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        array_initializer_t * initializer = this->initializer();
        if (initializer != nullptr)
        {
            initializer->each_element([&, this](expression_t * exp) -> bool {
                walk_expression(this->__context, context, exp);
                return true;
            });

            type_t * element_type = this->get_element_type();
            if (element_type != nullptr && !is_generic_param(element_type))
                __convert_initializer_items(initializer, element_type);
        }

        return true;
    }

    // Returns length of specified dimension.
    array_length_t new_array_ast_node_t::__get_length(dimension_t dimension)
    {
        array_initializer_t * initializer = this->initializer();

        while (dimension-- > 0 && initializer != nullptr)
        {
            // An empty initializer has no length of the others: they are 0 too.
            if (initializer->empty())
                return 0;

            array_initialize_element_t element = (*initializer)[0];
            if (element.type != array_initialize_element_type_t::initializer)
                return unkown_array_length;

            initializer = element.initializer;
        }

        if (initializer == nullptr)
            return unkown_array_length;

        return initializer->size();
    }

    ////////// ////////// ////////// ////////// //////////
    // array_initializer

    // Commits this node.
    void array_initializer_ast_node_t::on_commit()
    {
        this->each_child_node<ast_node_t>(__elements__, [&, this](ast_node_t * node) {

            expression_ast_t * expression_ast;
            array_initializer_ast_t * initializer_ast;

            if ((expression_ast = as<expression_ast_t *>(node)) != nullptr)
            {
                this->append(expression_ast->to_eobject());
            }
            else if ((initializer_ast = as<array_initializer_ast_t *>(node)) != nullptr)
            {
                this->append(initializer_ast->to_eobject());
            }
            else
            {
                X_UNEXPECTED();
            }
        });
    }

    // Returns this eobject.
    array_initializer_t * array_initializer_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool array_initializer_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        try
        {
            this->check();
        }
        catch (logic_error_t<array_initialize_check_error_code_t> & e)
        {
            this->__log(this, __c_t::array_initializer_error, _str(e));
        }

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // array_lengths

    // Commits this node.
    void array_lengths_ast_node_t::on_commit()
    {
        this->transform_child_to(__lengths__, *this);
    }

    // Returns this eobject.
    array_lengths_t * array_lengths_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool array_lengths_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // default_value

    // Commits this node.
    void default_value_ast_node_t::on_commit()
    {
        this->type_name = __to_eobject<type_name_t *>(__type_name__);
    }

    // Returns this eobject.
    expression_t * default_value_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool default_value_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        // The default literal has no type: the context tells it (int a = default;), it is told when the analysis ends.
        if ((walk_step_t)step == walk_step_t::end)
        {
            if (this->type_name == nullptr)
                this->__log((ast_node_t *)this, __c_t::default_literal_untyped);

            return true;
        }

        if ((walk_step_t)step == walk_step_t::default_ && this->type_name == nullptr)
            this->__delay(context, walk_step_t::end);

        return __super_t::on_walk(context, step, tag);
    }

    ////////// ////////// ////////// ////////// //////////
    // lambda

    // Adds the name of a param that has no type. The second _ of (_, _) => 1 is a discard: it has a name that nothing reads.
    void lambda_ast_node_t::add_param_name(name_t name)
    {
        name_t discard = __to_name(_T("_"));

        if (name == discard && std::find(__param_names.begin(), __param_names.end(), discard) != __param_names.end())
        {
            static int discard_count = 0;
            name = __to_name(_F(_T("__discard%1%"), ++discard_count));
        }

        __param_names.push_back(name);
    }

    // Commits this node.
    void lambda_ast_node_t::on_commit()
    {
    }

    // Gives the body of this lambda to another one.
    bool lambda_ast_node_t::move_body_to(lambda_ast_node_t * target)
    {
        if (this->has_child(__body__))
        {
            target->set_child(__body__, this->child_at(__body__));
            return true;
        }

        if (this->has_child(__expression__))
            target->set_child(__expression__, this->child_at(__expression__));

        return false;
    }

    // The name of the call is System.Threading.Tasks.Task.Run.
    void lambda_ast_node_t::set_task_run_name(function_ast_node_t * call, arguments_ast_node_t * arguments)
    {
        call->set_namex(__system_member(this->__context, _T("AsyncLambda"), _T("Run")));
        call->set_arguments((arguments_t *)arguments);
    }

    // Returns this eobject.
    expression_t * lambda_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node: the params and the body are not walked as its children, but as those
    // of the method that is made.
    bool lambda_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if ((walk_step_t)step == walk_step_t::default_)
        {
            if (this->static_keyword)
                this->__log((ast_node_t *)this, __c_t::static_keyword_not_allowed);

            __walk_default(context);
        }
        else if ((walk_step_t)step == walk_step_t::analysis)
            analyze_now(context);
        else if ((walk_step_t)step == walk_step_t::end)
            __walk_end(context);

        return true;
    }

    static void __collect_expressions(ast_node_t * node, std::vector<expression_t *> & expressions, bool deep = true);

    // Walks the items of the lambda that were kept apart.
    void lambda_ast_node_t::analyze_now(ast_walk_context_t & context)
    {
        context.run_pending(__pending);
        __decide_static();
    }

    // The names of the variables of the method that a local function that is declared later uses, and the ones that the local functions that
    // it calls use (the lambda that calls it makes its environment, so it has them too).
    void lambda_ast_node_t::collect_forward_names(variable_region_t * region, method_t * outer, std::vector<name_t> & names,
                                                  std::vector<lambda_ast_node_t *> & visited)
    {
        if (std::find(visited.begin(), visited.end(), this) != visited.end())
            return;

        visited.push_back(this);

        std::vector<expression_t *> used;
        __collect_expressions(this->child_at(__body__), used);
        __collect_expressions(this->child_at(__expression__), used);

        params_t * typed_params = __to_eobject<params_t *>(__params__);

        auto is_param = [&](name_t used_name) {
            for (name_t param_name : __param_names)
            {
                if (param_name == used_name)
                    return true;
            }

            if (typed_params != nullptr)
            {
                for (param_t * param : *typed_params)
                {
                    if (param->name == used_name)
                        return true;
                }
            }

            return false;
        };

        for (expression_t * exp : used)
        {
            if (exp->this_family() != expression_family_t::name)
                continue;

            name_t used_name = ((name_expression_t *)exp)->name;
            if (used_name.empty() || is_param(used_name))
                continue;

            bool outer_param = false;
            if (outer->params != nullptr)
            {
                for (param_t * param : *outer->params)
                    outer_param = outer_param || param->name == used_name;
            }

            for (name_t outer_name : outer->lambda_captured_names)
                outer_param = outer_param || outer_name == used_name;

            variable_t * variable = region->get(used_name);
            bool local = variable != nullptr
                && (variable->this_type() == variable_type_t::local || variable->this_type() == variable_type_t::param);

            if (!local && !outer_param)
                continue;

            // A local function that is declared later: the one that calls it needs what it uses; one that is not, is a variable.
            if (variable != nullptr && variable->this_type() == variable_type_t::local)
            {
                local_variable_t * function = (local_variable_t *)variable;
                if (function->function_method_of != nullptr)
                {
                    if (function->direct_source != (void *)this)
                        ((lambda_ast_node_t *)function->direct_source)->collect_forward_names(region, outer, names, visited);

                    continue;
                }
            }

            if (std::find(names.begin(), names.end(), used_name) == names.end())
                names.push_back(used_name);
        }
    }

    // A lambda of an instance method that uses nothing of its method (no variable, no member of the object) is a static method: the body
    // is analyzed, the names are known. (It is called directly when it is a local function, and a delegate of it needs no object.)
    void lambda_ast_node_t::__decide_static()
    {
        method_ast_node_t * method = dynamic_cast<method_ast_node_t *>(__plain_method);
        if (method == nullptr || method->decorate == nullptr || method->decorate->is_static || method->lambda_state_method != nullptr
                || __static_decided)
        {
            return;
        }

        __static_decided = true;

        std::vector<expression_t *> exps;
        __collect_expressions(method->child_at(method_ast_node_t::__body__), exps);
        __collect_expressions(method->lambda_expression_node, exps);

        auto is_right = [](expression_t * exp) -> bool {
            binary_expression_t * binary = dynamic_cast<binary_expression_t *>(exp->parent);
            return binary != nullptr && binary->op() == operator_t::member_point && binary->exp2() == exp;
        };

        for (expression_t * exp : exps)
        {
            switch (exp->this_family())
            {
                case expression_family_t::this_:
                case expression_family_t::base:
                    return;

                case expression_family_t::name: {
                    name_expression_t * name_exp = (name_expression_t *)exp;
                    variable_t * variable = name_exp->variable;

                    if (dynamic_cast<lambda_ast_node_t *>(exp) != nullptr)
                        return;

                    if (name_exp->expression_type != name_expression_type_t::variable || variable == nullptr)
                        break;

                    variable_type_t vt = variable->this_type();
                    if (vt == variable_type_t::field || vt == variable_type_t::property
                            || vt == variable_type_t::event || vt == variable_type_t::method)
                    {
                        member_t * relation = variable->get_relation_member();
                        if (relation == nullptr || (!relation->is_static() && !is_right(exp)))
                            return;
                    }
                    break;
                }

                case expression_family_t::function: {
                    function_expression_t * call = (function_expression_t *)exp;

                    // A call of another local function that is not a static method (yet): it may need the object.
                    if (call->get_ftype() == function_expression_type_t::variable && call->get_variable() != nullptr
                            && call->get_variable()->this_type() == variable_type_t::local)
                    {
                        local_variable_t * called_local = (local_variable_t *)call->get_variable();
                        method_t * called_method = called_local->function_method_of != nullptr?
                                                called_local->function_method_of(called_local->direct_source) : nullptr;

                        if (called_method != nullptr && called_method != (method_t *)method && !called_method->is_static())
                            return;
                    }

                    if (call->get_ftype() == function_expression_type_t::method)
                    {
                        method_t * called = dynamic_cast<method_t *>(call->get_method());
                        if (called == nullptr || (!called->is_static() && !is_right(exp)))
                            return;
                    }
                    break;
                }

                default:
                    break;
            }
        }

        method->decorate->is_static = true;
    }

    // Returns whether the node has a return statement that returns a value, the lambdas in it
    // are other methods.
    static bool __has_return_value(ast_node_t * node)
    {
        if (node == nullptr)
            return false;

        ast_value_t value = node->value();
        if (value == (ast_value_t)__xcvalue_t::return_st)
            return node->child_count() > 0 && node->child_at(0) != nullptr;

        if (value == (ast_value_t)__xcvalue_t::lambda)
            return false;

        for (size_t index = 0, count = node->child_count(); index < count; index++)
        {
            if (__has_return_value(node->child_at(index)))
                return true;
        }

        return false;
    }

    // The list that expressions are collected into: an expression is in it once. Whether one is in is asked for each of them, so a long list
    // (a method with thousands of expressions: the table of a static constructor) is also kept in a set, or the collect would take the time of the
    // square of its length.
    class __collected_expressions_t
    {
    public:
        explicit __collected_expressions_t(std::vector<expression_t *> & list) : __list(list) { }

        // Adds the expression if it is not in the list: returns whether it was added.
        bool add(expression_t * expression)
        {
            if (!__use_set)
            {
                if (__list.size() < 128)
                {
                    if (std::find(__list.begin(), __list.end(), expression) != __list.end())
                        return false;

                    __list.push_back(expression);
                    return true;
                }

                __set.insert(__list.begin(), __list.end());
                __use_set = true;
            }

            if (!__set.insert(expression).second)
                return false;

            __list.push_back(expression);
            return true;
        }

    private:
        std::vector<expression_t *> & __list;
        std::unordered_set<expression_t *> __set;
        bool __use_set = false;
    };

    // Collects the expressions of an expression and those below it.
    static void __collect_sub_expressions(expression_t * expression, __collected_expressions_t & expressions)
    {
        if (expression == nullptr || !expressions.add(expression))
            return;

        for (size_t index = 0, count = expression->expression_count(); index < count; index++)
        {
            __collect_sub_expressions(expression->expression_at(index), expressions);
        }

        // The name of a call is not one of its arguments: f(1) uses the variable f (a delegate).
        if (expression->this_family() == expression_family_t::function)
            __collect_sub_expressions(((function_expression_t *)expression)->namex, expressions);
    }

    // Collects the expressions of a node and its children into a collection.
    static void __collect_expressions(ast_node_t * node, __collected_expressions_t & expressions, bool deep)
    {
        if (node == nullptr)
            return;

        if (expression_ast_t * expression_ast = as<expression_ast_t *>(node))
            __collect_sub_expressions(expression_ast->to_eobject(), expressions);

        if (!deep && node->value() == (ast_value_t)__xcvalue_t::lambda)
            return;

        for (size_t index = 0, count = node->child_count(); index < count; index++)
        {
            __collect_expressions(node->child_at(index), expressions, deep);
        }
    }

    // Collects the expressions of a node and its children. The expressions of the lambdas that
    // are in it are collected too, if deep is true, or the lambdas only.
    static void __collect_expressions(ast_node_t * node, std::vector<expression_t *> & expressions,
                                                                         bool deep)
    {
        __collected_expressions_t collected(expressions);
        __collect_expressions(node, collected, deep);
    }

    // Returns the type name of a local variable or a param.
    static type_name_t * __type_name_of(variable_t * variable)
    {
        if (variable->this_type() == variable_type_t::param)
            return ((param_variable_t *)variable)->param->type_name;

        return ((local_variable_t *)variable)->type_name;
    }

    // Returns whether the code of the method has a lambda.
    static bool __method_has_lambda(method_t * method)
    {
        static std::map<method_t *, bool> cache;

        auto found = cache.find(method);
        if (found != cache.end())
            return found->second;

        method_ast_node_t * ast = dynamic_cast<method_ast_node_t *>(method);
        bool has = false;

        if (ast != nullptr)
        {
            std::vector<expression_t *> exps;
            __collect_expressions(ast->child_at(method_ast_node_t::__body__), exps);
            __collect_expressions(ast->lambda_expression_node, exps);

            for (expression_t * exp : exps)
                has = has || dynamic_cast<lambda_ast_node_t *>(exp) != nullptr;
        }

        cache[method] = has;
        return has;
    }

    // Returns whether the expression is the target of an assignment (x = ..., x += ..., x++), or the argument
    // of a ref / out param (F(ref x)): the callee writes it.
    static bool __is_written_target(expression_t * exp)
    {
        expression_t * parent = exp->parent;

        if (__arguments_expression_base_t * call = dynamic_cast<__arguments_expression_base_t *>(parent))
        {
            if (arguments_t * arguments = call->arguments())
            {
                for (argument_t * argument : *arguments)
                {
                    if (argument->expression == exp)
                        return argument->atype == param_type_t::ref || argument->atype == param_type_t::out;
                }
            }

            return false;
        }

        op_expression_base_t * op_exp = dynamic_cast<op_expression_base_t *>(parent);
        if (op_exp == nullptr)
            return false;

        switch (op_exp->get_operator_property()->op)
        {
            case operator_t::assign:
            case operator_t::add_assign: case operator_t::sub_assign:
            case operator_t::mul_assign: case operator_t::div_assign:
            case operator_t::mod_assign:
            case operator_t::left_shift_assign: case operator_t::right_shift_assign:
            case operator_t::bit_and_assign: case operator_t::bit_or_assign:
            case operator_t::bit_xor_assign: case operator_t::null_coalescing_assign:
                return parent->expression_at(0) == exp;

            case operator_t::left_increment: case operator_t::left_decrement:
            case operator_t::right_increment: case operator_t::right_decrement:
                return true;

            default:
                return false;
        }
    }

    // Returns whether the code of the method writes the variable of the name (x = ..., x++).
    static bool __is_name_written(method_t * method, name_t name)
    {
        method_ast_node_t * ast = dynamic_cast<method_ast_node_t *>(method);
        if (ast == nullptr)
            return false;

        std::vector<expression_t *> exps;
        __collect_expressions(ast->child_at(method_ast_node_t::__body__), exps);
        __collect_expressions(ast->lambda_expression_node, exps);

        for (expression_t * exp : exps)
        {
            if (exp->this_family() == expression_family_t::name
                    && ((name_expression_t *)exp)->name == name && __is_written_target(exp))
            {
                return true;
            }
        }

        return false;
    }

    // Returns the param of the method that a lambda may share (it is written, and the method is a plain one), or null.
    static param_t * __shareable_param(method_t * method, name_t name)
    {
        if (method == nullptr || method->params == nullptr || method->is_lambda || method->iterator_info != nullptr)
            return nullptr;

        for (param_t * param : *method->params)
        {
            if (param->name != name)
                continue;

            if (is_addr_param(param->ptype) || param->ptype == param_type_t::extends
                    || !__method_has_lambda(method) || !__is_name_written(method, name))
            {
                return nullptr;
            }

            return param;
        }

        return nullptr;
    }

    // The classes of the cells of the params.
    struct __param_cell_t
    {
        method_t *      method;
        name_t          name;
        param_t *       param;
        general_type_t * cell_type;
        field_t *       value_field;
        type_t *        cell_instance;      // The type of the cell objects: the class, or the instance of it that a generic method has.
    };

    static std::vector<__param_cell_t> __param_cells;

    static __param_cell_t * __find_param_cell(method_t * method, name_t name)
    {
        for (__param_cell_t & cell : __param_cells)
        {
            if (cell.method == method && cell.name == name)
                return &cell;
        }

        return nullptr;
    }

    static __param_cell_t * __find_param_cell(param_t * param)
    {
        for (__param_cell_t & cell : __param_cells)
        {
            if (cell.param == param)
                return &cell;
        }

        return nullptr;
    }

    // Returns whether the param is one of the method.
    static bool __is_param_of(method_t * method, param_t * param)
    {
        if (method == nullptr || method->params == nullptr)
            return false;

        for (param_t * item : *method->params)
        {
            if (item == param)
                return true;
        }

        return false;
    }

    // The slot and the field of the cell of a variable (null when it has none).
    static local_variable_t * __cell_local_of(variable_t * variable)
    {
        if (variable == nullptr)
            return nullptr;

        if (variable->this_type() == variable_type_t::local)
            return ((local_variable_t *)variable)->cell_value != nullptr? ((local_variable_t *)variable)->cell_local : nullptr;

        if (variable->this_type() == variable_type_t::param)
            return ((param_variable_t *)variable)->cell_value != nullptr? ((param_variable_t *)variable)->cell_local : nullptr;

        return nullptr;
    }

    static field_variable_t * __cell_value_of(variable_t * variable)
    {
        if (variable == nullptr)
            return nullptr;

        switch (variable->this_type())
        {
            case variable_type_t::local:    return ((local_variable_t *)variable)->cell_value;
            case variable_type_t::param:    return ((param_variable_t *)variable)->cell_value;
            default:                        return nullptr;
        }
    }

    // The classes that are made for the lambdas (the environment, the cells of the variables that are modified) when the type that has the
    // method, or the method, is generic.
    //
    // A method that is generic: the class has the params of the method (the same ones: T of a variable is T of a field).
    // A type that is generic: the class is nested in it, and the runtime does not make the nest types of the instances of a generic type, so
    // the class has params of its own, those of the type, then those of the method (Env<U, T>), and the types of its fields are those of
    // the variables with its params in place of theirs.
    static bool __host_is_generic(type_t * host)
    {
        return host != nullptr && is_general(host) && ((general_type_t *)host)->params_count() > 0;
    }

    // The method of the lambda, for a direct call: not in a generic method, nor in a generic type, nor in a state machine.
    method_t * lambda_ast_node_t::direct_method() const
    {
        // (A lambda that uses the variables of its method has an environment: __method.)
        method_t * method = __plain_method;
        if (method == nullptr || method->lambda_state_method != nullptr)
            return nullptr;

        if (method->generic_params != nullptr && method->generic_params->size() > 0)
            return nullptr;

        return __host_is_generic(__host)? nullptr : method;
    }

    // The params of the type that has the method, then those of the method.
    static std::vector<generic_param_t *> __lambda_params(type_t * host, method_t * method)
    {
        std::vector<generic_param_t *> params;

        if (__host_is_generic(host))
        {
            for (generic_param_t * gp : *((general_type_t *)host)->params)
                params.push_back(gp);
        }

        if (method != nullptr && method->generic_params != nullptr)
        {
            for (generic_param_t * gp : *method->generic_params)
                params.push_back(gp);
        }

        return params;
    }

    // The generic params of a class that is made for lambdas as the text of its declaration: "<U, T>", or nothing if it has none. The
    // class of a generic method (the type is not) has the params of the method after it is made, see __give_generic_params.
    static string_t __generic_text_of(type_t * host, method_t * method)
    {
        string_t text;

        // The names of the params of the type are not those of the class: they would be the same as those of the type that has it.
        size_t host_count = __host_is_generic(host)? ((general_type_t *)host)->params_count() : 0;
        size_t index = 0;

        for (generic_param_t * gp : __lambda_params(host, method))
        {
            text += (text.empty()? _T("<") : _T(", "))
                  + string_t(index++ < host_count? _T("__host_") : _T("")) + string_t(_str(gp->name));
        }

        if (!text.empty())
            text += _T(">");

        return text;
    }

    // The class of a lambda of a generic method (of a type that is not) has the params of the method.
    static void __give_generic_params(general_type_t * type, type_t * host, method_t * method)
    {
        if (!__host_is_generic(host) && method != nullptr && method->generic_params != nullptr && method->generic_params->size() > 0)
            type->params = method->generic_params;
    }

    // The type with the params of the class that has the lambda changed to those of the class that is made for it.
    static type_t * __remap_lambda_type(type_t * type, const std::vector<generic_param_t *> & from, generic_params_t * to, type_t * host)
    {
        if (type == nullptr || to == nullptr)
            return type;

        if (is_generic_param(type))
        {
            for (size_t k = 0; k < from.size() && k < to->size(); k++)
            {
                if (from[k] == (generic_param_t *)type)
                    return (*to)[k];
            }

            return type;
        }

        if (is_generic(type))
        {
            generic_type_t * generic_type = (generic_type_t *)type;

            type_collection_t args;
            for (typex_t arg : generic_type->args)
                args.push_back(__remap_lambda_type((type_t *)arg, from, to, host));

            return __XPool.new_generic_type(generic_type->template_, args, generic_type->host_type);
        }

        if (type->this_gtype() == gtype_t::array)
        {
            array_type_t * array_type = (array_type_t *)type;
            type_t * element = __remap_lambda_type(array_type->element_type, from, to, host);

            return element == array_type->element_type? type : __XPool.new_array_type(element, array_type->dimension);
        }

        // The type that has the lambda, as a type (Box<U>): the template is not the type of a field (the tables of the types that the field
        // refers to are made for the instances only), the type is the instance that has the params of the class as the arguments.
        if (type == host && __host_is_generic(host))
        {
            type_collection_t args;
            size_t count = ((general_type_t *)host)->params_count();

            for (size_t k = 0; k < count && k < to->size(); k++)
                args.push_back((type_t *)(*to)[k]);

            return __XPool.new_generic_type((general_type_t *)host, args, host->host_type);
        }

        return type;
    }

    // The name of the type of a field of the class: the one of the variable, or when the class has params of its own, the type with them.
    static type_name_t * __lambda_type_name(type_name_t * type_name, general_type_t * cls, type_t * host, method_t * method)
    {
        if (type_name == nullptr || !__host_is_generic(host) || type_name->type == nullptr)
            return type_name;

        return __XPool.new_obj<type_name_t>(__remap_lambda_type(type_name->type, __lambda_params(host, method), cls->params, host));
    }

    // The type of the objects of the class: the class itself, or, when it has params, the instance of it that has the params of the type and
    // of the method as the arguments (the members of an instance are made when the types are committed).
    static type_t * __lambda_class_instance(ast_walk_context_t & context, general_type_t * type, type_t * host, method_t * method)
    {
        if (type->params_count() == 0)
            return (type_t *)type;

        type_collection_t args;
        for (generic_param_t * gp : __lambda_params(host, method))
            args.push_back((type_t *)gp);

        type_t * instance = (type_t *)__XPool.new_generic_type(type, args, type->host_type);

        // The members of the instance are made when the types are committed.
        context.commit_types();
        if (instance->this_gtype() == gtype_t::generic)
            ((generic_type_t *)instance)->sync_template_fields();

        return instance;
    }

    // The field of the class that the code uses: of the instance (C<T>) when the class has the params of the method, as the code of a
    // generic method uses the fields of a generic object, and the layout of the object is that of the arguments that the method runs with.
    static field_t * __instance_field(type_t * instance, field_t * field)
    {
        if (instance == nullptr || field == nullptr || instance->this_gtype() != gtype_t::generic)
            return field;

        analyze_member_args_t member_args(member_type_t::field, field->name);
        field_t * found = (field_t *)instance->get_member(member_args, true);
        return found != nullptr? found : field;
    }

    // The cells that are not finished: the type of the variable was not known when the class of the cell was made (a type that is generic).
    struct __pending_cell_t
    {
        local_variable_t *  local;
        general_type_t *    cell_type;
        field_t *           value_field;
        type_t *            host;
        method_t *          outer;
    };

    static std::vector<__pending_cell_t> & __pending_cells()
    {
        static std::vector<__pending_cell_t> cells;
        return cells;
    }

    // Finishes the cells whose types are known: the field has the type with the params of the class, and the code uses the field of the
    // instance of the class (and the local variable that has the cell is of that instance).
    static void __finish_cells(ast_walk_context_t & context)
    {
        std::vector<__pending_cell_t> & cells = __pending_cells();

        for (size_t k = 0; k < cells.size(); )
        {
            __pending_cell_t cell = cells[k];

            if (cell.local->type_name == nullptr || cell.local->type_name->type == nullptr)
            {
                k++;
                continue;
            }

            cells.erase(cells.begin() + k);

            cell.value_field->type_name = __lambda_type_name(cell.local->type_name, cell.cell_type, cell.host, cell.outer);

            type_t * instance = __lambda_class_instance(context, cell.cell_type, cell.host, cell.outer);
            field_t * field = __instance_field(instance, cell.value_field);

            if (field->variable == nullptr)
                field->variable = __XPool.new_obj<field_variable_t>(field);

            cell.local->cell_local->type_name->type = instance;
            cell.local->cell_value->field = field;
        }
    }

    // Returns whether the environment of a lambda that is in the method has the object of the method (this of it).
    static bool __this_is_captured(method_t * outer, type_t * type)
    {
        if (outer == nullptr || type == nullptr || outer->is_static())
            return false;

        if (type->this_gtype() != gtype_t::general || type->this_ttype() != ttype_t::class_)
            return false;

        // A lambda that has an environment has the object when it was given: the lambda in it gets it from there.
        if (outer->lambda_env_type != nullptr)
            return outer->lambda_this_field != nullptr;

        return true;
    }

    void lambda_ast_node_t::__walk_default(ast_walk_context_t & context)
    {
        type_t * type = context.current_type();
        method_t * outer = context.current_method();

        // A lambda of the value of a field (Func<Int32> f = () => 1;): it is in no method, the lambda is a static method of the type
        // that uses no variable (a field initializer has no local variables, and no object). The method that has it is an
        // empty one, that is made for the type.
        if (outer == nullptr && type != nullptr && type->this_gtype() == gtype_t::general)
        {
            static std::map<type_t *, method_t *> field_initializers;

            method_t *& initializer = field_initializers[type];
            if (initializer == nullptr)
            {
                decorate_value_t dv = decorate_value_t::default_value;
                dv.is_static = true;
                dv.access = access_value_t::private_;

                initializer = __new_obj<method_t>();
                initializer->name = __to_name(_T("__field_initializer"));
                initializer->host_type = type;
                initializer->decorate = __new_obj<decorate_t>(dv);
            }

            outer = initializer;
        }

        if (type == nullptr || type->this_gtype() != gtype_t::general || outer == nullptr)
        {
            this->__log((ast_node_t *)this, __c_t::lambda_outside_method);
            return;
        }

        __host = type;

        // The serial of the lambda is the one among those of the method.
        static std::map<method_t *, int> lambda_serials;
        int lambda_serial = lambda_serials[outer]++;

        string_t owner_text = __generated_owner(((general_type_t *)type)->to_full_name(), outer);
        name_t name = __to_name(__generated_name(_T("lambda"), lambda_serial, owner_text));

        // The params that have no types.
        params_t * untyped_params = nullptr;
        if (!__param_names.empty())
        {
            untyped_params = __new_obj<params_t>();
            for (name_t param_name : __param_names)
            {
                untyped_params->push_back(__new_obj<param_t>(
                    __new_obj<type_name_t>(uncertain_type_t::instance()), param_name
                ));
            }
        }

        // The local variables of the method that has the lambda, that it uses.
        __collect_expressions(this->child_at(__body__), __used);
        __collect_expressions(this->child_at(__expression__), __used);
        __collect_expressions(this->child_at(__body__), __own, false);
        __collect_expressions(this->child_at(__expression__), __own, false);

        {
            params_t * typed_params = __to_eobject<params_t *>(__params__);

            auto is_param = [&](name_t used_name) {
                for (name_t param_name : __param_names)
                {
                    if (param_name == used_name)
                        return true;
                }

                if (typed_params != nullptr)
                {
                    for (param_t * param : *typed_params)
                    {
                        if (param->name == used_name)
                            return true;
                    }
                }

                return false;
            };

            variable_region_t * region = context.current_region();
            for (expression_t * exp : __used)
            {
                if (exp->this_family() != expression_family_t::name || region == nullptr)
                    continue;

                name_t used_name = ((name_expression_t *)exp)->name;
                if (used_name.empty() || is_param(used_name))
                    continue;

                // The params of the method are defined after its body is walked.
                bool outer_param = false;
                if (((method_t *)outer)->params != nullptr)
                {
                    for (param_t * param : *((method_t *)outer)->params)
                        outer_param = outer_param || param->name == used_name;
                }

                // The variables of the method that has the lambda that has this one.
                for (name_t outer_name : ((method_t *)outer)->lambda_captured_names)
                    outer_param = outer_param || outer_name == used_name;

                variable_t * variable = region->get(used_name);
                bool local = variable != nullptr
                    && (variable->this_type() == variable_type_t::local
                        || variable->this_type() == variable_type_t::param);

                if (!local && !outer_param)
                    continue;

                // A local function that is called (and is not used as a value) is not a captured variable when it is the one that this
                // lambda is (the call is a call of the method of the object that is the environment), or when it is declared later (the
                // call is a call of its method).
                if (variable != nullptr && variable->this_type() == variable_type_t::local
                        && ((local_variable_t *)variable)->function_method_of != nullptr)
                {
                    local_variable_t * function = (local_variable_t *)variable;
                    bool self = function == __function_variable;

                    // The method of the function that is called (its environment is made by the call, from the environment of this lambda).
                    method_t * function_method = function->function_method_of(function->direct_source);

                    // (Not in a state machine: the method of a lambda in it is not called directly.)
                    bool in_state = ((method_t *)outer)->iterator_info != nullptr || ((method_t *)outer)->lambda_state_method != nullptr;

                    if (self || (!in_state && (function->function_pending || function_method != nullptr)))
                    {
                        // Every use of the name is the name of a call; for the function itself, the calls are not those of a lambda in it.
                        bool calls_only = true;
                        for (expression_t * use : __used)
                        {
                            if (use->this_family() != expression_family_t::name || ((name_expression_t *)use)->name != used_name)
                                continue;

                            bool called = false;
                            for (expression_t * other : __used)
                            {
                                called = called || (other->this_family() == expression_family_t::function
                                                    && ((function_expression_t *)other)->namex == use);
                            }

                            bool own = std::find(__own.begin(), __own.end(), use) != __own.end();
                            calls_only = calls_only && called && (own || !self);
                        }

                        if (calls_only)
                        {
                            __function_names.push_back(used_name);

                            // A function that is declared later and uses variables: the call makes its environment, from this one.
                            if (!self)
                            {
                                std::vector<name_t> forward_names;
                                std::vector<lambda_ast_node_t *> visited;
                                ((lambda_ast_node_t *)function->direct_source)->collect_forward_names(region, (method_t *)outer, forward_names, visited);

                                for (name_t forward_name : forward_names)
                                {
                                    if (std::find(__captured_names.begin(), __captured_names.end(), forward_name) == __captured_names.end())
                                        __captured_names.push_back(forward_name);
                                }
                            }

                            continue;
                        }

                        if (!self && function->function_pending)
                        {
                            this->__log((ast_node_t *)this, __c_t::lambda_capture_not_supported,
                                _T("because a local function that is declared later is used as a value"));
                            continue;
                        }
                    }
                }

                if (std::find(__captured_names.begin(), __captured_names.end(), used_name)
                                                                    == __captured_names.end())
                {
                    __captured_names.push_back(used_name);
                }
            }
        }

        // A variable that is modified (by the lambda, or by the method) is shared by the method and the lambdas: it is a field of a
        // cell, an object that they have. (The lambda has the cell, the method has it in a local variable.) The ones that are
        // not modified are copied.
        for (name_t captured_name : __captured_names)
        {
            // A param of the method: it is not defined yet (its cell is made at the start of the method, see the end step).
            param_t * shared_param = __shareable_param((method_t *)outer, captured_name);
            if (shared_param != nullptr)
            {
                if (__find_param_cell((method_t *)outer, captured_name) != nullptr)
                    continue;

                string_t param_cell_name = __generated_name(_T("cell"), lambda_serial, owner_text) + _str(captured_name);
                ast_node_t * param_cell_root = this->__parse_snippet(
                    _T("public class ") + param_cell_name + __generic_text_of(type, outer) + _T(" { public Object value; }")
                );

                if (param_cell_root == nullptr || param_cell_root->child_count() == 0)
                    continue;

                type_ast_node_t * param_cell_node = (type_ast_node_t *)param_cell_root->child_at(0);
                this->__mark_generated_type(context, (general_type_t *)param_cell_node);
                ((general_type_t *)type)->nest_types.push_back((type_t *)param_cell_node);
                __give_generic_params((general_type_t *)param_cell_node, type, outer);

                auto * param_cell_layer = context.enter_type_level();
                param_cell_node->on_walk(context, (int)walk_step_t::default_, nullptr);
                context.leave_type_level(param_cell_layer);

                general_type_t * param_cell_type = (general_type_t *)param_cell_node;
                field_t * param_value_field = nullptr;
                for (field_t * field : param_cell_type->fields)
                    param_value_field = field;

                if (param_value_field == nullptr)
                    continue;

                param_value_field->type_name = __lambda_type_name(shared_param->type_name, param_cell_type, type, (method_t *)outer);
                if (param_value_field->variable == nullptr)
                    param_value_field->variable = __new_obj<field_variable_t>(param_value_field);

                type_t * param_cell_instance = __lambda_class_instance(context, param_cell_type, type, (method_t *)outer);
                field_t * param_cell_field = __instance_field(param_cell_instance, param_value_field);
                if (param_cell_field->variable == nullptr)
                    param_cell_field->variable = __new_obj<field_variable_t>(param_cell_field);

                __param_cells.push_back({ (method_t *)outer, captured_name, shared_param, param_cell_type, param_cell_field,
                                          param_cell_instance });
                continue;
            }

            variable_region_t * cell_region = context.current_region();
            variable_t * found = cell_region != nullptr? cell_region->get(captured_name) : nullptr;
            if (found == nullptr || found->this_type() != variable_type_t::local)
                continue;

            local_variable_t * local = (local_variable_t *)found;
            if (local->cell_local == nullptr || local->cell_value != nullptr || local->definition == nullptr || local->constant
                    || local->owner_method == nullptr)
            {
                continue;
            }

            method_ast_node_t * owner_ast = (method_ast_node_t *)local->owner_method;
            std::vector<expression_t *> owner_exps;
            __collect_expressions(owner_ast->child_at(method_ast_node_t::__body__), owner_exps);
            __collect_expressions(owner_ast->lambda_expression_node, owner_exps);

            // (A local function is shared with its own lambda, that is made before the function has a value.)
            if (!((defination_statement_item_t *)local->definition)->is_local_function && !__is_name_written(local->owner_method, captured_name))
                continue;

            string_t cell_name = __generated_name(_T("cell"), lambda_serial, owner_text) + _str(captured_name);
            string_t cell_text = _T("public class ") + cell_name + __generic_text_of(type, outer) + _T(" { public Object value; }");

            ast_node_t * cell_root = this->__parse_snippet(cell_text);
            if (cell_root == nullptr || cell_root->child_count() == 0)
                continue;

            type_ast_node_t * cell_node = (type_ast_node_t *)cell_root->child_at(0);
            this->__mark_generated_type(context, (general_type_t *)cell_node);
            ((general_type_t *)type)->nest_types.push_back((type_t *)cell_node);
            __give_generic_params((general_type_t *)cell_node, type, outer);

            auto * cell_layer = context.enter_type_level();
            cell_node->on_walk(context, (int)walk_step_t::default_, nullptr);
            context.leave_type_level(cell_layer);

            general_type_t * cell_type = (general_type_t *)cell_node;
            field_t * value_field = nullptr;
            for (field_t * field : cell_type->fields)
                value_field = field;

            if (value_field == nullptr)
                continue;

            // The type of the field is the one of the variable (it may be known later: the type name is the same object).
            type_t * cell_instance;
            field_t * cell_field;

            // The class has params of its own (the type that has the method is generic) and the type of the variable is not known yet: the
            // type of the field is the one with the params of the class, it is made when it is known (the end of a lambda), see __finish_cells.
            if (__host_is_generic(type) && local->type_name != nullptr && local->type_name->type == nullptr)
            {
                value_field->type_name = local->type_name;
                cell_instance = (type_t *)cell_type;
                cell_field = value_field;

                __pending_cells().push_back({ local, cell_type, value_field, type, (method_t *)outer });
            }
            else
            {
                value_field->type_name = __lambda_type_name(local->type_name, cell_type, type, (method_t *)outer);

                // The local variable of the cell was made where the variable was defined (it was an object).
                cell_instance = __lambda_class_instance(context, cell_type, type, (method_t *)outer);
                cell_field = __instance_field(cell_instance, value_field);
            }

            local->cell_local->type_name->type = cell_instance;
            if (cell_field->variable == nullptr)
                cell_field->variable = __new_obj<field_variable_t>(cell_field);

            local->cell_value = __new_obj<field_variable_t>(cell_field);
            local->cell_value->hoist_base = local->cell_local;

            // In a state machine the value is in the cell, the slot of the cell is the field of the state object (the variable has none).
            if (local->owner_method->iterator_info != nullptr)
                local->no_hoist = true;
        }

        // The class of the object that has the values of the variables.
        if (!__captured_names.empty())
        {
            string_t env_name = __generated_name(_T("env"), lambda_serial, owner_text);
            string_t fields_text, params_text, assigns_text;
            string_t G;

            for (size_t index = 0; index < __captured_names.size(); index++)
            {
                string_t i = _F(_T("%1%"), (int)index);
                string_t field = __generated_name(_T("captured"),
                                            _str(__captured_names[index]), env_name);

                fields_text += _T(" ") + G + _T("public Object ") + field + _T(";");
                params_text += string_t(index > 0? _T(", ") : _T("")) + _T("Object p") + i;
                assigns_text += _T(" this.") + field + _T(" = p") + i + _T(";");
            }

            // The object of the method that has the lambda (this of it): the members of the object that the lambda uses are reached through it.
            // A struct is not captured (this of it is a value), nor is the object of a generic type (the class of the environment is a nest type
            // of the type: the runtime does not make those of the instances of a generic type).
            __has_this = __this_is_captured(outer, type);
            if (__has_this)
            {
                string_t field = __generated_name(_T("captured"), _T("this"), env_name);
                fields_text += _T(" ") + G + _T("public Object ") + field + _T(";");
                params_text += string_t(_T(", ")) + _T("Object pthis");
                assigns_text += _T(" this.") + field + _T(" = pthis;");
            }

            // A lambda in a generic method, or in a generic type: the class of the environment has generic params (see __host_is_generic).
            string_t env_generic = __generic_text_of(type, outer);

            string_t env_text = G + _T("public class ") + env_name + env_generic + _T(" {") + fields_text
                + _T(" ") + G + _T("public ") + env_name + _T("(") + params_text + _T(") {")
                + assigns_text + _T(" } }");

            ast_node_t * root = this->__parse_snippet(env_text);
            if (root == nullptr || root->child_count() == 0)
            {
                this->__log((ast_node_t *)this, __c_t::lambda_capture_not_supported,
                    _T("because the class of its environment cannot be made"));
                __captured_names.clear();
            }
            else
            {
                type_ast_node_t * env_node = (type_ast_node_t *)root->child_at(0);

                this->__mark_generated_type(context, (general_type_t *)env_node);

                // The class is a nest type of the type that has the method.
                ((general_type_t *)type)->nest_types.push_back((type_t *)env_node);

                // The generic params are those of the method, so the types of the variables (T) are the ones of the fields.
                __give_generic_params((general_type_t *)env_node, type, outer);

                auto * env_layer = context.enter_type_level();
                env_node->on_walk(context, (int)walk_step_t::default_, nullptr);
                context.leave_type_level(env_layer);

                __env_node = env_node;

                if (__has_this)
                {
                    name_t this_name = __to_name(__generated_name(_T("captured"), _T("this"), env_name));
                    for (field_t * field : env_node->fields)
                    {
                        if (field->name == this_name)
                            __this_field = field;
                    }

                    if (__this_field == nullptr)
                        __has_this = false;
                }
            }
        }

        bool captures = !__captured_names.empty();

        method_ast_node_t * method = __new_obj<method_ast_node_t>(this->__context);
        method->checked_mode = context.checked_mode;
        method->lambda_no_value = this->child_at(__body__) != nullptr
                                    && !__has_return_value(this->child_at(__body__));
        method->lambda_ref_body = this->is_ref;
        method->init_lambda(name, outer->is_static() && !captures, this->child_at(__params__),
            this->child_at(__body__), this->child_at(__expression__),
            __to_eobject<expression_t *>(__expression__), (ast_node_t *)this, untyped_params
        );

        // The state machine that has the lambda (directly, or through the lambdas that have it).
        ((method_t *)method)->lambda_state_method = outer->iterator_info != nullptr? (method_t *)outer : outer->lambda_state_method;

        // A lambda in a generic method has the generic params of the method (T of the lambda is T of the method).
        if (outer->generic_params != nullptr && outer->generic_params->size() > 0)
        {
            ((method_t *)method)->generic_params = outer->generic_params;
            ((method_t *)method)->constraints = outer->constraints;
        }

        // The environment: the lambdas in this one know whether it has the object of the method (before the end step).
        if (captures && __env_node != nullptr)
        {
            ((method_t *)method)->lambda_env_type = (type_t *)__env_node;
            ((method_t *)method)->lambda_this_field = __has_this? __this_field : nullptr;
        }

        ((general_type_t *)type)->append_member((method_t *)method);
        this->__mark_generated(context, (method_t *)method, (method_t *)method);

        // The body is analyzed after the statements that give the types of the params.
        // The items of the body are kept apart (see begin_pending), they are ordered among
        // themselves: the bias of the lambda that has it (a lambda in a lambda) does not add up,
        // or the steps of the body would be those of the later steps.
        int saved_bias = context.delay_bias;
        context.delay_bias = untyped_params != nullptr? 1 : 0;

        if (captures || !__function_names.empty())
        {
            // The variables of the method are seen by the lambda.
            method->lambda_walk_inside = true;
            method->lambda_captured_names = __captured_names;
            method->lambda_captured_names.insert(method->lambda_captured_names.end(), __function_names.begin(), __function_names.end());

            __pending = context.begin_pending();
            method->on_walk(context, (int)walk_step_t::default_, nullptr);
            context.end_pending(__pending);

            {
                auto * layer = context.enter_type_level();
                variable_defination_t vd(this->__context, context, (method_t *)method);
                vd.define_method(method);
                context.leave_type_level(layer);
            }

            __method = method;
            __outer  = outer;

            // A lambda that calls local functions only (no variable of the method): its method has no environment.
            if (!captures)
                __plain_method = method;

            this->__delay(context, walk_step_t::end);
        }
        else
        {
            auto * layer = context.enter_type_level();

            __pending = context.begin_pending();
            method->on_walk(context, (int)walk_step_t::default_, nullptr);
            context.end_pending(__pending);

            context.leave_type_level(layer);

            __plain_method = method;
        }

        context.delay_bias = saved_bias;

        // The body is analyzed after the statement that has the lambda: it gives the type of the
        // delegate that it is converted to, or the types of the params. Or earlier, when the
        // type of the lambda is needed.
        method->lambda_pending = __pending;

        context.delay_bias = saved_bias + (untyped_params != nullptr? 2 : 1);
        context.delay(this, (int)walk_step_t::analysis);
        context.delay_bias = saved_bias;

        // The name is that of the method: a lambda that is returned by a lambda is bound to the
        // type of the delegate when the one that has it is, before it is analyzed.
        if (method->variable != nullptr)
            this->set(method->variable);

        this->name = name;
    }

    // The end of the lambda that uses local variables. The class of its environment has a
    // field for each of them: they are the fields that the lambda uses, and the delegate has an
    // object of that class that has the values of the variables when the lambda is made.
    void lambda_ast_node_t::__walk_end(ast_walk_context_t & context)
    {
        // The types of the variables are known now.
        __finish_cells(context);

        if (__env_node == nullptr || __method == nullptr)
            return;

        general_type_t * env = __env_node;

        // The variables: the params of the method are defined now.
        variable_region_t * region = context.current_region();
        for (name_t captured_name : __captured_names)
        {
            variable_t * variable = region != nullptr? region->get(captured_name) : nullptr;
            if (variable == nullptr || (variable->this_type() != variable_type_t::local
                                    && variable->this_type() != variable_type_t::param))
            {
                this->__log((ast_node_t *)this, __c_t::lambda_capture_not_supported,
                    _T("because the class of its environment is incomplete"));
                return;
            }

            // A ref local variable is another name of a variable, or keeps its address: the lambda has not them.
            if (variable->this_type() == variable_type_t::local && (is_ref_init(variable) || ref_alias_of(variable) != variable))
            {
                this->__log((ast_node_t *)this, __c_t::lambda_capture_not_supported,
                    _T("because it uses the ref local variable \"") + _str(captured_name) + _T("\""));
                return;
            }

            __captured.push_back(variable);
        }

        // A param that is shared: its cell is a local variable that the method makes at its start.
        for (variable_t * variable : __captured)
        {
            if (variable->this_type() != variable_type_t::param)
                continue;

            param_variable_t * param_var = (param_variable_t *)variable;
            __param_cell_t * param_cell = __find_param_cell(param_var->param);
            if (param_cell == nullptr || param_var->cell_local == nullptr || param_var->cell_value != nullptr)
                continue;

            param_var->cell_local->type_name->type = param_cell->cell_instance;
            param_var->cell_value = __new_obj<field_variable_t>(param_cell->value_field);
            param_var->cell_value->hoist_base = param_var->cell_local;
        }

        // The fields and the constructor.
        std::vector<field_t *> fields;
        for (size_t index = 0; index < __captured.size(); index++)
        {
            name_t field_name = __to_name(__generated_name(_T("captured"),
                                    _str(__captured_names[index]), _str(env->name)));
            field_t * found = nullptr;

            for (field_t * field : env->fields)
            {
                if (field->name == field_name)
                    found = field;
            }

            fields.push_back(found);
        }

        method_t * constructor = nullptr;
        for (method_t * method : env->methods)
        {
            if (method->trait == method_trait_t::constructor)
                constructor = method;
        }

        bool complete = constructor != nullptr && constructor->params != nullptr
                    && constructor->params->size() == __captured.size() + (__has_this? 1 : 0);

        for (field_t * field : fields)
            complete = complete && field != nullptr;

        if (!complete)
        {
            this->__log((ast_node_t *)this, __c_t::lambda_capture_not_supported,
                _T("because its code cannot be made"));
            return;
        }

        // A variable of a state machine (an iterator, a method that awaits) that is modified, by the lambda or by the method: it is a field of the
        // state object, the lambda has the state object (as the lambda of a variable that has a cell has the cell) and uses that field.
        std::vector<field_t *> shared_fields(__captured.size(), nullptr);
        {
            method_ast_node_t * state_ast = (method_ast_node_t *)__method->lambda_state_method;
            iterator_info_t * state_info = state_ast != nullptr? (iterator_info_t *)state_ast->iterator_info : nullptr;

            for (size_t index = 0; state_info != nullptr && index < __captured.size(); index++)
            {
                variable_t * variable = __captured[index];
                // A local variable of the state machine (the params of the method of the user are among them).
                if (variable->this_type() != variable_type_t::local || __cell_local_of(variable) != nullptr
                        || std::find(state_info->locals.begin(), state_info->locals.end(), (local_variable_t *)variable) == state_info->locals.end())
                {
                    continue;
                }

                // Modified anywhere in the method (by name: the names that a lambda made before this one changed are still the same).
                if (!__is_name_written((method_t *)state_ast, variable->get_name()))
                    continue;

                state_ast->hoist_iterator_locals(context);

                field_variable_t * hoisted = ((local_variable_t *)variable)->hoisted;
                if (hoisted != nullptr && hoisted->field != nullptr)
                    shared_fields[index] = hoisted->field;
            }
        }

        // The types of the variables.
        for (size_t index = 0; index < __captured.size(); index++)
        {
            type_name_t * type_name = __type_name_of(__captured[index]);

            // A variable that is modified: the lambda has its cell.
            if (__cell_local_of(__captured[index]) != nullptr)
                type_name = __cell_local_of(__captured[index])->type_name;

            // A variable of a state machine: the lambda has the state object (the param of the method that is the state).
            if (shared_fields[index] != nullptr)
                type_name = ((param_variable_t *)((iterator_info_t *)__method->lambda_state_method->iterator_info)->base)->param->type_name;

            // The class that has params of its own (the type that has the method is generic): the type is the one with them.
            type_name = __lambda_type_name(type_name, env, __host, (method_t *)__outer);

            fields[index]->type_name = type_name;
            (*constructor->params)[index]->type_name = type_name;
        }

        // The object of the method: the type of the field and of the param is the type that has the method.
        if (__has_this)
        {
            type_name_t * this_type_name = __new_obj<type_name_t>(__remap_lambda_type(
                __host, __lambda_params(__host, (method_t *)__outer), env->params, __host
            ));

            __this_field->type_name = this_type_name;
            (*constructor->params)[__captured.size()]->type_name = this_type_name;
        }

        // The object of the environment: the class, or the instance of it that has the params of the method when the method is generic. The
        // code uses the fields of the instance (the fields were given their types above).
        type_t * env_type = __lambda_class_instance(context, env, __host, (method_t *)__outer);

        for (field_t *& field : fields)
            field = __instance_field(env_type, field);

        if (__has_this)
        {
            __this_field = __instance_field(env_type, __this_field);

            if (__this_field->variable == nullptr)
                __this_field->variable = __new_obj<field_variable_t>(__this_field);
        }

        __method->lambda_env_type = env_type;
        __method->lambda_this_field = __has_this? __this_field : nullptr;

        // The variables are not modified.
        auto is_written = [&](expression_t * exp) -> bool {
            return __is_written_target(exp);
        };

        std::vector<expression_t *> all(__used);
        method_ast_node_t * outer_ast = (method_ast_node_t *)__outer;
        __collect_expressions(outer_ast->child_at(method_ast_node_t::__body__), all);

        bool modified = false;
        for (expression_t * exp : all)
        {
            if (modified || exp->this_family() != expression_family_t::name)
                continue;

            name_expression_t * name_exp = (name_expression_t *)exp;
            if (name_exp->expression_type != name_expression_type_t::variable
                    || name_exp->variable == nullptr || !is_written(exp))
            {
                continue;
            }

            // The ones that have a cell are shared: they can be modified.
            bool has_cell = __cell_local_of(name_exp->variable) != nullptr;

            // The ones of a state machine are fields of the state object: they are shared too.
            for (size_t k = 0; k < __captured.size(); k++)
                has_cell = has_cell || (__captured[k] == name_exp->variable && shared_fields[k] != nullptr);

            if (!has_cell && std::find(__captured.begin(), __captured.end(), name_exp->variable)
                                                                    != __captured.end())
            {
                this->__log((ast_node_t *)this, __c_t::lambda_capture_modified,
                                                    _str(name_exp->variable->get_name()));
                modified = true;
            }
        }

        // The expressions of the lambda, not those of the lambdas in it: they have their own
        // environment, that is made here with the values of the variables of this one.
        std::vector<expression_t *> own(__own);
        for (expression_t * exp : __own)
        {
            lambda_ast_node_t * nested = dynamic_cast<lambda_ast_node_t *>(exp);
            expression_t * env_new = nested != nullptr? nested->env_new() : nullptr;

            if (env_new != nullptr && env_new->this_family() == expression_family_t::new_)
            {
                arguments_t * nested_args = ((new_expression_t *)env_new)->arguments();
                for (argument_t * argument : *nested_args)
                    own.push_back(argument->expression);
            }
        }

        // The members of the object are not seen: the object of the lambda is the environment.
        for (expression_t * exp : own)
        {
            bool member = exp->this_family() == expression_family_t::this_
                       || exp->this_family() == expression_family_t::base;

            if (exp->this_family() == expression_family_t::name)
            {
                name_expression_t * name_exp = (name_expression_t *)exp;
                variable_t * variable = name_exp->variable;

                if (name_exp->expression_type == name_expression_type_t::variable
                        && variable != nullptr)
                {
                    variable_type_t vt = variable->this_type();
                    if (vt == variable_type_t::field || vt == variable_type_t::property
                            || vt == variable_type_t::event || vt == variable_type_t::method)
                    {
                        member_t * relation = variable->get_relation_member();
                        bool right = false;

                        if (exp->parent != nullptr)
                        {
                            binary_expression_t * binary =
                                        dynamic_cast<binary_expression_t *>(exp->parent);

                            right = binary != nullptr
                                    && binary->op() == operator_t::member_point
                                    && binary->exp2() == exp;
                        }

                        bool lambda = vt == variable_type_t::method
                                    && ((method_variable_t *)variable)->method != nullptr
                                    && ((method_variable_t *)variable)->method->is_lambda;

                        member = relation != nullptr && !relation->is_static()
                                    && !right && !lambda;
                    }
                }
            }

            // The members are reached through the object that the environment has.
            if (member && !__has_this)
            {
                this->__log((ast_node_t *)this, __c_t::lambda_capture_member);
                break;
            }
        }

        // The fields that have the variables (a call of a local function that is declared later makes its environment from them).
        for (size_t index = 0; index < __captured.size(); index++)
        {
            if (shared_fields[index] != nullptr)
                continue;

            field_t * field = fields[index];
            if (field->variable == nullptr)
                field->variable = __new_obj<field_variable_t>(field);

            local_variable_t * holder = __cell_local_of(__captured[index]);
            __method->lambda_variable_map.push_back({ holder != nullptr? (variable_t *)holder : __captured[index], field->variable });
        }

        // The names are the fields.
        for (expression_t * exp : own)
        {
            if (exp->this_family() != expression_family_t::name)
                continue;

            name_expression_t * name_exp = (name_expression_t *)exp;
            if (name_exp->expression_type != name_expression_type_t::variable)
                continue;

            for (size_t index = 0; index < __captured.size(); index++)
            {
                local_variable_t * cell_holder = __cell_local_of(__captured[index]);
                bool shared = shared_fields[index] != nullptr;
                bool cell = cell_holder != nullptr || shared;

                field_t * field = fields[index];
                if (field->variable == nullptr)
                    field->variable = __new_obj<field_variable_t>(field);

                // The cell that a lambda in this one passes to its own environment: the field that has it. (The state object, for
                // the variables of a state machine.)
                if (cell_holder != nullptr && name_exp->variable == cell_holder)
                {
                    name_exp->variable = field->variable;
                    continue;
                }

                if (shared && name_exp->variable == (variable_t *)((iterator_info_t *)__method->lambda_state_method->iterator_info)->base)
                {
                    name_exp->variable = field->variable;
                    continue;
                }

                if (name_exp->variable != __captured[index])
                    continue;

                if (!cell)
                {
                    name_exp->variable = field->variable;
                    continue;
                }

                // The value of the variable is the field of the cell (of the state object) that the field of the environment has.
                auto * value = __new_obj<field_variable_t>(shared? shared_fields[index] : __cell_value_of(__captured[index])->field);
                value->hoist_base = field->variable;
                name_exp->variable = value;
            }
        }

        // The delegates that the lambda calls (f(1)): the variable of a call is the one of the name, it is the field too.
        for (expression_t * exp : own)
        {
            if (exp->this_family() != expression_family_t::function)
                continue;

            function_expression_t * call = (function_expression_t *)exp;
            if (call->get_ftype() != function_expression_type_t::variable)
                continue;

            variable_t * called = call->get_variable();
            if (called == nullptr)
                continue;

            for (size_t index = 0; index < __captured.size(); index++)
            {
                local_variable_t * cell_holder = __cell_local_of(__captured[index]);
                bool shared = shared_fields[index] != nullptr;
                bool cell = cell_holder != nullptr || shared;

                field_t * field = fields[index];
                if (field->variable == nullptr)
                    field->variable = __new_obj<field_variable_t>(field);

                if (cell_holder != nullptr && called == cell_holder)
                {
                    call->set_variable(field->variable);
                    break;
                }

                if (called != __captured[index])
                    continue;

                if (!cell)
                {
                    call->set_variable(field->variable);
                    break;
                }

                auto * value = __new_obj<field_variable_t>(shared? shared_fields[index] : __cell_value_of(__captured[index])->field);
                value->hoist_base = field->variable;
                call->set_variable(value);
                break;
            }
        }

        // The variables of the method that makes the lambda that are cells: the method uses the field of the cell, and makes
        // the cell where the variable is defined.
        {
            std::vector<expression_t *> outer_own;
            __collect_expressions(outer_ast->child_at(method_ast_node_t::__body__), outer_own, false);
            __collect_expressions(outer_ast->lambda_expression_node, outer_own, false);

            for (variable_t * variable : __captured)
            {
                if (variable->this_type() == variable_type_t::param)
                {
                    param_variable_t * param_var = (param_variable_t *)variable;
                    if (param_var->cell_value == nullptr || !__is_param_of((method_t *)__outer, param_var->param))
                        continue;

                    for (expression_t * exp : outer_own)
                    {
                        if (exp->this_family() == expression_family_t::name
                                && ((name_expression_t *)exp)->variable == variable)
                        {
                            ((name_expression_t *)exp)->variable = param_var->cell_value;
                        }
                    }

                    if (param_var->cell_ready)
                        continue;

                    typedef system_expression_t<name_expression_t> __name_t;

                    auto * cell_class = (type_t *)param_var->cell_local->get_type();
                    auto * new_cell = __new_obj<system_expression_t<new_expression_t>>();
                    new_cell->type_name = __new_obj<type_name_t>(cell_class);
                    new_cell->set_arguments(__new_obj<arguments_t>());

                    expression_t * make = __new_obj<system_expression_t<binary_expression_t>>(operator_t::assign,
                        __new_obj<__name_t>((variable_t *)param_var->cell_local), new_cell
                    );

                    walk_expression(this->__context, context, make);
                    new_cell->constructor = find_constructor(this->__context, cell_class, new_cell->arguments());

                    expression_t * assign = __new_obj<system_expression_t<binary_expression_t>>(operator_t::assign,
                        __new_obj<__name_t>((variable_t *)param_var->cell_value),
                        __new_obj<__name_t>(variable)
                    );

                    walk_expression(this->__context, context, assign);

                    // The statement that makes the cell, and gives it the value of the param, is run at the start of the method.
                    auto * holder = __new_obj<local_variable_t>(param_var->cell_local->type_name, param_var->param->name);
                    holder->cell_local = param_var->cell_local;

                    auto * item = __new_obj<defination_statement_item_t>(param_var->param->name, nullptr, holder);
                    item->cell_new = make;
                    item->hoist_assign = assign;

                    auto * prologue = __new_obj<defination_statement_t>();
                    prologue->push_back(item);

                    ((method_t *)__outer)->lambda_prologue.push_back(prologue);
                    param_var->cell_ready = true;
                    continue;
                }

                if (variable->this_type() != variable_type_t::local)
                    continue;

                local_variable_t * local = (local_variable_t *)variable;
                if (local->cell_value == nullptr || local->owner_method != (method_t *)__outer)
                    continue;

                for (expression_t * exp : outer_own)
                {
                    if (exp->this_family() == expression_family_t::name
                            && ((name_expression_t *)exp)->variable == variable)
                    {
                        ((name_expression_t *)exp)->variable = local->cell_value;
                    }

                    // The call of a delegate that is the variable: f(1).
                    if (exp->this_family() == expression_family_t::function
                            && ((function_expression_t *)exp)->get_ftype() == function_expression_type_t::variable
                            && ((function_expression_t *)exp)->get_variable() == variable)
                    {
                        ((function_expression_t *)exp)->set_variable(local->cell_value);
                    }
                }

                defination_statement_item_t * item = (defination_statement_item_t *)local->definition;
                if (item->cell_new != nullptr)
                    continue;

                typedef system_expression_t<name_expression_t> __name_t;

                auto * cell_class = (type_t *)local->cell_local->get_type();
                auto * new_cell = __new_obj<system_expression_t<new_expression_t>>();
                new_cell->type_name = __new_obj<type_name_t>(cell_class);
                new_cell->set_arguments(__new_obj<arguments_t>());

                auto * cell_name = __new_obj<__name_t>((variable_t *)local->cell_local);
                expression_t * make = __new_obj<system_expression_t<binary_expression_t>>(operator_t::assign, cell_name, new_cell);

                // The slot of the cell of a state machine is a field of the state object: the name is changed to it with the others.
                if (local->owner_method->iterator_info != nullptr)
                    ((iterator_info_t *)local->owner_method->iterator_info)->refs.push_back(cell_name);

                walk_expression(this->__context, context, make);
                new_cell->constructor = find_constructor(this->__context, cell_class, new_cell->arguments());
                item->cell_new = make;

                if (item->expression != nullptr)
                {
                    expression_t * assign = __new_obj<system_expression_t<binary_expression_t>>(operator_t::assign,
                        __new_obj<__name_t>((variable_t *)local->cell_value), item->expression
                    );

                    walk_expression(this->__context, context, assign);
                    item->hoist_assign = assign;
                }
            }
        }

        // The object of the delegate: new Env(variable, ...)
        arguments_t * arguments = __new_obj<arguments_t>();
        for (size_t captured_index = 0; captured_index < __captured.size(); captured_index++)
        {
            variable_t * variable = __captured[captured_index];
            argument_t * argument = __new_obj<argument_t>();

            if (shared_fields[captured_index] != nullptr)
            {
                // The state object: the param of the method that is the state.
                argument->expression = __new_obj<system_expression_t<name_expression_t>>(
                    (variable_t *)((iterator_info_t *)__method->lambda_state_method->iterator_info)->base
                );
            }
            else if (__cell_local_of(variable) != nullptr)
            {
                auto * cell_name = __new_obj<system_expression_t<name_expression_t>>((variable_t *)__cell_local_of(variable));
                argument->expression = cell_name;

                // The slot of the cell of a state machine is a field of the state object: the name is changed to it with the others (a
                // lambda in a lambda gets it from the environment of the one that has it).
                if (((method_t *)__outer)->iterator_info != nullptr)
                    ((iterator_info_t *)((method_t *)__outer)->iterator_info)->refs.push_back(cell_name);
            }
            else
            {
                argument->expression = __new_obj<system_expression_t<name_expression_t>>(
                    variable->get_name()
                );
            }

            arguments->push_back(argument);
        }

        // The object of the method.
        if (__has_this)
        {
            auto * this_exp = __new_obj<system_expression_t<this_expression_t>>();
            this_exp->set_type(__host);

            argument_t * argument = __new_obj<argument_t>();
            argument->expression = this_exp;
            arguments->push_back(argument);
        }

        // The type of the object: the class of the environment, with the generic params of the method as its arguments.
        auto * new_exp = __new_obj<system_expression_t<new_expression_t>>();
        new_exp->type_name = __new_obj<type_name_t>(env_type);
        new_exp->set_arguments(arguments);

        // The object is the value of an expression that is effective: it is not popped.
        __new_obj<system_expression_t<binary_expression_t>>(operator_t::assign,
            __new_obj<system_expression_t<name_expression_t>>(__captured[0]->get_name()), new_exp
        );

        walk_expression(this->__context, context, new_exp);

        new_exp->constructor = find_constructor(this->__context, env_type, arguments);
        if (new_exp->constructor == nullptr)
        {
            this->__log((ast_node_t *)this, __c_t::lambda_capture_not_supported,
                _T("because the object of its environment cannot be made"));
            return;
        }

        __method->lambda_env_new = new_exp;
    }

    ////////// ////////// ////////// ////////// //////////
    // field

    // Sets name.
    void field_ast_node_t::set_name(name_t name, __el_t * el)
    {
        this->__name_el = el;
        this->__assign_name(this->name, name, el, _T("field"));
    }

    // Commits this node.
    void field_ast_node_t::on_commit()
    {
        this->decorate   = __to_eobject<decorate_t *>(__decorate__);
        this->type_name  = __to_eobject<type_name_t *>(__type_name__);
        this->init_value = __to_eobject<expression_t *>(__init_value__);
        this->attributes = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                        (field_t *)this);
    }

    // Returns this eobject.
    field_t * field_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool field_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (step == (int)walk_step_t::default_ && doc_collecting())
            doc_note_member(static_cast<field_t *>(this), this->get_code_unit());

        if (step == (int)walk_step_t::default_ && symbol_query_enabled())
            symbol_query_define(static_cast<field_t *>(this), this->get_code_unit(), this->name);

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                if (__walk_default(context, step, tag))
                {
                    this->__delay(context, walk_step_t::analysis);
                    return true;
                }

                return false;

            case walk_step_t::analysis:
                return __walk_analysis(context);

            default: return true;
        }
    }

    // Walks default step.
    bool field_ast_node_t::__walk_default(ast_walk_context_t & context, int step, void * tag)
    {
        std::vector<expression_t *> length_exps;
        this->each_child<expression_t *>(__length__, [&](expression_t * exp) { length_exps.push_back(exp); });

        // Int32[2][3] m: the brackets of the type are the lengths of the field, as in Int32 m[2][3].
        {
            type_name_t * item_type_name;
            std::vector<expression_t *> exps;

            if (__split_inline_type_name(this->type_name, item_type_name, exps))
            {
                this->type_name = item_type_name;
                length_exps.insert(length_exps.end(), exps.begin(), exps.end());
            }
        }

        // JsonNode?[] items = { 1, "x" }: the items are of the type of the elements of the array that the field is.
        if (length_exps.empty())
        {
            new_array_ast_node_t * typeless = dynamic_cast<new_array_ast_node_t *>(this->child_at(__init_value__));
            array_type_name_t * array_declared = dynamic_cast<array_type_name_t *>(this->type_name);

            if (typeless != nullptr && typeless->type_name == nullptr && array_declared != nullptr
                    && array_declared->element_type_name != nullptr)
                typeless->type_name = array_declared->element_type_name;
        }

        // Byte buf[4] = { 1, 2 }: the array of the initializer has the type of the items.
        if (!length_exps.empty())
        {
            new_array_ast_node_t * init_array = dynamic_cast<new_array_ast_node_t *>(this->child_at(__init_value__));
            if (init_array != nullptr && init_array->type_name == nullptr)
            {
                init_array->type_name = this->type_name;

                // Int32 m[2][3] = { {1, 2, 3}, {4, 5, 6} }: the items are listed in the order of the memory.
                std::vector<int64_t> lengths;
                if (length_exps.size() > 1 && this->__eval_inline_lengths(context, length_exps, lengths, __name_el, _str(this->name), false))
                {
                    this->__flatten_inline_initializer(
                        init_array->initializer(), lengths, init_array->type_name, __name_el, _str(this->name)
                    );
                }
            }
        }

        context.push(this->to_eobject());
        bool r = __super_t::on_walk(context, step, tag);
        context.pop();

        if (r)
        {
            this->__check_empty(this->type_name, this, __c_t::type_name_missing,
                    _F(_T("field %1%"), _str(this->name)));
            this->__check_empty(this->name, this, __c_t::name_empty, _T("field"));

            // Byte buf[16]: the type of the field is a struct that has the 16 bytes.
            std::vector<type_t *> inline_lengths;
            if (!length_exps.empty() && this->type_name != nullptr
                    && this->__eval_inline_length_args(context, length_exps, inline_lengths, __name_el, _str(this->name), true))
            {
                this->type_name->resolve(context);
                type_t * array_type = this->__make_inline_array_type(
                    context, to_type(this->type_name), inline_lengths, __name_el, _str(this->name)
                );

                if (array_type != nullptr)
                    this->type_name = __new_obj<type_name_t>(array_type);
            }

            variable_defination_t vd(this->__context, context, (field_t *)this);
            vd.define_field(this);
        }

        return r;
    }

    // Walks analysis step.
    bool field_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        this->__check_member(context.current_type(), (field_t *)this, __name_el);

        // The value of a ref struct is in a variable of the stack: a field of it is in a ref struct only.
        if (type_t * field_type = to_type(this->type_name); field_type != nullptr && is_ref_struct_type(field_type))
        {
            type_t * owner = context.current_type();
            if (owner != nullptr && !is_ref_struct_type(owner))
                this->__log(__name_el, __c_t::ref_struct_field_not_ref_struct, this->name, field_type);
        }

        // A lambda is converted to the delegate that the field is of: Func<Int32> f = () => 1; (its body is analyzed later).
        if (this->init_value != nullptr)
            bind_lambda_to_type(this->init_value, to_type(this->type_name));

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // method

    // Sets name.
    void method_ast_node_t::set_name(name_t name, __el_t * el)
    {
        __name_el = el;

        if (__op_property != nullptr)
        {
            __log(el, __c_t::duplicate, _T("method name / operator overload"), name);
            return;
        }

        this->__assign_name(this->name, name, el, _T("method"));
    }

    // Sets operator. ( for operator overloading. )
    void method_ast_node_t::set_operator(const operator_property_t * op_property, __el_t * el)
    {
        _A(op_property != nullptr);

        if (__op_property != nullptr)
        {
            __log(el, __c_t::duplicate, _F(_T("operator overload")), op_property);
            return;
        }

        if (!this->name.empty())
        {
            __log(el, __c_t::duplicate, _F(_T("method name / operator overload")), op_property);
            return;
        }

        this->__op_property = op_property;

        if (__name_el == nullptr)
            __name_el = el;

        const char_t * op_name = op_property->name;
        _A(op_name != nullptr);

        this->name = __to_name(_F(__op_checked? _T("op_Checked%1%") : _T("op_%1%"), op_name));
    }

    // Sets that the method is a conversion: the name tells the kind (op_Implicit, op_Explicit, op_CheckedExplicit).
    void method_ast_node_t::set_conversion(__el_t * el)
    {
        __is_conversion = true;

        // The place of the name, for the messages (a duplicated conversion).
        if (__name_el == nullptr)
            __name_el = el;

        if (__conversion_kind == 0)
        {
            this->__log(el, __c_t::conversion_kind_missing);
            this->name = __to_name(_T("op_Explicit"));
            return;
        }

        if (!this->name.empty() || __op_property != nullptr)
        {
            __log(el, __c_t::duplicate, _F(_T("method name / operator overload")), _T("conversion"));
            return;
        }

        this->name = __to_name(__conversion_kind == 1? _T("op_Implicit")
                                    : (__op_checked? _T("op_CheckedExplicit") : _T("op_Explicit")));
    }

    // Sets trait.
    void method_ast_node_t::set_trait(method_trait_t trait, __el_t * el)
    {
        this->__assign(this->trait, trait, el, _T("method trait"));
    }

    // Commits it.
    void method_ast_node_t::on_commit()
    {
        this->type_name       = __to_eobject<type_name_t *>(__type_name__);
        this->decorate        = __to_eobject<decorate_t *>(__decorate__);
        this->params          = __to_eobject<params_t *>(__params__);
        this->generic_params  = __to_eobject<generic_params_t *>(__generic_params__);
        this->owner_type_name = __to_eobject<type_name_t *>(__owner_type_name__);
        this->implements_type_names.clear();
        this->transform_child_to(__implements_type_name__, this->implements_type_names);
        this->body            = __to_eobject<method_body_t *>(__body__);
        this->constraints     = __to_eobject<generic_constraints_t *>(__generic_constraints__);
        if (auto constraints_node = dynamic_cast<generic_constraints_ast_node_t *>(this->constraints))
            constraints_node->owner_params = this->generic_params;
        __link_constraints(this->generic_params, this->constraints);
        this->attributes      = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                                (method_t *)this);
    }

    // Returns whether the first param is (this Type name): the method is an extension method.
    bool method_ast_node_t::has_this_param() const
    {
        if (this->params == nullptr || this->params->empty())
            return false;

        param_ast_node_t * first = dynamic_cast<param_ast_node_t *>((*this->params)[0]);
        return first != nullptr && first->is_this;
    }

    // Returns this eobject.
    method_t * method_ast_node_t::to_eobject()
    {
        return this;
    }

    // Makes this method the method of a lambda.
    void method_ast_node_t::init_lambda(name_t name, bool is_static, ast_node_t * params,
        ast_node_t * body, ast_node_t * expression_node, expression_t * expression,
        ast_node_t * lambda_node, params_t * untyped_params)
    {
        if (params != nullptr)
            this->set_child(__params__, params);

        if (body != nullptr)
            this->set_child(__body__, body);

        // The attributes of a local function are those of its method.
        lambda_ast_node_t * lambda = dynamic_cast<lambda_ast_node_t *>(lambda_node);
        if (lambda != nullptr && lambda->child_at(lambda_ast_node_t::__attributes__) != nullptr)
            this->set_child(__attributes__, lambda->child_at(lambda_ast_node_t::__attributes__));

        this->on_commit();

        if (untyped_params != nullptr)
        {
            this->params = untyped_params;
            this->lambda_implicit = true;
        }

        this->name      = name;
        this->trait     = method_trait_t::normal;
        this->is_lambda = true;
        this->lambda_expression = expression;
        this->lambda_expression_node = expression_node;
        this->lambda_node = lambda_node;

        // The return type is the one of the delegate that the lambda is converted to.
        this->type_name = __new_obj<type_name_t>(uncertain_type_t::instance());

        this->decorate = __new_obj<decorate_t>(decorate_value_t::private_);
        this->decorate->is_static = is_static;
    }

    // Walks this node.
    bool method_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (step == (int)walk_step_t::default_ && doc_collecting())
            doc_note_member(static_cast<method_t *>(this), this->get_code_unit());

        if (step == (int)walk_step_t::default_ && symbol_query_enabled())
            symbol_query_define(static_cast<method_t *>(this), this->get_code_unit(), this->name);

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_: {
                if (__partial_skipped)
                    return true;

                __check_extension(context);
                __check_lambda_params();

                context.push(this->to_eobject());

                // The method that does the work of an iterator: the params of the method of
                // the user are local variables, that are fields of the state object.
                if (this->iterator_info != nullptr && ((iterator_info_t *)this->iterator_info)->params != nullptr)
                {
                    variable_defination_t vd(this->__context, context,
                                                        (object_t *)(ast_node_t *)this);

                    // The params of a generic method have the generic params of the method of the
                    // user: the code has those of this method.
                    iterator_info_t * info = (iterator_info_t *)this->iterator_info;
                    generic_params_t * user_params = info->user_method != nullptr?
                                                        info->user_method->generic_params : nullptr;

                    for (param_t * param : *info->params)
                    {
                        // The items of a params generic parameter are params of this method.
                        if (param->ptype == param_type_t::extends)
                            continue;

                        type_name_t * type_name = param->type_name;

                        // The types are not known yet: they are given in the step pre_analysis.
                        if (user_params != nullptr && this->generic_params != nullptr
                                && type_name != nullptr)
                        {
                            type_name_t * copy = __new_obj<type_name_t>();
                            info->param_remaps.push_back({ type_name, copy });
                            type_name = copy;
                        }

                        vd.define_local(type_name, param->name, false, nullptr,
                                                        (object_t *)(ast_node_t *)this);
                    }

                    if (!info->param_remaps.empty())
                        this->__delay(context, walk_step_t::pre_analysis);
                }

                // The types of the params of the lambda are checked before its body is analyzed.
                if (this->lambda_implicit)
                    this->__delay(context, walk_step_t::analysis, (void *)this->params);

                __super_t::on_walk(context, step, tag);

                // A partial method that has no implementation does nothing.
                if (__partial_empty && this->body == nullptr)
                {
                    this->body = __new_obj<method_body_t>(context.current_region());
                    this->body->push_back(__new_obj<return_statement_t>());
                }

                // The expression that is the body of a lambda.
                if (this->lambda_expression_node != nullptr)
                    this->lambda_expression_node->on_walk(context, step, tag);

                bool r = __walk_default(context);
                if (r)
                {
                    this->__delay(context, walk_step_t::analysis);

                    // The return type of a lambda is given by the statement that has it,
                    // in its analysis step.
                    if (this->is_lambda)
                        this->__delay(context, walk_step_t::post_analysis);

                    // The iterator is made when all the types are known.
                    if (this->iterator_info != nullptr)
                        this->__delay(context, walk_step_t::end);
                }

                context.pop();

                if (this->trait == method_trait_t::normal && !this->lambda_walk_inside)
                {
                    variable_defination_t vd(this->__context, context, (method_t *)this);
                    vd.define_method(this);
                }

                return r;
            }

            case walk_step_t::analysis:
                if (tag != nullptr)
                {
                    __fix_implicit_lambda(context);
                    return true;
                }

                return __walk_analysis(context);

            case walk_step_t::pre_analysis:
                __attach_extension(context);
                __remap_iterator_params();
                return true;

            case walk_step_t::post_analysis:
                __walk_lambda_analysis(context);
                return true;

            case walk_step_t::end:
                __walk_iterator_end(context);
                return true;

            default: return true;
        }
    }

    // Checks the extension method: the param "this" is the first, and the method is a static
    // method of a static class that is not generic.
    // A param of a lambda has no default value (a lambda has the params of its delegate type, it has no overloads to be called without them).
    void method_ast_node_t::__check_lambda_params()
    {
        if (!this->is_lambda || this->params == nullptr)
            return;

        for (param_t * param : *this->params)
        {
            if (param != nullptr && param->default_value != nullptr)
                this->__log(this, __c_t::lambda_param_default, param->name);
        }
    }

    void method_ast_node_t::__check_extension(ast_walk_context_t & context)
    {
        if (this->params == nullptr)
            return;

        for (size_t index = 1, count = this->params->size(); index < count; index++)
        {
            param_ast_node_t * param = dynamic_cast<param_ast_node_t *>((*this->params)[index]);
            if (param != nullptr && param->is_this)
                this->__log(param, __c_t::this_param_not_first);
        }

        if (!this->has_this_param())
            return;

        type_t * type = context.current_type();
        bool valid = this->is_static() && type != nullptr && type->this_gtype() == gtype_t::general
                        && ((general_type_t *)type)->is_static()
                        && !((general_type_t *)type)->is_generic();

        if (!valid)
        {
            this->__log(this, __c_t::extension_method_wrong_container);
            return;
        }

        // The attribute is written when the types are known.
        __extension_type = (general_type_t *)type;
        this->__delay(context, walk_step_t::pre_analysis);
    }

    // The types of the params of the method of the user are those of the generic params of the
    // method that does the work of an iterator.
    void method_ast_node_t::__remap_iterator_params()
    {
        iterator_info_t * info = (iterator_info_t *)this->iterator_info;
        if (info == nullptr || info->user_method == nullptr)
            return;

        for (auto & item : info->param_remaps)
        {
            item.second->type = __remap_generic_params(
                item.first->type, info->user_method->generic_params, this->generic_params
            );

            item.second->nullable = item.first->nullable;
        }
    }

    // Marks the extension method, its class and its assembly with the attribute
    // System.Runtime.CompilerServices.ExtensionAttribute, as .NET does: the extension methods
    // are found by the assemblies and the classes that have the attribute.
    void method_ast_node_t::__attach_extension(ast_walk_context_t & context)
    {
        general_type_t * extension_type = __get_xpool().get_extension_attribute_type();

        // The assembly System is compiled: its types are not known by the pool yet.
        if (extension_type == nullptr)
        {
            context.assembly.types.each_general_types([&](general_type_t * type) {
                if (extension_type == nullptr && type->name == __to_name(_T("ExtensionAttribute"))
                        && type->namespace_ != nullptr && type->namespace_->full_name != nullptr
                        && (string_t)*type->namespace_->full_name == _T("Runtime.CompilerServices"))
                {
                    extension_type = type;
                }
            });
        }

        if (extension_type == nullptr || __extension_type == nullptr)
            return;

        method_t * constructor = find_default_constructor(extension_type);
        if (constructor == nullptr)
            return;

        auto mark = [&](with_attributes_object_t * target, eobject_t * owner) {
            if (target->has_attribute(extension_type))
                return;

            attribute_t * attribute = __new_obj<attribute_t>();
            attribute->type_name    = __new_obj<type_name_t>((type_t *)extension_type);
            attribute->constructor  = constructor;

            if (owner != nullptr)
                attribute->set_owner(owner);

            if (target->attributes == nullptr)
                target->attributes = __new_obj<attributes_t>();

            target->attributes->push_back(attribute);
        };

        mark((method_t *)this, (method_t *)this);
        mark(__extension_type, __extension_type);
        mark(&context.assembly, nullptr);
    }

    // Walks the default step.
    bool method_ast_node_t::__walk_default(ast_walk_context_t & context)
    {
        type_t * type = context.current_type();
        if (type != nullptr && this->name == type->get_name()
                                && this->owner_type_name == nullptr)  // constructor
        {
            if (this->trait == method_trait_t::__default__)
            {
                if (this->decorate && this->decorate->is_static)
                    this->trait = method_trait_t::static_constructor;
                else
                    this->trait = method_trait_t::constructor;
            }
        }
        else
        {
            if (this->trait == method_trait_t::__default__)
                this->trait = method_trait_t::normal;

            this->__check_empty(this->type_name, this, __c_t::type_name_missing,
                _F(_T("method %1%"), _str(this->name))
            );
        }

        if (this->type_name != nullptr)
        {
            switch (this->trait)
            {
                case method_trait_t::constructor:
                    this->__log(this, __c_t::constructor_method_should_no_return_type,
                                                        _str(this->name));
                    break;

                case method_trait_t::static_constructor:
                    this->__log(this, __c_t::static_constructor_method_should_no_return_type,
                                                        _str(this->name));
                    break;

                case method_trait_t::destructor:
                    this->__log(this, __c_t::destructor_method_should_no_return_type,
                                                        _str(this->name));
                    break;

                default:
                    break;
            }
        }

        this->__check_empty(this->name, this, __c_t::name_empty, _T("method"));

        if (this->params && !this->params->empty())
        {
            variable_defination_t vd(this->__context, context, (method_t *)this);

            for (param_t * param : *this->params)
            {
                param_variable_t * variable = vd.define_param(param);

                // A param that a lambda may modify has the slot of its cell (it holds an object; the type is that of the cell).
                if (variable != nullptr && __shareable_param((method_t *)this, param->name) != nullptr)
                {
                    variable->cell_local = vd.define_local(
                        __new_obj<type_name_t>(__XPool.get_object_type()),
                        __to_name(_T("__cell_") + _str(param->name)), false, nullptr,
                        (object_t *)(ast_node_t *)this
                    );
                }

                // The state object of an iterator: the first param.
                if (this->iterator_info != nullptr && ((iterator_info_t *)this->iterator_info)->base == nullptr)
                    ((iterator_info_t *)this->iterator_info)->base = variable;
            }

            switch (this->trait)
            {
                case method_trait_t::static_constructor:
                    this->__log(this, __c_t::static_constructor_method_should_no_params,
                                                        _str(this->name));
                    break;

                case method_trait_t::destructor:
                    this->__log(this, __c_t::destructor_method_should_no_params,
                                                        _str(this->name));
                    break;

                default:
                    break;
            }
        }

        return true;
    }

    // The end of the method that does the work of an iterator: all the types are known. The
    // local variables are fields of the state object, the names of them are those fields, the
    // yield statements are the places where the method goes on at the next call:
    //     if (state == -1) return false;
    //     if (state == 1) goto label1; ...
    //     ... current = x; state = 1; return true; label1: ...
    //     state = -1; return false;
    // Makes the fields of the state object for the local variables, and gives each variable its field (it is done once).
    void method_ast_node_t::hoist_iterator_locals(ast_walk_context_t & context)
    {
        iterator_info_t * info = (iterator_info_t *)this->iterator_info;
        if (info == nullptr || info->hoisted_done)
            return;

        general_type_t * state = info->state_type;
        if (info->base == nullptr || state == nullptr || this->body == nullptr)
            return;

        info->hoisted_done = true;

        auto find_field = [&](name_t name) -> field_t * {
            for (field_t * field : state->fields)
            {
                if (field->name == name)
                    return field;
            }

            return nullptr;
        };

        // The state object of a generic method has the generic params, that are not those of this method: the fields are declared with
        // those of the state object, and the code uses the fields of the instance that has those of this method (State<T>).
        bool generic_state = state->params != nullptr && state->params->size() > 0 && this->generic_params != nullptr;
        type_t * state_instance = nullptr;

        auto code_field_of = [&](field_t * field) -> field_t * {
            if (!generic_state)
                return field;

            if (state_instance == nullptr)
            {
                type_collection_t args;
                for (generic_param_t * gp : *this->generic_params)
                    args.push_back((type_t *)gp);

                state_instance = __XPool.new_generic_type(state, args, state->host_type);
                context.commit_types();

                if (state_instance->this_gtype() == gtype_t::generic)
                    ((generic_type_t *)state_instance)->sync_template_fields();
            }

            analyze_member_args_t member_args(member_type_t::field, field->name);
            field_t * found = (field_t *)state_instance->get_member(member_args, true);
            return found != nullptr? found : field;
        };

        // (All the fields are made before the variables that use them: the fields of a generic object are known when it is made.)
        int index = 0;
        std::vector<std::pair<local_variable_t *, field_t *>> hoisted;

        for (local_variable_t * variable : info->locals)
        {
            if (variable->no_hoist)
                continue;

            field_t * field = find_field(variable->name);   // The params.
            if (field == nullptr)
            {
                field = __new_obj<field_t>();
                field->name = __to_name(__generated_name(_T("local"),
                    _F(_T("%1%_%2%"), ++index, _str(variable->name)), _str(state->name)));
                field->type_name = variable->type_name;

                if (generic_state && variable->type_name != nullptr)
                {
                    field->type_name = __new_obj<type_name_t>(__remap_generic_params(
                        variable->type_name->type, this->generic_params, state->params
                    ));
                }

                field->decorate = __new_obj<decorate_t>(decorate_value_t::public_);
                field->host_type = state;
                field->variable = __new_obj<field_variable_t>(field);

                state->append_member(field);
                this->__mark_generated(context, field, field);
            }

            hoisted.push_back({ variable, field });
        }

        for (auto & item : hoisted)
        {
            auto * variable = __new_obj<field_variable_t>(code_field_of(item.second));
            variable->hoist_base = info->base;
            item.first->hoisted = variable;
        }

        context.commit_types();
    }

    void method_ast_node_t::__walk_iterator_end(ast_walk_context_t & context)
    {
        typedef system_expression_t<binary_expression_t> __binary_t;

        iterator_info_t * info = (iterator_info_t *)this->iterator_info;
        general_type_t * state = info->state_type;

        if (info->base == nullptr || state == nullptr || this->body == nullptr)
            return;

        auto find_field = [&](name_t name) -> field_t * {
            for (field_t * field : state->fields)
            {
                if (field->name == name)
                    return field;
            }

            return nullptr;
        };

        // The state object of a generic method has the generic params, that are not those of this
        // method: the fields are declared with those of the state object, and the code uses the
        // fields of the state object that has those of this method (State<T>), like it uses the
        // fields of any generic object.
        bool generic_state = state->params != nullptr && state->params->size() > 0
                                && this->generic_params != nullptr;

        type_t * state_instance = nullptr;

        // The field of the state object that the code uses.
        auto code_field_of = [&](field_t * field) -> field_t * {
            if (!generic_state)
                return field;

            if (state_instance == nullptr)
            {
                type_collection_t args;
                for (generic_param_t * gp : *this->generic_params)
                    args.push_back((type_t *)gp);

                // The state is nested in the type that has the method: it is the host of the
                // instance (Box<U>.State<T>), the type itself is Box<U> in its own methods.
                type_t * host = state->host_type;

                state_instance = __XPool.new_generic_type(state, args, host);
                context.commit_types();

                // The fields that were made after it.
                if (state_instance->this_gtype() == gtype_t::generic)
                    ((generic_type_t *)state_instance)->sync_template_fields();
            }

            analyze_member_args_t member_args(member_type_t::field, field->name);
            field_t * found = (field_t *)state_instance->get_member(member_args, true);
            return found != nullptr? found : field;
        };

        // The variable of a field of the state object: the object is the first param.
        auto variable_of = [&](field_t * field) -> field_variable_t * {
            auto * variable = __new_obj<field_variable_t>(code_field_of(field));
            variable->hoist_base = info->base;
            return variable;
        };

        auto name_of = [&](field_t * field) -> expression_t * {
            return __new_obj<system_expression_t<name_expression_t>>(variable_of(field));
        };

        auto assign_of = [&](field_t * field, expression_t * value) -> expression_t * {
            expression_t * assign = __new_obj<__binary_t>(operator_t::assign,
                                                          name_of(field), value);
            walk_expression(this->__context, context, assign);
            return assign;
        };

        // The local variables are fields.
        hoist_iterator_locals(context);

        // The variables that have a cell (a lambda modifies them): the field of the cell is reached through the cell, and the slot that has the
        // cell is a field of the state object.
        for (local_variable_t * variable : info->locals)
        {
            if (variable->cell_value != nullptr && variable->cell_local != nullptr && variable->cell_local->hoisted != nullptr)
                variable->cell_value->hoist_base = variable->cell_local->hoisted;
        }

        // The names are the fields.
        for (name_expression_t * name_exp : info->refs)
        {
            if (name_exp->variable == nullptr
                    || name_exp->variable->this_type() != variable_type_t::local)
            {
                continue;
            }

            local_variable_t * variable = (local_variable_t *)name_exp->variable;
            if (variable->hoisted != nullptr)
                name_exp->variable = variable->hoisted;
        }

        // The delegates that are called.
        for (function_expression_t * call : info->calls)
        {
            variable_t * called = call->get_variable();

            // (A call before the declaration of the function is a call of its method: it has no delegate.)
            if (call->forward_local_call)
                continue;

            if (called != nullptr && called->this_type() == variable_type_t::local
                    && ((local_variable_t *)called)->hoisted != nullptr)
            {
                call->set_variable(((local_variable_t *)called)->hoisted);
            }
        }

        // The initial values are assigned to the fields.
        for (defination_statement_item_t * item : info->defs)
        {
            if (item->variable == nullptr || item->variable->hoisted == nullptr
                    || item->expression == nullptr)
            {
                continue;
            }

            expression_t * assign = __new_obj<__binary_t>(operator_t::assign,
                __new_obj<system_expression_t<name_expression_t>>(item->variable->hoisted),
                item->expression
            );

            walk_expression(this->__context, context, assign);
            item->hoist_assign = assign;
        }

        // The yield statements.
        field_t * state_field = find_field(__to_name(__generated_name(_T("state"), string_t(), _str(state->name))));
        field_t * current_field = find_field(__to_name(__generated_name(_T("current"), string_t(), _str(state->name))));

        // A state machine of a method that waits: the awaits and the returns are statements that suspend the method, or give
        // the value to the task. (The awaiter of each await is a field of the state object.)
        if (info->is_async)
        {
            typedef system_expression_t<name_expression_t> __name_t;

            field_t * builder_field = find_field(__to_name(__generated_name(_T("builder"), string_t(), _str(state->name))));
            field_t * cont_field = find_field(__to_name(__generated_name(_T("cont"), string_t(), _str(state->name))));
            if (state_field == nullptr || builder_field == nullptr || cont_field == nullptr)
                return;

            auto statement_of = [&](expression_t * exp) -> statement_t * {
                return __new_obj<expression_statement_t>(exp);
            };

            auto walk = [&](expression_t * exp) -> expression_t * {
                walk_expression(this->__context, context, exp);
                return exp;
            };

            auto call_of = [&](const char_t * call_name, std::vector<expression_t *> args) -> expression_t * {
                auto * function = __new_obj<system_expression_t<function_expression_t>>();
                function->set_namex(__new_obj<__name_t>(__to_name(call_name)));

                if (!args.empty())
                {
                    arguments_t * arguments = __new_obj<arguments_t>();
                    for (expression_t * arg_exp : args)
                    {
                        argument_t * argument = __new_obj<argument_t>();
                        argument->expression = arg_exp;
                        arguments->push_back(argument);
                    }

                    function->set_arguments(arguments);
                }

                return function;
            };

            auto member_of = [&](expression_t * target, expression_t * member) -> expression_t * {
                return __new_obj<__binary_t>(operator_t::member_point, target, member);
            };

            auto group_of = [&]() -> statement_group_t * {
                statement_group_t * group = __new_obj<statement_group_t>();
                group->variable_region = this->body->variable_region;
                return group;
            };

            string_t user_name = info->user_method != nullptr? string_t(_str(info->user_method->name)) : string_t();

            // The returns: task.SetResult(value); return;
            if (info->async_iterator && !info->returns.empty())
            {
                this->__log((ast_node_t *)this, __c_t::await_not_supported, user_name,
                                _T("an async iterator cannot have return (use yield break)"));
                info->returns.clear();
            }

            for (return_statement_t * ret : info->returns)
            {
                std::vector<expression_t *> args;
                if (ret->expression != nullptr)
                    args.push_back(ret->expression);

                statement_group_t * group = group_of();
                group->push_back(statement_of(walk(member_of(name_of(builder_field),
                                                             call_of(_T("SetResult"), args)))));
                group->push_back(__new_obj<return_statement_t>());

                ret->lowered = group;
            }

            // The fields of the awaiters (their types are known now).
            std::vector<std::pair<checked_expression_t *, field_t *>> awaiters;
            int awaiter_index = 0;

            for (checked_expression_t * aw : info->awaits)
            {
                // The await of an expression that is evaluated only sometimes would be made before the condition.
                bool conditional = false;
                for (expression_t * child = aw, * up = aw->parent; up != nullptr; child = up, up = up->parent)
                {
                    op_expression_base_t * op_exp = as<op_expression_base_t *>(up);
                    if (op_exp != nullptr && up->expression_count() == 2 && up->expression_at(1) == child)
                    {
                        const operator_property_t * property = op_exp->get_operator_property();
                        operator_t op = property != nullptr? property->op : operator_t::__default__;

                        if (op == operator_t::logic_and || op == operator_t::logic_or
                                || op == operator_t::null_coalescing)
                        {
                            conditional = true;
                        }
                    }

                    if (up->is_condition() && up->expression_at(0) != child)
                        conditional = true;
                }

                if (conditional)
                {
                    this->__log((ast_node_t *)this, __c_t::await_not_supported, user_name,
                                    _T("it is in an expression that does not always run (&&, ||, ??, ?:)"));
                    continue;
                }

                expression_t * chain = aw->expression();
                type_t * awaiter_type = nullptr;

                if (chain != nullptr && chain->expression_count() > 0 && chain->expression_at(0) != nullptr
                        && chain->expression_at(0)->walked)
                {
                    awaiter_type = chain->expression_at(0)->get_type();
                }

                if (awaiter_type == nullptr)
                    continue;

                field_t * field = __new_obj<field_t>();
                field->name = __to_name(__generated_name(_T("awaiter"),
                                                _F(_T("%1%"), ++awaiter_index), _str(state->name)));
                field->type_name = __XPool.to_type_name(awaiter_type);
                field->decorate = __new_obj<decorate_t>(decorate_value_t::public_);
                field->host_type = state;
                field->variable = __new_obj<field_variable_t>(field);

                state->append_member(field);
                this->__mark_generated(context, field, field);

                awaiters.push_back({ aw, field });
            }

            context.commit_types();

            iterator_dispatch_statement_t * dispatch = __new_obj<iterator_dispatch_statement_t>();
            int await_state = 0;

            for (auto & item : awaiters)
            {
                checked_expression_t * aw = item.first;
                field_t * field = item.second;

                expression_t * awaiter_exp = aw->expression()->expression_at(0);

                // awaiter = task.GetAwaiter();
                // if (awaiter.IsCompleted == false) { state = n; awaiter.OnCompleted(callback); return; }
                // ... the method goes on here (state n) ...
                // and the value of the await is awaiter.GetResult().
                expression_t * assign = walk(__new_obj<__binary_t>(operator_t::assign, name_of(field), awaiter_exp));

                expression_t * not_completed = walk(__new_obj<__binary_t>(operator_t::equal,
                    member_of(name_of(field), __new_obj<__name_t>(__to_name(_T("IsCompleted")))),
                    __to_value_expression(false)
                ));

                int32_t state_value = ++await_state;

                statement_group_t * suspend = group_of();
                suspend->push_back(statement_of(assign_of(state_field, __to_value_expression(state_value))));
                suspend->push_back(statement_of(walk(member_of(name_of(field),
                                        call_of(_T("OnCompleted"), { name_of(cont_field) })))));

                // The method returns, and goes on later: the finally blocks that it is in do not run.
                return_statement_t * suspend_return = __new_obj<return_statement_t>();
                suspend_return->suspend = true;
                suspend->push_back(suspend_return);

                statement_group_t * prepare = group_of();
                prepare->push_back(statement_of(assign));
                prepare->push_back(__new_obj<if_statement_t>(not_completed, suspend, nullptr));

                expression_t * value = walk(member_of(name_of(field), call_of(_T("GetResult"), {})));

                aw->await_prepare = (object_t *)prepare;
                aw->await_state = state_value;
                aw->set_expression(value);

                expression_t * condition = __new_obj<__binary_t>(operator_t::equal,
                    name_of(state_field), __to_value_expression(state_value)
                );

                walk(condition);

                dispatch->awaits.push_back(aw);
                dispatch->await_conditions.push_back(condition);
            }

            // The yield statements of an async iterator: the item is the current one, the task of MoveNextAsync ends with true, and
            // the method returns until the next call (state n); yield break ends it.
            if (info->async_iterator && current_field != nullptr)
            {
                for (yield_statement_t * yield : info->yields)
                {
                    statement_group_t * group = group_of();

                    if (yield->is_break)
                    {
                        group->push_back(statement_of(assign_of(state_field, __to_value_expression((int32_t)-1))));
                        group->push_back(statement_of(walk(member_of(name_of(builder_field),
                                                            call_of(_T("SetResult"), { __to_value_expression(false) })))));
                        group->push_back(__new_obj<return_statement_t>());
                    }
                    else
                    {
                        yield->state = ++await_state;

                        group->push_back(statement_of(assign_of(current_field, yield->expression)));
                        group->push_back(statement_of(assign_of(state_field, __to_value_expression((int32_t)yield->state))));
                        group->push_back(statement_of(walk(member_of(name_of(builder_field),
                                                            call_of(_T("SetResult"), { __to_value_expression(true) })))));

                        return_statement_t * suspend_return = __new_obj<return_statement_t>();
                        suspend_return->suspend = true;
                        group->push_back(suspend_return);

                        expression_t * condition = __new_obj<__binary_t>(operator_t::equal,
                            name_of(state_field), __to_value_expression((int32_t)yield->state)
                        );

                        walk(condition);

                        dispatch->yields.push_back(yield);
                        dispatch->conditions.push_back(condition);
                    }

                    yield->lowered = group;
                }
            }

            if (!dispatch->awaits.empty() || !dispatch->yields.empty())
                this->body->push_front((statement_t *)dispatch);

            context.commit_types();
            return;
        }

        if (state_field == nullptr || current_field == nullptr)
            return;

        auto value_of = [&](int32_t value) -> expression_t * {
            return __to_value_expression(value);
        };

        auto return_of = [&](bool value) -> statement_t * {
            return __new_obj<return_statement_t>(__to_value_expression(value));
        };

        auto statement_of = [&](expression_t * exp) -> statement_t * {
            return __new_obj<expression_statement_t>(exp);
        };

        iterator_dispatch_statement_t * dispatch = __new_obj<iterator_dispatch_statement_t>();
        int state_index = 0;

        for (yield_statement_t * yield : info->yields)
        {
            statement_group_t * group = __new_obj<statement_group_t>();
            group->variable_region = this->body->variable_region;

            if (yield->is_break)
            {
                group->push_back(statement_of(assign_of(state_field, value_of(-1))));
                group->push_back(return_of(false));
            }
            else
            {
                yield->state = ++state_index;

                group->push_back(statement_of(assign_of(current_field, yield->expression)));
                group->push_back(statement_of(assign_of(state_field, value_of(yield->state))));

                // The iterator goes on from here: the finally blocks that it is in do not run now.
                statement_t * suspend = return_of(true);
                ((return_statement_t *)suspend)->suspend = true;
                group->push_back(suspend);

                expression_t * condition = __new_obj<__binary_t>(operator_t::equal,
                    name_of(state_field), value_of(yield->state)
                );

                walk_expression(this->__context, context, condition);

                dispatch->yields.push_back(yield);
                dispatch->conditions.push_back(condition);
            }

            yield->lowered = group;
        }

        // if (state == -1) return false;
        expression_t * ended = __new_obj<__binary_t>(operator_t::equal,
            name_of(state_field), value_of(-1)
        );

        walk_expression(this->__context, context, ended);
        dispatch->end_check = __new_obj<if_statement_t>(ended, return_of(false), nullptr);

        this->body->push_front((statement_t *)dispatch);

        context.commit_types();
    }

    // The params of a lambda that has no types are the ones of the delegate, if it is not
    // converted to a delegate they have no types: they are objects, to analyze the body.
    void method_ast_node_t::__fix_implicit_lambda(ast_walk_context_t & context)
    {
        bool logged = false;

        for (param_t * param : *this->params)
        {
            if (param->type_name == nullptr
                    || param->type_name->type != uncertain_type_t::instance())
            {
                continue;
            }

            if (!logged)
            {
                this->__log(this->lambda_node, __c_t::lambda_type_undetermined);
                logged = true;
            }

            param->type_name->type = __XPool.get_object_type();
        }
    }

    // Walks the analysis step of the method of a lambda: the return type is known now, the body
    // of a lambda that is an expression is made.
    void method_ast_node_t::__walk_lambda_analysis(ast_walk_context_t & context)
    {
        // A block that returns only null: its type is object.
        if (this->lambda_return_inferred && this->type_name != nullptr
                && is_null(this->type_name->type))
        {
            this->type_name->type = __XPool.get_object_type();
            if (this->variable != nullptr)
                this->variable->reset_type();
        }

        type_t * return_type = this->type_name != nullptr? this->type_name->type : nullptr;
        if (return_type == nullptr || return_type == uncertain_type_t::instance())
        {
            // The type of the body, an expression, or void for a block that returns no value.
            type_t * inferred = nullptr;

            if (this->lambda_expression != nullptr)
            {
                if (!this->lambda_expression->walked)
                    walk_expression(this->__context, context, this->lambda_expression);

                // The type of null is object.
                inferred = this->lambda_expression->get_type();
                if (inferred != nullptr && is_null(inferred))
                    inferred = __XPool.get_object_type();

                if (inferred == uncertain_type_t::instance())
                    inferred = nullptr;
            }
            else if (this->lambda_no_value)
            {
                inferred = __XPool.get_internal_type(vtype_t::void_);
            }

            if (inferred != nullptr)
            {
                return_type = this->type_name->type = inferred;
                if (this->variable != nullptr)
                    this->variable->reset_type();
            }
            else
            {
                this->__log(this->lambda_node, __c_t::lambda_type_undetermined);

                return_type = __XPool.get_internal_type(vtype_t::void_);
                this->type_name->type = return_type;
            }
        }

        if (this->lambda_expression == nullptr)
            return;

        expression_t * exp = this->lambda_expression;
        if (!exp->walked)
            walk_expression(this->__context, context, exp);

        method_body_t * body = __new_obj<method_body_t>(context.current_region());

        if (is_void_type(return_type))
        {
            body->statements.push_back(__new_obj<expression_statement_t>(exp));
            body->statements.push_back(__new_obj<return_statement_t>());
        }
        else
        {
            // => ref x : the lambda returns System.Ref<T> (the delegate returns ref T), and only such a lambda is written with ref.
            type_t * ref_element = ref_element_type(return_type);
            if ((ref_element != nullptr) != this->lambda_ref_body)
                this->__log(this->lambda_node, __c_t::method_ref_return_mismatch, (method_t *)this);

            type_t * type = exp->get_type();
            type_t * expected = ref_element != nullptr? ref_element : return_type;
            if (type == nullptr || (!is_type_compatible(type, expected)
                                    && !is_constant_compatible(exp, expected)))
            {
                this->__log(this->lambda_node, __c_t::method_incompatible_return_value,
                                                                    (method_t *)this);
            }

            statement_t * ret = __new_obj<return_statement_t>(exp);
            if (ref_element != nullptr)
                mark_ref_return(static_cast<return_statement_t *>(ret));

            body->statements.push_back(ret);
        }

        this->body = body;
    }

    // Walks the analysis step.
    bool method_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        // The condition on the values of the generic params that are constants (where N >= 0), kept in the assembly.
        if (this->constraints != nullptr)
            __value_constraint_of(this->__context, context, (method_t *)this);

        // Construct, static constructor, destructor.
        switch (this->trait)
        {
            case method_trait_t::static_constructor:
                __method_utils_t(__context, context).revise_static_constructor(*this);
                break;

            case method_trait_t::constructor:
                __method_utils_t(__context, context).revise_constructor(*this,
                    __to_eobject<arguments_t *>(__base_ctor_args__),
                    this->child_at(__base_ctor_args__), __ctor_this
                );
                break;

            case method_trait_t::destructor:
                break;

            default:
                break;
        }

        // Check duplicated.
        if (this->relation_member == nullptr)
            this->__check_member(context.current_type(), (method_t *)this, __name_el);

        // Check constraints.
        if (this->constraints != nullptr && this->constraints->size() > 0)
            __check_generic_template_constraints(this->__context, this, this);

        // A conversion operator: public and static, one parameter, from or to the containing type.
        if (__is_conversion)
        {
            type_t * host_type = context.current_type();

            // The members of an interface are public, its conversions are static abstract (or virtual).
            if (!this->is_static() || (!this->is_public() && !(host_type != nullptr && is_interface(host_type))))
                this->__log(this, __c_t::operator_overload_prototype_error);

            if (this->param_count() != 1)
            {
                this->__log(this, __c_t::conversion_wrong_param_count);
            }
            else
            {
                type_t * from_type = this->params->at(0)->get_type();
                type_t * to_type = ((__w_t<method_t> *)this)->get_type();

                // In an interface, a generic param (TSelf) is the type that implements it.
                bool in_interface = host_type != nullptr && is_interface(host_type);

                auto is_host = [&](type_t * type) {
                    return type == host_type
                        || (type != nullptr && type->this_gtype() == gtype_t::generic
                                && ((generic_type_t *)type)->template_ == host_type)
                        || (in_interface && type != nullptr && is_generic_param(type));
                };

                if (!is_host(from_type) && !is_host(to_type))
                    this->__log(this, __c_t::conversion_wrong_containing_type);
            }

            return true;
        }

        // Operator overload, checks prototype.
        if (__op_property == nullptr)
            return true;

        // The members of an interface are public, its operators are static abstract (or virtual).
        type_t * host_type = context.current_type();
        bool in_interface = host_type != nullptr && is_interface(host_type);

        // operator +=: an instance method, one parameter, returns nothing.
        if (is_compound_assign_operator(__op_property->op))
        {
            type_t * ret = ((__w_t<method_t> *)this)->get_type();
            if (this->is_static() || (!this->is_public() && !in_interface) || this->param_count() != 1
                    || (ret != nullptr && !is_void_type(ret)))
                this->__log(this, __c_t::compound_operator_prototype_error, __op_property->op);

            return true;
        }

        if (!this->is_static() || (!this->is_public() && !in_interface))
            this->__log(this, __c_t::operator_overload_prototype_error);

        if (this->param_count() != __op_property->arity)
        {
            this->__log(this, (__op_property->arity == 1)?
                    __c_t::unitary_operator_overload_wrong_param_count :
                    __c_t::binary_operator_overload_wrong_param_count, __op_property->op
            );
        }

        // One of the parameters is the containing type, or in an interface, a generic param
        // (TSelf) that is the type that implements it.
        // In a generic type, it is the type made of the generic params of the type (List<T>).
        bool has_containing_type = al::any_of(*this->params, [&](param_t * param) {
            type_t * param_type = param->get_type();
            return param_type == context.current_type()
                || (param_type != nullptr && param_type->this_gtype() == gtype_t::generic
                        && ((generic_type_t *)param_type)->template_ == context.current_type())
                || (in_interface && param_type != nullptr && is_generic_param(param_type));
        });

        if (!has_containing_type)
        {
            this->__log(this, (__op_property->arity == 1)?
                    __c_t::unitary_operator_overload_wrong_containing_type :
                    __c_t::binary_operator_overload_wrong_containing_type, __op_property->op
            );
        }

        type_t * return_type = ((__w_t<method_t> *)this)->get_type();
        if (return_type == nullptr || is_void_type(return_type))
        {
            this->__log(this, __c_t::operator_overload_cannot_return_void);
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // property

    // Sets name.
    void property_ast_node_t::set_name(name_t name, __el_t * el)
    {
        __name_el = el;

        this->__assign_name(this->name, name, el, _T("property"));
    }

    // Commits this node.
    void property_ast_node_t::on_commit()
    {
        this->type_name  = __to_eobject<type_name_t *>(__type_name__);
        this->decorate   = __to_eobject<decorate_t *>(__decorate__);
        this->get_method = __to_eobject<method_t *>(__get_method__);
        this->set_method = __to_eobject<method_t *>(__set_method__);
        this->params     = __to_eobject<params_t *>(__params__);
        this->owner_type_name = __to_eobject<type_name_t *>(__owner_type_name__);
        this->attributes = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                            (property_t *)this);

        __initializer = __to_eobject<expression_t *>(__initializer__);

        // An indexer is named Item before the type collects its members (they are found by the name: an indexer that overrides another
        // finds it).
        if (this->name.empty() && this->params != nullptr)
            this->name = __XPool.to_name(PropertyIndexName);
    }

    // Returns this eobject.
    property_t * property_ast_node_t::to_eobject()
    {
        return this;
    }

    // Appends method.
    bool __append_member(ast_context_t & cctx, ast_walk_context_t & wctx, member_t * member)
    {
        type_t * type = wctx.current_type();
        if (type == nullptr || type->this_gtype() != gtype_t::general)
        {
            ast_log(cctx, member, __c_t::type_undetermind, member);
            return false;
        }

        ((general_type_t *)type)->append_member(member);
        return true;
    }

    // Walk this node.
    bool property_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (step == (int)walk_step_t::default_ && doc_collecting())
            doc_note_member(static_cast<property_t *>(this), this->get_code_unit());

        if (step == (int)walk_step_t::default_ && symbol_query_enabled())
            symbol_query_define(static_cast<property_t *>(this), this->get_code_unit(), this->name);

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                if (__walk_default(context, step, tag))
                {
                    this->__delay(context, walk_step_t::analysis);
                    return true;
                }

                return false;

            case walk_step_t::analysis:
                return __walk_analysis(context);

            default: return true;
        }
    }

    // Walks default step.
    bool property_ast_node_t::__walk_default(ast_walk_context_t & context, int step, void * tag)
    {
        bool has_error = false;

        if (!this->name.empty())
        {
            if (this->params != nullptr && this->name != __XPool.to_name(PropertyIndexName))
            {
                has_error = true;
                this->__log(this->child_at(__params__), __c_t::unexpected_params, "property");
            }
        }
        else
        {
            if (this->params == nullptr)
            {
                has_error = true;
                this->__log(this, __c_t::name_empty, _T("property"));
            }
            else
            {
                this->name = __XPool.to_name(PropertyIndexName);
            }
        }

        this->__append_default_methods(context);

        if (!has_error)
        {
            variable_region_t * region = context.current_region();

            variable_defination_t vd(this->__context, context, (property_t *)this);
            vd.define_property(this);
        }

        context.push(this->to_eobject());
        __super_t::on_walk(context, step, tag);
        context.pop();

        return true;
    }

    // Append default methods for get/set methods.
    void property_ast_node_t::__append_default_methods(ast_walk_context_t & context)
    {
        type_t * type = context.current_type();
        _A(type != nullptr);

        if (this->get_method != nullptr)
        {
            this->get_method->name      = __to_method_name(_T("get"));
            // The getter of a ref property returns System.Ref<T> (the node of the getter has the type name).
            if (!this->is_ref || this->get_method->type_name == nullptr)
                this->get_method->type_name = this->type_name;

            this->get_method->decorate  = this->decorate;
            this->get_method->params    = this->params;
            this->get_method->relation_member = this;
            this->get_method->owner_type_name = this->owner_type_name;

            __append_member(this->__context, context, this->get_method);
        }

        param_t * value_param = nullptr;
        xpool_t & xpool = __get_xpool();

        if (this->set_method != nullptr)
        {
            this->set_method->name      = __to_method_name(_T("set"));
            this->set_method->type_name = xpool.to_type_name(xpool.get_void_type());
            this->set_method->decorate  = this->decorate;
            this->set_method->relation_member = this;
            this->set_method->owner_type_name = this->owner_type_name;

            params_t * params = __new_obj<params_t>();

            if (this->params != nullptr)
                al::copy(*this->params, std::back_inserter(*params));

            value_param = __new_obj<param_t>(this->type_name, __to_name(_T("value")));
            params->push_back(value_param);

            this->set_method->params = params;
            __append_member(this->__context, context, this->set_method);
        }

        // The accessors of a property that the compiler makes (the one of an iterator).
        if (__has_generated_attribute(this->attributes))
        {
            if (this->get_method != nullptr)
                this->__mark_generated(context, this->get_method, this->get_method);

            if (this->set_method != nullptr)
                this->__mark_generated(context, this->set_method, this->set_method);
        }

        if (type->this_ttype() != ttype_t::interface_ && !this->is_abstract())
            __generate_ignored_method_bodies(context, value_param);
    }

    // Walks analysis step.
    bool property_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        // An indexer has no name in the code: the position is that of the property.
        code_element_t * el = __name_el != nullptr? (code_element_t *)__name_el
                                                   : (code_element_t *)(ast_node_t *)this;

        this->__check_member(context.current_type(), (property_t *)this, el);

        // A lambda is converted to the delegate that the property is of: Func<Int32> F { get; set; } = () => 1;
        if (__initializer != nullptr)
            bind_lambda_to_type(__initializer, to_type(this->type_name));

        return true;
    }

    // Generates ignored method bodies.
    void property_ast_node_t::__generate_ignored_method_bodies(ast_walk_context_t & context,
                                                               param_t * value_param)
    {
        #define __AccessorEmpty(name)                                                   \
            (this->name##_method == nullptr)

        #define __BodyEmpty(name)                                                       \
            (this->name##_method->body == nullptr)

        #define __BodyIgnored(name)                                                     \
            (!__AccessorEmpty(name) && __BodyEmpty(name))

        if (__AccessorEmpty(get) && __AccessorEmpty(set))
        {
            this->__log(this, __c_t::property_accessor_missing, (property_t *)this);
            return;
        }

        if (!__AccessorEmpty(get) && !__AccessorEmpty(set))
        {
            if (__BodyEmpty(get) != __BodyEmpty(set))
            {
                this->__log(this, __c_t::property_method_body_missing,
                    __BodyEmpty(set)? _T("set") : _T("get")
                );

                return;
            }
        }

        if (!__BodyIgnored(get) && !__BodyIgnored(set))
        {
            if (__initializer != nullptr)
                this->__log(this, __c_t::property_initializer_not_auto, (property_t *)this);

            return;
        }

        if (this->attributes != nullptr && __generate_bit_field(context, value_param))
            return;

        // Appends a field for the property.
        field_t * field = __new_obj<field_t>();
        field->type_name = this->type_name;

        // int Number { get; set; } = 5; : the field has the value.
        field->init_value = __initializer;
        field->name = __to_name(__generated_name(_T("backing"), _str(this->name),
                                    ((general_type_t *)context.current_type())->to_full_name()));

        decorate_value_t dv = decorate_value_t::default_value;
        dv.is_static = this->is_static();
        dv.access = access_value_t::private_;

        field->decorate = __new_obj<decorate_t>(dv);

        __append_member(this->__context, context, field);

        // What the compiler makes: the field and the accessors, and the property.
        this->__mark_generated(context, field, field);
        this->__mark_generated(context, (property_t *)this, (property_t *)this);

        if (this->get_method != nullptr)
            this->__mark_generated(context, this->get_method, this->get_method);

        if (this->set_method != nullptr)
            this->__mark_generated(context, this->set_method, this->set_method);

        // Appends get method body.
        if (__BodyIgnored(get))
        {
            statement_t * statement = __new_obj<return_statement_t>(
                __new_field_expression(field)
            );

            this->get_method->body = __new_obj<method_body_t>(context.current_region());
            this->get_method->body->push_back(statement);
        }

        if (__BodyIgnored(set))
        {
            _A(value_param != nullptr);

            method_body_t * body = __new_obj<method_body_t>(std::initializer_list<statement_t *>{

                // Assign value.
                __new_expression_statement<binary_expression_t>(
                    operator_t::assign,
                    __new_field_expression(field), __new_param_expression(value_param)
                ),

                // Returns.
                __new_obj<return_statement_t>()

            }, context.current_region());

            this->set_method->body = body;
        }

        #undef __AccessorEmpty
        #undef __BodyEmpty
        #undef __BodyIgnored
    }

    // [BitField("bits", 3, 2)] Int32 Mode { get; set; }: the property is the 2 bits of the field `bits` that start at the bit 3. The language `layout` (and a
    // program that arranges the bits by itself) gives the field and the places; here the accessors are made:
    //
    //   get:  (T)((((Int64)(((UInt64)bits >> shift) & mask)) ^ sign) - sign)        sign is 1 << (width - 1) for a type that has a sign, 0 for the others
    //   set:  bits = (S)(((UInt64)bits & ~(mask << shift)) | (((UInt64)value & mask) << shift))
    //
    // (T is the type of the property and S the one of the field). The field has the rest of the bits, and the property has no field of its own.
    bool property_ast_node_t::__generate_bit_field(ast_walk_context_t & context, param_t * value_param)
    {
        attribute_t * bit_attribute = nullptr;
        for (attribute_t * attribute : *this->attributes)
        {
            if (attribute->type_name == nullptr)
                continue;

            string_t text = _str(attribute->type_name);
            if (text == _T("BitField") || text == _T("BitFieldAttribute") || text.size() > 9 && text.compare(text.size() - 9, 9, _T(".BitField")) == 0
                    || text.size() > 18 && text.compare(text.size() - 18, 18, _T(".BitFieldAttribute")) == 0)
                bit_attribute = attribute;
        }

        if (bit_attribute == nullptr)
            return false;

        // The arguments: the name of the field, the first bit and the number of bits.
        string_t storage_name;
        int64_t shift = -1, width = -1;
        {
            size_t index = 0;
            if (bit_attribute->arguments != nullptr)
            {
                for (argument_t * argument : *bit_attribute->arguments)
                {
                    if (argument->expression == nullptr)
                        continue;

                    try
                    {
                        cvalue_t value = argument->expression->execute();
                        if (index == 0 && value.value_type == cvalue_type_t::string)
                            storage_name = string_t(value.string, value.get_string_length());
                        else if (index == 1 && value.value_type == cvalue_type_t::number)
                            shift = (int64_t)value.number;
                        else if (index == 2 && value.value_type == cvalue_type_t::number)
                            width = (int64_t)value.number;
                    }
                    catch (const error_t &)
                    {
                    }

                    index++;
                }
            }
        }

        type_t * host = context.current_type();
        field_t * storage = nullptr;

        if (!storage_name.empty() && host != nullptr)
        {
            analyze_member_args_t member_args(member_type_t::field, __to_name(storage_name));
            storage = dynamic_cast<field_t *>(host->get_member(member_args));
        }

        if (storage == nullptr || storage->is_static() || shift < 0 || width < 1 || width > 64 || shift + width > 64
                || this->get_method == nullptr || this->set_method == nullptr || this->is_static())
        {
            this->__log(this, __c_t::bit_field_invalid, (property_t *)this);
            return true;
        }

        uint64_t mask = width == 64? ~(uint64_t)0 : (((uint64_t)1 << width) - 1);

        // The type of the property decides the sign: the signed integers read the bits with their sign.
        string_t type_text = _str(this->type_name);
        {
            string_t compact;
            for (char_t c : type_text)
                compact += (c >= _T('A') && c <= _T('Z'))? (char_t)(c - _T('A') + _T('a')) : c;

            size_t dot = compact.rfind(_T('.'));
            if (dot != string_t::npos)
                compact = compact.substr(dot + 1);

            type_text = compact;
        }

        bool signed_type = type_text == _T("int8") || type_text == _T("int16") || type_text == _T("int32") || type_text == _T("int64")
            || type_text == _T("sbyte") || type_text == _T("short") || type_text == _T("int") || type_text == _T("long");

        bool unsigned_type = type_text == _T("uint8") || type_text == _T("uint16") || type_text == _T("uint32") || type_text == _T("uint64")
            || type_text == _T("byte") || type_text == _T("ushort") || type_text == _T("uint") || type_text == _T("ulong");

        if (!signed_type && !unsigned_type && type_text != _T("boolean") && type_text != _T("bool"))
        {
            this->__log(this, __c_t::bit_field_invalid, (property_t *)this);
            return true;
        }

        // The bits are in the type: Byte x : 9 is not.
        {
            int64_t type_bits = 64;
            if (type_text == _T("int8") || type_text == _T("uint8") || type_text == _T("sbyte") || type_text == _T("byte") || type_text == _T("boolean") || type_text == _T("bool"))
                type_bits = 8;
            else if (type_text == _T("int16") || type_text == _T("uint16") || type_text == _T("short") || type_text == _T("ushort"))
                type_bits = 16;
            else if (type_text == _T("int32") || type_text == _T("uint32") || type_text == _T("int") || type_text == _T("uint"))
                type_bits = 32;

            if (width > type_bits)
            {
                this->__log(this, __c_t::bit_field_invalid, (property_t *)this);
                return true;
            }
        }

        xpool_t & xpool = __get_xpool();
        type_name_t * u64_name = xpool.to_type_name(xpool.get_internal_type(vtype_t::uint64_));
        type_name_t * i64_name = xpool.to_type_name(xpool.get_internal_type(vtype_t::int64_));

        auto number = [this](uint64_t value) -> expression_t * {
            return __new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(value));
        };

        auto number64 = [this](int64_t value) -> expression_t * {
            return __new_obj<system_expression_t<cvalue_expression_t>>(__new_obj<cvalue_t>(value));
        };

        auto cast = [this](type_name_t * type_name, expression_t * exp) -> expression_t * {
            return __new_system_expression<type_cast_expression_t>(type_name, exp);
        };

        auto binary = [this](operator_t op, expression_t * exp1, expression_t * exp2) -> expression_t * {
            return __new_system_expression<binary_expression_t>(op, exp1, exp2);
        };

        // The bits of the field as a UInt64.
        auto bits_of_field = [&]() -> expression_t * {
            return cast(u64_name, __new_field_expression(storage));
        };

        // get
        {
            expression_t * value = binary(operator_t::bit_and, binary(operator_t::right_shift, bits_of_field(), number((uint64_t)shift)), number(mask));

            if (signed_type)
            {
                int64_t sign = (int64_t)((uint64_t)1 << (width - 1));
                value = cast(i64_name, value);
                value = binary(operator_t::sub, binary(operator_t::bit_xor, value, number64(sign)), number64(sign));
            }

            this->get_method->body = __new_obj<method_body_t>(context.current_region());
            this->get_method->body->push_back(__new_obj<return_statement_t>(cast(this->type_name, value)));
        }

        // set
        {
            _A(value_param != nullptr);

            expression_t * kept = binary(operator_t::bit_and, bits_of_field(), number(~(mask << shift)));
            expression_t * put = binary(operator_t::left_shift,
                binary(operator_t::bit_and, cast(u64_name, __new_param_expression(value_param)), number(mask)),
                number((uint64_t)shift)
            );

            expression_t * all = cast(storage->type_name, binary(operator_t::bit_or, kept, put));

            this->set_method->body = __new_obj<method_body_t>(std::initializer_list<statement_t *>{

                __new_expression_statement<binary_expression_t>(operator_t::assign, __new_field_expression(storage), all),
                __new_obj<return_statement_t>()

            }, context.current_region());
        }

        this->__mark_generated(context, (property_t *)this, (property_t *)this);
        this->__mark_generated(context, this->get_method, this->get_method);
        this->__mark_generated(context, this->set_method, this->set_method);
        return true;
    }

    // Gets get/set method name.
    name_t property_ast_node_t::__to_method_name(const char_t * prefix)
    {
        if (this->name != name_t::null)
            return __to_name(_F(_T("%1%_%2%"), prefix, this->name));

        return __to_name(_F(_T("%1%_Item"), prefix));
    }

    ////////// ////////// ////////// ////////// //////////
    // event

    // Sets name.
    void event_ast_node_t::set_name(name_t name, __el_t * el)
    {
        __name_el = el;
        this->__assign_name(this->name, name, el, _T("event"));
    }

    // Commits this node.
    void event_ast_node_t::on_commit()
    {
        this->type_name       = __to_eobject<type_name_t *>(__type_name__);
        this->decorate        = __to_eobject<decorate_t *>(__decorate__);
        this->add_method      = __to_eobject<method_t *>(__add_method__);
        this->remove_method   = __to_eobject<method_t *>(__remove_method__);
        this->raise_method    = __to_eobject<method_t *>(__raise_method__);
        this->owner_type_name = __to_eobject<type_name_t *>(__owner_type_name__);
        this->attributes      = __to_eobject_with_owner<attributes_t *>(__attributes__,
                                                                (event_t *)this);
    }

    // Returns this eobject.
    event_t * event_ast_node_t::to_eobject()
    {
        return this;
    }

    // Walks this node.
    bool event_ast_node_t::on_walk(ast_walk_context_t & context, int step, void * tag)
    {
        if (step == (int)walk_step_t::default_ && doc_collecting())
            doc_note_member(static_cast<event_t *>(this), this->get_code_unit());

        if (step == (int)walk_step_t::default_ && symbol_query_enabled())
            symbol_query_define(static_cast<event_t *>(this), this->get_code_unit(), this->name);

        switch ((walk_step_t)step)
        {
            case walk_step_t::default_:
                if (__walk_default(context, step, tag))
                {
                    this->__delay(context, walk_step_t::confirm);
                    this->__delay(context, walk_step_t::analysis);
                    return true;
                }

                return false;

            case walk_step_t::confirm:
                return __walk_confirm(context);

            case walk_step_t::analysis:
                return __walk_analysis(context);

            default: return true;
        }
    }

    // Makes the add and remove methods of an event that has no accessors, and the field that keeps
    // the handlers: `event Handler Changed;` is a field of the list of the handlers, add_Changed
    // and remove_Changed. The accessors of an abstract event, and of an event of an interface, have
    // no body and no field.
    void event_ast_node_t::__make_default_accessors(ast_walk_context_t & context,
                                                    bool abstract_accessors)
    {
        xpool_t & xpool = __get_xpool();

        decorate_value_t dv = decorate_value_t::default_value;
        dv.is_static = this->is_static();
        dv.access = access_value_t::private_;

        if (!abstract_accessors)
        {
            // The type of the field is that of the handlers of the type of the event: it is made
            // when the type of the event is known.
            __list_type_name = __new_obj<type_name_t>();

            this->field = __new_obj<field_t>();
            this->field->type_name = __list_type_name;
            this->field->name = __to_name(__generated_name(_T("backing"), _str(this->name),
                                    ((general_type_t *)context.current_type())->to_full_name()));
            this->field->decorate = __new_obj<decorate_t>(dv);
            this->field->variable = __new_obj<field_variable_t>(this->field);

            __append_member(this->__context, context, this->field);
            this->__mark_generated(context, this->field, this->field);
        }

        __value_param = __new_obj<param_t>(this->type_name, __to_name(_T("value")));

        auto make_method = [&](const char_t * prefix, operator_t op) {
            method_t * method = __new_obj<method_t>();

            method->name            = __to_name(_F(_T("%1%_%2%"), prefix, this->name));
            method->type_name       = xpool.to_type_name(xpool.get_void_type());
            method->decorate        = this->decorate;
            method->relation_member = this;
            method->owner_type_name = this->owner_type_name;

            params_t * params = __new_obj<params_t>();
            params->push_back(__value_param);
            method->params = params;

            if (!abstract_accessors)
            {
                // field = field + value;  field = field - value;
                expression_statement_t * statement = (expression_statement_t *)
                    __new_expression_statement<binary_expression_t>(
                        operator_t::assign,
                        __new_field_expression(this->field),
                        __new_system_expression<binary_expression_t>(op,
                            __new_field_expression(this->field),
                            __new_param_expression(__value_param)
                        )
                    );

                (op == operator_t::add? __add_expression : __remove_expression) = statement->expression;

                method->body = __new_obj<method_body_t>(std::initializer_list<statement_t *>{
                    statement, __new_obj<return_statement_t>()
                }, context.current_region());
            }

            __append_member(this->__context, context, method);

            if (!abstract_accessors)
                this->__mark_generated(context, method, method);

            return method;
        };

        this->add_method    = make_method(_T("add"), operator_t::add);
        this->remove_method = make_method(_T("remove"), operator_t::sub);

        if (abstract_accessors)
            return;

        // The raise method: its params and its body are made when the type is known.
        __return_type_name = __new_obj<type_name_t>();
        __default_raise = true;

        decorate_value_t raise_dv = decorate_value_t::default_value;
        raise_dv.is_static = this->is_static();
        raise_dv.access = access_value_t::private_;

        method_t * raise = __new_obj<method_t>();
        raise->name            = __to_name(_F(_T("raise_%1%"), this->name));
        raise->type_name       = __return_type_name;
        raise->decorate        = __new_obj<decorate_t>(raise_dv);
        raise->relation_member = this;
        raise->params          = __new_obj<params_t>();

        this->raise_method = raise;
        __append_member(this->__context, context, raise);
        this->__mark_generated(context, raise, raise);
    }

    // Makes the body of the raise method that an event that has no accessors has: the handlers are
    // called if there is any, the result is the one of the last of them.
    void event_ast_node_t::__make_default_raise(generic_type_t * delegate_type)
    {
        xpool_t & xpool = __get_xpool();
        method_t * raise = this->raise_method;

        // The params: those of the delegate.
        arguments_t * arguments = __new_obj<arguments_t>();
        for (size_t k = 1, count = delegate_type->args.size(); k < count; k++)
        {
            param_t * param = __new_obj<param_t>(
                xpool.to_type_name(delegate_type->type_at(k)), __to_name(_F(_T("arg%1%"), k - 1))
            );

            raise->params->push_back(param);

            argument_t * argument = __new_obj<argument_t>();
            argument->expression = __new_param_expression(param);
            arguments->push_back(argument);
        }

        type_t * return_type = delegate_type->type_at(0);

        auto * call = __new_system_expression<function_expression_t>();
        call->set_variable(this->field->variable);
        call->set_arguments(arguments);

        // if (field != null) [return] field(args);
        statement_t * call_statement;
        if (is_void_type(return_type))
            call_statement = __new_obj<expression_statement_t>(call);
        else
            call_statement = __new_obj<return_statement_t>(call);

        statement_t * check = __new_obj<if_statement_t>(
            __new_system_expression<binary_expression_t>(
                operator_t::not_equal, __new_field_expression(this->field),
                __to_value_expression(nullptr)
            ),
            call_statement, nullptr
        );

        raise->body = __new_obj<method_body_t>(__region);
        raise->body->push_back(check);

        if (is_void_type(return_type))
        {
            raise->body->push_back(__new_obj<return_statement_t>());
        }
        else
        {
            raise->body->push_back(__new_obj<return_statement_t>(
                __new_system_expression<default_value_expression_t>(__return_type_name)
            ));
        }
    }

    // Walks default step.
    bool event_ast_node_t::__walk_default(ast_walk_context_t & context, int step, void * tag)
    {
        this->__check_name_empty(this->name, _T("event"));

        type_t * host_type = context.current_type();
        bool in_interface = host_type != nullptr && host_type->this_ttype() == ttype_t::interface_;

        __region = context.current_region();

        bool custom = this->add_method != nullptr || this->remove_method != nullptr
                                                  || this->raise_method != nullptr;

        if (custom)
        {
            if (this->add_method == nullptr)
                this->__log(this, __c_t::event_accessor_missing, this->name, _T("add"));
            else if (this->remove_method == nullptr)
                this->__log(this, __c_t::event_accessor_missing, this->name, _T("remove"));

            if (this->raise_method != nullptr && in_interface)
            {
                this->__log(this, __c_t::event_raise_not_valid, this->name,
                                                    _T("the events of an interface are only added and removed"));
            }
        }
        else
        {
            __make_default_accessors(context, in_interface || this->is_abstract());
        }

        xpool_t & xpool = __get_xpool();

        if (custom)
        {
            __value_param = __new_obj<param_t>(this->type_name, __to_name(_T("value")));

            method_t * accessors[] = { this->add_method, this->remove_method };
            const char_t * prefixes[] = { _T("add"), _T("remove") };

            for (int k = 0; k < 2; k++)
            {
                method_t * method = accessors[k];
                if (method == nullptr)
                    continue;

                method->name = __to_name(_F(_T("%1%_%2%"), prefixes[k], this->name));
                method->type_name = xpool.to_type_name(xpool.get_void_type());
                method->relation_member = this;
                method->owner_type_name = this->owner_type_name;

                if (method->decorate == nullptr)
                    method->decorate = this->decorate;

                params_t * params = __new_obj<params_t>();
                params->push_back(__value_param);
                method->params = params;

                __append_member(this->__context, context, method);
            }

            // The raise method: the type that it returns is that of the delegate.
            if (this->raise_method != nullptr)
            {
                __return_type_name = __new_obj<type_name_t>();

                this->raise_method->name = __to_name(_F(_T("raise_%1%"), this->name));
                this->raise_method->type_name = __return_type_name;
                this->raise_method->relation_member = this;
                this->raise_method->owner_type_name = this->owner_type_name;

                if (this->raise_method->decorate == nullptr)
                    this->raise_method->decorate = this->decorate;

                if (this->raise_method->params == nullptr)
                    this->raise_method->params = __new_obj<params_t>();

                __append_member(this->__context, context, this->raise_method);
            }
        }

        // The variable of the event, that the code names.
        if (!this->name.empty())
        {
            variable_defination_t vd(this->__context, context, (event_t *)this);
            vd.define_event(this);
        }

        context.push(this->to_eobject());
        __super_t::on_walk(context, step, tag);
        context.pop();

        return true;
    }

    // Walks confirm step: the type of the event is known, before the types that are made of
    // the generic types are committed.
    bool event_ast_node_t::__walk_confirm(ast_walk_context_t & context)
    {
        xpool_t & xpool = __get_xpool();

        type_t * type = to_type(this->type_name);
        if (type == nullptr)
            return true;

        generic_type_t * delegate_type = nullptr;
        if (type->this_gtype() == gtype_t::generic
                && ((generic_type_t *)type)->template_ == xpool.get_delegate_type())
        {
            delegate_type = (generic_type_t *)type;
        }

        if (delegate_type == nullptr)
        {
            this->__log(__name_el != nullptr? (code_element_t *)__name_el : (code_element_t *)this,
                __c_t::event_type_not_delegate, type, this->name);
            return true;
        }

        // The type of the field is the list of the handlers, the return type of the raise method
        // is that of the delegate.
        if (__list_type_name != nullptr)
        {
            __list_type_name->type = xpool.new_generic_type(
                xpool.get_multicast_delegate_type(), delegate_type->args, nullptr
            );
        }

        if (__return_type_name != nullptr)
            __return_type_name->type = delegate_type->type_at(0);

        if (__default_raise)
        {
            __make_default_raise(delegate_type);
        }
        else if (this->raise_method != nullptr)
        {
            // The params of a raise accessor are those of the delegate.
            size_t count = this->raise_method->params != nullptr? this->raise_method->params->size() : 0;
            bool match = count + 1 == delegate_type->args.size();

            for (size_t k = 0; match && k < count; k++)
            {
                type_t * param_type = to_type((*this->raise_method->params)[k]->type_name);
                match = param_type == delegate_type->type_at(k + 1);
            }

            if (!match)
            {
                this->__log(this->raise_method, __c_t::event_raise_not_valid, this->name,
                    _F(_T("its params are not those of \"%1%\""), type));
            }
        }

        return true;
    }

    // Walks analysis step.
    bool event_ast_node_t::__walk_analysis(ast_walk_context_t & context)
    {
        // The operators of the bodies of the add and remove methods.
        walk_expression(this->__context, context, __add_expression);
        walk_expression(this->__context, context, __remove_expression);

        this->__check_member(context.current_type(), (event_t *)this, __name_el);
        return true;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

