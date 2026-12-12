
#include <rt.h>
#include "utils.h"

namespace X_ROOT_NS::modules::rt {

    // The layout of a struct that has [StructLayout] (System.Runtime.InteropServices): the fields in the order of the
    // declaration (Sequential), or at the offsets of [FieldOffset] (Explicit), as a compiler of C does. See StructLayout.cs.

    namespace
    {
        enum class __layout_kind_t { auto_ = 0, sequential = 1, explicit_ = 2 };

        struct __layout_info_t
        {
            __layout_kind_t kind = __layout_kind_t::auto_;
            int             pack = 0;
            int             size = 0;
        };

        // The offsets of the greatest alignment of a field: 8 bytes by default.
        const int __default_pack = 8;

        // Returns the name of the attribute class of an attribute: StructLayoutAttribute. The constructor is a method of this assembly, or
        // of another one (a method ref): the metadata tells the type that has it.
        string_t __attribute_name(assembly_analyzer_t & analyzer, rt_assembly_t * assembly, rt_attribute_t * attribute)
        {
            ref_t constructor = (*attribute)->constructor;

            // An attribute of the compiler has no constructor.
            if (constructor == ref_t::null)
                return string_t();

            rt_type_t * host = nullptr;

            switch ((mt_member_extra_t)constructor.extra)
            {
                case mt_member_extra_t::internal:
                    host = assembly->get_host_by_method_ref(constructor);
                    break;

                case mt_member_extra_t::import: {
                    rt_method_ref_t * method_ref = assembly->get_method_ref(constructor);
                    if (method_ref != nullptr)
                        host = analyzer.get_type((*method_ref)->host);
                }   break;

                default:
                    break;
            }

            return host == nullptr? string_t() : string_t(host->get_name(analyzer.env));
        }

        // Reads the numbers of the arguments of an attribute: the ones that are not named, in order, and the named fields.
        template<typename f_t>
        void __each_attribute_number(assembly_analyzer_t & analyzer, rt_assembly_t * assembly,
                                                        rt_attribute_t * attribute, f_t f)
        {
            int position = 0;
            for (ref_t arg_ref : (*attribute)->arguments)
            {
                rt_attribute_argument_t * argument = assembly->get_attribute_argument(arg_ref);
                if ((*argument)->value == ref_t::null)
                    continue;

                cvalue_t value = assembly->get_constant((*argument)->value);
                if (value.value_type != cvalue_type_t::number)
                {
                    if ((*argument)->name_type != argument_name_type_t::field)
                        position++;

                    continue;
                }

                int number = (int)value.change_type(vtype_t::int32_).number.get_value<int32_t>();

                if ((*argument)->name_type == argument_name_type_t::field)
                    f(true, position, string_t(analyzer.to_sid((*argument)->name)), number);
                else
                    f(false, position++, string_t(), number);
            }
        }

        // Reads the attribute StructLayout of a type, false when it has none.
        bool __read_layout_info(assembly_analyzer_t & analyzer, rt_general_type_t * type, __layout_info_t & info)
        {
            ref_t refs = (*type)->attributes;
            if (refs == ref_t::null)
                return false;

            rt_assembly_t * assembly = type->get_assembly();
            for (ref_t ref : refs)
            {
                rt_attribute_t * attribute = assembly->get_attribute(ref);
                if (__attribute_name(analyzer, assembly, attribute) != _T("StructLayoutAttribute"))
                    continue;

                __each_attribute_number(analyzer, assembly, attribute,
                    [&](bool named, int position, const string_t & name, int number) {

                        if (!named)
                        {
                            if (position == 0)
                                info.kind = (__layout_kind_t)number;
                        }
                        else if (name == _T("Pack"))
                        {
                            info.pack = number;
                        }
                        else if (name == _T("Size"))
                        {
                            info.size = number;
                        }
                        else if (name == _T("Value"))
                        {
                            info.kind = (__layout_kind_t)number;
                        }
                    }
                );

                return info.kind != __layout_kind_t::auto_;
            }

            return false;
        }

        // Reads the offset of a field: [FieldOffset(n)], false when it has none.
        bool __read_field_offset(assembly_analyzer_t & analyzer, rt_assembly_t * assembly, rt_field_t * field, int * out_offset)
        {
            ref_t refs = (*field)->attributes;
            if (refs == ref_t::null)
                return false;

            for (ref_t ref : refs)
            {
                rt_attribute_t * attribute = assembly->get_attribute(ref);
                if (__attribute_name(analyzer, assembly, attribute) != _T("FieldOffsetAttribute"))
                    continue;

                bool found = false;
                __each_attribute_number(analyzer, assembly, attribute,
                    [&](bool named, int position, const string_t & name, int number) {

                        if ((!named && position == 0) || (named && name == _T("Value")))
                        {
                            *out_offset = number;
                            found = true;
                        }
                    }
                );

                return found;
            }

            return false;
        }

        // The alignment of a type of the natural kind (the size of a number).
        msize_t __natural_align(msize_t size)
        {
            switch (size)
            {
                case 0:
                case 1:     return 1;
                case 2:     return 2;
                case 3:
                case 4:     return 4;
                default:    return 8;
            }
        }

        // Returns the alignment of a type, to put it in a struct: a number is aligned as its size, a struct that has a layout as its fields are.
        msize_t __align_of(analyzer_env_t & env, assembly_analyzer_t & analyzer, rt_type_t * type, int pack);

        // Returns the alignment that the fields of a struct that has a layout give it, 0 when the struct has none.
        msize_t __struct_align(analyzer_env_t & env, assembly_analyzer_t & analyzer, rt_general_type_t * type)
        {
            __layout_info_t info;
            if (!__read_layout_info(analyzer, type, info))
                return 0;

            int pack = info.pack == 0? __default_pack : info.pack;

            msize_t align = 1;
            type->each_field(env, [&](ref_t, rt_field_base_t * field) {
                rt_type_t * field_type = field->get_field_type(analyzer);
                align = al::max(align, __align_of(env, analyzer, field_type, pack));
                return true;
            });

            return al::min(align, (msize_t)pack);
        }

        msize_t __align_of(analyzer_env_t & env, assembly_analyzer_t & analyzer, rt_type_t * type, int pack)
        {
            msize_t align = 0;

            // An inline array (Int16 buf[3]) is a generic struct: it is aligned as its item.
            if (type->get_kind() == rt_type_kind_t::generic && ((rt_generic_type_t *)type)->is_inline_array())
            {
                rt_generic_type_t * array = (rt_generic_type_t *)type;
                if (array->atype_count() > 0)
                    align = __align_of(env, analyzer, array->atypes[0], pack);
            }

            else if (type->get_kind() == rt_type_kind_t::general)
            {
                rt_general_type_t * general = (rt_general_type_t *)type;

                // An inline array (Int32 buf[4]) is aligned as its item.
                if ((*general)->inline_length > 0)
                {
                    general->each_field(env, [&](ref_t, rt_field_base_t * field) {
                        align = __align_of(env, analyzer, field->get_field_type(analyzer), pack);
                        return false;
                    });
                }
                else
                {
                    align = __struct_align(env, analyzer, general);
                }
            }

            // A struct that the runtime arranges is aligned as its fields are.
            if (align == 0)
                align = type->get_inline_align(env);

            if (align == 0)
                align = __natural_align(type->get_variable_size(env));

            return al::min(align, (msize_t)pack);
        }
    }

    // The alignment that the fields of a struct that has [StructLayout] give it, 0 when it has none.
    msize_t rt_struct_layout_align(analyzer_env_t & env, rt_general_type_t * type)
    {
        assembly_analyzer_t analyzer(env, type->get_assembly());
        return __struct_align(env, analyzer, type);
    }

    ////////// ////////// ////////// ////////// //////////

    // Arranges the fields of a struct that has [StructLayout(Sequential | Explicit)]: returns false when it has none (the runtime arranges the
    // fields), else sets the offsets and the size.
    bool rt_arrange_struct_layout(analyzer_env_t & env, rt_general_type_t * type, msize_t base_size, msize_t * out_size)
    {
        assembly_analyzer_t analyzer(env, type->get_assembly());

        __layout_info_t info;
        if (!__read_layout_info(analyzer, type, info))
            return false;

        string_t type_name = string_t(type->get_name(env));

        if (type->is_generic_template())
            throw __RtAssemblyError(_F(_T("the generic struct %1% has no layout"), type_name));

        if (info.pack != 0 && info.pack != 1 && info.pack != 2 && info.pack != 4 && info.pack != 8 && info.pack != 16)
        {
            throw __RtAssemblyError(_F(_T("the Pack of the struct %1% must be 0, 1, 2, 4, 8 or 16: %2%"),
                type_name, info.pack
            ));
        }

        if (info.size < 0)
            throw __RtAssemblyError(_F(_T("the Size of the struct %1% is negative: %2%"), type_name, info.size));

        int pack = info.pack == 0? __default_pack : info.pack;
        bool is_explicit = info.kind == __layout_kind_t::explicit_;

        msize_t offset = base_size, extent = base_size, struct_align = 1;

        type->each_field(env, [&](ref_t, rt_field_base_t * field) {

            rt_type_t * field_type = field->get_field_type(analyzer);
            _A(field_type != nullptr);

            storage_type_t storage_type;
            msize_t size = field_type->get_variable_size(env, &storage_type);

            // The memory of a struct that has a layout is read as it is: it has no references.
            if (storage_type != storage_type_t::value)
            {
                throw __RtAssemblyError(_F(_T("a field of the struct %1% that has a layout has references (%2%)"),
                    type_name, string_t(field_type->get_name(env))
                ));
            }

            msize_t align = __align_of(env, analyzer, field_type, pack);
            struct_align = al::max(struct_align, align);

            if (is_explicit)
            {
                int field_offset;
                if (!__read_field_offset(analyzer, type->get_assembly(), (rt_field_t *)field, &field_offset))
                {
                    throw __RtAssemblyError(_F(_T("a field of the struct %1% that has the layout Explicit has no [FieldOffset]"),
                        type_name
                    ));
                }

                if (field_offset < 0)
                {
                    throw __RtAssemblyError(_F(_T("the offset of a field of the struct %1% is negative: %2%"),
                        type_name, field_offset
                    ));
                }

                field->set_offset((msize_t)field_offset);
                extent = al::max(extent, (msize_t)(field_offset + size));
            }
            else
            {
                offset = _alignf(offset, align);
                field->set_offset(offset);
                offset += size;
                extent = offset;
            }

            return true;
        });

        msize_t size = al::max(extent, (msize_t)info.size);
        *out_size = (msize_t)_alignf(size, struct_align);

        return true;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::rt
