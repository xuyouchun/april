
// dump meta: the declarations of an assembly (the types and their members, the attributes, the
// references and the resources), as text.

#include <april.h>
#include <exec.h>
#include "util.h"
#include "../exec/verifier.h"

#include <cstring>
#include <map>
#include <algorithm>
#include <ostream>

namespace X_ROOT_NS::modules::april {

    using namespace core;
    using namespace rt;

    namespace
    {
        typedef std::ostream __out_t;

        // Converts a string of the host to UTF-8.
        std::string __u8(const string_t & s)
        {
            return string_convert<char_t, char>(s);
        }

        // Returns whether the text is in the name.
        bool __matches(const std::string & filter, const std::string & name)
        {
            return filter.empty() || std::strstr(name.c_str(), filter.c_str()) != nullptr;
        }

        // The words of the decorate: public static ...
        std::string __decorate_text(decorate_t decorate)
        {
            return __u8((string_t)(decorate_value_t)decorate);
        }

        const char * __ttype_text(uint8_t ttype)
        {
            switch ((ttype_t)ttype)
            {
                case ttype_t::class_:       return "class";
                case ttype_t::struct_:      return "struct";
                case ttype_t::interface_:   return "interface";
                case ttype_t::enum_:        return "enum";
                default:                    return "type";
            }
        }

        // The dumper of one assembly.
        class __meta_dumper_t
        {
        public:
            __meta_dumper_t(rt_context_t & ctx, rt_assembly_t * assembly, __out_t & out,
                            const std::string & filter)
                : __env(to_env(ctx)), __assembly(assembly), __out(out), __filter(filter)
                , __analyzer(__env, assembly)
            { }

            void dump()
            {
                __dump_header();
                __dump_refs();
                __dump_types();
                __dump_resources();
            }

        private:
            analyzer_env_t      __env;
            rt_assembly_t *     __assembly;
            __out_t &           __out;
            std::string         __filter;
            assembly_analyzer_t __analyzer;

            // Returns the text of a type of a ref.
            std::string __type_text(ref_t ref)
            {
                if (ref == ref_t::null)
                    return "void";

                try
                {
                    // A generic param of the type or of the method: T.
                    if (ref.extra == (int)mt_type_extra_t::generic_param)
                    {
                        rt_generic_param_t * gp = __assembly->get_generic_param(ref);
                        if (gp != nullptr)
                            return __u8((string_t)__assembly->to_sid((*gp)->name));
                    }

                    // A generic type is the template with its arguments, an array the element type with its dimensions: they
                    // are made from the metadata, a generic argument of a method has no instance to ask for.
                    if (ref.extra == (int)mt_type_extra_t::generic)
                    {
                        auto * generic = __assembly->mt_of_generic_type(ref);
                        if (generic != nullptr)
                        {
                            std::string text = __type_text(generic->template_);
                            const char * lt = std::strchr(text.c_str(), '<');
                            if (lt != nullptr)
                                text.erase((size_t)(lt - text.c_str()));

                            return text + "<" + __types_text(generic->args) + ">";
                        }
                    }
                    else if (ref.extra == (int)mt_type_extra_t::array)
                    {
                        auto * array = __assembly->mt_of_array(ref);
                        if (array != nullptr)
                            return __type_text(array->element_type) + "[" + std::string(array->dimension > 1? array->dimension - 1 : 0, ',') + "]";
                    }

                    rt_type_t * type = __analyzer.get_type(ref);
                    if (type == nullptr)
                        return "?";

                    return __u8((string_t)type->get_full_name(__env));
                }
                catch (...)
                {
                    return "?";
                }
            }

            // Returns the text of a constant of a ref.
            std::string __constant_text(ref_t ref)
            {
                try
                {
                    cvalue_t value = __assembly->get_constant(ref);

                    switch (value.value_type)
                    {
                        case cvalue_type_t::number:
                            return __u8((string_t)value.number);

                        case cvalue_type_t::string:
                            return "\"" + __u8(string_t((const char_t *)value.string)) + "\"";

                        case cvalue_type_t::null:
                            return "null";

                        default:
                            return "?";
                    }
                }
                catch (...)
                {
                    return "?";
                }
            }

            // Writes the attributes of a ref, a line each.
            void __dump_attributes(ref_t attributes, const char * indent)
            {
                if (attributes == ref_t::null)
                    return;

                for (uint32_t index = 0; index < attributes.count; index++)
                {
                    rt_attribute_t * attribute = __assembly->get_attribute(attributes[index]);
                    if (attribute == nullptr)
                        continue;

                    __out << indent << "attr    [" << __type_text((*attribute)->type);

                    ref_t arguments = (*attribute)->arguments;
                    if (arguments != ref_t::null && arguments.count > 0)
                    {
                        __out << "(";

                        for (uint32_t i = 0; i < arguments.count; i++)
                        {
                            rt_attribute_argument_t * argument = __assembly->get_attribute_argument(arguments[i]);
                            if (argument == nullptr)
                                continue;

                            if (i > 0)
                                __out << ", ";

                            std::string name = __u8((string_t)__assembly->to_sid((*argument)->name));
                            if (!name.empty())
                                __out << name << " = ";

                            __out << __constant_text((*argument)->value);
                        }

                        __out << ")";
                    }

                    __out << "]\n";
                }
            }

            // The signature of a method: Int32 Name<T>(ref String a, params Int32[] b).
            std::string __method_text(rt_method_t * method, bool with_return = true)
            {
                mt_method_t * mt = method->mt;
                std::string text;

                if (with_return && mt->trait != method_trait_t::constructor && mt->trait != method_trait_t::static_constructor
                                                                           && mt->trait != method_trait_t::destructor)
                {
                    text = __type_text(mt->type) + " ";
                }

                text += __u8((string_t)__assembly->get_name(method));

                ref_t gps = mt->generic_params;
                if (gps != ref_t::null && gps.count > 0)
                {
                    text += "<";
                    for (uint32_t index = 0; index < gps.count; index++)
                    {
                        rt_generic_param_t * gp = __assembly->get_generic_param(gps[index]);
                        text += (index > 0? ", " : "") + (gp == nullptr? std::string("?") : __u8((string_t)__assembly->to_sid((*gp)->name)));
                    }
                    text += ">";
                }

                text += "(";

                ref_t params = mt->params;
                for (uint32_t index = 0; params != ref_t::null && index < params.count; index++)
                {
                    rt_param_t * param = __assembly->get_param(params[index]);
                    if (param == nullptr)
                        continue;

                    if (index > 0)
                        text += ", ";

                    switch ((*param)->param_type)
                    {
                        case param_type_t::ref:     text += "ref ";     break;
                        case param_type_t::out:     text += "out ";     break;
                        case param_type_t::params:  text += "params ";  break;
                        default: break;
                    }

                    text += __type_text((*param)->type) + " " + __u8((string_t)__assembly->to_sid((*param)->name));
                }

                return text + ")";
            }

            //-------- ---------- ---------- ---------- ----------

            void __dump_header()
            {
                std::string version = __u8((string_t)(*__assembly)->version);

                __out << "assembly " << __u8((string_t)__assembly->get_name()) << " " << version;

                rt_method_t * entry = __assembly->get_entry_point();
                if (entry != nullptr)
                    __out << "  entry: " << __method_text(entry);

                __out << "\n";
                __dump_attributes(__assembly->get_attributes(), "  ");
            }

            void __dump_refs()
            {
                int count = __assembly->assembly_ref_count();
                if (count == 0)
                {
                    __out << "refs     (none)\n";
                    return;
                }

                for (int index = 0; index < count; index++)
                {
                    rt_assembly_ref_t * ref = __assembly->get_assembly_ref(ref_t(index));
                    std::string package = __u8((string_t)__assembly->get_package(ref));
                    std::string name = __u8((string_t)__assembly->get_name(ref));

                    __out << "ref      " << (package.empty()? "" : package + "/") << name << "\n";
                }
            }

        private:

            // The text of the types of a list of generic arguments: Int32, String.
            std::string __types_text(ref_t types)
            {
                std::string text;
                for (uint32_t index = 0; types != ref_t::null && index < types.count; index++)
                {
                    rt_generic_argument_t * argument = __assembly->get_generic_argument(types[index]);
                    text += (index > 0? ", " : "") + (argument == nullptr? std::string("?") : __type_text((*argument)->type));
                }

                return text;
            }

            // The name of a method of a ref of the xils: Host.Name(params). A method of another assembly has its own ref
            // (extra 1), a generic method has the method of its template and its arguments (extra 2).
            std::string __method_ref_text(ref_t ref)
            {
                switch ((mt_member_extra_t)ref.extra)
                {
                    case mt_member_extra_t::internal:
                    {
                        rt_method_t * method = __assembly->get_method(ref);
                        rt_general_type_t * host = __assembly->get_host_by_method_ref(ref);
                        if (method == nullptr)
                            return "?";

                        return (host == nullptr? std::string() : __type_name(host) + ".") + __method_text(method, false);
                    }

                    case mt_member_extra_t::import:
                    {
                        rt_method_ref_t * method_ref = __assembly->get_method_ref(ref);
                        if (method_ref == nullptr)
                            return "?";

                        std::string text = __type_text((*method_ref)->host) + "."
                                         + __u8((string_t)__assembly->to_sid((*method_ref)->name)) + "(";

                        ref_t params = (*method_ref)->params;
                        for (uint32_t index = 0; params != ref_t::null && index < params.count; index++)
                        {
                            rt_method_ref_param_t * param = __assembly->get_method_ref_param(params[index]);
                            if (param == nullptr)
                                continue;

                            text += index > 0? ", " : "";
                            switch ((*param)->ptype)
                            {
                                case param_type_t::ref:     text += "ref ";     break;
                                case param_type_t::out:     text += "out ";     break;
                                case param_type_t::params:  text += "params ";  break;
                                default: break;
                            }

                            text += __type_text((*param)->type);
                        }

                        return text + ")";
                    }

                    case mt_member_extra_t::generic:
                    {
                        auto * generic = __assembly->mt_of_generic_method(ref);
                        if (generic == nullptr)
                            return "?";

                        std::string text = __method_ref_text(generic->template_);

                        // Name<T>(...): the arguments come after the name.
                        std::string args = __types_text(generic->args);
                        const char * paren = std::strchr(text.c_str(), '(');
                        if (!args.empty() && paren != nullptr)
                        {
                            // The name of a method has its generic params (Name<T>): they are replaced. The host type may have
                            // its own (Host<T>.Name<U>): the params of the method follow the last dot that is not inside <>.
                            size_t end = (size_t)(paren - text.c_str()), from = end, depth = 0, name_begin = 0;

                            for (size_t i = 0; i < end; i++)
                            {
                                if (text[i] == '<')
                                    depth++;
                                else if (text[i] == '>')
                                {
                                    depth--;
                                }
                                else if (text[i] == '.' && depth == 0)
                                {
                                    name_begin = i + 1;
                                }
                            }

                            for (size_t i = name_begin; i < end; i++)
                            {
                                if (text[i] == '<')
                                {
                                    from = i;
                                    break;
                                }
                            }

                            text.replace(from, end - from, "<" + args + ">");
                        }

                        return text;
                    }

                    default:
                        return "?";
                }
            }

            // The name of a field of a ref of the xils: Host.name.
            std::string __field_ref_text(ref_t ref)
            {
                switch ((mt_member_extra_t)ref.extra)
                {
                    case mt_member_extra_t::internal:
                    {
                        rt_field_t * field = __assembly->get_field(ref);
                        rt_general_type_t * host = __assembly->get_host_by_field_ref(ref);
                        if (field == nullptr)
                            return "?";

                        return (host == nullptr? std::string() : __type_name(host) + ".")
                             + __u8((string_t)__assembly->get_name(field));
                    }

                    case mt_member_extra_t::import:
                    {
                        rt_field_ref_t * field_ref = __assembly->get_field_ref(ref);
                        if (field_ref == nullptr)
                            return "?";

                        return __type_text((*field_ref)->host) + "." + __u8((string_t)__assembly->to_sid((*field_ref)->name));
                    }

                    case mt_member_extra_t::generic:
                    {
                        auto * generic = __assembly->mt_of_generic_field(ref);
                        if (generic == nullptr)
                            return "?";

                        std::string text = __field_ref_text(generic->template_);
                        const char * dot = std::strrchr(text.c_str(), '.');
                        return __type_text(generic->host) + (dot == nullptr? "." + text : std::string(dot));
                    }

                    default:
                        return "?";
                }
            }

            // Replaces the refs of a line of xil ({5(1)}) by the names that they have: of a method for a call, of a field
            // for the commands of the fields, of a type for the others. A ref that is not found stays as it is.
            std::string __resolve_refs(const std::string & line)
            {
                std::string result;

                for (size_t pos = 0; pos < line.size(); )
                {
                    if (line[pos] != '{')
                    {
                        result += line[pos++];
                        continue;
                    }

                    // {N}, {N(E)}: a range (N-M) is a list, not a name.
                    size_t end = pos + 1;
                    unsigned long index = 0, extra = 0;
                    bool digits = false;

                    while (end < line.size() && line[end] >= '0' && line[end] <= '9')
                    {
                        index = index * 10 + (line[end++] - '0');
                        digits = true;
                    }

                    if (end < line.size() && line[end] == '(')
                    {
                        end++;
                        while (end < line.size() && line[end] >= '0' && line[end] <= '9')
                            extra = extra * 10 + (line[end++] - '0');

                        if (end < line.size() && line[end] == ')')
                            end++;
                        else
                            digits = false;
                    }

                    if (!digits || end >= line.size() || line[end] != '}')
                    {
                        result += line[pos++];
                        continue;
                    }

                    std::string head = line.substr(0, pos);
                    ref_t ref((uint32_t)index, 1, (int32_t)extra);
                    std::string name;

                    try
                    {
                        if (std::strstr(head.c_str(), "call ") != nullptr)
                            name = __method_ref_text(ref);
                        else if (std::strstr(head.c_str(), "field") != nullptr && std::strstr(head.c_str(), "array_element") == nullptr)
                            name = __field_ref_text(ref);
                        else
                            name = __type_text(ref);
                    }
                    catch (...)
                    {
                        name.clear();
                    }

                    if (name.empty() || name == "?")
                        result += line.substr(pos, end + 1 - pos);
                    else
                        result += name;

                    pos = end + 1;
                }

                return result;
            }

        public:

            // Writes the xils of the methods that have the text in their names, as they are in the assembly.
            void dump_xils(memory_t * memory)
            {
                for (int index = 0, count = __assembly->get_type_count(); index < count; index++)
                {
                    rt_general_type_t * type = __assembly->get_type(ref_t(index));
                    if (type == nullptr)
                        continue;

                    ref_range_t methods = __assembly->range_of(type->mt->methods);
                    for (uint32_t i = 0; i < methods.count; i++)
                    {
                        rt_method_t * method = __assembly->get_method(methods[i]);
                        if (method == nullptr)
                            continue;

                        rt_bytes_t body = __assembly->get_method_body(method);
                        if (body.length == 0)
                            continue;

                        std::string name = __type_name(type) + "." + __method_text(method, false);
                        if (!__matches(__filter, name))
                            continue;

                        std::vector<string_t> lines = exec::disassemble_method_body(body.bytes, body.length, memory);

                        __out << "\n== " << name << "  (" << lines.size() << " xils)\n";
                        for (const string_t & line : lines)
                            __out << "  " << __resolve_refs(__u8(line)) << "\n";
                    }
                }
            }

            // Verifies the bodies of the methods that have the text in their names: tells each one that is not valid. Returns whether all are.
            bool verify_bodies(memory_t * memory)
            {
                size_t checked = 0, failed = 0, xils = 0, known = 0;
                std::map<std::string, size_t> unknown;

                for (int index = 0, count = __assembly->get_type_count(); index < count; index++)
                {
                    rt_general_type_t * type = __assembly->get_type(ref_t(index));
                    if (type == nullptr)
                        continue;

                    ref_range_t methods = __assembly->range_of(type->mt->methods);
                    for (uint32_t i = 0; i < methods.count; i++)
                    {
                        rt_method_t * method = __assembly->get_method(methods[i]);
                        if (method == nullptr)
                            continue;

                        rt_bytes_t body = __assembly->get_method_body(method);
                        if (body.length == 0)
                            continue;

                        std::string name = __type_name(type) + "." + __method_text(method, false);
                        if (!__matches(__filter, name))
                            continue;

                        checked++;

                        exec::verify_stats_t stats;
                        // The calls of a generic type or method are resolved with the arguments that the program gives: not known here.
                        assembly_analyzer_t analyzer = to_analyzer(__env, type);
                        bool generic = type->is_generic_template() || method->generic_param_count() > 0;
                        std::string error = exec::verify_method_body(body.bytes, body.length, memory, &stats,
                                                    generic? exec::make_generic_call_effect(__env, analyzer) : exec::make_call_effect(__env, analyzer),
                                                    generic? exec::verify_generic_return_type(__env, analyzer, method) : exec::verify_return_type(__env, method),
                                                    generic? exec::verify_ref_check_t() : exec::make_ref_check(analyzer));
                        xils += stats.xils;
                        known += stats.known_depth;
                        for (auto & item : stats.unknown) unknown[item.first] += item.second;
                        if (!error.empty())
                        {
                            failed++;
                            __out << name << ": " << error << "\n";
                        }
                    }
                }

                if (std::getenv("APRIL_VERIFY_STATS") != nullptr)
                {
                    std::vector<std::pair<size_t, std::string>> sorted;
                    for (auto & item : unknown) sorted.push_back({ item.second, item.first });
                    std::sort(sorted.rbegin(), sorted.rend());
                    for (size_t k = 0; k < sorted.size() && k < 40; k++)
                        __out << "  " << sorted[k].first << "  " << sorted[k].second << "\n";
                }

                // The instances of the generic types against the constraints of their templates.
                for (const std::string & text : exec::verify_generic_instances(__env, __assembly))
                {
                    failed++;
                    __out << text << "\n";
                }

                __out << checked << " methods checked, " << failed << " not valid (" << xils << " xils, the depth of the stack is known at "
                      << known << ")\n";
                return failed == 0;
            }

        private:

            void __dump_resources()
            {
                for (int index = 0, count = __assembly->get_resource_count(); index < count; index++)
                {
                    std::string name = __u8((string_t)__assembly->get_resource_name(index));
                    if (!__matches(__filter, name))
                        continue;

                    __out << "resource " << name << "  "
                          << __assembly->get_resource_bytes(index).length << " bytes\n";
                }
            }

            //-------- ---------- ---------- ---------- ----------

            // The name of a type: namespace, name and the generic params.
            std::string __type_name(rt_general_type_t * type)
            {
                // The full name has the generic params: Box<T>.
                return __u8((string_t)type->get_full_name(__env));
            }

            // One member line of a type: filtered by the name of the member, or the type.
            struct __line_t
            {
                std::string text;
                ref_t       attributes;
                std::string name;
            };

            void __dump_types()
            {
                for (int index = 0, count = __assembly->get_type_count(); index < count; index++)
                {
                    rt_general_type_t * type = __assembly->get_type(ref_t(index));
                    if (type == nullptr)
                        continue;

                    std::vector<__line_t> lines = __members_of(type);

                    std::string name = __type_name(type);
                    bool type_matches = __matches(__filter, name);

                    if (!type_matches)
                    {
                        lines.erase(std::remove_if(lines.begin(), lines.end(), [&](const __line_t & line) {
                            return !__matches(__filter, line.name);
                        }), lines.end());

                        if (lines.empty())
                            continue;
                    }

                    mt_type_t * mt = type->mt;

                    __out << "type     " << name << "  " << __ttype_text(mt->ttype);

                    std::string decorate = __decorate_text((decorate_t)mt->decorate);
                    if (!decorate.empty())
                        __out << "  " << decorate;

                    __dump_super_types(mt->super_types);
                    __out << "\n";

                    if (type_matches)
                        __dump_attributes(mt->attributes, "  ");

                    for (const __line_t & line : lines)
                    {
                        __out << "  " << line.text << "\n";
                        __dump_attributes(line.attributes, "      ");
                    }
                }
            }

            void __dump_super_types(ref_t super_types)
            {
                if (super_types == ref_t::null || super_types.count == 0)
                    return;

                __out << "  : ";

                for (uint32_t index = 0; index < super_types.count; index++)
                {
                    rt_super_type_t * super_type = __assembly->get_super_type(super_types[index]);
                    if (index > 0)
                        __out << ", ";

                    __out << (super_type == nullptr? std::string("?") : __type_text((*super_type)->type));
                }
            }

            // The members: fields, properties, events, methods.
            std::vector<__line_t> __members_of(rt_general_type_t * type)
            {
                std::vector<__line_t> lines;
                mt_type_t * mt = type->mt;

                ref_range_t fields = __assembly->range_of(mt->fields);
                for (uint32_t index = 0; index < fields.count; index++)
                {
                    rt_field_t * field = __assembly->get_field(fields[index]);
                    if (field == nullptr)
                        continue;

                    std::string name = __u8((string_t)__assembly->get_name(field));
                    std::string decorate = __decorate_text((decorate_t)(*field)->decorate);

                    lines.push_back({
                        "field   " + __type_text((*field)->type) + " " + name + (decorate.empty()? "" : "  " + decorate),
                        (*field)->attributes, name
                    });
                }

                ref_range_t properties = __assembly->range_of(mt->properties);
                for (uint32_t index = 0; index < properties.count; index++)
                {
                    rt_property_t * property = __assembly->get_property(properties[index]);
                    if (property == nullptr)
                        continue;

                    std::string name = __u8((string_t)__assembly->to_sid((*property)->name));
                    std::string accessors = std::string((*property)->get_method != ref_t::null? " get" : "")
                                          + ((*property)->set_method != ref_t::null? " set" : "");
                    std::string decorate = __decorate_text((decorate_t)(*property)->decorate);

                    lines.push_back({
                        "prop    " + __type_text((*property)->type) + " " + name + " {" + accessors + " }"
                            + (decorate.empty()? "" : "  " + decorate),
                        (*property)->attributes, name
                    });
                }

                ref_range_t events = __assembly->range_of(mt->events);
                for (uint32_t index = 0; index < events.count; index++)
                {
                    rt_event_t * event = __assembly->get_event(events[index]);
                    if (event == nullptr)
                        continue;

                    std::string name = __u8((string_t)__assembly->to_sid((*event)->name));
                    lines.push_back({
                        "event   " + __type_text((*event)->type) + " " + name, (*event)->attributes, name
                    });
                }

                ref_range_t methods = __assembly->range_of(mt->methods);
                for (uint32_t index = 0; index < methods.count; index++)
                {
                    rt_method_t * method = __assembly->get_method(methods[index]);
                    if (method == nullptr)
                        continue;

                    std::string name = __u8((string_t)__assembly->get_name(method));
                    std::string decorate = __decorate_text((decorate_t)(*method)->decorate);
                    size_t body = __assembly->get_method_body(method).length;

                    std::string text = "method  " + __method_text(method);
                    if (!decorate.empty())
                        text += "  " + decorate;
                    if (body > 0)
                        text += "  body: " + std::to_string(body) + " bytes";

                    lines.push_back({ text, (*method)->attributes, name });
                }

                return lines;
            }
        };
    }

    // Writes the xils of the methods of the assembly (the filter is a text of their names).
    void dump_assembly_xils(rt_context_t & ctx, rt_assembly_t * assembly, std::ostream & out,
                            const std::string & filter, memory_t * memory)
    {
        __meta_dumper_t(ctx, assembly, out, filter).dump_xils(memory);
    }

    // Verifies the bodies of the methods of the assembly (the filter is a text of their names). Returns whether all are valid.
    bool verify_assembly_bodies(rt_context_t & ctx, rt_assembly_t * assembly, std::ostream & out,
                                const std::string & filter, memory_t * memory)
    {
        return __meta_dumper_t(ctx, assembly, out, filter).verify_bodies(memory);
    }

    // Writes the declarations of the assembly.
    void dump_assembly_metadata(rt_context_t & ctx, rt_assembly_t * assembly, std::ostream & out,
                                const std::string & filter)
    {
        __meta_dumper_t(ctx, assembly, out, filter).dump();
    }

}
