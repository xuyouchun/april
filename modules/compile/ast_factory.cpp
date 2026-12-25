
#include "compile.h"
#include <compile_docs.h>

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    typedef ast_build_error_code_t e_t;
    typedef token_tag_t __tag_t;
    typedef lang_ast_build_elements_t __elements_t;

    ////////// ////////// ////////// ////////// //////////

    // Root ast node.
    class __root_ast_node_t : public document_ast_node_t
    {
        typedef document_ast_node_t __super_t;

    public:
        using __super_t::__super_t;
        __root_ast_node_t(ast_context_t & context) : __context(context) { }

        // The editors complete `using x.`: the namespaces that the file can name (the ones of the assemblies that it imports, System is one) are told once for the file.
        virtual void on_document_ready(ast_walk_context_t & walk_context, document_t * document) override
        {
            bool wants_namespaces = symbol_query_wants_namespaces(document);

            const code_unit_t * cu = nullptr;
            for (size_t index = 0, count = this->child_count(); cu == nullptr && index < count; index++)
            {
                ast_node_t * child = this->child_at(index);
                cu = child == nullptr? nullptr : child->get_code_unit();
            }

            // (The types that the code can name are told for a file that has a place that is completed, the namespaces for the files that have none told.)
            bool wants_types = cu != nullptr && symbol_query_wants_types(cu);
            if (cu == nullptr || (!wants_namespaces && !wants_types))
                return;

            std::set<string_t> names;
            auto add = [&](const string_t & full) {
                for (size_t at = 0; at <= full.size(); at++)
                {
                    if (at > 0 && (at == full.size() || full[at] == _T('.')))
                        names.insert(full.substr(0, at));
                }
            };

            std::vector<assembly_t *> assemblies { &walk_context.assembly };
            for (import_t * import : document->all_imports())
            {
                assembly_t * assembly = nullptr;
                try { assembly = walk_context.load_assembly(to_mname(import->package), to_mname(import->assembly)); }
                catch (...) { }

                if (assembly != nullptr && std::find(assemblies.begin(), assemblies.end(), assembly) == assemblies.end())
                    assemblies.push_back(assembly);
            }

            for (assembly_t * assembly : assemblies)
            {
                if (!wants_namespaces)
                    break;

                bool compiling = assembly == &walk_context.assembly;
                string_t assembly_name = assembly->name == nullptr? string_t() : (string_t)*assembly->name;
                if (!compiling && !assembly_name.empty())
                    add(assembly_name);

                // (The namespace of a type of another assembly begins with the name of the assembly.)
                assembly->types.each_general_types([&](general_type_t * t) {
                    if (t->namespace_ == nullptr || t->namespace_->full_name == nullptr)
                        return;

                    string_t ns = (string_t)*t->namespace_->full_name;
                    if (!ns.empty())
                        add(compiling || assembly_name.empty()? ns : assembly_name + _T(".") + ns);
                });
            }

            if (wants_namespaces)
                symbol_query_namespaces(cu, std::vector<string_t>(names.begin(), names.end()));

            if (wants_types)
            {
                // It is told when the project is walked (the usings of the document and the types of the project are known then).
                assembly_t * compiling_assembly = &walk_context.assembly;
                symbol_query_defer([cu, document, assemblies, compiling_assembly]() {
                // The namespaces that the file uses (and the global one): the types of the assemblies that it imports are the ones that these have; the types of the project
                // are all told (a type of another namespace is written with its using).
                std::set<string_t> used;
                used.insert(string_t());
                document->all_using_namespaces([&](using_namespace_t * u) {
                    if (u != nullptr && u->ns != nullptr && !u->is_static && u->alias == name_t::null)
                        used.insert((string_t)*u->ns);
                });

                std::vector<std::tuple<string_t, string_t, char_t, int>> types;
                std::vector<general_type_t *> type_sources;
                std::set<std::tuple<string_t, string_t, int>> seen;
                for (assembly_t * assembly : assemblies)
                {
                    bool compiling = assembly == compiling_assembly;
                    string_t assembly_name = assembly->name == nullptr? string_t() : (string_t)*assembly->name;

                    assembly->types.each_general_types([&](general_type_t * t) {
                        string_t name = (string_t)t->name;
                        if (name.empty() || name.compare(0, 2, _T("__")) == 0 || name.find(_T('<')) != string_t::npos || name.find(_T('`')) != string_t::npos)
                            return;

                        string_t ns = t->namespace_ == nullptr || t->namespace_->full_name == nullptr? string_t() : (string_t)*t->namespace_->full_name;
                        string_t full = compiling || assembly_name.empty()? ns : (ns.empty()? assembly_name : assembly_name + _T(".") + ns);
                        if (!compiling && used.count(full) == 0)
                            return;

                        int generics = t->params == nullptr? 0 : (int)t->params->size();
                        if (!seen.insert(std::make_tuple(full, name, generics)).second)
                            return;

                        char_t kind = t->ttype == ttype_t::struct_? _T('s') : t->ttype == ttype_t::interface_? _T('i') : t->ttype == ttype_t::enum_? _T('e') : _T('c');
                        types.push_back(std::make_tuple(name, full, kind, generics));
                        type_sources.push_back(t);
                    });
                }

                // What the documents say of the types.
                std::vector<string_t> type_docs;
                for (general_type_t * t : type_sources)
                {
                    docs::doc_entry_t doc;
                    type_docs.push_back(doc_find(t, doc)? symbol_query_doc_json(doc) : string_t());
                }

                symbol_query_type_docs(cu, type_docs);
                symbol_query_types(cu, types, std::vector<string_t>(used.begin(), used.end()));
                });
            }
        }

    private:
        ast_context_t & __context;
    };

    //-------- ---------- ---------- ---------- ----------

    // Root ast builder.
    class __root_ast_builder_t : public tast_builder_t<__root_ast_node_t>
    {
        typedef tast_builder_t<__root_ast_node_t> __super_t;

    public:
        using __super_t::__super_t;

        // Applies token.
        virtual void apply_token(token_t * token, __apply_token_args_t & args) override { }

        // Applies ast node.
        virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
        {
            // The members that follow namespace A.B; belong to it.
            if (__file_namespace != nullptr && __file_namespace->append_member(node))
                return;

            (*this)->append(node);

            if (node->value() == (ast_value_t)__xcvalue_t::namespace_)
            {
                auto * ns = (namespace_ast_node_t *)node;
                if (ns->is_file_scoped() && __file_namespace == nullptr)
                    __file_namespace = ns;
            }
        }

        // Completed.
        virtual void completed(__completed_args_t & args) override
        {
            // The namespace was committed with no member.
            if (__file_namespace != nullptr)
                __file_namespace->on_commit();

            (*this)->on_commit();
        }

    private:
        namespace_ast_node_t * __file_namespace = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////

    // When branch matched.
    void ast_factory_t::match(const analyze_matched_items_t & items)
    {
        for (const analyze_matched_item_t & item : items)
        {
            __elements_t elements(__reader, item.begin_tag, item.end_tag);
            lang_ast_build_args_t args(item.value, elements);

            ast_node_t * ast_node = __build_ast(args);

            // The names of the node are compared as the language that made it says.
            if (ast_node != nullptr && item.node != nullptr)
            {
                ast_node->case_mode = (int8_t)__build_service->get_case_mode_of_rank(item.node->language_rank);
                if (ast_node->case_mode == 2)
                    ast_case_modes_used.store(true, std::memory_order_relaxed);
            }

            if (ast_node != nullptr)
                __reader.append_ast(item.begin_tag, item.end_tag, ast_node, item.node);
        }
    }

    // Builds ast nodes.
    ast_node_t * ast_factory_t::__build_ast(lang_ast_build_args_t & args)
    {
        if ((__node_value_t)args.node_value == __root_node_value)
        {
            // A language that translates its code builds its own root: it needs the tokens that the root has.
            if (auto * translate = dynamic_cast<lang_translate_service_t *>(__build_service))
                return translate->build_root(__ast_context, args);

            return __root_ast_builder_t(__ast_context, args).build();
        }

        return __build_service->build_ast(__ast_context, args);
    }

    // Returns the analyze result.
    ast_node_t * ast_factory_t::get_result()
    {
        return __reader.get_root_ast();
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns node flag.
    static const char_t * __get_node_flag(analyze_element_t & element)
    {
        const analyze_node_t * node = element.matched_node;

        if (node == nullptr)
            return _T("");

        return node->flag.c_str();
    }

    // Builds ast node.
    ast_node_t * ast_builder_t::build()
    {
        ast_node_t * node = this->create();
        if (node == nullptr)
            return nullptr;

        analyze_element_t * element;
        const code_unit_t * first = nullptr, * last = nullptr;

        while ((element = __args.elements.next()) != nullptr)
        {
            if (first == nullptr)
                first = last = element->code_unit();
            else
                last = element->code_unit();

            switch (element->type)
            {
                case analyze_element_type_t::token: {
                    ast_builder_apply_token_args_t args;
                    this->apply_token(element->token, args);
                }   break;

                case analyze_element_type_t::ast_node: {
                    ast_builder_apply_ast_args_t args { __get_node_flag(*element) };
                    this->apply_ast(element->ast_node, args);
                } break;

                default:
                    break;
            }
        }

        ast_builder_completed_args_t args { nullptr };
        this->completed(args);

        node->code_unit = combine_code_unit(__context.get_memory(), first, last);
        return node;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

