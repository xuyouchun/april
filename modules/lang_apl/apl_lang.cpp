#include "apl_service.h"

namespace X_ROOT_NS::modules::lang_apl {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the tokens, the branches and the pattern of the language.
    apl_lang_t::apl_lang_t(const lang_create_args_t & args, const apl_language_data_t * data)
        : lang_base_t(args.lang_id, data->def.full_name.c_str(), (data->def.name.empty()? data->def.full_name : data->def.name).c_str()), __data(data)
    {
        set_service(new_obj<apl_lang_service_t>(new_base_service(args), args.lang_id, data));
    }

    ////////// ////////// ////////// ////////// //////////

    // A language that was added: the data, and the object that makes the language for the factory.
    struct apl_languages_t::__item_t : public object_t, public lang_creator_t
    {
        apl_language_data_t     data;
        lang_id_t               lang_id = unknown_lang_id;

        // Creates a language with specified arguments.
        virtual lang_t * create(memory_t * memory, const lang_create_args_t & args) override
        {
            _A(memory != nullptr);
            return memory_t::new_obj<apl_lang_t>(memory, args, &data);
        }

        // Destories a language.
        virtual void destory(memory_t * memory, lang_t * obj) override { }

        X_TO_STRING_IMPL(_T("apl_languages_t::__item_t"))
    };

    apl_languages_t::~apl_languages_t()
    {
        for (__item_t * item : __items)
            delete item;
    }

    namespace
    {
        // Throws the error of a language.
        [[noreturn]] void __throw(const apl_language_def_t & def, const string_t & message)
        {
            throw _E(compile::compile_error_code_t::unknown_lang,
                sprintf(_T("language \"%1%\": %2%"), def.full_name, message)
            );
        }

        // Adds a name of the language: it is not used by another one.
        void __add_name(simple_lang_factory_t & factory, lang_id_t lang_id, const string_t & name, bool full_name = false)
        {
            if (name.empty())
                return;

            lang_id_t found = factory.get_lang_id(name);
            if (found == lang_id && !full_name)
                return;

            factory.add_lang_alias(lang_id, name.c_str(), full_name);
        }
    }

    // Adds a language.
    lang_id_t apl_languages_t::add(simple_lang_factory_t & factory, const apl_language_def_t & def,
                                                                    apl_language_host_t * host)
    {
        // A language that has no name is the one of its full name (and of its aliases, if it has them).
        if (def.name.empty() && def.full_name.empty())
            __throw(def, _T("it has no name"));

        // A name is used by one language.
        auto check_name = [&](const string_t & name) {
            if (!name.empty() && factory.get_lang_id(name) != unknown_lang_id)
                __throw(def, sprintf(_T("the name \"%1%\" is used by another language"), name));
        };

        static const string_t system_prefix = _T("System.");
        bool has_system_prefix = def.full_name.compare(0, system_prefix.length(), system_prefix) == 0;

        check_name(def.name);
        for (const string_t & alias : def.aliases)
            check_name(alias);

        check_name(def.full_name);
        if (has_system_prefix)
            check_name(def.full_name.substr(system_prefix.length()));

        std::unique_ptr<__item_t> item(new __item_t());
        item->data.def = def;
        item->data.host = host;

        // The parameters: a line for each key, `key=value1|value2` (the first value is the default).
        {
            size_t count = 1;
            lang_param_decl_t decl;
            string_t word;
            bool in_values = false;

            auto flush_word = [&]() {
                size_t b = 0, e = word.size();
                while (b < e && (word[b] == _T(' ') || word[b] == _T('\t')))
                    b++;

                while (e > b && (word[e - 1] == _T(' ') || word[e - 1] == _T('\t') || word[e - 1] == _T('\r')))
                    e--;

                string_t text = word.substr(b, e - b);
                word.clear();

                if (!in_values)
                    decl.key = text;
                else
                    decl.values.push_back(text);
            };

            auto flush_line = [&]() {
                if (in_values)
                {
                    flush_word();
                    if (!decl.key.empty() && !decl.values.empty())
                    {
                        decl.default_value = decl.values.front();
                        count *= decl.values.size();
                        item->data.params.push_back(decl);
                    }
                }

                decl = lang_param_decl_t();
                word.clear();
                in_values = false;
            };

            for (size_t k = 0; k < def.params.length(); k++)
            {
                char_t c = def.params[k];
                if (c == _T('\n'))
                    flush_line();
                else if (c == _T('=') && !in_values)
                {
                    flush_word();
                    in_values = true;
                }
                else if (c == _T('|') && in_values)
                    flush_word();
                else
                    word.push_back(c);
            }

            flush_line();

            if (count > 256)
                __throw(def, _T("its parameters have more than 256 combinations"));
        }

        scan_apl_pattern(def.pattern, item->data.info);

        // The text of the pattern is right: it is told here, with its place, and not as an error of a code that has nothing to do with it.
        {
            size_t offset = 0;
            string_t problem = apl_pattern_problem(item->data.info, apl_public_rule_names(), offset);

            if (!problem.empty())
            {
                size_t line = 1, column = 1;
                for (size_t k = 0; k < offset && k < def.pattern.length(); k++)
                {
                    if (def.pattern[k] == _T('\n'))
                    {
                        line++;
                        column = 1;
                    }
                    else
                    {
                        column++;
                    }
                }

                __throw(def, sprintf(_T("the pattern is wrong at %1%:%2%: %3%"), line, column, problem));
            }
        }

        lexicon_error_t error;
        item->data.lexicon = lexicon_t::parse(def.lexicon, item->data.info.literals, error);
        if (item->data.lexicon == nullptr)
        {
            __throw(def, sprintf(_T("the lexicon is wrong at %1%:%2%: %3%"),
                                                    error.line, error.column, error.message));
        }

        // `nocase when key == value`: the key is a parameter of the language, and the value is one of its values.
        {
            string_t key, value;
            bool equal = true;
            if (item->data.lexicon->ignore_case_condition(key, value, equal))
            {
                auto decl = std::find_if(item->data.params.begin(), item->data.params.end(), [&](const lang_param_decl_t & d) { return d.key == key; });
                if (decl == item->data.params.end())
                    __throw(def, sprintf(_T("the lexicon says `nocase when %1% ...`: \"%1%\" is not a parameter of the language"), key));

                if (std::find(decl->values.begin(), decl->values.end(), value) == decl->values.end())
                    __throw(def, sprintf(_T("the lexicon says `nocase when %1% == %2%`: \"%2%\" is not a value of the parameter"), key, value));
            }
        }

        // The values of the tokens of the language are a range of the ids of the languages (after the ones of the common vocabulary): 767 of them.
        if (item->data.lexicon->kinds().size() >= (size_t)(lang_token_range_t::size - lang_token_range_t::common_size))
            __throw(def, _T("it has too many tokens (767 at most)"));

        // An operator of the lexicon is like one of C#: the service of the language (made when the language is used) cannot tell it.
        const std::vector<string_t> & kinds = item->data.lexicon->kinds();
        for (size_t k = 0; k < kinds.size(); k++)
        {
            string_t arity, like;
            if (item->data.lexicon->is_literal((int)k) || !item->data.lexicon->operator_of((int)k, arity, like))
                continue;

            char_t relation = _T('=');
            bool like_is_rule = false;
            string_t assoc;
            item->data.lexicon->operator_style_of((int)k, relation, like_is_rule, assoc);

            // Another operator of the lexicon: it is an operator of it, with the same count of operands side (a loop is not an operator).
            if (like_is_rule)
            {
                int other = item->data.lexicon->kind_of(like);
                string_t other_arity, other_like;

                if (other < 0 || item->data.lexicon->is_literal(other) || !item->data.lexicon->operator_of(other, other_arity, other_like))
                {
                    __throw(def, sprintf(_T("the token \"%1%\" is placed by the operator \"%2%\", and the lexicon has no such operator"), kinds[k], like));
                }

                continue;
            }

            const operator_property_t * found = apl_operator_like(arity, like);
            if (found == nullptr)
            {
                __throw(def, sprintf(_T("the token \"%1%\" is a %2% operator like \"%3%\", and C# has no such operator"),
                                                    kinds[k], arity, like));
            }

            // The same priority and another direction: the operators of one level have the same direction (`=` with left or right that is not the one of the operator).
            if (relation == _T('=') && ((assoc == _T("left") && found->direct != operator_direct_t::left_to_right)
                                     || (assoc == _T("right") && found->direct != operator_direct_t::right_to_left)))
            {
                __throw(def, sprintf(_T("the token \"%1%\" has the priority of \"%2%\" and not its direction (%3%): operators of one level have one direction"),
                                                    kinds[k], like, assoc));
            }
        }

        const string_t & primary_name = def.name.empty()? def.full_name : def.name;
        lang_id_t lang_id = factory.register_lang(primary_name.c_str(), item.get());
        item->lang_id = lang_id;
        factory.set_lang_from_assembly(lang_id, !item->data.info.entries.empty());

        for (const string_t & alias : def.aliases)
            __add_name(factory, lang_id, alias);

        // The full name, and the full name without System. : the code of April does not write it.
        if (def.full_name != primary_name)
            __add_name(factory, lang_id, def.full_name, true);

        if (has_system_prefix)
            __add_name(factory, lang_id, def.full_name.substr(system_prefix.length()), true);

        __items.push_back(item.release());
        return lang_id;
    }

    // Returns the data of a language.
    const apl_language_data_t * apl_languages_t::find(lang_id_t lang_id) const
    {
        for (const __item_t * item : __items)
        {
            if (item->lang_id == lang_id)
                return &item->data;
        }

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////

    // The pattern for the values of the parameters.
    string_t apl_language_data_t::pattern_for(const lang_params_t & values) const
    {
        if (params.empty())
            return def.pattern;

        // The number of the combination: the first key changes first.
        int ordinal = 0, weight = 1;
        for (const lang_param_decl_t & decl : params)
        {
            auto it = values.find(decl.key);
            string_t value = it == values.end()? decl.default_value : it->second;

            int position = 0;
            for (size_t k = 0; k < decl.values.size(); k++)
            {
                if (decl.values[k] == value)
                    position = (int)k;
            }

            ordinal += position * weight;
            weight *= (int)decl.values.size();
        }

        std::lock_guard<std::mutex> lock(__variants_mutex);

        auto found = __variants.find(ordinal);
        if (found != __variants.end())
            return found->second;

        string_t text;
        apl_error_t error;
        if (host == nullptr || !host->get_pattern_variant(def.host_index, ordinal, text, error))
        {
            throw _E(compile::compile_error_code_t::unknown_lang,
                sprintf(_T("language \"%1%\": the pattern of its parameters cannot be read: %2%"), def.full_name, error.message));
        }

        __variants[ordinal] = text;
        return text;
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_apl

