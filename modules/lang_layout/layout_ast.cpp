#include "layout_tree.h"
#include <modules/common_ast_maker.h>
#include <algorithm>
#include <functional>

// The builder of the ast node of a declaration of the language layout (see include/modules/lang_layout.h): the struct that a `struct` or a `union` is, with the
// attributes [StructLayout] and [FieldOffset] that give it the layout of C, the fields, and the properties that have [BitField] for the bit fields. The nodes are
// made here, one by one, as the builders of cs make them for the text of a struct: the parts that the user wrote (the attributes, the modifiers, the types of the
// members) are the nodes that the public rules gave, they are put in the struct as they are.
//
// The grammar does not give a node for the members: their tokens and the type names come to the builder of the declaration, in the order of the text, and the
// builder reads them (a member is a type name, a name, and `:` bits, or `[` length `]`, then `;`; a nested type is `struct` or `union`, the members in braces, a
// name that can be left out, and `;`).
//
// The bits are packed as a compiler of C for Windows does: the bits of the fields that have the types of the same size follow each other in a unit of that size,
// the lowest bits first; a field that does not fit, one of another size, and `: 0` begin a new unit. A unit is a private field __bitsN (UInt8, UInt16, UInt32
// or UInt64) and each field is a property that has [BitField] (the compiler makes its accessors, see property_ast_node_t::__generate_bit_field). A field of a union
// is at the bit 0 of a unit of its own.

namespace X_ROOT_NS::modules::lang_layout {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t   __t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // A thing of the body, in the order of the text: a token, or the node of a type name.
        struct __event_t
        {
            token_t *   token = nullptr;
            ast_node_t * node = nullptr;
        };

        // A member of a struct or a union.
        struct __member_t
        {
            enum class kind_t { field, bits, nested };

            kind_t          kind = kind_t::field;
            ast_node_t *    type_name = nullptr;
            token_t *       name_token = nullptr;   // nullptr: no name (a padding, an anonymous type).
            bool            is_array = false;
            int64_t         number = 0;             // The number of bits, or the length of the array.
            bool            is_union = false;       // A nested type.
            token_t *       kind_token = nullptr;
            std::vector<__member_t> members;
        };

        class __layout_builder_t : public x_ast_builder_base_t<type_ast_node_t, __layout_builder_t>
        {
            typedef x_ast_builder_base_t<type_ast_node_t, __layout_builder_t> __super_t;

        public:
            using __super_t::__super_t;

            // The bits are placed as GCC does (see __gcc_run), instead of as the compiler of C for Windows does.
            void set_gcc(bool gcc) { __gcc = gcc; }

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                __event_t event;
                event.token = token;
                __events.push_back(event);
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                switch (node->value())
                {
                    case (element_value_t)common_branch_value_t::attributes:
                        __attributes = node;
                        break;

                    case (element_value_t)xbranch_value_t::decorate:
                        __decorate_node = (decorate_ast_node_t *)node;
                        break;

                    case (element_value_t)common_branch_value_t::type_name:
                    {
                        __event_t event;
                        event.node = node;
                        __events.push_back(event);
                        break;
                    }

                    default:
                        break;
                }
            }

            virtual void on_completed(__completed_args_t & args) override
            {
                common_node_maker_t maker(this->__context);
                __m = &maker;

                size_t index = 0;
                if (!__read_header(index))
                {
                    __m = nullptr;
                    return;
                }

                __unit = &__name_token->code_unit;
                this->__node->code_unit = __unit;

                __read_members(index, __members);
                __make(this->__node, __name_of(__name_token), __name_token, __kind_token, __declared_union, __members, __pack, true);

                __m = nullptr;
            }

        private:
            common_node_maker_t *      __m = nullptr;
            const code_unit_t *             __unit = nullptr;

            std::vector<__event_t>          __events;
            ast_node_t *                    __attributes = nullptr;
            decorate_ast_node_t *           __decorate_node = nullptr;

            token_t *                       __kind_token = nullptr;
            token_t *                       __name_token = nullptr;
            bool                            __declared_union = false;
            int64_t                         __pack = 0;             // 0: none.
            std::vector<__member_t>         __members;
            int                             __anonymous = 0;        // The count of the anonymous types made.

            //-------- ---------- ---------- ---------- ----------
            // The text.

            static string_t __text(token_t * token)
            {
                return string_t(token->code_unit.s, token->code_unit.length);
            }

            bool __is_token(size_t index, const char_t * text) const
            {
                return index < __events.size() && __events[index].token != nullptr && __text(__events[index].token) == text;
            }

            static bool __is_name(token_t * token)
            {
                if (token == nullptr || token->code_unit.length == 0)
                    return false;

                char_t c = token->code_unit.s[0];
                return c == _T('_') || (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c > 127;
            }

            static int64_t __number(token_t * token)
            {
                string_t text = __text(token);
                int64_t value = 0;
                int base = 10;
                size_t i = 0;

                if (text.size() > 2 && text[0] == _T('0') && (text[1] == _T('x') || text[1] == _T('X')))
                {
                    base = 16;
                    i = 2;
                }

                for (; i < text.size(); i++)
                {
                    char_t c = text[i];
                    int digit;

                    if (c >= _T('0') && c <= _T('9'))
                        digit = c - _T('0');
                    else if (base == 16 && c >= _T('a') && c <= _T('f'))
                        digit = c - _T('a') + 10;
                    else if (base == 16 && c >= _T('A') && c <= _T('F'))
                        digit = c - _T('A') + 10;
                    else
                        break;

                    value = value * base + digit;
                }

                return value;
            }

            // The head: [packed | align ( n )] struct|union name {
            bool __read_header(size_t & index)
            {
                if (__is_token(index, _T("packed")))
                {
                    __pack = 1;
                    index++;
                }
                else if (__is_token(index, _T("align")))
                {
                    // align ( n )
                    if (index + 3 >= __events.size())
                        return false;

                    __pack = __number(__events[index + 2].token);
                    index += 4;
                }

                if (index >= __events.size() || __events[index].token == nullptr)
                    return false;

                __kind_token = __events[index].token;
                __declared_union = __text(__kind_token) == _T("union");
                index++;

                if (index + 1 >= __events.size() || __events[index].token == nullptr || !__is_token(index + 1, _T("{")))
                    return false;

                __name_token = __events[index].token;
                index += 2;
                return true;
            }

            // The members up to the `}` that ends them (index is after the `{` and at the end after the `}`).
            void __read_members(size_t & index, std::vector<__member_t> & members)
            {
                while (index < __events.size())
                {
                    if (__is_token(index, _T("}")))
                    {
                        index++;
                        return;
                    }

                    __member_t member;

                    if (__events[index].token != nullptr && (__is_token(index, _T("union")) || __is_token(index, _T("struct"))))
                    {
                        member.kind = __member_t::kind_t::nested;
                        member.kind_token = __events[index].token;
                        member.is_union = __text(member.kind_token) == _T("union");
                        index++;

                        if (__is_token(index, _T("{")))
                            index++;

                        __read_members(index, member.members);

                        if (index < __events.size() && __is_name(__events[index].token) && !__is_token(index, _T(";")))
                            member.name_token = __events[index++].token;

                        if (__is_token(index, _T(";")))
                            index++;

                        members.push_back(member);
                        continue;
                    }

                    if (__events[index].token != nullptr && __is_token(index, _T("pad")) || __events[index].token != nullptr && __is_token(index, _T("next")))
                    {
                        // pad bits ;  (a padding)   next Type ;  (the end of a unit: `Type : 0;`)
                        bool is_pad = __is_token(index, _T("pad"));
                        index++;

                        member.kind = __member_t::kind_t::bits;
                        if (is_pad)
                        {
                            if (index < __events.size() && __events[index].token != nullptr)
                                member.number = __number(__events[index++].token);

                            // The padding has the type of the bit field before it (it goes on in its unit), or a byte at the start.
                            if (!members.empty() && members.back().kind == __member_t::kind_t::bits && members.back().type_name != nullptr)
                                member.type_name = members.back().type_name;
                            else
                                member.type_name = __global_type({ _T("System"), _T("UInt8") });
                        }
                        else if (index < __events.size() && __events[index].node != nullptr)
                        {
                            member.type_name = __events[index++].node;
                            member.number = 0;
                        }

                        if (__is_token(index, _T(";")))
                            index++;

                        if (member.type_name != nullptr)
                            members.push_back(member);

                        continue;
                    }

                    if (__events[index].node == nullptr)
                    {
                        // Not a member (the grammar does not give it): skip.
                        index++;
                        continue;
                    }

                    member.type_name = __events[index++].node;

                    if (index < __events.size() && __events[index].token != nullptr && __is_name(__events[index].token))
                        member.name_token = __events[index++].token;

                    if (__is_token(index, _T(":")))
                    {
                        // Type name : bits ;
                        member.kind = __member_t::kind_t::bits;
                        index++;

                        if (index < __events.size() && __events[index].token != nullptr)
                            member.number = __number(__events[index++].token);
                    }
                    else if (__is_token(index, _T("[")))
                    {
                        // Type name [ length ] ;
                        member.is_array = true;
                        index++;

                        if (index < __events.size() && __events[index].token != nullptr)
                            member.number = __number(__events[index++].token);

                        if (__is_token(index, _T("]")))
                            index++;
                    }

                    if (__is_token(index, _T(";")))
                        index++;

                    members.push_back(member);
                }
            }

            //-------- ---------- ---------- ---------- ----------
            // The nodes.

            name_t __nm(const char_t * text)
            {
                return this->__to_name(string_t(text));
            }

            name_t __name_of(token_t * token)
            {
                return this->__to_name(token);
            }

            template<typename node_t>
            node_t * __new()
            {
                node_t * node = __m->new_node<node_t>();
                ((ast_node_t *)node)->code_unit = __unit;
                return node;
            }

            token_t * __token(__t value)
            {
                return this->template __new_obj<token_t>((token_value_t)value, __unit);
            }

            // A type name of the units: System.Runtime.InteropServices.StructLayoutAttribute.
            type_name_ast_node_t * __global_type(const std::vector<const char_t *> & names)
            {
                auto * general = __new<general_type_name_ast_node_t>();

                for (const char_t * text : names)
                {
                    auto * unit = __new<name_unit_ast_node_t>();
                    unit->name = __nm(text);
                    unit->on_commit();
                    general->append_child(general_type_name_ast_node_t::__units__, unit);
                }

                general->set_global_type(global_type_t::global);
                general->on_commit();

                auto * type_name = __new<type_name_ast_node_t>();
                type_name->set_child(type_name_ast_node_t::__underlying__, general);
                type_name->on_commit();

                return type_name;
            }

            // A type name that is a name of the unit: __anonymous0_type.
            type_name_ast_node_t * __local_type(name_t name)
            {
                auto * general = __new<general_type_name_ast_node_t>();

                auto * unit = __new<name_unit_ast_node_t>();
                unit->name = name;
                unit->on_commit();
                general->append_child(general_type_name_ast_node_t::__units__, unit);
                general->on_commit();

                auto * type_name = __new<type_name_ast_node_t>();
                type_name->set_child(type_name_ast_node_t::__underlying__, general);
                type_name->on_commit();

                return type_name;
            }

            //-------- ---------- ---------- ---------- ----------
            // The expressions.

            ast_node_t * __constant(const cvalue_t & value)
            {
                auto * cvalue = __new<cvalue_ast_node_t>();
                cvalue->set_value(value);
                cvalue->on_commit();

                auto * expression = __new<expression_ast_node_t>();
                expression->append_cvalue(cvalue);
                expression->on_commit();
                return expression;
            }

            ast_node_t * __string(const string_t & text)
            {
                sid_t sid = this->__get_spool().to_sid(text);
                return __constant(cvalue_t(sid.c_str(), text.length()));
            }

            ast_node_t * __int(int32_t value)
            {
                return __constant(cvalue_t(value));
            }

            ast_node_t * __name_exp(name_t name)
            {
                auto * single = __new<common_single_node_t>();
                single->append_name(name, __token(__t::name));
                single->on_commit();
                return single;
            }

            ast_node_t * __this()
            {
                auto * single = __new<common_single_node_t>();
                single->append_token(__token(__t::k_this));
                single->on_commit();
                return single;
            }

            // receiver.name
            ast_node_t * __member(ast_node_t * receiver, name_t name)
            {
                auto * single = __new<common_single_node_t>();
                single->append_expression(receiver);
                single->append_token(__token(__t::member_point));
                single->append_name(name, __token(__t::name));
                single->on_commit();
                return single;
            }

            // left op right
            ast_node_t * __binary(ast_node_t * left, __t op, ast_node_t * right)
            {
                auto * expression = __new<expression_ast_node_t>();
                expression->append_expression(left);
                expression->append_token(__token(op));
                expression->append_expression(right);
                expression->on_commit();
                return expression;
            }

            // System.Runtime.InteropServices.Type.Member
            ast_node_t * __interop_member(const char_t * type, const char_t * member)
            {
                return __m->member_expression(__nm(_T("System")), { _T("Runtime"), _T("InteropServices"), type, member }, this->__node);
            }

            arguments_ast_node_t * __arguments(const std::vector<ast_node_t *> & expressions)
            {
                auto * arguments = __new<arguments_ast_node_t>();
                for (ast_node_t * expression : expressions)
                {
                    auto * argument = __new<argument_ast_node_t>();
                    argument->set_child(argument_ast_node_t::__expression__, expression);
                    argument->on_commit();
                    arguments->append_child(arguments_ast_node_t::__arguments__, argument);
                }

                arguments->on_commit();
                return arguments;
            }

            // [System.Runtime.InteropServices.Name(arguments)]
            attribute_ast_node_t * __make_attribute(const char_t * name, const std::vector<ast_node_t *> & arguments)
            {
                auto * attribute = __new<attribute_ast_node_t>();
                attribute->set_child(attribute_ast_node_t::__type_name__, __global_type({ _T("System"), _T("Runtime"), _T("InteropServices"), name }));
                attribute->set_child(attribute_ast_node_t::__arguments__, __arguments(arguments));
                attribute->on_commit();
                return attribute;
            }

            attributes_ast_node_t * __attributes_of(attribute_ast_node_t * attribute)
            {
                auto * attributes = __new<attributes_ast_node_t>();
                attributes->append_child(attributes_ast_node_t::__attributes__, attribute);
                attributes->on_commit();
                return attributes;
            }

            //-------- ---------- ---------- ---------- ----------
            // The members.

            decorate_ast_node_t * __decorate(access_value_t access)
            {
                auto * decorate = __new<decorate_ast_node_t>();
                decorate->set_access(access, __token(access == access_value_t::public_? __t::k_public : __t::k_private));
                decorate->on_commit();
                return decorate;
            }

            // A field: public Type name; (private for a unit of bits), with the length of an array, and [FieldOffset(0)] in a union.
            field_ast_node_t * __field(name_t name, ast_node_t * type_name, access_value_t access, bool in_union, ast_node_t * length = nullptr)
            {
                auto * field = __new<field_ast_node_t>();
                field->set_name(name, __name_token);
                field->set_child(field_ast_node_t::__type_name__, type_name);
                field->set_child(field_ast_node_t::__decorate__, __decorate(access));

                if (length != nullptr)
                    field->append_child(field_ast_node_t::__length__, length);

                if (in_union)
                    field->set_child(field_ast_node_t::__attributes__, __attributes_of(__make_attribute(_T("FieldOffsetAttribute"), { __int(0) })));

                field->on_commit();
                return field;
            }

            // The accessor of a property: get or set.
            impl_fake_method_ast_node_t * __accessor(bool getter, ast_node_t * body = nullptr)
            {
                auto * accessor = __new<impl_fake_method_ast_node_t>();
                accessor->token_value = getter? __t::k_get : __t::k_set;
                accessor->set_name(__nm(getter? _T("get") : _T("set")), nullptr);

                if (body != nullptr)
                    accessor->set_child(impl_fake_method_ast_node_t::__body__, body);

                accessor->on_commit();
                return accessor;
            }

            // public Type name { get; set; }, with [BitField("unit", shift, width)]: some bits of a field of the struct.
            property_ast_node_t * __bit_property(name_t name, ast_node_t * type_name, const string_t & unit, int shift, int width)
            {
                auto * property = __new<property_ast_node_t>();
                property->set_name(name, __name_token);
                property->set_child(property_ast_node_t::__type_name__, type_name);
                property->set_child(property_ast_node_t::__decorate__, __decorate(access_value_t::public_));
                property->set_child(property_ast_node_t::__get_method__, __accessor(true));
                property->set_child(property_ast_node_t::__set_method__, __accessor(false));
                property->set_child(property_ast_node_t::__attributes__, __attributes_of(__make_attribute(_T("BitFieldAttribute"), { __string(unit), __int(shift), __int(width) })));
                property->on_commit();
                return property;
            }

            // public Type name { get { return field.name; } set { field.name = value; } }: a name of an anonymous type that goes to its field.
            property_ast_node_t * __forward_property(name_t name, ast_node_t * type_name, name_t field)
            {
                auto * property = __new<property_ast_node_t>();
                property->set_name(name, __name_token);
                property->set_child(property_ast_node_t::__type_name__, type_name);
                property->set_child(property_ast_node_t::__decorate__, __decorate(access_value_t::public_));

                auto make_target = [&]() { return __member(__member(__this(), field), name); };

                auto * return_st = __new<return_st_ast_node_t>();
                return_st->set_child(return_st_ast_node_t::__expression__, make_target());
                return_st->on_commit();

                auto * assign_st = __new<expression_st_ast_node_t>();
                assign_st->set_child(expression_st_ast_node_t::__expression__, __binary(make_target(), __t::assign, __name_exp(__nm(_T("value")))));
                assign_st->on_commit();

                property->set_child(property_ast_node_t::__get_method__, __accessor(true, __m->block_of({ return_st }, this->__node)));
                property->set_child(property_ast_node_t::__set_method__, __accessor(false, __m->block_of({ assign_st }, this->__node)));
                property->on_commit();
                return property;
            }

            //-------- ---------- ---------- ---------- ----------
            // The bits.

            // The size in bits of the type of a bit field, 0 when it is not an integer.
            static int __bit_size(const string_t & type)
            {
                size_t dot = type.rfind(_T('.'));
                string_t name = dot == string_t::npos? type : type.substr(dot + 1);

                if (name == _T("Int8") || name == _T("UInt8") || name == _T("SByte") || name == _T("Byte") || name == _T("Boolean")
                        || name == _T("sbyte") || name == _T("byte") || name == _T("bool"))
                    return 8;

                if (name == _T("Int16") || name == _T("UInt16") || name == _T("short") || name == _T("ushort"))
                    return 16;

                if (name == _T("Int32") || name == _T("UInt32") || name == _T("int") || name == _T("uint"))
                    return 32;

                if (name == _T("Int64") || name == _T("UInt64") || name == _T("long") || name == _T("ulong"))
                    return 64;

                return 0;
            }

            ast_node_t * __unit_type(int bits)
            {
                switch (bits)
                {
                    case 8:     return __global_type({ _T("System"), _T("UInt8") });
                    case 16:    return __global_type({ _T("System"), _T("UInt16") });
                    case 32:    return __global_type({ _T("System"), _T("UInt32") });
                    default:    return __global_type({ _T("System"), _T("UInt64") });
                }
            }

            //-------- ---------- ---------- ---------- ----------
            // The struct.

            // Makes the type of a declaration or of a nested one: its attributes, its fields and its properties.
            void __make(type_ast_node_t * type, name_t name, token_t * name_el, token_t * kind_token, bool is_union, std::vector<__member_t> & members, int64_t pack, bool top)
            {
                type->set_ttype(ttype_t::struct_, kind_token);
                type->set_name(name, name_el);

                // [StructLayout(LayoutKind.Sequential | Explicit, Pack = n)], with the attributes that the user wrote.
                std::vector<ast_node_t *> arguments = { __interop_member(_T("LayoutKind"), is_union? _T("Explicit") : _T("Sequential")) };
                if (pack != 0)
                    arguments.push_back(__binary(__name_exp(__nm(_T("Pack"))), __t::assign, __int((int32_t)pack)));

                attribute_ast_node_t * layout = __make_attribute(_T("StructLayoutAttribute"), arguments);
                if (top && __attributes != nullptr)
                {
                    ((attributes_ast_node_t *)__attributes)->append_child(attributes_ast_node_t::__attributes__, layout);
                    type->set_child(type_ast_node_t::__attributes__, __attributes);
                }
                else
                {
                    type->set_child(type_ast_node_t::__attributes__, __attributes_of(layout));
                }

                if (top && __decorate_node != nullptr)
                    type->set_child(type_ast_node_t::__decorate__, __decorate_node);
                else if (!top)
                    type->set_child(type_ast_node_t::__decorate__, __decorate(access_value_t::public_));

                // The unit of bits that is open (a struct): its name, its size in bits and the bits that are used.
                string_t unit;
                int unit_size = 0, used = 0, units = 0;

                for (size_t index = 0; index < members.size(); index++)
                {
                    __member_t & member = members[index];
                    switch (member.kind)
                    {
                        case __member_t::kind_t::field:
                        {
                            unit.clear();
                            ast_node_t * length = member.is_array? __int((int32_t)member.number) : nullptr;
                            type->append_child(type_ast_node_t::__fields__,
                                __field(__name_of(member.name_token), member.type_name, access_value_t::public_, is_union, length));
                            break;
                        }

                        case __member_t::kind_t::nested:
                        {
                            unit.clear();
                            string_t base = member.name_token != nullptr? __text(member.name_token) : string_t(_T("__anonymous")) + _F(_T("%1%"), __anonymous++);
                            name_t nested_type_name = __nm((string_t(_T("__")) + base + _T("_type")).c_str());

                            auto * nested = __new<type_ast_node_t>();
                            __make(nested, nested_type_name, member.kind_token, member.kind_token, member.is_union, member.members, 0, false);
                            nested->on_commit();
                            type->append_child(type_ast_node_t::__nest_types__, nested);

                            if (member.name_token != nullptr)
                            {
                                type->append_child(type_ast_node_t::__fields__,
                                    __field(__name_of(member.name_token), __local_type(nested_type_name), access_value_t::public_, is_union));
                            }
                            else
                            {
                                // The names of an anonymous type are the names of the type that has it: a property for each, that goes to the field of it.
                                name_t field_name = __nm(base.c_str());
                                type->append_child(type_ast_node_t::__fields__, __field(field_name, __local_type(nested_type_name), access_value_t::public_, is_union));
                                __forward(type, member, field_name);
                            }

                            break;
                        }

                        case __member_t::kind_t::bits:
                        {
                            if (__gcc && !is_union)
                            {
                                unit.clear();
                                index = __gcc_run(type, members, index, units);
                                break;
                            }

                            int size = __bit_size(_str(((type_name_ast_node_t *)member.type_name)->to_eobject()));
                            int width = (int)member.number;

                            if (is_union)
                            {
                                // Every field of a union starts at the bit 0 of a unit of its own.
                                if (member.name_token != nullptr && width > 0)
                                {
                                    string_t unit_name = string_t(_T("__bits")) + _F(_T("%1%"), units++);
                                    type->append_child(type_ast_node_t::__fields__, __field(__nm(unit_name.c_str()), __unit_type(size == 0? 64 : size), access_value_t::private_, true));
                                    type->append_child(type_ast_node_t::__properties__, __bit_property(__name_of(member.name_token), member.type_name, unit_name, 0, width));
                                }

                                break;
                            }

                            // A type that is not an integer: the compiler tells it at the property (its unit is not a field).
                            if (size == 0)
                            {
                                if (member.name_token != nullptr)
                                    type->append_child(type_ast_node_t::__properties__, __bit_property(__name_of(member.name_token), member.type_name, string_t(), 0, width));

                                break;
                            }

                            // The unit that is open has not room for the bits, or has another size: a new one begins (and `: 0` closes it).
                            if (width == 0 || unit.empty() || unit_size != size || used + width > unit_size)
                            {
                                unit.clear();
                                if (width == 0)
                                    break;

                                unit = string_t(_T("__bits")) + _F(_T("%1%"), units++);
                                unit_size = size;
                                used = 0;
                                type->append_child(type_ast_node_t::__fields__, __field(__nm(unit.c_str()), __unit_type(size), access_value_t::private_, false));
                            }

                            if (member.name_token != nullptr)
                                type->append_child(type_ast_node_t::__properties__, __bit_property(__name_of(member.name_token), member.type_name, unit, used, width));

                            used += width;
                            break;
                        }
                    }
                }
            }

            // GCC: the bits of a run of bit fields follow each other whatever the types are, a field only may not cross a boundary of its own type; `: 0` goes to the next
            // boundary of its type. The storage is units of the biggest type of the run. Starts at the member `start`, returns the index of the last member of the run.
            // (The run is taken as it began at a boundary of its unit.)
            size_t __gcc_run(type_ast_node_t * type, std::vector<__member_t> & members, size_t start, int & units)
            {
                struct __place_t { __member_t * member; int size; int offset; };

                std::vector<__place_t> places;
                int unit_size = 0, offset = 0;
                size_t last = start;

                for (size_t index = start; index < members.size() && members[index].kind == __member_t::kind_t::bits; index++)
                {
                    __member_t & member = members[index];
                    int size = __bit_size(_str(((type_name_ast_node_t *)member.type_name)->to_eobject()));
                    int width = (int)member.number;
                    last = index;

                    if (size == 0)
                    {
                        places.push_back({ &member, 0, 0 });
                        continue;
                    }

                    unit_size = std::max(unit_size, size);

                    if (width == 0)
                    {
                        offset = (offset + size - 1) / size * size;
                        continue;
                    }

                    if (offset / size != (offset + width - 1) / size)
                        offset = (offset + size - 1) / size * size;

                    places.push_back({ &member, size, offset });
                    offset += width;
                }

                int base = units;
                if (unit_size > 0)
                {
                    int count = (offset + unit_size - 1) / unit_size;
                    for (int k = 0; k < count; k++)
                    {
                        string_t unit_name = string_t(_T("__bits")) + _F(_T("%1%"), units++);
                        type->append_child(type_ast_node_t::__fields__, __field(__nm(unit_name.c_str()), __unit_type(unit_size), access_value_t::private_, false));
                    }
                }

                for (__place_t & place : places)
                {
                    if (place.member->name_token == nullptr)
                        continue;

                    string_t unit_name;
                    int shift = 0;
                    if (place.size != 0)
                    {
                        unit_name = string_t(_T("__bits")) + _F(_T("%1%"), base + place.offset / unit_size);
                        shift = place.offset % unit_size;
                    }

                    type->append_child(type_ast_node_t::__properties__,
                        __bit_property(__name_of(place.member->name_token), place.member->type_name, unit_name, shift, (int)place.member->number));
                }

                return last;
            }

            // The properties of the names of an anonymous type.
            void __forward(type_ast_node_t * type, __member_t & member, name_t field_name)
            {
                for (__member_t & item : member.members)
                {
                    if (item.name_token == nullptr)
                        continue;

                    switch (item.kind)
                    {
                        case __member_t::kind_t::field:
                        case __member_t::kind_t::bits:
                            if (!item.is_array)
                                type->append_child(type_ast_node_t::__properties__, __forward_property(__name_of(item.name_token), item.type_name, field_name));

                            break;

                        case __member_t::kind_t::nested:
                            type->append_child(type_ast_node_t::__properties__, __forward_property(__name_of(item.name_token),
                                __local_type(__nm((string_t(_T("__")) + __text(item.name_token) + _T("_type")).c_str())), field_name));
                            break;
                    }
                }
            }

            bool __gcc = false;
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_layout_ast(ast_context_t & context, lang_ast_build_args_t & args, bool gcc)
    {
        __layout_builder_t builder(context, args);
        builder.set_gcc(gcc);
        return builder.build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_layout
