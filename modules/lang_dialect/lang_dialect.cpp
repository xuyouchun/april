
#include <modules/lang_dialect.h>

namespace X_ROOT_NS::modules::lang_dialect {

    using namespace core;
    using namespace compile;
    using namespace lang_apl;

    ////////// ////////// ////////// ////////// //////////

    // The pattern (__pattern) and the lexicon (__lexicon) of the language: modules/lang_dialect/text.src.
    #include "text.csec"

    ////////// ////////// ////////// ////////// //////////

    // The translation of a file: the C# text of the class, or the errors that the compiler of the dialect found (the first one, and the others in it).
    static bool __translate(const apl_syntax_t & root, const string_t & code, const apl_translate_info_t & info, string_t & text, lang_translate_error_t & error)
    {
        std::vector<dialect_error_t> errors;
        if (compile_dialect(root, code, text, errors))
            return true;

        for (size_t k = 0; k < errors.size(); k++)
        {
            lang_translate_error_t item;
            item.message = errors[k].message;
            item.line = errors[k].line;
            item.column = errors[k].column;

            if (k == 0)
                error = item;
            else
                error.others.push_back(item);
        }

        return false;
    }

    // The language `dialect`.
    apl_language_def_t dialect_language_def()
    {
        apl_language_def_t def;

        def.full_name = _T("System.Compiler.Languages.Dialect");
        def.name = _T("dialect");
        def.block = false;
        def.aliases.push_back(_T("dl"));
        def.info = _T("<info><description>The text of a language that is written in a few lines (a .dialect file).</description></info>");
        def.pattern = __pattern;
        def.lexicon = __lexicon;
        def.native_translate = __translate;

        return def;
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dialect
