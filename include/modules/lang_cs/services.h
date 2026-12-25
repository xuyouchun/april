#ifndef __LANG_CS_SERVICES_H__
#define __LANG_CS_SERVICES_H__

#include <modules/lang_cs.h>
#include <modules/lang_base/services.h>
#include <modules/lang_cs/cs_analyze_tree.h>

namespace X_ROOT_NS::modules::lang_cs {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // The service of cs: its grammar and what it says about itself. The builders of the nodes are those of the base service.
    class cs_lang_service_t : public lang_base::base_lang_service_t
    {
    public:
        cs_lang_service_t(lang_t * lang) : lang_base::base_lang_service_t(lang) { }

        // lang_statement_analyze_service_t
        virtual const string_t get_analyze_pattern(global_context_t & context) override;

        // Merging: the rules of cs are a segment of the patterns of the file (`%language csharp`), as the rules of the other languages.
        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // cs as the language of a block (<%cs ... %> in a file of vb): its rules and the root of the block, the statements between the flags.
        virtual bool merge_block_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // Merging: cs in a file with others is a layer over the languages before it, that takes its name off the rules and the tokens of its segment.
        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override;

        // cs is a main language: it takes no parameters, and the languages that are written in it get these values by default (docs/lang-params.md).
        virtual bool is_main_language() override { return true; }
        virtual void publish_default_params(lang_params_t & defaults) override
        {
            defaults[_T("case")]    = _T("sensitive");
            defaults[_T("block")]   = _T("brace");
            defaults[_T("phrases")] = _T("joined");
            defaults[_T("index")]   = _T("square");
        }

        X_TO_STRING_IMPL(_T("cs_lang_service_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // The layer of cs in a file that has many languages: the names of its segment (csharp::name) are the names of the base.
    class cs_member_service_t : public lang_service_extension_t
    {
    public:
        cs_member_service_t(lang_service_base_t * base) : lang_service_extension_t(base) { }

        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        X_TO_STRING_IMPL(_T("cs_member_service_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // The language cs.
    class cs_lang_t : public lang_base_t
    {
    public:
        cs_lang_t(const lang_create_args_t & args)
            : lang_base_t(args.lang_id, _T("csharp"), __default_name__)
        {
            set_service(new_obj<cs_lang_service_t>(this));
        }

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("cs_lang_t"))
    };

}   // namespace X_ROOT_NS::modules::lang_cs

#endif //__LANG_CS_SERVICES_H__
