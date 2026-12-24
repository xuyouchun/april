
#include <compile.h>
#include "utils.h"
#include <deque>
#include <mutex>

namespace X_ROOT_NS::modules::compile {

    using namespace core;
    using namespace xilx;

    typedef statement_compile_context_t     __context_t;
    typedef statement_exit_point_type_t     __exit_point_type_t;
    typedef compile_error_code_t            __e_t;
    typedef statement_exit_type_t           __exit_type_t;
    typedef enum_t<__exit_type_t>           __e_exit_type_t;
    typedef statement_region_property_t     __region_property_t;
    typedef enum_t<__region_property_t>     __e_region_property_t;
    typedef statement_exit_type_context_t   __exit_type_context_t;
    typedef statement_region_property_t     __region_property_t;
    typedef method_xil_block_type_t         __block_type_t;

    #define __FreeExitFlags     bit_or(__exit_type_t::break_,                   \
            __exit_type_t::return_, __exit_type_t::goto_, __exit_type_t::throw_ \
        )

    ////////// ////////// ////////// ////////// //////////

    void __walk_variables(expression_t * exp);

    namespace xilx
    {
        // Appends jmp xilx.
        point_jmp_xilx_t * append_jmp(__context_t & ctx, __exit_point_type_t type,
                                xil_jmp_model_t jmp_model)
        {
            return append_xilx<point_jmp_xilx_t>(ctx, type, jmp_model);
        }

        // Appends jmp xilx.
        local_label_jmp_xilx_t * append_jmp(__context_t & ctx, local_label_t label,
                                xil_jmp_model_t jmp_model)
        {
            return append_xilx<local_label_jmp_xilx_t>(ctx, label, jmp_model);
        }

        // Appends jmp xilx.
        global_label_jmp_xilx_t * append_jmp(__context_t & ctx, name_t name,
                                xil_jmp_model_t jmp_model)
        {
            return append_xilx<global_label_jmp_xilx_t>(ctx, name, jmp_model);
        }

        // Appends jmp xilx.
        global_label_jmp_xilx_t * append_jmp(__context_t & ctx, const string_t & name,
                                xil_jmp_model_t jmp_model)
        {
            return append_jmp(ctx, ctx.to_name(name), jmp_model);
        }

        // Appends switch jmp xilx.
        switch_jmp_xilx_t * __append_switch(__context_t & ctx, switch_table_t * tbl)
        {
            return append_xilx<switch_jmp_xilx_t>(ctx, tbl);
        }

        //-------- ---------- ---------- ---------- ----------

        // Appends global label.
        global_label_xilx_t * append_global_label(__context_t & ctx, name_t name)
        {
            return append_xilx<global_label_xilx_t>(ctx, name);
        }

        // Appends global label.
        global_label_xilx_t * append_global_label(__context_t & ctx, const string_t & name)
        {
            return append_global_label(ctx, ctx.to_name(name));
        }

        // Appends local lable.
        local_label_xilx_t * append_local_label(__context_t & ctx, local_label_t flag)
        {
            return append_xilx<local_label_xilx_t>(ctx, flag);
        }

        //-------- ---------- ---------- ---------- ----------

        // Sets point.
        local_label_xilx_t * set_point(__context_t & ctx, __exit_point_type_t point_type)
        {
            local_label_xilx_t * label = append_xilx<local_label_xilx_t>(
                ctx, ctx.next_local_label()
            );

            ctx.set_point(point_type, label);

            return label;
        }

        // A method that is a state machine waits at the beginning of the statement, where nothing is on the stack of the
        // evaluation (it is left there when the method returns, and the method goes on from there): for each await of the
        // expression (the inner ones first) the awaiter is got, and the method suspends if the task has not ended.
        static void __append_await_prepares(__context_t & ctx, expression_t * expression)
        {
            if (expression == nullptr || ctx.method == nullptr || ctx.method->iterator_info == nullptr)
                return;

            std::vector<checked_expression_t *> awaits;

            std::function<void (expression_t *)> collect = [&](expression_t * e) {
                if (e == nullptr)
                    return;

                for (size_t k = 0, count = e->expression_count(); k < count; k++)
                    collect(e->expression_at(k));

                if (e->this_family() == expression_family_t::checked)
                {
                    checked_expression_t * aw = (checked_expression_t *)e;
                    if (aw->is_await && aw->await_prepare != nullptr)
                        awaits.push_back(aw);
                }
            };

            collect(expression);

            for (checked_expression_t * aw : awaits)
            {
                if (std::find(ctx.awaits_made.begin(), ctx.awaits_made.end(), (void *)aw) != ctx.awaits_made.end())
                    continue;

                ctx.awaits_made.push_back((void *)aw);

                _A(aw->await_label >= 0);
                compile_statement(ctx, (statement_t *)aw->await_prepare);
                append_local_label(ctx, aw->await_label);
            }
        }

        // The places that the debugger stops at for a block: its braces (`{` and `}`), or the word that ends it in Visual Basic (End If, Next, Loop ...), that is
        // after the statements of the block. The units are kept for the whole run (the xilxes point to them).
        const code_unit_t * __kept_unit(const char_t * s, int32_t length, const code_file_t * file)
        {
            static std::deque<code_unit_t> units;
            static std::mutex lock;

            std::lock_guard<std::mutex> guard(lock);
            units.push_back(code_unit_t(s, length, file));
            return &units.back();
        }

        bool __is_vb_file(const code_file_t * file)
        {
            string_t name = file->get_file_name();
            size_t n = name.length();
            return n > 3 && name[n - 3] == _T('.') && (name[n - 2] == _T('v') || name[n - 2] == _T('V')) && (name[n - 1] == _T('b') || name[n - 1] == _T('B'));
        }

        bool __is_letter(char_t c)
        {
            return (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z'));
        }

        bool __is_word(const char_t * p, size_t length, const char * word)
        {
            for (size_t k = 0; k < length; k++)
                if (word[k] == 0 || (char_t)(word[k]) != (char_t)((p[k] >= _T('A') && p[k] <= _T('Z'))? p[k] + 32 : p[k]))
                    return false;

            return word[length] == 0;
        }

        void __block_places(const code_unit_t * unit, const code_unit_t ** open, const code_unit_t ** close)
        {
            *open = *close = nullptr;
            if (unit == nullptr || unit->file == nullptr || unit->length <= 0)
                return;

            if (unit->length >= 2 && unit->s[0] == _T('{') && unit->s[unit->length - 1] == _T('}'))
            {
                *open = __kept_unit(unit->s, 1, unit->file);
                *close = __kept_unit(unit->s + unit->length - 1, 1, unit->file);
                return;
            }

            if (!__is_vb_file(unit->file))
                return;

            // The word after the statements: End If, End While, Next, Loop (and what follows it in the line).
            const char_t * p = unit->s + unit->length;
            while (*p == _T(' ') || *p == _T('\t') || *p == _T('\r') || *p == _T('\n'))
                p++;

            const char_t * word = p;
            while (__is_letter(*p))
                p++;

            size_t length = p - word;
            const char_t * end = nullptr;
            if (__is_word(word, length, "end"))
            {
                while (*p == _T(' ') || *p == _T('\t'))
                    p++;

                const char_t * second = p;
                while (__is_letter(*p))
                    p++;

                if (p > second)
                    end = p;
            }
            else if (__is_word(word, length, "next") || __is_word(word, length, "loop"))
            {
                end = p;
                while (*end != 0 && *end != _T('\r') && *end != _T('\n') && *end != _T('\''))
                    end++;

                while (end > p && (end[-1] == _T(' ') || end[-1] == _T('\t')))
                    end--;
            }

            if (end != nullptr)
                *close = __kept_unit(word, (int32_t)(end - word), unit->file);
        }

        // The places of a body of a method of Visual Basic: the line of the header (Sub Main()) before the first statement, and the End Sub (End Function ...) after
        // the last one. The place of the body is not the whole text of it (it ends in the first word of its last statement), so the text is read.
        void __vb_body_places(const code_unit_t * unit, const code_unit_t ** open, const code_unit_t ** close)
        {
            *open = *close = nullptr;
            if (unit == nullptr || unit->file == nullptr || unit->length <= 0 || !__is_vb_file(unit->file))
                return;

            const char_t * source = unit->file->get_source_code();
            if (source == nullptr || unit->s < source)
                return;

            // The header: the line before the line of the first statement that is not blank.
            const char_t * line = unit->s;
            while (line > source && line[-1] != _T('\n'))
                line--;

            while (line > source)
            {
                const char_t * end = line - 1;                  // The \n that ends the line before.
                const char_t * begin = end;
                while (begin > source && begin[-1] != _T('\n'))
                    begin--;

                while (end > begin && (end[-1] == _T('\r') || end[-1] == _T(' ') || end[-1] == _T('\t')))
                    end--;

                while (begin < end && (*begin == _T(' ') || *begin == _T('\t')))
                    begin++;

                if (end > begin)
                {
                    *open = __kept_unit(begin, (int32_t)(end - begin), unit->file);
                    break;
                }

                line = begin;
            }

            // The End: the first `End Sub` (or Function, Get, Set ...) after the statements.
            const char_t * p = unit->s;
            bool at_start = false;
            for (; *p != 0; p++)
            {
                if (*p == _T('\n'))
                {
                    at_start = true;
                    continue;
                }

                if (at_start && (*p == _T(' ') || *p == _T('\t')))
                    continue;

                if (at_start && __is_letter(*p))
                {
                    const char_t * word = p;
                    while (__is_letter(*p))
                        p++;

                    if (__is_word(word, p - word, "end"))
                    {
                        while (*p == _T(' ') || *p == _T('\t'))
                            p++;

                        const char_t * second = p;
                        while (__is_letter(*p))
                            p++;

                        size_t n = p - second;
                        if (__is_word(second, n, "sub") || __is_word(second, n, "function") || __is_word(second, n, "get") || __is_word(second, n, "set")
                            || __is_word(second, n, "operator") || __is_word(second, n, "property"))
                        {
                            *close = __kept_unit(word, (int32_t)(p - word), unit->file);
                            return;
                        }
                    }

                    p--;
                }

                at_start = false;
            }
        }

        // Appends expression condition.
        // The place of a statement in the code (null when it has none).
        const code_unit_t * __statement_unit(statement_t * statement)
        {
            code_element_t * element = dynamic_cast<code_element_t *>(statement);
            const code_unit_t * unit = element == nullptr? nullptr : element->get_code_unit();
            return unit != nullptr && unit->file != nullptr? unit : nullptr;
        }

        void append_expression(__context_t & ctx, expression_t * expression, bool sealed_parent, const code_unit_t * statement_unit)
        {
            if (expression != nullptr)
            {
                __append_await_prepares(ctx, expression);
                __walk_variables(expression);

                if (sealed_parent)
                    set_assign_parent(expression);

                append_xilx<expression_xilx_t>(ctx, expression)->statement_unit = statement_unit;
            }
        }
    }

    //-------- ---------- ---------- ---------- ----------

    // Returns whether the statement is empty.
    X_ALWAYS_INLINE bool __is_empty_statement(__context_t & ctx, statement_t * statement)
    {
        if (statement == nullptr)
            return true;

        return statement->is_empty();
    }

    // Compiles statement.
    void compile_statement(__context_t & ctx, statement_t * statement)
    {
        if (statement != nullptr)
            statement->compile(ctx);
    }

    // Compiles statements.
    void compile_statements(__context_t & ctx, statements_t * statements)
    {
        if (statements != nullptr)
        {
            for (statement_t * statement : *statements)
            {
                compile_statement(ctx, statement);
            }
        }
    }

    // Returns exit type of a statement.
    __e_exit_type_t __exit_type(__exit_type_context_t & ctx, statement_t * statement)
    {
        if (statement == nullptr)
            return __exit_type_t::none;

        return statement->exit_type(ctx);
    }

    // Returns exit type of a statement.
    __e_exit_type_t __exit_type(statement_compile_context_t & ctx, statement_t * statement)
    {
        statement_exit_type_context_t et_ctx;
        return __exit_type(et_ctx, statement);
    }

    // Returns exit type of statement.
    __exit_type_t __exit_type_of(__exit_type_context_t & ctx, statement_t * statement)
    {
        if (statement == nullptr)
            return statement_exit_type_t::none;

        return statement->exit_type(ctx);
    }

    // Returns whether statement is pass through.
    bool __statement_pass(statement_compile_context_t & ctx, statement_t * statement)
    {
        __e_exit_type_t et = __exit_type(ctx, statement);
        return et == __exit_type_t::none || et.has(__exit_type_t::pass);
    }

    // Remove unreached codes.
    bool __remove_unreached_codes(statement_compile_context_t & ctx)
    {
        return is_optimize(ctx, compile_optimize_code_t::remove_unreached_codes);
    }

    ////////// ////////// ////////// ////////// //////////

    #define __EMask(v)  (1 << (int)v)

    // Exit point mask.
    X_ENUM(__exit_point_mask_t)

        none        = 0,
        break_      = __EMask(__exit_point_type_t::break_),
        continue_   = __EMask(__exit_point_type_t::continue_),

    X_ENUM_END

    // Exit point mask.
    X_ENUM_INFO(__exit_point_mask_t)

        X_C(none,       _T("none"))
        X_C(break_,     _T("break"))
        X_C(continue_,  _T("continue"))

    X_ENUM_INFO_END

    typedef __exit_point_mask_t __e_mask_t;

    // Returns exit point mask of point type.
    __exit_point_mask_t __e_mask(__exit_point_type_t point_type)
    {
        return (__exit_point_mask_t)__EMask(point_type);
    }

    #undef __EMask

    //-------- ---------- ---------- ---------- ----------

    // Statement region.
    template<statement_region_property_t _property, __exit_point_mask_t ... _masks>
    class __x_statement_region_t : public statement_region_t
    {
        typedef statement_region_t __super_t;
        static const __exit_point_mask_t mask = bit_xor<__exit_point_mask_t>(_masks ...);

    public:
        using __super_t::__super_t;

        // Sets point.
        virtual void set_point(__exit_point_type_t type, statement_point_t * label) override
        {
            if (!__is_supported(type))
                __Failed("unexpected jmp '%1%'", type);

            __super_t::set_point(type, label);
        }

        // Gets point.
        virtual statement_point_t * get_point(__exit_point_type_t type) override
        {
            statement_point_t * point;

            if (!__is_supported(type))
            {
                statement_region_t * parent = this->parent;
                if (parent == nullptr || (point = parent->get_point(type)) == nullptr)
                    __Failed("jmp point '%1%' not found", type);

            }
            else
            {
                point = __super_t::get_point(type);
                if (point == nullptr)
                    __Failed("jmp point '%1%' not found", type);
            }

            return point;
        }

        // Returns whether the specified point type can be blocked.
        virtual bool can_block(__exit_point_type_t point_type) override
        {
            return __is_supported(point_type);
        }

        // Returns statement region property.
        virtual statement_region_property_t get_property() override
        {
            return _property;
        }

    private:

        // Returns whether specified type is supported.
        bool __is_supported(__exit_point_type_t type)
        {
            return bit_has_flag(mask, __e_mask(type));
        }
    };

    template<__exit_point_mask_t ... _masks>
    using __statement_region_t = __x_statement_region_t<__region_property_t::none, _masks ... >;

    // Finds protected region.
    statement_region_t * __find_protected_region(statement_region_t * region,
           __exit_point_type_t point_type = __exit_point_type_t::none,
           __region_property_t property = __region_property_t::protected_block)
    {
        for (; region != nullptr; region = region->parent)
        {
            if (region->can_block(point_type))
                break;

            __e_region_property_t e_property = region->get_property();
            if (e_property.has(property))
                return region;
        }

        return nullptr;
    }

    // Returns whether it's in protected region.
    bool __in_protected_region(statement_compile_context_t & ctx,
            __exit_point_type_t point_type = __exit_point_type_t::none,
            __region_property_t property = __region_property_t::protected_block)
    {
        return __find_protected_region(ctx.current_region(), point_type, property) != nullptr;
    }

    // Returns whether needs a leave command
    bool __need_leave(statement_compile_context_t & ctx,
            __exit_point_type_t point_type = __exit_point_type_t::none)
    {
        return __find_protected_region(ctx.current_region(), point_type,
            bit_or(__region_property_t::protected_block, __region_property_t::with_finally)
        ) != nullptr;
    }

    ////////// ////////// ////////// ////////// //////////

    // Pushes a statement.
    void statement_group_t::push_back(statement_t * statement)
    {
        _A(statement != nullptr);

        __statements.push_back(statement);
    }

    // Compiles this statement group.
    void statement_group_t::compile(statement_compile_context_t & ctx)
    {
        // The group has a region of its own: the variable region is read when the xilxes are written, after all the
        // statements are compiled, so the groups that follow in the same region (`{ ... } { ... }`) would replace
        // it, and the temporary variables of the first one would be defined in the region of the last one.
        statement_region_t * region = ctx.begin_region<__statement_region_t< >>();
        region->variable_region = this->variable_region;

        bool checked = ctx.checked;
        if (this->has_checked)
            ctx.checked = this->checked;

        // The braces of a block that the user wrote (the End of a block of Visual Basic) are places of the debugger too.
        const code_unit_t * open_place = nullptr, * close_place = nullptr;
        __block_places(__statement_unit(this), &open_place, &close_place);
        if (open_place != nullptr)
            append_xilx<debug_mark_xilx_t>(ctx, open_place);

        if (!__remove_unreached_codes(ctx))
        {
            for (statement_t * statement : __statements)
            {
                compile_statement(ctx, statement);
            }
        }
        else
        {
            statement_exit_type_context_t et_ctx;

            for (statement_t * statement : __statements)
            {
                compile_statement(ctx, statement);

                if (unreached(statement->exit_type(et_ctx)))
                    break;
            }
        }

        // The end of a block that leaves (return, throw, break, continue) is not reached.
        statement_exit_type_context_t close_ctx;
        if (close_place != nullptr && !unreached(this->exit_type(close_ctx)))
            append_xilx<debug_mark_xilx_t>(ctx, close_place);

        ctx.checked = checked;
        ctx.end_region();
    }

    // The places of the debugger of the body of a method: its braces, or the End of it (called by the method, only when the debug information is asked for).
    void debug_body_braces(statement_compile_context_t & ctx, method_body_t * body, bool open)
    {
        code_element_t * element = dynamic_cast<code_element_t *>(body);
        const code_unit_t * open_place = nullptr, * close_place = nullptr;
        const code_unit_t * body_unit = element == nullptr? nullptr : element->get_code_unit();
        __block_places(body_unit, &open_place, &close_place);
        if (open_place == nullptr && close_place == nullptr)
            __vb_body_places(body_unit, &open_place, &close_place);

        if (open)
        {
            if (open_place != nullptr)
                append_xilx<debug_mark_xilx_t>(ctx, open_place);

            return;
        }

        if (close_place == nullptr)
            return;

        // The return that the compiler puts at the end of a method has no place in the code: it is not the end of the user's code.
        statement_exit_type_context_t et_ctx;
        for (statement_t * statement : body->statements)
            if (__statement_unit(statement) != nullptr && unreached(statement->exit_type(et_ctx)))
                return;

        append_xilx<debug_mark_xilx_t>(ctx, close_place);
    }

    // Returns exit type.
    __exit_type_t statement_group_t::exit_type(__exit_type_context_t & ctx)
    {
        return exit_type_of(ctx, &__statements);
    }

    // Returns whether the statement is empty.
    bool statement_group_t::is_empty()
    {
        for (statement_t * statement : __statements)
        {
            if (!statement->is_empty())
                return false;
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////

    // Pick variables from expression, returns nullptr if it's not a variable expression.
    variable_t * __pick_variable(expression_t * exp)
    {
        if (exp == nullptr)
            return nullptr;

        variable_expression_t * var_exp = as_variable_expression(exp);
        if (var_exp == nullptr)
            return nullptr;

        if (var_exp->is_variable_expression())
            return var_exp->get_variable();

        return nullptr;
    }

    // Walk variables, add variable reference count.
    void __walk_variables(expression_t * exp)
    {
        if (exp == nullptr)
            return;

        each_expression(exp, [](expression_t * e) {

            variable_t * var = __pick_variable(e);
            if (var == nullptr)
                return true;

            op_expression_base_t * op_exp = as<op_expression_base_t *>(e->parent);
            const operator_property_t * op_property;

            if (op_exp && (op_property = op_exp->get_operator_property()) != nullptr
                      && op_property->is_assign)
            {
                var->write_count++;
            }
            else
            {
                var->read_count++;
            }

            return true;

        }, true);
    }

    // Compiles this expression statement.
    void expression_statement_t::compile(statement_compile_context_t & ctx)
    {
        if (expression == nullptr)
            return;

        append_expression(ctx, expression, false, debug_unit.file != nullptr? &debug_unit : __statement_unit(this));
    }

    // Returns exit type.
    __exit_type_t expression_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return __exit_type_t::pass;
    }

    // Returns whether the statement is empty.
    bool expression_statement_t::is_empty()
    {
        return expression == nullptr || expression->is_empty();
    }

    X_DEFINE_TO_STRING(expression_statement_t)
    {
        return _str(expression);
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void type_def_statement_t::compile(statement_compile_context_t & ctx)
    {
        // Do nothing.
    }

    // Returns exit type.
    __exit_type_t type_def_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return __exit_type_t::none;
    }

    X_DEFINE_TO_STRING(type_def_statement_t)
    {
        return _str(type_def);
    }

    ////////// ////////// ////////// ////////// //////////

    // Converts to string.
    X_DEFINE_TO_STRING(defination_statement_item_t)
    {
        if (expression == nullptr)
            return _str(name);

        return _F(_T("%1% = %2%"), _str(name), _str(expression));
    }

    // Converts to string.
    X_DEFINE_TO_STRING(defination_statement_t)
    {
        string_t names = al::join_str(items.begin(), items.end(), _T(", "),
            [](auto & it) { return _str(it); }
        );

        return _F(_T("%1% %2%"), _str(type_name), names);
    }

    // Assign expression.
    class __assign_expression_t : public expression_t
    {
    public:
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::__unknown__;
        }

        virtual size_t expression_count() const override { return 0; }

        virtual expression_t * expression_at(size_t index) const override
        {
            return nullptr;
        }

        virtual expression_behaviour_t get_behaviour() const override
        {
            return expression_behaviour_t::assign;
        }

    } __assign_expression_instance;

    // Sets parent of expression.
    void set_assign_parent(expression_t * exp)
    {
        if (exp != nullptr)
            exp->parent = &__assign_expression_instance;
    }

    // Compiles this statement.
    void defination_statement_t::compile(statement_compile_context_t & ctx)
    {
        for (defination_statement_item_t * item : items)
        {
            _A(item->variable != nullptr);

            // The variable is a field of a cell: the cell is made here (each time the statement runs).
            if (item->cell_new != nullptr)
            {
                append_xilx<local_define_xilx_t>(ctx, item->variable->cell_local);
                append_expression(ctx, item->cell_new, false);
            }

            // The variable is a field of the state object of an iterator, or of a cell.
            if (item->hoist_assign != nullptr || item->cell_new != nullptr)
            {
                if (item->hoist_assign != nullptr)
                    append_expression(ctx, item->hoist_assign, false);

                continue;
            }

            append_xilx<local_define_xilx_t>(ctx, item->variable);

            if (!item->variable->constant && item->expression != nullptr)
            {
                item->variable->write_count++;

                __walk_variables(item->expression);
                set_assign_parent(item->expression);

                append_xilx<local_assign_xilx_t>(ctx, item->variable, item->expression)->statement_unit = __statement_unit(this);
            }
        }
    }

    // Returns exit type.
    __exit_type_t defination_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        if (is_empty())
            return __exit_type_t::none;

        return __exit_type_t::pass;
    }

    // Returns whether the statement is empty.
    bool defination_statement_t::is_empty()
    {
        for (defination_statement_item_t * item : items)
        {
            if (item->expression != nullptr)
                return false;
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void break_statement_t::compile(statement_compile_context_t & ctx) 
    {
        if (const code_unit_t * unit = __statement_unit(this))
            append_xilx<debug_mark_xilx_t>(ctx, unit);

        if (__need_leave(ctx, __exit_point_type_t::break_))
            append_jmp(ctx, __exit_point_type_t::break_, xil_jmp_model_t::leave);

        append_jmp(ctx, __exit_point_type_t::break_);
    }

    // Returns exit type.
    __exit_type_t break_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return __exit_type_t::break_;
    }

    X_DEFINE_TO_STRING(break_statement_t)
    {
        return _T("break");
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void continue_statement_t::compile(statement_compile_context_t & ctx) 
    {
        if (const code_unit_t * unit = __statement_unit(this))
            append_xilx<debug_mark_xilx_t>(ctx, unit);

        if (__need_leave(ctx, __exit_point_type_t::continue_))
            append_jmp(ctx, __exit_point_type_t::continue_, xil_jmp_model_t::leave);

        append_jmp(ctx, __exit_point_type_t::continue_);
    }

    // Returns exit type.
    __exit_type_t continue_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return __exit_type_t::continue_;
    }

    X_DEFINE_TO_STRING(continue_statement_t)
    {
        return _T("continue");
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void throw_statement_t::compile(statement_compile_context_t & ctx) 
    {
        if (expression != nullptr)
        {
            append_expression(ctx, expression, true);
            append_xilx<throw_xilx_t>(ctx);
        }
        else
        {
            // Throws the exception of the catch block again.
            if (ctx.catch_variables.empty())
                __Failed("throw without an expression is only allowed in a catch block");

            expression_t * exception = ctx.new_obj<system_expression_t<name_expression_t>>(
                ctx.catch_variables.back());

            append_expression(ctx, exception, true);
            append_xilx<throw_xilx_t>(ctx);
        }
    }

    // Returns exit type.
    __exit_type_t throw_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return __exit_type_t::throw_;
    }

    X_DEFINE_TO_STRING(throw_statement_t)
    {
        return _F(_T("throw %1%"), expression);
    }

    ////////// ////////// ////////// ////////// //////////

    // The depth of the protected blocks (try) that the statement is in: goto cannot jump into one or out of one.
    static int __protected_depth(statement_compile_context_t & ctx)
    {
        int depth = 0;

        for (statement_region_t * region = ctx.current_region(); region != nullptr; region = region->parent)
        {
            __e_region_property_t e_property = region->get_property();
            if (e_property.has(__region_property_t::protected_block) || e_property.has(__region_property_t::with_finally))
                depth++;
        }

        return depth;
    }

    // The local label of a label of the method (it is made by the first goto or the label that is compiled).
    static local_label_t __goto_label(statement_compile_context_t & ctx, name_t name)
    {
        string_t key = (string_t)(sid_t)name;
        int depth = __protected_depth(ctx);

        auto it = ctx.goto_labels.find(key);
        if (it == ctx.goto_labels.end())
        {
            local_label_t label = ctx.next_local_label();

            ctx.goto_labels[key] = label;
            ctx.goto_label_depths[key] = depth;

            return label;
        }

        if (ctx.goto_label_depths[key] != depth)
            __Failed("goto cannot jump into a try block, or out of one: the label '%1%'", name);

        return it->second;
    }

    // Compiles this statement.
    void goto_statement_t::compile(statement_compile_context_t & ctx)
    {
        // label: statement
        if (is_definition)
        {
            append_local_label(ctx, __goto_label(ctx, label));

            if (statement != nullptr)
                compile_statement(ctx, statement);

            return;
        }

        // goto case constant; goto default;
        if (is_case || is_default)
        {
            if (ctx.switches.empty())
                __Failed("goto case and goto default are only allowed in a switch");

            switch_statement_t * target = (switch_statement_t *)ctx.switches.back();
            append_jmp(ctx, target->goto_label(ctx, is_default, case_expression));
            return;
        }

        append_jmp(ctx, __goto_label(ctx, label));
    }

    // Returns exit type.
    __exit_type_t goto_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        if (is_definition)
            return statement != nullptr? statement->exit_type(ctx) : __exit_type_t::none;

        return __exit_type_t::goto_;
    }

    X_DEFINE_TO_STRING(goto_statement_t)
    {
        return _F(_T("goto %1%"), label);
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void return_statement_t::compile(statement_compile_context_t & ctx) 
    {
        // A state machine: the value is given to the task (that has its own awaits).
        if (lowered != nullptr)
        {
            compile_statement(ctx, lowered);
            return;
        }

        if (expression != nullptr)
        {
            __walk_variables(expression);

            // The value of the expression is not used (like an expression statement).
            if (!discard_value)
                set_assign_parent(expression);
        }

        if (discard_value && expression != nullptr)
        {
            append_expression(ctx, expression, false, __statement_unit(this));
            append_xilx<return_xilx_t>(ctx, nullptr, __need_leave(ctx));
            return;
        }

        // In protected regions, a leave command is inserted before the return, after the
        // value of the expression.
        append_xilx<return_xilx_t>(ctx, expression, !suspend && __need_leave(ctx), is_ref_return(this))->statement_unit = __statement_unit(this);
    }

    // Returns exit type.
    __exit_type_t return_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return __exit_type_t::return_;
    }

    X_DEFINE_TO_STRING(return_statement_t)
    {
        return _F(_T("return %1%"), expression);
    }

    ////////// ////////// ////////// ////////// //////////

    typedef __statement_region_t<
        __e_mask_t::continue_, __e_mask_t::break_
    > __do_while_statement_region_t;

    //-------- ---------- ---------- ---------- ----------

    // Compiles this statement.
    void do_while_statement_t::compile(statement_compile_context_t & ctx) 
    {
        ctx.begin_region<__do_while_statement_region_t>();

        set_point(ctx, __exit_point_type_t::continue_);
        compile_statement(ctx, body);

        cvalue_t condition_value = __remove_unreached_codes(ctx)?
                        execute_expression(condition) : cvalue_t::nan;

        if (condition_value == true || condition == nullptr)
        {
            append_jmp(ctx, __exit_point_type_t::continue_);
        }
        else if (condition_value == false)
        {
            // Do nothing
        }
        else
        {
            append_expression(ctx, condition, true);
            append_jmp(ctx, __exit_point_type_t::continue_, xil_jmp_model_t::true_);
        }

        set_point(ctx, __exit_point_type_t::break_);
        ctx.end_region();
    }

    // Returns exit type.
    __exit_type_t do_while_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        cvalue_t condition_value = execute_expression(condition);

        // When condition always true.
        if (condition_value == true || condition == nullptr)
        {
            __e_exit_type_t et_body = __exit_type(ctx, body);
            if (!et_body.has(__FreeExitFlags))
                return __exit_type_t::dead_cycle;

            // A loop that never ends by its condition ends by a break: the code that follows it is reached.
            bool has_break = et_body.has(__exit_type_t::break_);
            __e_exit_type_t et_loop = et_body.remove(__exit_type_t::break_, __exit_type_t::continue_,
                                                     __exit_type_t::pass);
            if (has_break)
                et_loop.add(__exit_type_t::pass);

            return et_loop;
        }

        __e_exit_type_t et_body = __exit_type(ctx, body);
        return et_body.remove(__exit_type_t::break_, __exit_type_t::continue_);
    }

    X_DEFINE_TO_STRING(do_while_statement_t)
    {
        stringstream_t ss;

        ss << _T("do\n{\n");
        ss << _str(body).c_str();
        ss << _T("\n} while (") << _str(condition).c_str() << _T(")");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    typedef __statement_region_t<
        __e_mask_t::continue_, __e_mask_t::break_
    > __loop_until_statement_region_t;

    //-------- ---------- ---------- ---------- ----------

    // Compiles this statement.
    void loop_until_statement_t::compile(statement_compile_context_t & ctx) 
    {
        ctx.begin_region<__loop_until_statement_region_t>();

        set_point(ctx, __exit_point_type_t::continue_);
        compile_statement(ctx, body);

        cvalue_t condition_value = __remove_unreached_codes(ctx)?
                        execute_expression(condition) : cvalue_t::nan;

        if (condition_value == false || condition == nullptr)
        {
            append_jmp(ctx, __exit_point_type_t::continue_);
        }
        else if (condition_value == true)
        {
            // Do nothing
        }
        else
        {
            append_expression(ctx, condition, true);
            append_jmp(ctx, __exit_point_type_t::continue_, xil_jmp_model_t::false_);
        }

        set_point(ctx, __exit_point_type_t::break_);
        ctx.end_region();
    }

    // Returns exit type.
    __exit_type_t loop_until_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        cvalue_t condition_value = execute_expression(condition);

        // When condition always false.
        if (condition_value == false || condition == nullptr)
        {
            __e_exit_type_t et_body = __exit_type(ctx, body);
            if (!et_body.has(__FreeExitFlags))
                return __exit_type_t::dead_cycle;

            // A loop that never ends by its condition ends by a break: the code that follows it is reached.
            bool has_break = et_body.has(__exit_type_t::break_);
            __e_exit_type_t et_loop = et_body.remove(__exit_type_t::break_, __exit_type_t::continue_,
                                                     __exit_type_t::pass);
            if (has_break)
                et_loop.add(__exit_type_t::pass);

            return et_loop;
        }

        // When condition always true.
        if (condition_value == true)
            return __exit_type_t::none;

        __e_exit_type_t et_body = __exit_type(ctx, body);
        return et_body.remove(__exit_type_t::break_, __exit_type_t::continue_);
    }

    X_DEFINE_TO_STRING(loop_until_statement_t)
    {
        stringstream_t ss;

        ss << _T("loop\n{\n");
        ss << _str(body).c_str();
        ss << _T("\n} until (") << _str(condition).c_str() << _T(")");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    typedef __statement_region_t<
        __e_mask_t::continue_, __e_mask_t::break_
    > __while_statement_region_t;

    //-------- ---------- ---------- ---------- ----------

    // Compiles this statement.
    void while_statement_t::compile(statement_compile_context_t & ctx)
    {
        cvalue_t condition_value = __remove_unreached_codes(ctx)?
                        execute_expression(condition) : cvalue_t::nan;

        if (condition_value == false)
            return;

        ctx.begin_region<__while_statement_region_t>();

        // With the optimization of the xils the condition is tested at the end of the loop: the loop enters at the condition, and one jump
        // is saved at each turn:   jmp cond;  body: ...;  cond: test;  jmp true body.
        if (!(condition_value == true || condition == nullptr) && xil_optimize_enabled(ctx.mctx.controller))
        {
            local_label_t label_body = ctx.next_local_label();

            append_jmp(ctx, __exit_point_type_t::continue_);
            append_local_label(ctx, label_body);

            compile_statement(ctx, body);

            set_point(ctx, __exit_point_type_t::continue_);
            append_expression(ctx, condition, true);
            append_jmp(ctx, label_body, xil_jmp_model_t::true_);

            set_point(ctx, __exit_point_type_t::break_);

            ctx.end_region();
            return;
        }

        set_point(ctx, __exit_point_type_t::continue_);

        if (!(condition_value == true || condition == nullptr))
        {
            append_expression(ctx, condition, true);
            append_jmp(ctx, __exit_point_type_t::break_, xil_jmp_model_t::false_);
        }

        compile_statement(ctx, body);
        append_jmp(ctx, __exit_point_type_t::continue_);

        set_point(ctx, __exit_point_type_t::break_);

        ctx.end_region();
    }

    // Returns exit type.
    __exit_type_t while_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        cvalue_t condition_value = execute_expression(condition);

        // When condition always false.
        if (condition_value == false)
            return __exit_type_t::none;

        // When condition always true.
        if (condition_value == true || condition == nullptr)
        {
            __e_exit_type_t et_body = __exit_type(ctx, body);
            if (!et_body.has(__FreeExitFlags))
                return __exit_type_t::dead_cycle;

            // A loop that never ends by its condition ends by a break: the code that follows it is reached.
            bool has_break = et_body.has(__exit_type_t::break_);
            __e_exit_type_t et_loop = et_body.remove(__exit_type_t::break_, __exit_type_t::continue_,
                                                     __exit_type_t::pass);
            if (has_break)
                et_loop.add(__exit_type_t::pass);

            return et_loop;
        }

        // The body is not run when the condition is false: the loop ends the normal way.
        __e_exit_type_t et_body = __exit_type(ctx, body);
        __e_exit_type_t et = et_body.remove(__exit_type_t::break_, __exit_type_t::continue_);
        et.add(__exit_type_t::pass);

        return et;
    }

    X_DEFINE_TO_STRING(while_statement_t)
    {
        stringstream_t ss;

        ss << _T("while (") << _str(condition).c_str() << _T(")\n {\n");
        ss << _str(body).c_str();
        ss << _T("\n}\n");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    typedef __statement_region_t<
        __e_mask_t::continue_, __e_mask_t::break_
    > __for_statement_region_t;

    //-------- ---------- ---------- ---------- ----------

    // Compiles this statement.
    void for_statement_t::compile(statement_compile_context_t & ctx)
    {
        ctx.begin_region<__for_statement_region_t>();

        // initialize expression
        if (defination_initialize != nullptr)
        {
            compile_statement(ctx, defination_initialize);
        }
        else if (initialize != nullptr)
        {
            append_expression(ctx, initialize, false);
        }

        cvalue_t condition_value = __remove_unreached_codes(ctx)?
                        execute_expression(condition) : cvalue_t::nan;

        if (condition_value == false)
        {
            // Do nothing   
        }
        else if (!(condition_value == true || condition == nullptr) && xil_optimize_enabled(ctx.mctx.controller))
        {
            // With the optimization of the xils the condition is tested at the end of the loop (see the while statement):
            //   jmp cond;  body: ...;  continue: increase;  cond: test;  jmp true body.
            local_label_t label_condition = ctx.next_local_label();
            local_label_t label_body = ctx.next_local_label();

            append_jmp(ctx, label_condition);
            append_local_label(ctx, label_body);

            compile_statement(ctx, body);

            set_point(ctx, __exit_point_type_t::continue_);

            if (increase != nullptr)
                append_expression(ctx, increase, false);

            append_local_label(ctx, label_condition);
            append_expression(ctx, condition);
            append_jmp(ctx, label_body, xil_jmp_model_t::true_);

            set_point(ctx, __exit_point_type_t::break_);
        }
        else
        {
            local_label_t label_condition = ctx.next_local_label();

            if (increase != nullptr)
                append_jmp(ctx, label_condition);

            set_point(ctx, __exit_point_type_t::continue_);

            // increase expression
            if (increase != nullptr)
                append_expression(ctx, increase, false);

            append_local_label(ctx, label_condition);
            if (!(condition_value == true || condition == nullptr))
            {
                append_expression(ctx, condition);
                append_jmp(ctx, __exit_point_type_t::break_, xil_jmp_model_t::false_);
            }

            compile_statement(ctx, body);
            append_jmp(ctx, __exit_point_type_t::continue_);
            set_point(ctx, __exit_point_type_t::break_);
        }

        ctx.end_region();
    }

    // Returns exit type.
    __exit_type_t for_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        cvalue_t condition_value = execute_expression(condition);

        // When condition always false.
        if (condition_value == false)
            return __exit_type_t::none;

        // When condition always true.
        if (condition_value == true || condition == nullptr)
        {
            __e_exit_type_t et_body = __exit_type(ctx, body);
            if (!et_body.has(__FreeExitFlags))
                return __exit_type_t::dead_cycle;

            // A loop that never ends by its condition ends by a break: the code that follows it is reached.
            bool has_break = et_body.has(__exit_type_t::break_);
            __e_exit_type_t et_loop = et_body.remove(__exit_type_t::break_, __exit_type_t::continue_,
                                                     __exit_type_t::pass);
            if (has_break)
                et_loop.add(__exit_type_t::pass);

            return et_loop;
        }

        // The body is not run when the condition is false: the loop ends the normal way.
        __e_exit_type_t et_body = __exit_type(ctx, body);
        __e_exit_type_t et = et_body.remove(__exit_type_t::break_, __exit_type_t::continue_);
        et.add(__exit_type_t::pass);

        return et;
    }

    X_DEFINE_TO_STRING(for_statement_t)
    {
        stringstream_t ss;

        ss << _T("for (") << 
            (initialize != nullptr? _str(initialize).c_str() : _str(defination_initialize).c_str())
            << _T("; ") << _str(condition).c_str()
            << _T("; ") << _str(increase).c_str() << _T(")\n{\n");
        ss << _str(body).c_str();
        ss << _T("\n}\n");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void yield_statement_t::compile(statement_compile_context_t & ctx)
    {
        _A(lowered != nullptr);
        compile_statement(ctx, lowered);

        // The iterator goes on from here, at the next call.
        if (!is_break)
        {
            _A(label >= 0);
            append_local_label(ctx, label);
        }
    }

    // Compiles this statement.
    void iterator_dispatch_statement_t::compile(statement_compile_context_t & ctx)
    {
        if (end_check != nullptr)
            compile_statement(ctx, end_check);

        for (size_t index = 0; index < yields.size(); index++)
        {
            yields[index]->label = ctx.next_local_label();

            append_expression(ctx, conditions[index]);
            append_jmp(ctx, yields[index]->label, xil_jmp_model_t::true_);
        }

        for (size_t index = 0; index < awaits.size(); index++)
        {
            awaits[index]->await_label = ctx.next_local_label();

            append_expression(ctx, await_conditions[index]);
            append_jmp(ctx, awaits[index]->await_label, xil_jmp_model_t::true_);
        }
    }

    X_DEFINE_TO_STRING(iterator_dispatch_statement_t)
    {
        return _T("iterator dispatch");
    }

    // Returns exit type: yield return goes on at the next call, yield break returns.
    __exit_type_t yield_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        if (is_break && lowered != nullptr)
            return lowered->exit_type(ctx);

        return __exit_type_t::none;
    }

    X_DEFINE_TO_STRING(yield_statement_t)
    {
        return is_break? string_t(_T("yield break")) : _F(_T("yield return %1%"), expression);
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void using_statement_t::compile(statement_compile_context_t & ctx)
    {
        _A(lowered != nullptr);
        compile_statement(ctx, lowered);
    }

    // Returns exit type.
    __exit_type_t using_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return lowered != nullptr? lowered->exit_type(ctx) : __exit_type_t::none;
    }

    X_DEFINE_TO_STRING(using_statement_t)
    {
        stringstream_t ss;

        ss << _T("using (") << _str(type_name).c_str() << _T(" ") << _str(variable) <<
            _T(" = ") << _str(initializer).c_str() << _T(")\n{\n");
        ss << _str(body).c_str();
        ss << _T("\n}\n");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void for_each_statement_t::compile(statement_compile_context_t & ctx)
    {
        _A(lowered != nullptr);
        compile_statement(ctx, lowered);
    }

    // Returns exit type.
    __exit_type_t for_each_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return lowered != nullptr? lowered->exit_type(ctx) : __exit_type_t::none;
    }

    X_DEFINE_TO_STRING(for_each_statement_t)
    {
        stringstream_t ss;

        ss << _T("foreach (") << _str(type_name).c_str() << _T(" ") << _str(variable) <<
            _T(" in ") << _str(iterator).c_str() << _T(")\n{\n");
        ss << _str(body).c_str();
        ss << _T("\n}\n");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    typedef __statement_region_t< > __if_statement_region_t, __else_statement_region_t;

    //-------- ---------- ---------- ---------- ----------

    // Compiles this statement.
    void if_statement_t::compile(statement_compile_context_t & ctx)
    {
        cvalue_t condition_value = __remove_unreached_codes(ctx)?
                        execute_expression(condition) : cvalue_t::nan;

        if (condition_value == true)
        {
            compile_with_region<__if_statement_region_t>(ctx, if_body);
        }
        else if (condition_value == false)
        {
            compile_with_region<__else_statement_region_t>(ctx, else_body);
        }
        else
        {
            // if statement
            ctx.begin_region<__if_statement_region_t>();

            local_label_t label_else = ctx.next_local_label();
            local_label_t label_end  = ctx.next_local_label();

            if (condition != nullptr)
            {
                append_expression(ctx, condition);
                append_jmp(ctx, label_else, xil_jmp_model_t::false_);
            }

            compile_statement(ctx, if_body);

            // A body that returns, throws, breaks... does not go on: no jump to the end of the statement (it can be the end of the
            // method, that has no code to jump to).
            if (__statement_pass(ctx, if_body))
                append_jmp(ctx, label_end);

            append_local_label(ctx, label_else);

            ctx.end_region();

            // else statement
            if (else_body != nullptr)
            {
                compile_with_region<__else_statement_region_t>(ctx, else_body);
            }

            append_local_label(ctx, label_end);
        }
    }

    // Returns exit type.
    __exit_type_t if_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        cvalue_t condition_value = execute_expression(condition);

        // When condition always true.
        if (condition_value == true)
            return __exit_type(ctx, if_body);

        // When condition always false.
        if (condition_value == false)
            return __exit_type(ctx, else_body);

        __e_exit_type_t et_if   = __exit_type(ctx, if_body);
        __e_exit_type_t et_else = __exit_type(ctx, else_body);

        __e_exit_type_t et = et_if | et_else;
        if ((!et_if || !et_else) && et)
            et.add(__exit_type_t::pass);

        return et;
    }

    X_DEFINE_TO_STRING(if_statement_t)
    {
        stringstream_t ss;

        ss << _T("if (") << _str(condition).c_str() << _T(")\n{\n")
            << _str(if_body).c_str() << _T("\n}\n");
        
        if (else_body != nullptr)
            ss << _T("{\n") << _str(else_body).c_str() << _T("\n}\n");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns whether it contains a default label.
    bool case_t::contains_default() const
    {
        for (expression_t * exp : constants)
        {
            if (exp == nullptr)
                return true;
        }

        return false;
    }

    X_DEFINE_TO_STRING(case_t)
    {
        stringstream_t ss;

        for (expression_t * exp : constants)
        {
            if (exp == nullptr)
                ss << _T("default:");
            else
                ss << _T("case ") << _str(exp).c_str() << _T(":");

            ss << _T("\n");
            if (statements != nullptr)
            {
                for (statement_t * statement : *statements)
                {
                    ss << _str(statement).c_str() << _T("\n");
                }
            }
        }

        return ss.str();
    }

    typedef __statement_region_t<__e_mask_t::break_> __switch_statement_region_t;

    // Compiles this statement.
    void switch_statement_t::compile(statement_compile_context_t & ctx)
    {
        if (lowered != nullptr)
        {
            compile_statement(ctx, lowered);
            return;
        }

        if (expression == nullptr)
            __Failed("switch expression missing");

        int row_count = __get_rows();

        // No case: nothing is compared (the value can be of a type that has no table, a string).
        if (row_count == 0)
        {
            __compile_as_statement(ctx);
            return;
        }

        if (is_optimize(ctx, compile_optimize_code_t::convert_switch_to_if_statement))
        {
            switch (row_count)
            {
                case 0:
                    __compile_as_statement(ctx);
                    break;

                case 1:
                    __compile_as_if (ctx);
                    break;

                default:
                    __compile_as_switch (ctx, row_count);
                    break;
            }
        }
        else
        {
            __compile_as_switch (ctx, row_count);
        }
    }

    // Compiles as switch statement.
    void switch_statement_t::__compile_as_switch (statement_compile_context_t & ctx, int row_count)
    {
        ctx.begin_region<__switch_statement_region_t>();
        append_expression(ctx, expression);

        switch_table_t * tbl = ctx.switch_manager.append_table(row_count);
        __append_switch (ctx, tbl);

        switch_row_t * rows = (switch_row_t *)tbl->rows;

        local_label_t default_case_label = 0;
        std::set<int> case_values;
        std::vector<local_label_t> labels;

        // The labels of the cases are known before the statements are compiled: goto case jumps to one that follows.
        case_labels.clear();

        for (case_t * c : cases)
        {
            local_label_t case_label = ctx.next_local_label();
            labels.push_back(case_label);

            for (expression_t * exp : c->constants)
            {
                if (exp == nullptr)      // default case
                {
                    if (default_case_label != 0)
                        __Failed("duplicate case 'default'");
                    default_case_label = case_label;
                }
                else
                {
                    int32_t value = __read_const_int(ctx, exp);
                    if (!case_values.insert(value).second)
                        __Failed("duplicate case '%1%'", execute_expression(exp));

                    *rows++ = switch_row_t(value, case_label);
                    case_labels.push_back(std::make_pair(value, case_label));
                }
            }
        }

        // The default label is made after the cases, when the switch has none.
        bool has_default = default_case_label != 0;
        if (!has_default)
            default_case_label = ctx.next_local_label();

        this->default_label = has_default? default_case_label : 0;

        ctx.switches.push_back(this);

        size_t case_index = 0;
        for (case_t * c : cases)
        {
            append_local_label(ctx, labels[case_index++]);
            compile_statements(ctx, c->statements);
        }

        ctx.switches.pop_back();

        set_point(ctx, __exit_point_type_t::break_);

        // A switch that has no default case goes on after it.
        if (!has_default)
            append_local_label(ctx, default_case_label);

        tbl->default_label = default_case_label;

        std::sort(tbl->rows, tbl->rows + tbl->count, [](switch_row_t & r1, switch_row_t & r2) {
            return r1.value < r2.value;
        });

        ctx.end_region();
    }

    // The label that goto case constant; (goto default;) jumps to.
    local_label_t switch_statement_t::goto_label(statement_compile_context_t & ctx, bool is_default,
                                                                                    expression_t * exp)
    {
        if (is_default)
        {
            if (default_label == 0)
                __Failed("goto default: the switch has no default case");

            return default_label;
        }

        if (exp == nullptr)
            __Failed("goto case: the constant is missing");

        int32_t key;

        // A switch of the indexes (strings, patterns): the index of the value.
        if (!lowered_values.empty())
        {
            cvalue_t value = execute_expression(exp);
            size_t index = 0;

            while (index < lowered_values.size() && !(lowered_values[index] == value))
                index++;

            if (index == lowered_values.size())
                __Failed("goto case: the switch has no case '%1%'", value);

            key = (int32_t)index;
        }
        else
        {
            key = __read_const_int(ctx, exp);
        }

        for (auto & item : case_labels)
        {
            if (item.first == key)
                return item.second;
        }

        __Failed("goto case: the switch has no such case");
    }

    // Reads a constant int value.
    int32_t switch_statement_t::__read_const_int(statement_compile_context_t & ctx,
                                                 expression_t * exp)
    {
        if (exp == nullptr)
            __Failed("case expression missing");

        cvalue_t const_value = execute_expression(exp);
        if (is_nan(const_value))
            __Failed("expected constant value");

        if (const_value.value_type != cvalue_type_t::number)
            __Failed("expected constant value type: 'int'");

        tvalue_t tvalue = const_value.number;
        value_t  value  = tvalue.value;

        switch (tvalue.type)
        {
            case value_type_t::int8_:
                return value.int8_value;

            case value_type_t::uint8_:
                return value.uint8_value;

            case value_type_t::int16_:
                return value.int16_value;

            case value_type_t::uint16_:
                return value.uint16_value;

            case value_type_t::int32_:
                return value.int32_value;

            case value_type_t::uint32_:
                return *(int32_t *)&value.uint32_value;

            case value_type_t::char_:
                return value.char_value;

            case value_type_t::bool_:
                return value.bool_value;

            default:
                __Failed("expected constant value type: 'int'");
        }
    }

    // Returns rows of cases.
    int switch_statement_t::__get_rows()
    {
        int count = 0;

        for (case_t * c : cases)
        {
            for (expression_t * exp : c->constants)
            {
                if (exp != nullptr)
                    count++;
            }
        }

        return count;
    }

    // Compiles as statement.
    void switch_statement_t::__compile_as_statement(statement_compile_context_t & ctx)
    {
        append_expression(ctx, expression, false);

        if (cases.size() == 0)
            return;

        statements_t * statements = cases[0]->statements;
        if (statements == nullptr)
            return;

        ctx.begin_region<__switch_statement_region_t>();

        compile_statements(ctx, statements);

        set_point(ctx, __exit_point_type_t::break_);
        ctx.end_region();
    }

    // Compiles as if statement.
    void switch_statement_t::__compile_as_if (statement_compile_context_t & ctx)
    {
        statements_t * if_statements = nullptr, * else_statements = nullptr;
        expression_t * if_condition = nullptr;

        for (case_t * c : cases)
        {
            for (expression_t * exp : c->constants)
            {
                if (exp != nullptr)
                {
                    if_condition = exp;
                    if_statements = c->statements;
                }
                else
                {
                    else_statements = c->statements;
                }
            }
        }

        _A(if_condition != nullptr);

        ctx.begin_region<__switch_statement_region_t>();

        if (if_statements == else_statements)
        {
            append_expression(ctx, expression, false);
            compile_statements(ctx, if_statements);
        }
        else
        {
            auto condition = new_expression<binary_expression_t>(ctx.get_memory(),
                operator_t::equal, expression, if_condition
            );

            cvalue_t condition_cvalue = __remove_unreached_codes(ctx)?
                            execute_expression(condition) : cvalue_t::nan;

            if (condition_cvalue == true)
            {
                compile_statements(ctx, if_statements);
            }
            else if (condition_cvalue == false)
            {
                compile_statements(ctx, else_statements);
            }
            else
            {
                local_label_t label_else = ctx.next_local_label();

                append_expression(ctx, condition);
                append_jmp(ctx, label_else, xil_jmp_model_t::false_);

                compile_statements(ctx, if_statements);

                append_local_label(ctx, label_else);
                compile_statements(ctx, else_statements);
            }
        }

        set_point(ctx, __exit_point_type_t::break_);
        ctx.end_region();
    }

    // Finds case by constant value.
    switch_statement_t::__case_iterator_t
    switch_statement_t::__find_case(cvalue_t value, __case_iterator_t * default_iterator)
    {
        for (__case_iterator_t it = cases.begin(), it_end = cases.end();
            it != it_end; it++)
        {
            for (expression_t * exp : (*it)->constants)
            {
                if (exp == nullptr)
                    *default_iterator = it;
                else if (execute_expression(exp) == value)
                    return it;
            }
        }

        return cases.end();
    }

    // Returns exit type of statements.
    __exit_type_t switch_statement_t::__exit_type_of(__exit_type_context_t & ctx,
                                                     statements_t * statements)
    {
        if (statements == nullptr)
            return statement_exit_type_t::none;

        __e_exit_type_t type;
        const __exit_type_t until = bit_or(__exit_type_t::return_,
            __exit_type_t::throw_, __exit_type_t::dead_cycle, __exit_type_t::break_
        );

        for (statement_t * statement : *statements)
        {
            __e_exit_type_t et = statement->exit_type(ctx);
            type |= et;

            if (et.has_only(until))
            {
                type.remove(__exit_type_t::pass);
                break;
            }
        }

        return *type;
    }

    // Returns exit type.
    __exit_type_t switch_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        if (lowered != nullptr)
            return (lowered_switch != nullptr? lowered_switch : lowered)->exit_type(ctx);

        __e_exit_type_t type;

        cvalue_t value = execute_expression(expression);
        if (value != cvalue_t::nan)
        {
            __case_iterator_t it_start = cases.begin(), it_end = cases.end();

            __case_iterator_t default_case = it_end;
            __case_iterator_t it = __find_case(value, &default_case);

            if (it == cases.end() && (it = default_case) == it_end)
                return __exit_type_t::none;

            it_start = it;

            const __exit_type_t until = bit_or(__exit_type_t::return_,
                __exit_type_t::throw_, __exit_type_t::dead_cycle, __exit_type_t::break_
            );

            for (__case_iterator_t it = it_start; it != it_end; it++)
            {
                if ((*it)->statements == nullptr)
                    continue;

                __e_exit_type_t et = __exit_type_of(ctx, (*it)->statements);
                type |= et;

                if (et.has_only(until))
                {
                    if (et.has(__exit_type_t::break_))
                        type.add(__exit_type_t::pass);
                    else
                        type.remove(__exit_type_t::pass);
                    break;
                }
            }
        }
        else
        {
            bool contains_default = false;
            for (__case_iterator_t it = cases.begin(), it_end = cases.end(); it != it_end; it++)
            {
                if (!contains_default && (*it)->contains_default())
                    contains_default = true;

                if ((*it)->statements == nullptr)
                    continue;

                __e_exit_type_t et = __exit_type_of(ctx, (*it)->statements);
                type |= et;

                if (et.has(__exit_type_t::break_))
                    type.add(__exit_type_t::pass);
            }

            if (!contains_default)
                type.add(__exit_type_t::pass);
        }

        type.remove(__exit_type_t::break_);

        // _PP( _eflags(*type) );

        return *type;
    }

    X_DEFINE_TO_STRING(switch_statement_t)
    {
        stringstream_t ss;

        ss << _T("switch (") << _str(expression).c_str() << _T(")\n{\n");

        for (auto && case_ : cases)
        {
            ss << _str(case_);
        }

        ss << _T("\n}\n");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    X_DEFINE_TO_STRING(catch_t)
    {
        stringstream_t ss;

        ss << _T("catch (") << _str(type_name).c_str() << _T(" ") << _str(name)
            << _T(")\r{\n") << _str(body).c_str() << _T("\r}\n");

        return ss.str();
    }

    template<__block_type_t _block_type, bool _push_back = false>
    class __block_statement_region_t : public __statement_region_t< >
    {
        typedef __block_statement_region_t<_block_type, _push_back> __self_t;
        typedef __statement_region_t< > __super_t;

    public:

        // Constructor.
        __block_statement_region_t(local_label_t begin, local_label_t end,
                    local_label_t entry_point, type_t * relation_type = nullptr)
            : __begin(begin), __end(end), __entry_point(entry_point)
            , __relation_type(relation_type)
        { }

        // Write xilxes to a pool.
        virtual void write(xilx_write_context_t & ctx, xil_pool_t & pool) override
        {
            ctx.block_manager.append_block(
                _block_type, __begin, __end, __entry_point, __relation_type
            );

            if (_push_back)
                ctx.regions.push(this);
            else
                __super_t::write(ctx, pool);
        }

    private:
        local_label_t __begin, __end, __entry_point;
        type_t * __relation_type;
    };

    typedef __x_statement_region_t<__region_property_t::protected_block> __try_statement_region_t;
    typedef __block_statement_region_t<__block_type_t::catch_, false>   __catch_statement_region_t;
    typedef __block_statement_region_t<__block_type_t::finally_, false> __finally_statement_region_t;

    typedef __x_statement_region_t<
        bit_or(__region_property_t::protected_block, __region_property_t::with_finally)
    > __try_with_finally_statement_region_t;

    // Compiles this statement.
    void try_statement_t::compile(statement_compile_context_t & ctx)
    {
        bool finally_empty = __is_empty_statement(ctx, finally_statement);
        bool catch_empty = catches.empty();

        if (__remove_unreached_codes(ctx))
        {
            if (__is_empty_statement(ctx, try_statement))
            {
                compile_statement(ctx, finally_statement);
                return;
            }

            if (finally_empty && catch_empty)
            {
                compile_statement(ctx, try_statement);
                return;
            }
        }

        local_label_t label_try       = ctx.next_local_label();     // Start of try block.
        local_label_t label_try_end   = ctx.next_local_label();     // End of try block.
        local_label_t label_catch_end = ctx.next_local_label();     // End of catch block.
        local_label_t label_end       = ctx.next_local_label();     // End of all.

        // Try ... finally.
        if (!finally_empty)
            ctx.begin_region<__try_with_finally_statement_region_t>();

        // Try ... catch.
        if (!catch_empty)
            ctx.begin_region<__try_statement_region_t>();

        append_local_label(ctx, label_try);
        compile_statement(ctx, try_statement);
        append_local_label(ctx, label_try_end);

        if (__statement_pass(ctx, try_statement))
        {
            if (!finally_empty)
                append_jmp(ctx, label_end, xil_jmp_model_t::leave);
            else
                append_jmp(ctx, label_end);
        }

        // End try region for catch.
        if (!catch_empty)
            ctx.end_region();

        // Compiles catch statements.
        for (catch_t * c : catches)
        {
            local_label_t label_catch = ctx.next_local_label();

            if (c->variable == nullptr)
                __Failed("cache exception variable undeterminded");

            ctx.begin_region<__catch_statement_region_t>(
                label_try, label_try_end, label_catch, to_type(c->type_name)
            );

            append_local_label(ctx, label_catch);
            xilx::append_xilx<pop_variable_xilx_t>(ctx, c->variable);

            ctx.catch_variables.push_back(c->variable);
            compile_statement(ctx, c->body);
            ctx.catch_variables.pop_back();

            if (__statement_pass(ctx, c->body))
            {
                if (!finally_empty)
                    append_jmp(ctx, label_end, xil_jmp_model_t::leave);
                else
                    append_jmp(ctx, label_end);
            }

            ctx.end_region();
        }

        append_local_label(ctx, label_catch_end);

        // Compiles finally statement.
        if (!finally_empty)
        {
            ctx.end_region();   // End try region for finally.

            local_label_t label_finally = ctx.next_local_label();

            ctx.begin_region<__finally_statement_region_t>(
                label_try, label_catch_end, label_finally
            );

            append_local_label(ctx, label_finally);
            compile_statement(ctx, finally_statement);

            if (__statement_pass(ctx, finally_statement))
                append_xilx<end_block_xilx_t>(ctx); // End finally block.

            ctx.end_region();
        }

        append_local_label(ctx, label_end);
    }

    // Returns exit type.
    __exit_type_t try_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        __e_exit_type_t et_finally = __exit_type_of(ctx, finally_statement);
        if (et_finally != __exit_type_t::none && !et_finally.has(__exit_type_t::pass))
            return et_finally;

        // The statement is left the way the try block is left, or a catch block: the
        // handlers run when the try block throws. An empty block passes.
        __e_exit_type_t et = __exit_type(ctx, try_statement);
        if (!et)
            et = __exit_type_t::pass;

        bool catch_all = false;
        general_type_t * exception_type = __XPool.get_exception_type();

        for (catch_t * c : catches)
        {
            if (c == nullptr)
                continue;

            __e_exit_type_t et_catch = __exit_type(ctx, c->body);
            if (!et_catch)
                et_catch = __exit_type_t::pass;

            et = et | et_catch;

            if (to_type(c->type_name) == exception_type)
                catch_all = true;
        }

        // Every exception is caught.
        if (catch_all)
            et.remove(__exit_type_t::throw_);

        return *et;
    }

    X_DEFINE_TO_STRING(try_statement_t)
    {
        stringstream_t ss;

        ss << _T("try\n{\n") << _str(try_statement).c_str() << _T("\n}\n");
        
        for (auto && it : catches)
        {
            ss << _str(it).c_str();
        }

        if (finally_statement != nullptr)
            ss << _T("finally\n{\n") << _str(finally_statement).c_str() << _T("\n}\n");

        return ss.str();
    }

    ////////// ////////// ////////// ////////// //////////

    // Compiles this statement.
    void empty_statement_t::compile(statement_compile_context_t & ctx)
    {
        // Do nothing
    }

    // Returns exit type.
    __exit_type_t empty_statement_t::exit_type(__exit_type_context_t & ctx)
    {
        return __exit_type_t::none;
    }

    // Returns whether the statement is empty.
    bool empty_statement_t::is_empty()
    {
        return true;
    }

    X_DEFINE_TO_STRING(empty_statement_t)
    {
        return _T("");
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

