#include <compile.h>
#include <compile_docs.h>
#include <compile_debug.h>
#include <lib.h>
#include <mutex>
#include <map>
#include <algorithm>

// The debug information: see compile_debug.h.
namespace X_ROOT_NS::modules::compile {

    using namespace core;

    void debug_body_braces(statement_compile_context_t & ctx, method_body_t * body, bool open);

    namespace {

        enum class __mode_t { none, embed, file };

        __mode_t __mode = __mode_t::none;
        std::mutex __mutex;

        // The text of each method, by its id (the order of the ids makes the output the same on every run).
        std::map<string_t, string_t> __methods;

        // The starts of the lines of a source code.
        std::map<const char_t *, std::vector<const char_t *>> __lines;

        // The line and the column (from 1) of a place of the source code.
        void __position(const char_t * source, const char_t * p, int & line, int & column)
        {
            auto it = __lines.find(source);
            if (it == __lines.end())
            {
                std::vector<const char_t *> starts { source };
                for (const char_t * s = source; *s != _T('\0'); s++)
                {
                    if (*s == _T('\n'))
                        starts.push_back(s + 1);
                }

                it = __lines.emplace(source, std::move(starts)).first;
            }

            const std::vector<const char_t *> & starts = it->second;
            auto pos = std::upper_bound(starts.begin(), starts.end(), p);
            size_t index = pos - starts.begin() - 1;

            line = (int)index + 1;
            column = (int)(p - starts[index]) + 1;
        }

        void __collect(method_t * method, xil_pool_t & pool, const std::vector<debug_point_t> & points,
                                                             const std::vector<debug_local_t> & locals)
        {
            if (points.empty() && locals.empty())
                return;

            stringstream_t ss;
            const code_file_t * source_file = nullptr;

            std::lock_guard<std::mutex> lock(__mutex);

            struct item_t { xil_index_t index; int line, column, end_line, end_column; };
            std::vector<item_t> items;

            for (const debug_point_t & point : points)
            {
                code_unit_t cu = point.unit->file->resolve(*point.unit);
                if (cu.file == nullptr || cu.file->get_source_code() == nullptr)
                    continue;

                if (source_file == nullptr)
                    source_file = cu.file;
                else if (source_file != cu.file)
                    continue;

                const char_t * source = cu.file->get_source_code();
                item_t item;
                item.index = pool.index_of(point.xil);
                __position(source, cu.s, item.line, item.column);

                // The end does not take the blanks and the line ends that a statement of some languages has at its end.
                int32_t length = std::max<int32_t>(cu.length, 0);
                while (length > 1 && (cu.s[length - 1] == _T(' ') || cu.s[length - 1] == _T('\t') || cu.s[length - 1] == _T('\r') || cu.s[length - 1] == _T('\n')))
                    length--;

                __position(source, cu.s + length, item.end_line, item.end_column);
                items.push_back(item);
            }

            std::stable_sort(items.begin(), items.end(), [](const item_t & a, const item_t & b) { return a.index < b.index; });

            // The name that the interpreter has for the method.
            // (The host type, the name, and the count of the xils: what the interpreter can tell of a method.)
            string_t host = method->host_type == nullptr? string_t() : method->host_type->to_full_name();
            if (is_general(method->host_type))
            {
                // (The full name begins with the name of the assembly; the interpreter does not tell it.)
                assembly_t * owner = ((general_type_t *)method->host_type)->assembly;
                string_t prefix = owner == nullptr || owner->name == nullptr? string_t() : (string_t)*owner->name + _T(".");
                if (!prefix.empty() && host.compare(0, prefix.size(), prefix) == 0)
                    host.erase(0, prefix.size());
            }

            ss << _T("name ") << host << _T(".")
               << (string_t)method->get_name() << _T("#") << pool.size() << _T("\n");

            if (source_file != nullptr)
                ss << _T("source ") << source_file->get_file_path() << _T("\n");

            for (const item_t & item : items)
                ss << _T("point ") << item.index << _T(" ") << item.line << _T(":") << item.column << _T("-")
                   << item.end_line << _T(":") << item.end_column << _T("\n");

            // The arguments, as the interpreter numbers them: this of an instance method first.
            int argument = 0;
            if (!method->is_static())
                ss << _T("param ") << argument++ << _T(" this : ") << (method->host_type == nullptr? string_t(_T("?")) : method->host_type->to_string()) << _T("\n");

            if (method->params != nullptr)
            {
                for (param_t * param : *method->params)
                    ss << _T("param ") << argument++ << _T(" ") << (string_t)param->name << _T(" : ") << param->type_name->to_string() << _T("\n");
            }

            std::vector<debug_local_t> sorted(locals);
            std::stable_sort(sorted.begin(), sorted.end(), [](const debug_local_t & a, const debug_local_t & b) {
                return a.index < b.index;
            });

            for (const debug_local_t & local : sorted)
                ss << _T("local ") << local.index << (local.is_temp? _T(" temp ") : _T(" var ")) << local.name << _T(" : ")
                   << (local.type == nullptr? string_t(_T("?")) : local.type->to_string()) << _T("\n");

            __methods[doc_id_of_member(method)] = ss.str();
        }

        string_t __text(const string_t & assembly_name)
        {
            stringstream_t ss;
            ss << _T("apdb 1 ") << assembly_name << _T("\n");

            std::lock_guard<std::mutex> lock(__mutex);
            for (auto && it : __methods)
                ss << _T("method ") << it.first << _T("\n") << it.second;

            return ss.str();
        }

        string_t __name_of(assembly_t * assembly)
        {
            return assembly == nullptr || assembly->name == nullptr? string_t() : (string_t)*assembly->name;
        }

        void __embed(assembly_t * assembly)
        {
            if (assembly == nullptr || __mode != __mode_t::embed)
                return;

            string_t name = __name_of(assembly);
            string_t text = __text(name);
            std::string bytes = string_convert<char_t, char>(text);

            assembly_resource_t resource;
            resource.name = debug_resource_name(name);
            resource.data.assign((const byte_t *)bytes.data(), (const byte_t *)bytes.data() + bytes.size());
            assembly->resources.push_back(std::move(resource));
        }
    }

    string_t debug_resource_name(const string_t & assembly_name)
    {
        return assembly_name + _T(".apdb");
    }

    void debug_begin_project(const string_t & mode)
    {
        {
            std::lock_guard<std::mutex> lock(__mutex);
            __methods.clear();
            __lines.clear();
        }

        __mode = mode == _T("embed")? __mode_t::embed : mode == _T("file")? __mode_t::file : __mode_t::none;

        if (__mode == __mode_t::none)
        {
            core::debug_info_hook = nullptr;
            core::debug_braces_hook = nullptr;
            core::late_resources_hook = nullptr;
        }
        else
        {
            core::debug_info_hook = &__collect;
            core::debug_braces_hook = &debug_body_braces;
            core::late_resources_hook = &__embed;
        }
    }

    void debug_write_file(assembly_t * assembly, const string_t & assembly_path)
    {
        if (assembly == nullptr || __mode != __mode_t::file || assembly_path.empty())
            return;

        string_t base = assembly_path;
        string_t::size_type dot = base.find_last_of(_T('.'));
        string_t::size_type slash = base.find_last_of(_T("/\\"));
        if (dot != string_t::npos && (slash == string_t::npos || dot > slash))
            base = base.substr(0, dot);

        std::string bytes = string_convert<char_t, char>(__text(__name_of(assembly)));
        lib::write_all_bytes(lib::path_t(base + _T(".apdb")), (const byte_t *)bytes.data(), bytes.size());
    }

}   // namespace X_ROOT_NS::modules::compile
