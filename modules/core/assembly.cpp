
#include <core.h>

namespace X_ROOT_NS::modules::core {

    typedef assembly_error_code_t __e_t;

    ////////// ////////// ////////// ////////// //////////
    // assembly_references_t

    // Add a reference.
    assembly_reference_t * assembly_references_t::add_reference(
                            __package_name_t package_name, assembly_t * assembly)
    {
        _A(assembly != nullptr);

        __assembly_reference_key_t key(package_name, assembly->name);

        auto it = __assembly_references.find(key);
        if (it != __assembly_references.end())
            return it->second;

        assembly_reference_t * ref = __XPool.new_reference(package_name, assembly);
        __assembly_references[key] = ref;

        if (!al::map_insert(__assembly_reference_relation, assembly, ref))
            throw _ED(__e_t::assembly_duplicated, assembly->name);

        return ref;
    }

    // Parses "1.2.3.4".
    bool parse_version(const string_t & text, version_t & version)
    {
        int parts[4] = { 0, 0, 0, 0 };
        size_t count = 0, k = 0;

        while (k < text.size() && count < 4)
        {
            size_t begin = k;
            long value = 0;
            while (k < text.size() && text[k] >= _T('0') && text[k] <= _T('9'))
            {
                value = value * 10 + (text[k] - _T('0'));
                if (value > 32767)
                    return false;

                k++;
            }

            if (k == begin)
                return false;

            parts[count++] = (int)value;
            if (k < text.size())
            {
                if (text[k] != _T('.'))
                    return false;

                k++;
            }
        }

        if (k < text.size() || count == 0)
            return false;

        version = version_t((int8_t)parts[0], (int8_t)parts[1], (int16_t)parts[2], (int16_t)parts[3]);
        return true;
    }

    // Get assembly reference for a assembly.
    assembly_reference_t * assembly_references_t::get_reference(assembly_t * assembly)
    {
        auto it = __assembly_reference_relation.find(assembly);
        if (it == __assembly_reference_relation.end())
            return nullptr;

        return it->second;
    }

    ////////// ////////// ////////// ////////// //////////
    // types_t

    // Returns value from a map.
    template<typename _map_t, typename _key_t = typename _map_t::key_type,
                              typename _value_t = typename _map_t::mapped_type>
    _value_t __get_type(const _map_t & map, const _key_t & key)
    {
        auto it = map.find(key);

        if (it != map.end())
            return it->second;

        return nullptr;
    }

    // Append a value to a map.
    template<typename _map_t, typename _key_t = typename _map_t::key_type,
                              typename _value_t = typename _map_t::mapped_type>
    bool __append(_map_t & map, const _key_t & key, _value_t && value)
    {
        typedef typename _map_t::value_type pair_t;
        return map.insert(pair_t(key, value)).second;
    }

    // Converts mname to a sid.
    static sid_t __to_sid(const mname_t * mname)
    {
        return mname? mname->sid : sid_t::null;
    }

    // Converts namespace to a sid.
    static sid_t __to_sid(namespace_t * ns)
    {
        return ns? __to_sid(ns->full_name) : sid_t::null;
    }

    // Converts namespace to a sid.
    static sid_t __ns_to_sid(type_t * type, sid_t default_ = sid_t::null)
    {
        if (type == nullptr)
            return default_;

        while (type->host_type != nullptr)
        {
            type = type->host_type;
        }

        return __to_sid(_M(general_type_t *, type)->namespace_);
    }

    // Appends a type.
    bool types_t::append_type(general_type_t * type)
    {
        _A(type != nullptr);

        __generic_argument_count_t params_count = type->params_count();
        if (params_count > 0
            && (*type->params)[params_count - 1]->param_type == generic_param_type_t::params)
            params_count = UNCERTERN_PARAM_COUNT;

        __general_type_key_t key(__ns_to_sid(type), (sid_t)type->name,
            params_count, type->host_type
        );

        type->assembly = __assembly;
        if (!__append(__general_types, key, type))
            return false;

        __general_type_list.push_back(type);
        return true;
    }

    // Appends typedef.
    bool types_t::append_type_def(sid_t ns, type_def_t * type_def)
    {
        _A(type_def != nullptr);

        __type_def_key_t key(ns, (sid_t)type_def->name,
            type_def->key_param_count(), type_def->host_type
        );

        if (!__append(__type_defs, key, type_def))
            return false;

        __type_def_list.push_back(type_def);
        return true;
    }

    // Gets general type by namespace, name, etc.
    // The key of the names without the case.
    static string_t __fold_key(sid_t ns, sid_t name)
    {
        return fold_case(ns.is_empty()? string_t() : (string_t)ns) + _T('\x1f') + fold_case((string_t)name);
    }

    types_t::__fold_names_t types_t::__fold_candidates(bool defs, sid_t ns, sid_t name)
    {
        std::lock_guard<std::mutex> lock(__fold_mutex);
        __fold_names_t result;

        if (!defs)
        {
            for (; __fold_general_count < __general_type_list.size(); __fold_general_count++)
            {
                general_type_t * type = __general_type_list[__fold_general_count];
                sid_t type_ns = __ns_to_sid(type);
                __fold_general[__fold_key(type_ns, (sid_t)type->name)].emplace_back(type_ns, (sid_t)type->name);
            }
        }
        else if (__fold_defs_count != __type_defs.size())
        {
            __fold_defs.clear();
            for (auto & pair : __type_defs)
                __fold_defs[__fold_key(std::get<0>(pair.first), std::get<1>(pair.first))].emplace_back(std::get<0>(pair.first), std::get<1>(pair.first));

            __fold_defs_count = __type_defs.size();
        }

        auto & table = defs? __fold_defs : __fold_general;
        auto it = table.find(__fold_key(ns, name));
        if (it != table.end())
        {
            for (auto & pair : it->second)
            {
                if (pair.first != ns || pair.second != name)
                    result.push_back(pair);
            }
        }

        return result;
    }

    general_type_t * types_t::get_general_type(sid_t ns, sid_t name,
            size_t template_param_count, type_t * host_type)
    {
        general_type_t * type = __get_general_type_exact(ns, name, template_param_count, host_type);
        if (type != nullptr || !ignore_case_now())
            return type;

        sid_t ns1 = __ns_to_sid(host_type, ns);
        general_type_t * found = nullptr;
        for (auto & pair : __fold_candidates(false, ns1, name))
        {
            general_type_t * t = __get_general_type_exact(pair.first, pair.second, template_param_count, host_type);
            if (t != nullptr)
            {
                if (found != nullptr && found != t)
                    return nullptr;     // Two of them.

                found = t;
            }
        }

        return found;
    }

    general_type_t * types_t::__get_general_type_exact(sid_t ns, sid_t name,
            size_t template_param_count, type_t * host_type)
    {
        ns = __ns_to_sid(host_type, ns);
        if (ns.is_empty())
            ns = sid_t::null;

        general_type_t * t = __get_type(__general_types,
            __general_type_key_t(ns, name, template_param_count, host_type)
        );

        if (t != nullptr)
            return t;

        t = __get_type(__general_types,
            __general_type_key_t(ns, name, UNCERTERN_PARAM_COUNT, host_type)
        );

        if (t != nullptr && t->params_count() - 1 <= template_param_count)
            return t;

        return nullptr;
    }

    // Gets typedef by namespace, name, etc.
    type_def_t * types_t::get_type_def(sid_t ns, sid_t name,
                    size_t template_param_count, type_t * host_type)
    {
        type_def_t * type_def = __get_type_def_exact(ns, name, template_param_count, host_type);
        if (type_def != nullptr || !ignore_case_now())
            return type_def;

        type_def_t * found = nullptr;
        for (auto & pair : __fold_candidates(true, ns, name))
        {
            type_def_t * t = __get_type_def_exact(pair.first, pair.second, template_param_count, host_type);
            if (t != nullptr)
            {
                if (found != nullptr && found != t)
                    return nullptr;

                found = t;
            }
        }

        return found;
    }

    type_def_t * types_t::__get_type_def_exact(sid_t ns, sid_t name,
                    size_t template_param_count, type_t * host_type)
    {
        type_def_t * type_def = __get_type(__type_defs, __type_def_key_t(
            ns, name, template_param_count, host_type
        ));

        if (type_def != nullptr)
            return type_def;

        // An alias that has a pack takes the arguments of its params before the pack, and any count of the others: the one
        // that has the most params is the closest.
        for (size_t count = template_param_count + 1; count > 0; count--)
        {
            type_def = __get_type(__type_defs, __type_def_key_t(
                ns, name, count + type_def_t::pack_key_offset, host_type
            ));

            if (type_def != nullptr)
                return type_def;
        }

        return nullptr;
    }

    // Gets generic type by template, types and host type.
    generic_type_t * types_t::get_generic_type(general_type_t * template_,
                                        xtype_collection_t & types, type_t * host_type)
    {
        _A(template_ != nullptr);

        return __get_type(__generic_types, __generic_type_key_t(
            template_, types.get_tcid(), types.size(), host_type
        ));
    }

    // Creates a generic type.
    generic_type_t * types_t::new_generic_type(general_type_t * template_,
                                        xtype_collection_t & types, type_t * host_type)
    {
        _A(template_ != nullptr);

        generic_type_t * generic_type = get_generic_type(template_, types, host_type);
        if (generic_type == nullptr)
        {
            generic_type = __XPool.new_generic_type(template_, types, host_type);
            __append(__generic_types,
                __generic_type_key_t(template_, types.get_tcid(), types.size(), host_type),
                generic_type
            );

            __generic_type_list.push_back(generic_type);
        }

        return generic_type;
    }

    // Creates a array type.
    array_type_t * types_t::new_array_type(type_t * type, size_t dimension)
    {
        if (type == nullptr)
            type = null_type_t::instance();

        array_type_t * array_type = __get_type(__array_types, __array_type_key_t(type, dimension));
        if (array_type == nullptr)
        {
            array_type = __XPool.new_array_type(type, dimension);
            __append(__array_types, __array_type_key_t(type, dimension), array_type);
            __array_type_list.push_back(array_type);
        }

        return array_type;
    }

    ////////// ////////// ////////// ////////// //////////
    // assembly_t

    // Writes the assembly to a stream.
    void assembly_t::write(xostream_t & stream, logger_t & logger,
                                            method_compile_controller_t * controller)
    {
        assembly_write(stream, *this, __current_lv, logger, controller);
    }

    // Loads assembly from a stream.
    void assembly_t::load(xistream_t & stream, assembly_loader_t * loader)
    {
        assembly_read(stream, *this, loader);
    }

    ///////// ////////// ////////// ////////// //////////
    // assemblies_t

    // Append a assembly.
    void assemblies_t::append(assembly_t * assembly)
    {
        _A(assembly != nullptr);

        __assembly_sid_map[to_sid(assembly->name)] = assembly;
        __assembly_string_map[(string_t)*assembly->name] = assembly;
        __assemblies.push_back(assembly);
    }

    // Returns assembly by its name.
    assembly_t * assemblies_t::get(const mname_t * name)
    {
        auto it = __assembly_sid_map.find(to_sid(name));
        if (it != __assembly_sid_map.end())
            return it->second;

        return nullptr;
    }

    // Returns assembly by its name.
    assembly_t * assemblies_t::get(const string_t & name)
    {
        auto it = __assembly_string_map.find(name);
        if (it != __assembly_string_map.end())
            return it->second;

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////

    #undef __S
    #undef __SearchRet
    #undef __CheckEmpty
    #undef __CheckEmptyV
    #undef __Unexpected

    #undef __M
    #undef __EntityMember

}   // namespace X_ROOT_NS::modules::core

