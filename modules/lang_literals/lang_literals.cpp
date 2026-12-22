#include <lang_literals.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>
#include <modules/lang_package.h>
#include "literal_check.h"

namespace X_ROOT_NS::modules::lang_literals {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The reader of the forms of the language (docs/literals.md): the reader of the family that reads them and nothing else, at the places where one
        // can start. The other languages of the file leave the forms to it (literal_forms_elsewhere), and it extends their readings (`"abc"u8` is more than `"abc"`).
        class literals_token_reader_t : public common_token_reader_t
        {
            typedef common_token_reader_t __super_t;

        public:
            literals_token_reader_t(token_reader_context_t & context)
                : __super_t(context, nullptr, __options_of_forms())
            { }

            // The code that it reads alone (no file has it so): the reader that reads the forms when the file has the language.
            virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override
            {
                return __context.compile_context.new_obj<common_token_enumerator_t>(__context, nullptr, code, length, file);
            }

        private:
            static common_reader_options_t __options_of_forms()
            {
                common_reader_options_t options;
                options.forms = common_forms_t::only;
                options.tags = &literal_tags();

                return options;
            }
        };

        // The service of the language: the services of the language that it is over, with nothing changed. The language is a member of a file,
        // what it gives is its reader.
        class literals_lang_service_t : public lang_service_extension_t
        {
            typedef lang_service_extension_t __super_t;

        public:
            using __super_t::__super_t;

            // The reader of the forms is one of those that read the code of a file.
            virtual bool has_own_lexer() override { return true; }

            virtual token_reader_t * create_member_token_reader(token_reader_context_t & context) override
            {
                return context.new_obj<literals_token_reader_t>(context);
            }

            // The service over the services of the languages before it in a file.
            virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override
            {
                return context.new_obj<literals_lang_service_t>(base);
            }

            X_TO_STRING_IMPL(_T("literals_lang_service_t"))
        };
    }

    // Constructor: the services of cs. Its names are lit and literals (the factory knows both, see add_lang_alias).
    literals_lang_t::literals_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("literals"), __default_name__)
    {
        set_service(new_obj<literals_lang_service_t>(new_common_service()));
    }

    const char_t * const literals_lang_t::__default_name__ = _T("lit");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_literals

////////// ////////// ////////// ////////// //////////

// The package: the language literals (using language literals;, <%lit ... %> is not a block language).
X_LANG_PACKAGE(literals)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_literals::literals_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("literals"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Literals"));
}
