#include <rt.h>
#include "utils.h"

namespace X_ROOT_NS::modules::rt {

    using namespace core;

    typedef rt_error_code_t __e_t;
    template<__tidx_t tidx> using __entity_t = rt_entity_t<tidx>;

    #define __AlwaysInline  X_ALWAYS_INLINE

    ////////// ////////// ////////// ////////// //////////

    template<typename loader_t, __lv_t lv, __lv_t rlv = lv>
    class __rt_assembly_loader_super_t { };

    //-------- ---------- ---------- ---------- ----------

    struct __mt_template_t
    {
        template<__tidx_t tidx> using mt_t = rt_mt_t<tidx>;
    };

    ////////// ////////// ////////// ////////// //////////

    // Base class of assembly loader.
    template<typename loader_t, __lv_t rlv>
    class __rt_assembly_loader_super_t<loader_t, 0, rlv>
            : public assembly_layout_t<rt_spool_t, rlv, __mt_template_t>
    {
        typedef __rt_assembly_loader_super_t<loader_t, 0, rlv> __self_t;
        typedef assembly_layout_t<rt_spool_t, rlv, __mt_template_t> __super_t;

        template<__tidx_t tidx>
        using __mt_t = typename __mt_template_t::template mt_t<tidx>;

    public:

        template<__tidx_t tidx> using mt_t = __mt_t<tidx>;

        // Constructor.
        __rt_assembly_loader_super_t(rt_context_t & ctx, xistream_t & stream,
                rt_assembly_t & assembly)
            : __super_t(ctx.spool), __stream(stream), __res_reader(this->__heap, ctx.spool)
            , __ctx(ctx), __assembly(assembly)
        {
            __init_mt_items();
        }

        // Loads assembly.
        void load()
        {
            read_metadata<rlv, __table_count, __mt_template_t>(
                __stream, this->__mt_objects, &__heap
            );

            __verify_metadata();
            __read_assembly();
            __init_search_datas();
        }

        // Gets entry point.
        rt_method_t * get_entry_point()
        {
            return __entry_point;
        }

        // Returns sid of resource.
        rt_sid_t to_sid(res_t res)
        {
            return __to_sid(res);
        }

        // Reads the value of a constant.
        cvalue_t read_constant(const mt_constant_t & mt)
        {
            return __res_reader.read_const(mt);
        }

        // Reads bytes from resource.
        rt_bytes_t read_bytes(res_t res)
        {
            if (res == res_t::null)
                return rt_bytes_t();

            size_t length;
            const byte_t * bytes = this->__heap.read_block(res, &length);
            return rt_bytes_t { bytes, length };
        }

        // Returns entity of specified ref.
        template<__tidx_t tidx, typename ... _args_t>
        __entity_t<tidx> * entity_at(ref_t ref, _args_t && ... args)
        {
            return __entity_at<tidx>(ref, std::forward<_args_t>(args) ...);
        }

        // Returns metadata of specified ref.
        template<__tidx_t tidx>
        rt_mt_t<tidx> & metadata_at(ref_t ref)
        {
            return __metadata_at<tidx>(ref.index);
        }

        // Gets type by namespace, name and generic param count.
        rt_general_type_t * get_type(rt_sid_t ns, rt_sid_t name, int generic_param_count)
        {
            auto it = __general_type_map.find(__general_type_key_t(ns, name, generic_param_count));
            if (it == __general_type_map.end())
                return nullptr;

            return __entity_at<__tidx_t::type>(*it);
        }

        // A binary search algorithm for searching host type by member.
        template<typename itor_t, typename cmp_t>
        bool __binary_find(itor_t begin, itor_t end, itor_t * out_r, cmp_t f)
        {
            if (begin == end)
                return false;

            itor_t it = begin + (end - begin) / 2;
            auto r = f(**it);

            if (r < 0)
                return __binary_find(begin, it, out_r, f);

            if (r > 0)
                return __binary_find(it + 1, end, out_r, f);

            al::assign_value(out_r, it);
            return true;
        }

        // A binary search algorithm for searching host type by member.
        template<typename itor_t, typename cmp_t>
        itor_t binary_find(itor_t begin, itor_t end, cmp_t f)
        {
            byte_t r[sizeof(itor_t)];
            return __binary_find(begin, end, (itor_t *)r, f)? *(itor_t *)r : end;
        }

        // A binary search algorithm for searching host type by member.
        template<typename container_t, typename cmp_t>
        auto binary_find(const container_t & container, cmp_t f)
        {
            return binary_find(std::begin(container), std::end(container), f);
        }

        // Searches host.
        template<typename cmp_t> rt_general_type_t * search_host(cmp_t f)
        {
            auto & type_mgr = __mt_manager<__tidx_t::type>();
            typedef rt_mt_t<__tidx_t::type> mt_t;
            auto it = binary_find(type_mgr, f);

            if (it == type_mgr.end())
                return nullptr;

            ref_t ref(it - type_mgr.begin());
            return __entity_at<__tidx_t::type>(**it, ref);
        }

        // Gets metadata manager.
        template<__tidx_t tidx> mt_manager_t<tidx, __mt_t<tidx>> & mt_manager()
        {
            return __mt_manager<tidx>();
        }

    private:
        static const size_t __table_count = __self_t::value_of(__ln_t::table_count);

        rt_context_t  & __ctx;                      // Runtime context.
        xistream_t    & __stream;                   // Stream.
        rt_assembly_t & __assembly;                 // Runtime assembly.
        mt_heap_t       __heap;                     // Heap.

        res_reader_t<rt_spool_t> __res_reader;      // Resource reader.
        al::heap_t<void *[]> __rt_heap;             // Runtime heap.

        rt_method_t   * __entry_point = nullptr;    // Entry point of assembly, the Main method.

        std::map<res_t, rt_string_t> __string_map;  // String map.

        typedef std::tuple<rt_sid_t, rt_sid_t, int> __general_type_key_t;
        al::fixed_map_t<__general_type_key_t, int> __general_type_map;

        // Metadata item with entity type.
        template<typename entity_t>
        struct __t_mt_item_t
        {
            entity_t ** mt_ptr;
            size_t count;

            typedef entity_t ** iterator;
            typedef entity_t *  value_type;

            entity_t ** begin() const { return mt_ptr; }
            entity_t ** end()   const { return mt_ptr + count; }
        };

        template<__tidx_t tidx>
        struct __tidx_mt_item_t : __t_mt_item_t<rt_entity_t<tidx>> { };

        typedef __t_mt_item_t<void> __mt_item_t;
        __mt_item_t __mt_items[__table_count];

        // Initialize metadata items.
        void __init_mt_items()
        {
            for (__mt_item_t * it = __mt_items, * it_end = it + X_ARRAY_SIZE(__mt_items);
                it < it_end; it++)
            {
                it->mt_ptr = nullptr;
            }
        }

        // Gets metadata manager.
        template<__tidx_t tidx> mt_manager_t<tidx, __mt_t<tidx>> & __mt_manager()
        {
            return __super_t::template __mt_manager<tidx>();
        }

        // Gets sid of resource.
        rt_sid_t __to_sid(res_t res)
        {
            return __res_reader.read_sid(res);
        }

        //-------- ---------- ---------- ---------- ----------

        // Creates a new object.
        template<typename t, typename ... args_t> t * __new_obj(args_t && ... args)
        {
            return memory_t::new_obj<t>(__ctx.memory, std::forward<args_t>(args) ...);
        }

        // Gets assembly name.
        rt_sid_t __assembly_name()
        {
            return __to_sid(__assembly.mt->name);
        }

        // Gets entity at specified index.
        template<__tidx_t tidx, typename ... _args_t>
        __entity_t<tidx> * __entity_at(int index, _args_t && ... args)
        {
            return __entity_at<tidx>(
                __metadata_at<tidx>(index), ref_t(index), std::forward<_args_t>(args) ...
            );
        }

        // Gets entity by metadata.
        template<__tidx_t tidx, typename ... _args_t>
        __entity_t<tidx> * __entity_at(rt_mt_t<tidx> & mt, ref_t ref, _args_t && ... args)
        {
            typedef __entity_t<tidx> entity_t;

            if constexpr (sizeof ... (args) == 0)
            {
                if (mt.rt_object == nullptr)
                    mt.rt_object = rt_mt_t<tidx>::new_entity(__ctx, ref, &mt, &__assembly);

                return mt.rt_object;
            }
            else
            {
                return rt_mt_t<tidx>::new_entity(
                    __ctx, ref, &mt, &__assembly, std::forward<_args_t>(args) ...
                );
            }
        }

        // Returns entity at ref.
        template<__tidx_t tidx, typename ... _args_t>
        __entity_t<tidx> * __entity_at(ref_t ref, _args_t && ... args)
        {
            if (ref == ref_t::null)
                return nullptr;

            return __entity_at<tidx>(ref.index, std::forward<_args_t>(args) ...);
        }

        // Returns metadata at index.
        template<__tidx_t tidx> rt_mt_t<tidx> & __metadata_at(int index)
        {
            auto & mgr = __mt_manager<tidx>();
            if (index >= mgr.count())
            {
                throw __RtAssemblyErrorF("'%1%:%2%' ref index '%3%' overflow",
                    __assembly_name(), tidx, index
                );
            }

            return mgr[index];
        }

        //-------- ---------- ---------- ---------- ----------

        // Reads assembly.
        void __read_assembly()
        {
            auto & assembly_mgr = __mt_manager<__tidx_t::assembly>();
            if (assembly_mgr.count() == 0)
                throw __RtAssemblyError(_T("no assembly information"));

            if (assembly_mgr.count() >= 2)
                throw __RtAssemblyError(_T("multiply assembly information"));

            rt_mt_t<__tidx_t::assembly> & mt_assembly = assembly_mgr[0];
            __assembly.mt = &mt_assembly;

            __entry_point = __entity_at<__tidx_t::method>(mt_assembly.entry_point);
        }

        //-------- ---------- ---------- ---------- ----------

        // Init searching data.
        // Refuses metadata whose refs go out of their tables or out of the heap (the loader would read what is not there): the ranges of the
        // members of the types and the methods, the strings and blocks of the heap, the entry point, the hierarchy of the types.
        // (APRIL_VERIFY=none: not asked.)
        void __verify_metadata()
        {
            static const bool none = []() {
                const char * value = std::getenv("APRIL_VERIFY");
                return value != nullptr && std::strcmp(value, "none") == 0;
            }();

            if (none)
                return;

            const size_t heap_size = this->__heap.size();

            auto fail = [](const std::string & text) {
                throw _ED(assembly_error_code_t::format_error, string_convert<char, char_t>(text));
            };

            // A string of the heap.
            auto check_res = [&](res_t res, const char * table, size_t row, const char * field) {
                if (res.pos != 0 && res.pos >= heap_size)
                    fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is out of the heap");

                // A string ends with a 0 (it is read up to it).
                if (res.pos != 0 && std::memchr(this->__heap.at(res.pos), 0, heap_size - res.pos) == nullptr)
                    fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is a string that does not end");
            };

            // A block of the heap: its length (a varint) and its bytes.
            auto check_block = [&](res_t res, const char * table, size_t row, const char * field) {
                if (res == res_t::null)
                    return;

                size_t pos = res.pos, length = 0;
                int shift = 0;
                for (;;)
                {
                    if (pos >= heap_size || shift > 28)
                        fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is out of the heap");

                    uint8_t b = *this->__heap.at(pos++);
                    length |= (size_t)(b & 0x7F) << shift;
                    if ((b & 0x80) == 0)
                        break;

                    shift += 7;
                }

                if (length > heap_size || pos + length > heap_size)
                    fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is out of the heap");
            };

            // A ref of a range of the rows of a table.
            auto check_range = [&](ref_t ref, size_t rows, const char * table, size_t row, const char * field) {
                size_t index = ref.index, count = ref.count;

                if (ref.is_indirect())
                {
                    auto & ranges = __mt_manager<__tidx_t::range>();
                    if (ref.index >= ranges.count())
                        fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is not a row of the ranges");

                    ref_range_t range = ranges.resolve(ref);
                    index = range.index;
                    count = range.count;
                }

                if (count > 0 && (index > rows || count > rows - index))
                    fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " goes out of the " + std::to_string(rows) + " rows");
            };

            #define __RowsOf(_tidx)     (__mt_manager<__tidx_t::_tidx>().count())

            // The ref of a type: the row is in the table that its `extra` tells (an empty ref is not asked).
            auto check_type = [&](ref_t ref, const char * table, size_t row, const char * field, bool required = false) {
                if (ref.empty() && ref.index == 0)
                {
                    if (required)
                        fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is not given");

                    return;
                }

                size_t rows = 0;
                switch ((mt_type_extra_t)ref.extra)
                {
                    case mt_type_extra_t::general:          rows = __RowsOf(type); break;
                    case mt_type_extra_t::type_ref:         rows = __RowsOf(type_ref); break;
                    case mt_type_extra_t::generic:          rows = __RowsOf(generic_type); break;
                    case mt_type_extra_t::array:            rows = __RowsOf(array_type); break;
                    case mt_type_extra_t::generic_param:    rows = __RowsOf(generic_param); break;
                    case mt_type_extra_t::type_def_param:   rows = __RowsOf(type_def_param); break;
                    case mt_type_extra_t::const_value:      rows = __RowsOf(const_value_type); break;
                    case mt_type_extra_t::generic_param_index:  return;
                    default:
                        fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is a type ref of the kind "
                             + std::to_string((int)ref.extra));
                }

                if (ref.index >= rows)
                    fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is not a row of the types ("
                         + std::to_string(ref.index) + " of " + std::to_string(rows) + ")");
            };

            for (size_t k = 0, n = __RowsOf(type_ref); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::type_ref>()[k];
                check_res(mt.name, "type_ref", k, "name");
                check_res(mt.namespace_, "type_ref", k, "namespace");
                check_type(mt.host, "type_ref", k, "host");

                if (!mt.assembly.empty() && mt.assembly.index >= __RowsOf(assembly_ref))
                    fail("the assembly of type_ref " + std::to_string(k) + " is not a row of the assembly refs");
            }

            for (size_t k = 0, n = __RowsOf(assembly_ref); k < n; k++)
            {
                check_res(__mt_manager<__tidx_t::assembly_ref>()[k].name, "assembly_ref", k, "name");
                check_res(__mt_manager<__tidx_t::assembly_ref>()[k].package, "assembly_ref", k, "package");
            }

            for (size_t k = 0, n = __RowsOf(method_ref); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::method_ref>()[k];
                check_res(mt.name, "method_ref", k, "name");
                check_type(mt.host, "method_ref", k, "host");
                check_type(mt.type, "method_ref", k, "type");
                check_type(mt.owner, "method_ref", k, "owner");
                check_range(mt.params, __RowsOf(method_ref_param), "method_ref", k, "params");
            }

            for (size_t k = 0, n = __RowsOf(method_ref_param); k < n; k++)
                check_type(__mt_manager<__tidx_t::method_ref_param>()[k].type, "method_ref_param", k, "type", true);

            for (size_t k = 0, n = __RowsOf(field_ref); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::field_ref>()[k];
                check_res(mt.name, "field_ref", k, "name");
                check_type(mt.host, "field_ref", k, "host");
                check_type(mt.type, "field_ref", k, "type", true);
            }

            for (size_t k = 0, n = __RowsOf(field); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::field>()[k];
                check_res(mt.name, "field", k, "name");
                check_type(mt.type, "field", k, "type", true);
            }

            for (size_t k = 0, n = __RowsOf(param); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::param>()[k];
                check_res(mt.name, "param", k, "name");
                check_type(mt.type, "param", k, "type", true);
            }

            for (size_t k = 0, n = __RowsOf(super_type); k < n; k++)
                check_type(__mt_manager<__tidx_t::super_type>()[k].type, "super_type", k, "type");

            // The ref of a method: its `extra` tells the table.
            auto check_method = [&](ref_t ref, const char * table, size_t row, const char * field) {
                if (ref.empty() && ref.index == 0)
                    return;

                size_t rows = 0;
                switch ((mt_member_extra_t)ref.extra)
                {
                    case mt_member_extra_t::internal:   rows = __RowsOf(method); break;
                    case mt_member_extra_t::import:     rows = __RowsOf(method_ref); break;
                    case mt_member_extra_t::generic:    rows = __RowsOf(generic_method); break;
                    default:
                        fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is a method ref of the kind "
                             + std::to_string((int)ref.extra));
                }

                if (ref.index >= rows)
                    fail(std::string("the ") + field + " of " + table + " " + std::to_string(row) + " is not a row of the methods");
            };

            for (size_t k = 0, n = __RowsOf(generic_type); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::generic_type>()[k];
                check_type(mt.template_, "generic_type", k, "template", true);
                check_type(mt.host, "generic_type", k, "host");
                check_range(mt.args, __RowsOf(generic_argument), "generic_type", k, "args");
            }

            for (size_t k = 0, n = __RowsOf(generic_argument); k < n; k++)
                check_type(__mt_manager<__tidx_t::generic_argument>()[k].type, "generic_argument", k, "type");

            for (size_t k = 0, n = __RowsOf(array_type); k < n; k++)
                check_type(__mt_manager<__tidx_t::array_type>()[k].element_type, "array_type", k, "element_type", true);

            for (size_t k = 0, n = __RowsOf(generic_param); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::generic_param>()[k];
                check_res(mt.name, "generic_param", k, "name");
                check_range(mt.attributes, __RowsOf(attribute), "generic_param", k, "attributes");
            }

            for (size_t k = 0, n = __RowsOf(generic_constraint); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::generic_constraint>()[k];
                check_res(mt.param_name, "generic_constraint", k, "param_name");
                check_range(mt.types, __RowsOf(super_type), "generic_constraint", k, "types");
            }

            for (size_t k = 0, n = __RowsOf(interface_impl); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::interface_impl>()[k];
                check_method(mt.interface_method, "interface_impl", k, "interface_method");
                check_method(mt.impl_method, "interface_impl", k, "impl_method");
            }

            for (size_t k = 0, n = __RowsOf(nest_type); k < n; k++)
                check_type(__mt_manager<__tidx_t::nest_type>()[k].type, "nest_type", k, "type");

            for (size_t k = 0, n = __RowsOf(property); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::property>()[k];
                check_res(mt.name, "property", k, "name");
                check_type(mt.type, "property", k, "type", true);
                check_type(mt.owner, "property", k, "owner");
                check_range(mt.params, __RowsOf(param), "property", k, "params");
                check_range(mt.attributes, __RowsOf(attribute), "property", k, "attributes");
                check_method(mt.get_method, "property", k, "get_method");
                check_method(mt.set_method, "property", k, "set_method");
            }

            for (size_t k = 0, n = __RowsOf(event); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::event>()[k];
                check_res(mt.name, "event", k, "name");
                check_type(mt.type, "event", k, "type", true);
                check_type(mt.owner, "event", k, "owner");
                check_range(mt.attributes, __RowsOf(attribute), "event", k, "attributes");
                check_method(mt.add_method, "event", k, "add_method");
                check_method(mt.remove_method, "event", k, "remove_method");
                check_method(mt.raise_method, "event", k, "raise_method");
            }

            for (size_t k = 0, n = __RowsOf(type_def); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::type_def>()[k];
                check_res(mt.name, "type_def", k, "name");
                check_res(mt.namespace_, "type_def", k, "namespace");
                check_type(mt.type, "type_def", k, "type");
                check_range(mt.params, __RowsOf(type_def_param), "type_def", k, "params");
            }

            for (size_t k = 0, n = __RowsOf(attribute); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::attribute>()[k];
                check_type(mt.type, "attribute", k, "type");
                check_method(mt.constructor, "attribute", k, "constructor");
                check_range(mt.arguments, __RowsOf(attribute_argument), "attribute", k, "arguments");
            }

            for (size_t k = 0, n = __RowsOf(attribute_argument); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::attribute_argument>()[k];
                check_res(mt.name, "attribute_argument", k, "name");
                check_type(mt.value_type, "attribute_argument", k, "value_type");
            }

            // The string constants are strings of the heap.
            for (size_t k = 0, n = __RowsOf(constant); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::constant>()[k];
                if (mt.constant_type == constant_type_t::string_)
                    check_res(*(res_t *)mt.data2, "constant", k, "string");
            }

            // The conditions on the generic params and the constants that are generic arguments.
            for (size_t k = 0, n = __RowsOf(type); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::type>()[k];
                check_range(mt.value_constraint, __RowsOf(generic_constraint_node), "type", k, "value_constraint");
                check_range(mt.constraints, __RowsOf(generic_constraint), "type", k, "constraints");
                check_res(mt.value_constraint_text, "type", k, "value_constraint_text");
            }

            for (size_t k = 0, n = __RowsOf(method); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::method>()[k];
                check_range(mt.value_constraint, __RowsOf(generic_constraint_node), "method", k, "value_constraint");
                check_range(mt.constraints, __RowsOf(generic_constraint), "method", k, "constraints");
                check_range(mt.implements_types, __RowsOf(super_type), "method", k, "implements_types");
                check_type(mt.owner, "method", k, "owner");
                check_res(mt.implements_names, "method", k, "implements_names");
            }

            for (size_t k = 0, n = __RowsOf(const_value_type); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::const_value_type>()[k];
                check_type(mt.enum_type, "const_value_type", k, "enum_type");
                check_range(mt.expr_nodes, __RowsOf(generic_constraint_node), "const_value_type", k, "expr_nodes");
                check_range(mt.expr_params, __RowsOf(generic_argument), "const_value_type", k, "expr_params");
            }

            for (size_t k = 0, n = __RowsOf(generic_constraint_node); k < n; k++)
            {
                auto & mt = __mt_manager<__tidx_t::generic_constraint_node>()[k];
                if (mt.left < -1 || mt.right < -1 || (size_t)(mt.left + 1) > n || (size_t)(mt.right + 1) > n)
                    fail("the operands of generic_constraint_node " + std::to_string(k) + " are not nodes");
            }

            // The attributes of the types, the methods, the fields and the params.
            for (size_t k = 0, n = __RowsOf(type); k < n; k++)
                check_range(__mt_manager<__tidx_t::type>()[k].attributes, __RowsOf(attribute), "type", k, "attributes");
            for (size_t k = 0, n = __RowsOf(method); k < n; k++)
                check_range(__mt_manager<__tidx_t::method>()[k].attributes, __RowsOf(attribute), "method", k, "attributes");
            for (size_t k = 0, n = __RowsOf(field); k < n; k++)
                check_range(__mt_manager<__tidx_t::field>()[k].attributes, __RowsOf(attribute), "field", k, "attributes");
            for (size_t k = 0, n = __RowsOf(param); k < n; k++)
                check_range(__mt_manager<__tidx_t::param>()[k].attributes, __RowsOf(attribute), "param", k, "attributes");

            auto & types = __mt_manager<__tidx_t::type>();
            for (size_t k = 0, n = types.count(); k < n; k++)
            {
                auto & mt = types[k];
                check_res(mt.name, "type", k, "name");
                check_res(mt.namespace_, "type", k, "namespace");
                check_range(mt.generic_params, __RowsOf(generic_param), "type", k, "generic_params");
                check_range(mt.super_types, __RowsOf(super_type), "type", k, "super_types");
                check_range(mt.impls, __RowsOf(interface_impl), "type", k, "impls");
                check_range(mt.methods, __RowsOf(method), "type", k, "methods");
                check_range(mt.properties, __RowsOf(property), "type", k, "properties");
                check_range(mt.fields, __RowsOf(field), "type", k, "fields");
                check_range(mt.events, __RowsOf(event), "type", k, "events");
                check_range(mt.type_defs, __RowsOf(type_def), "type", k, "type_defs");
                check_range(mt.nest_types, __RowsOf(nest_type), "type", k, "nest_types");
            }

            auto & methods = __mt_manager<__tidx_t::method>();
            for (size_t k = 0, n = methods.count(); k < n; k++)
            {
                auto & mt = methods[k];
                check_res(mt.name, "method", k, "name");
                check_block(mt.body, "method", k, "body");
                check_type(mt.type, "method", k, "type");
                check_range(mt.generic_params, __RowsOf(generic_param), "method", k, "generic_params");
                check_range(mt.params, __RowsOf(param), "method", k, "params");
            }

            auto & resources = __mt_manager<__tidx_t::resource>();
            for (size_t k = 0, n = resources.count(); k < n; k++)
            {
                check_res(resources[k].name, "resource", k, "name");
                check_block(resources[k].data, "resource", k, "data");
            }

            // The entry point is a method that has code (the others may be abstract, internal or native).
            if (__RowsOf(assembly) > 0)
            {
                ref_t entry = __mt_manager<__tidx_t::assembly>()[0].entry_point;
                if (!entry.empty())
                {
                    if (entry.index >= methods.count())
                        fail("the entry point is not a method of the assembly");

                    if (methods[entry.index].body == res_t::null)
                        fail("the entry point has no body");
                }
            }

            // The hierarchy of the types of this assembly has no cycle (a type that is its own base would not end).
            auto & supers = __mt_manager<__tidx_t::super_type>();
            std::vector<uint8_t> mark(types.count(), 0);       // 0: not seen, 1: on the path, 2: done.
            std::vector<std::pair<size_t, size_t>> path;       // (type, the next super type to see)

            for (size_t start = 0, n = types.count(); start < n; start++)
            {
                if (mark[start] != 0)
                    continue;

                path.push_back({ start, 0 });
                mark[start] = 1;

                while (!path.empty())
                {
                    size_t type = path.back().first, next = path.back().second++;
                    ref_t list = types[type].super_types;

                    if (list.is_indirect() || next >= list.count)
                    {
                        mark[type] = 2;
                        path.pop_back();
                        continue;
                    }

                    size_t row = (size_t)list.index + next;
                    if (row >= supers.count())
                        continue;

                    ref_t base = supers[row].type;
                    if (base.extra != (int32_t)mt_type_extra_t::general || base.index >= types.count())
                        continue;

                    if (mark[base.index] == 1)
                        fail("the type " + std::to_string(base.index) + " is its own base type (through the type " + std::to_string(type) + ")");

                    if (mark[base.index] == 0)
                    {
                        mark[base.index] = 1;
                        path.push_back({ (size_t)base.index, 0 });
                    }
                }
            }

            #undef __RowsOf
        }

        void __init_search_datas()
        {
            // init type search map
            auto & type_mgr = __mt_manager<__tidx_t::type>();
            __general_type_map.init(type_mgr.count());

            for (int index = 0, end = index + type_mgr.count(); index < end; index++)
            {
                rt_mt_t<__tidx_t::type> & mt = type_mgr[index];
                __general_type_map.append(__general_type_key_t(
                        __to_sid(mt.namespace_), __to_sid(mt.name), (int)mt.generic_params.count
                    ), index
                );
            }

            __general_type_map.commit();            
        }
    };

    ////////// ////////// ////////// ////////// //////////
    // layout 1

    // Base class of assembly loader for version 1.
    template<typename reader_t, __lv_t rlv>
    class __rt_assembly_loader_super_t<reader_t, 1, rlv>
        : public __rt_assembly_loader_super_t<reader_t, 0, rlv>
    {
        typedef __rt_assembly_loader_super_t<reader_t, 0, rlv> __super_t;

    public:
        using __super_t::__super_t;
    };

    ////////// ////////// ////////// ////////// //////////

    // Assembly loader for version 1.
    template<__lv_t lv>
    class __rt_assembly_loader_t
        : public __rt_assembly_loader_super_t<__rt_assembly_loader_t<lv>, lv>
    {
    public:
        typedef __rt_assembly_loader_super_t<__rt_assembly_loader_t<lv>, lv> __super_t;

        using __super_t::__super_t;
    };

    ////////// ////////// ////////// ////////// //////////

    // Runtime assembly.
    template<__lv_t lv>
    class __rt_assembly_t : public rt_assembly_t
    {
        typedef rt_assembly_t __super_t;
        typedef __rt_assembly_loader_t<lv> __loader_t;
        template<__tidx_t tidx> using __mt_t = typename __loader_t::template mt_t<tidx>;

    public:

        // Constructor.
        __rt_assembly_t(rt_context_t & ctx, xistream_t & stream)
            : __loader(ctx, stream, *this)
        { }

        // Converts string to sid.
        virtual rt_sid_t to_sid(res_t s) override
        {
            return __loader.to_sid(s);
        }

        // Converts string to sid.
        virtual rt_sid_t to_sid(const string_t & s) override
        {
            return __to_sid(s);
        }

        // Returns name.
        virtual rt_sid_t get_name() override
        {
            mt_assembly_t * mt = this->mt;
            return __loader.to_sid(mt->name);
        }

        // Returns entry point of assembly. the main method.
        virtual rt_method_t * get_entry_point() override
        {
            return __loader.get_entry_point();
        }

        // The static constructors of the types that are not generic.
        virtual void each_static_constructor(const std::function<void (ref_t)> & f) override
        {
            auto & methods = __mt_manager<__tidx_t::method>();

            for (int index = 0, count = methods.count(); index < count; index++)
            {
                if (methods[index].trait != method_trait_t::static_constructor)
                    continue;

                ref_t ref((uint32_t)index, 1, (int32_t)mt_member_extra_t::internal);

                rt_general_type_t * host = get_host_by_method_ref(ref);
                if (host != nullptr && !host->is_generic_template())
                    f(ref);
            }
        }

        virtual method_shape_t get_method_shape(ref_t ref) override
        {
            method_shape_t shape;

            switch ((mt_member_extra_t)ref.extra)
            {
                case mt_member_extra_t::internal: {
                    auto & methods = __mt_manager<__tidx_t::method>();
                    if (ref.index >= methods.count())
                        return shape;

                    auto & mt = methods[ref.index];
                    shape.ok = true;
                    ref_range_t range = __mt_manager<__tidx_t::param>().resolve(mt.params);
                    shape.param_count = (int)range.count;
                    if (range.count > 0 && (size_t)range.index + range.count <= __mt_manager<__tidx_t::param>().count())
                    {
                        for (size_t k = range.index, end = k + range.count; k < end; k++)
                        {
                            shape.param_types.push_back(__mt_manager<__tidx_t::param>()[k].type);
                            shape.param_ptypes.push_back(__mt_manager<__tidx_t::param>()[k].param_type);
                        }
                    }

                    shape.ret_type = mt.type;
                    shape.static_known = true;
                    shape.is_static = ((decorate_value_t)mt.decorate).is_static;
                }   break;

                case mt_member_extra_t::import: {
                    auto & methods = __mt_manager<__tidx_t::method_ref>();
                    if (ref.index >= methods.count())
                        return shape;

                    auto & mt = methods[ref.index];
                    shape.ok = true;
                    ref_range_t range = __mt_manager<__tidx_t::method_ref_param>().resolve(mt.params);
                    shape.param_count = (int)range.count;
                    if (range.count > 0 && (size_t)range.index + range.count <= __mt_manager<__tidx_t::method_ref_param>().count())
                    {
                        for (size_t k = range.index, end = k + range.count; k < end; k++)
                        {
                            shape.param_types.push_back(__mt_manager<__tidx_t::method_ref_param>()[k].type);
                            shape.param_ptypes.push_back(__mt_manager<__tidx_t::method_ref_param>()[k].ptype);
                        }
                    }

                    shape.ret_type = mt.type;
                }   break;

                case mt_member_extra_t::generic: {
                    auto & methods = __mt_manager<__tidx_t::generic_method>();
                    if (ref.index >= methods.count())
                        return shape;

                    ref_t template_ = methods[ref.index].template_;
                    if ((mt_member_extra_t)template_.extra == mt_member_extra_t::generic)
                        return shape;

                    shape = get_method_shape(template_);
                    shape.generic_instance = true;
                }   break;

                default:
                    break;
            }

            return shape;
        }

        virtual int get_array_dimension(ref_t ref) override
        {
            auto & types = __mt_manager<__tidx_t::array_type>();
            return ref.index < types.count()? (int)types[ref.index].dimension : -1;
        }

        virtual bool get_generic_type_template(ref_t ref, ref_t * out_template) override
        {
            auto & types = __mt_manager<__tidx_t::generic_type>();
            if (ref.index >= types.count())
                return false;

            *out_template = types[ref.index].template_;
            return true;
        }

        // The rows of a metadata table.
        virtual size_t get_table_rows(mt_table_index_t table) override
        {
            switch (table)
            {
                #define __Rows(_t)  case __tidx_t::_t: return __mt_manager<__tidx_t::_t>().count();

                __Rows(type) __Rows(type_ref) __Rows(generic_type) __Rows(array_type) __Rows(generic_param) __Rows(type_def_param)
                __Rows(const_value_type) __Rows(method) __Rows(method_ref) __Rows(generic_method) __Rows(field) __Rows(field_ref)
                __Rows(generic_field) __Rows(position_field)

                #undef __Rows

                default:
                    return (size_t)-1;
            }
        }

        // Gets method body.
        virtual rt_bytes_t get_method_body(rt_method_t * method) override
        {
            _A(method != nullptr);

            return __loader.read_bytes(method->mt->body);
        }

        // The resources.
        virtual int get_resource_count() override
        {
            return (int)__mt_manager<__tidx_t::resource>().count();
        }

        virtual rt_sid_t get_resource_name(int index) override
        {
            return __to_sid(__metadata_at<__tidx_t::resource>(ref_t(index)).name);
        }

        virtual rt_bytes_t get_resource_bytes(int index) override
        {
            return __loader.read_bytes(__metadata_at<__tidx_t::resource>(ref_t(index)).data);
        }

        // Gets name of field.
        virtual rt_sid_t get_name(rt_field_t * field) override
        {
            _A(field != nullptr);

            return __to_sid((*field)->name);
        }

        // Gets name of method.
        virtual rt_sid_t get_name(rt_method_t * method) override
        {
            _A(method != nullptr);

            return __to_sid((*method)->name);
        }

        // Gets method ref.
        virtual rt_method_ref_t * get_method_ref(ref_t ref) override
        {
            return __entity_at<__tidx_t::method_ref>(ref);
        }

        // The number of the types that the assembly defines.
        virtual int get_type_count() override
        {
            return (int)__mt_manager<__tidx_t::type>().count();
        }

        // The number of the assemblies that this one refers to.
        virtual int assembly_ref_count() override
        {
            return (int)__mt_manager<__tidx_t::assembly_ref>().count();
        }

        // Gets field ref.
        virtual rt_field_ref_t * get_field_ref(ref_t ref) override
        {
            return __entity_at<__tidx_t::field_ref>(ref);
        }

        // Gets type ref.
        virtual rt_type_ref_t * get_type_ref(ref_t ref) override
        {
            return __entity_at<__tidx_t::type_ref>(ref);
        }

        // Gets assembly ref.
        virtual rt_assembly_ref_t * get_assembly_ref(ref_t ref) override
        {
            return __entity_at<__tidx_t::assembly_ref>(ref);
        }

        // Gets name of assembly ref.
        virtual rt_sid_t get_name(rt_assembly_ref_t * assembly_ref) override
        {
            _A(assembly_ref != nullptr);

            return __to_sid(assembly_ref->mt->name);
        }

        // Gets package name of assembly ref.
        virtual rt_sid_t get_package(rt_assembly_ref_t * assembly_ref) override
        {
            _A(assembly_ref != nullptr);

            return __to_sid(assembly_ref->mt->package);
        }

        // Gets general type of ref.
        virtual rt_general_type_t * get_type(ref_t ref) override
        {
            return __entity_at<__tidx_t::type>(ref);
        }

        // Gets general type of specified namespace, name and generic param count.
        virtual rt_general_type_t * get_type(rt_sid_t ns, rt_sid_t name,
                                    int generic_param_count) override
        {
            return __loader.get_type(ns, name, generic_param_count);
        }

        // Gets general type by specified namespace, name and generic param count.
        virtual rt_general_type_t * get_type(const string_t & ns, const string_t & name,
                                    int generic_param_count) override
        {
            return __loader.get_type(__to_sid(ns), __to_sid(name), generic_param_count);
        }

        // Gets name of general type.
        virtual rt_sid_t get_name(rt_general_type_t * type) override
        {
            _A(type != nullptr);

            return __to_sid(type->mt->name);
        }

        // Gets array type metadata.
        virtual rt_mt_t<__tidx_t::array_type> * mt_of_array(ref_t ref) override
        {
            return &__metadata_at<__tidx_t::array_type>(ref);
        }

        // Gets generic type metadata.
        virtual rt_mt_t<__tidx_t::generic_type> * mt_of_generic_type(ref_t ref) override
        {
            return &__metadata_at<__tidx_t::generic_type>(ref);
        }

        // Gets the metadata of the type of a constant.
        virtual rt_mt_t<__tidx_t::const_value_type> * mt_of_const_value_type(ref_t ref) override
        {
            return &__metadata_at<__tidx_t::const_value_type>(ref);
        }

        // Gets the metadata of a node of the expression of a constant that is calculated from generic params.
        virtual rt_mt_t<__tidx_t::generic_constraint_node> * mt_of_constraint_node(ref_t ref) override
        {
            return &__metadata_at<__tidx_t::generic_constraint_node>(ref);
        }

        // Gets the metadata of a constraint on the types of a generic param.
        virtual rt_mt_t<__tidx_t::generic_constraint> * mt_of_generic_constraint(ref_t ref) override
        {
            return &__metadata_at<__tidx_t::generic_constraint>(ref);
        }

        // Gets generic field metadata.
        virtual rt_mt_t<__tidx_t::generic_field> * mt_of_generic_field(ref_t ref) override
        {
            return &__metadata_at<__tidx_t::generic_field>(ref);
        }

        // Gets position field metadata.
        virtual rt_mt_t<__tidx_t::position_field> * mt_of_position_field(ref_t ref) override
        {
            return &__metadata_at<__tidx_t::position_field>(ref);
        }

        // Gets generic method metadata.
        virtual rt_mt_t<__tidx_t::generic_method> * mt_of_generic_method(ref_t ref) override
        {
            return &__metadata_at<__tidx_t::generic_method>(ref);
        }

        /*
        // Gets generic type of ref.
        virtual rt_generic_type_t * get_generic_type(ref_t ref) override
        {
            return __entity_at<__tidx_t::generic_type>(ref);
        }
        */

        // Gets method of ref.
        virtual rt_method_t * get_method(ref_t ref) override
        {
            return __entity_at<__tidx_t::method>(ref);
        }

        // Gets field of ref.
        virtual rt_field_t * get_field(ref_t ref) override
        {
            return __entity_at<__tidx_t::field>(ref);
        }

        // Gets property of ref.
        virtual rt_property_t * get_property(ref_t ref) override
        {
            return __entity_at<__tidx_t::property>(ref);
        }

        // Gets event of ref.
        virtual rt_event_t * get_event(ref_t ref) override
        {
            return __entity_at<__tidx_t::event>(ref);
        }

        // Gets the attributes of the assembly.
        virtual ref_t get_attributes() override
        {
            mt_assembly_t * mt = this->mt;
            return mt->attributes;
        }

        // Gets attribute of ref.
        virtual rt_attribute_t * get_attribute(ref_t ref) override
        {
            return __entity_at<__tidx_t::attribute>(ref);
        }

        // Gets attribute argument of ref.
        virtual rt_attribute_argument_t * get_attribute_argument(ref_t ref) override
        {
            return __entity_at<__tidx_t::attribute_argument>(ref);
        }

        // Gets the value of the constant of ref.
        virtual cvalue_t get_constant(ref_t ref) override
        {
            return __loader.read_constant(__metadata_at<__tidx_t::constant>(ref));
        }

        // Returns whether the constant is a type, and its type ref.
        virtual bool get_constant_type(ref_t ref, ref_t * out_type_ref) override
        {
            if (ref == ref_t::null)
                return false;

            mt_constant_t & mt = __metadata_at<__tidx_t::constant>(ref);
            if (to_cvalue_type(mt.constant_type) != cvalue_type_t::type)
                return false;

            *out_type_ref = *(ref_t *)mt.data2;
            return true;
        }

        // Gets param of ref.
        virtual rt_param_t  * get_param(ref_t ref) override
        {
            return __entity_at<__tidx_t::param>(ref);
        }

        // Gets generic method of ref.
        virtual rt_generic_method_t * get_generic_method(ref_t ref,
                                    const generic_param_manager_t * gp_mgr) override
        {
            return __entity_at<__tidx_t::generic_method>(ref, gp_mgr);
        }

        // Gets generic argument of ref.
        virtual rt_generic_argument_t * get_generic_argument(ref_t ref) override
        {
            return __entity_at<__tidx_t::generic_argument>(ref);
        }

        // Gets generic param.
        virtual rt_generic_param_t * get_generic_param(ref_t ref) override
        {
            return __entity_at<__tidx_t::generic_param>(ref);
        }

        // Gets base type of ref.
        virtual rt_super_type_t * get_super_type(ref_t ref) override
        {
            return __entity_at<__tidx_t::super_type>(ref);
        }

        // Gets nest type of ref.
        virtual rt_nest_type_t  * get_nest_type(ref_t ref) override
        {
            return __entity_at<__tidx_t::nest_type>(ref);
        }

        // Enums methods.
        virtual bool each_methods(ref_t methods, __each_method_func_t f) override
        {
            return __mt_manager<__tidx_t::method>().each(methods, f);
        }

        // Enums fields.
        virtual bool each_fields(ref_t fields, __each_field_func_t f) override
        {
            return __mt_manager<__tidx_t::field>().each(fields, f);
        }

        // Enums params.
        virtual bool each_params(ref_t params, __each_param_func_t f) override
        {
            return __mt_manager<__tidx_t::param>().each(params, f);
        }

        // Enums the implementations of the interface methods.
        virtual bool each_interface_impls(ref_t impls, __each_interface_impl_func_t f) override
        {
            return __mt_manager<__tidx_t::interface_impl>().each(impls, f);
        }

        // Resolves a ref of a range of items.
        virtual ref_range_t range_of(ref_t ref) override
        {
            return __mt_manager<__tidx_t::range>().resolve(ref);
        }

        // Gets host type by method ref.
        virtual rt_general_type_t * get_host_by_method_ref(ref_t method_ref) override
        {
            return __loader.search_host([this, index=method_ref.index](
                                        const rt_mt_t<__tidx_t::type> & mt) {
                ref_range_t m = range_of(mt.methods);
                return index < m.index? -1 : index >= m.index + m.count? 1 : 0;
            });
        }

        // Gets host type by field ref.
        virtual rt_general_type_t * get_host_by_field_ref(ref_t field_ref) override
        {
            return __loader.search_host([this, index=field_ref.index](
                                        const rt_mt_t<__tidx_t::type> & mt) {
                ref_range_t f = range_of(mt.fields);
                return index < f.index? -1 : index >= f.index + f.count? 1 : 0;
            });
        }

        // Gets host by nest type ref.
        virtual rt_general_type_t * get_host_by_nest_type_ref(ref_t nest_type_ref) override
        {
            auto it = __nest_type_map.find(nest_type_ref);
            if (it == __nest_type_map.end())
                return nullptr;

            rt_general_type_t * t = __loader.search_host([this, index=*it](
                                        const rt_mt_t<__tidx_t::type> & mt) {
                ref_range_t f = range_of(mt.nest_types);
                return index < f.index? -1 : index >= f.index + f.count? 1 : 0;
            });

            return t;
        }

        // Gets method ref param by ref.
        virtual rt_method_ref_param_t * get_method_ref_param(ref_t ref) override
        {
            return __entity_at<__tidx_t::method_ref_param>(ref);
        }

        // Loads assembly.
        void load()
        {
            __loader.load();
            __init_search_datas();
        }

    private:
        __loader_t __loader;
        std::map<rt_sid_t, rt_general_type_t *> __types;
        al::fixed_map_t<ref_t, int> __nest_type_map;

        // Init search datas.
        void __init_search_datas()
        {
            // init nest type seach map
            auto & nest_type_mgr = __mt_manager<__tidx_t::nest_type>();

            __nest_type_map.init(nest_type_mgr.count());

            for (int index = 0, end = index + nest_type_mgr.count(); index < end; index++)
            {
                rt_mt_t<__tidx_t::nest_type> & mt = nest_type_mgr[index];
                __nest_type_map.append(mt.type, index);
            }

            __nest_type_map.commit();
        }

        // Returns entity at ref.
        template<__tidx_t tidx, typename ... _args_t>
        __entity_t<tidx> * __entity_at(ref_t ref, _args_t && ... args)
        {
            return __loader.template entity_at<tidx>(ref, std::forward<_args_t>(args) ...);
        }

        // Gets metadata at ref.
        template<__tidx_t tidx> rt_mt_t<tidx> & __metadata_at(ref_t ref)
        {
            return __loader.template metadata_at<tidx>(ref);
        }

        // Gets metadata manager.
        template<__tidx_t tidx> mt_manager_t<tidx, __mt_t<tidx>> & __mt_manager()
        {
            return __loader.template mt_manager<tidx>();
        }

        // Gets sid of specified string resource.
        rt_sid_t __to_sid(res_t s)
        {
            return __loader.to_sid(s);
        }

        // Gets sid of specified string.
        rt_sid_t __to_sid(const string_t & s)
        {
            return __loader.get_spool().to_sid(s);
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Loads assembly from stream.
    template<__lv_t lv>
    __rt_assembly_t<lv> * __load_rt_assembly(rt_context_t & ctx, xistream_t & stream)
    {
        __rt_assembly_t<lv> * assembly = memory_t::new_obj<__rt_assembly_t<lv>>(
            ctx.memory, ctx, stream
        );

        assembly->load();
        return assembly;
    }

    // Loads assembly from stream.
    rt_assembly_t * load_assembly(rt_context_t & ctx, xistream_t & stream)
    {
        mt_guide_t guide;
        assembly_read_guide(stream, &guide);

        rt_assembly_t * assembly;

        switch (guide.layout)
        {
            case 1:
                assembly = __load_rt_assembly<1>(ctx, stream);
                break;

            default:
                throw _ED(assembly_error_code_t::unsupported_layout, guide.layout);
        }

        return assembly;
    }

    // Loads assembly from assembly file.
    rt_assembly_t * load_assembly(rt_context_t & ctx, const string_t & path)
    {
        file_xistream_t fs;
        fs.open(path);

        return load_assembly(ctx, fs/*, ref_loader*/);
    }

    // Loads assembly by path and assembly name.
    rt_assembly_t * load_assembly(rt_context_t & ctx, const string_t & path,
            const string_t & package, const string_t & name)
    {
        if (package.empty())
        {
            return load_assembly(ctx,
                _F(_T("%1%/%2%.%3%"), path, name, JC_ASSEMBLY_EXT)
            );
        }

        X_UNEXPECTED();
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::rt


