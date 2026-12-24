
#ifndef __COMPILE_STATEMENTS_H__
#define __COMPILE_STATEMENTS_H__

namespace X_ROOT_NS::modules::compile {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;

        typedef statement_compile_context_t __context_t;
        typedef statement_exit_point_type_t __exit_point_type_t;
    }

    ////////// ////////// ////////// ////////// //////////

    // Base class of statement.
    class statement_base_t : public statement_t
    {
        // Returns whether the statement is empty.
        virtual bool is_empty() override { return false; }
    };

    ////////// ////////// ////////// ////////// //////////

    // Statement group.
    class statement_group_t : public statement_base_t
    {
        typedef al::svector_t<statement_t *, 2> __statements_t;

    public:
        typedef statement_t * value_type;

        // Appends a statement.
        void push_back(statement_t * statement);

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        // Returns whether the statement is empty.
        virtual bool is_empty() override;

        auto begin() const { return std::begin(__statements); }
        auto end()   const { return std::end(__statements);   }

        // Current variable region.
        variable_region_t * variable_region = nullptr;

        // checked { ... } or unchecked { ... }: the arithmetic raises on overflow, or not.
        bool has_checked = false;
        bool checked     = false;

        // The delimiters of the block, as the language wrote them (the debugger stops at them).
        block_places_t places;

    private:
        __statements_t __statements;
    };

    ////////// ////////// ////////// ////////// //////////

    // Expression statement.
    class expression_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        expression_statement_t() = default;
        expression_statement_t(expression_t * expression)
            : expression(expression)
        { }

        expression_t * expression = nullptr;

        // The place for the debugger of a statement that the compiler made (the variable of foreach): none when its file is null.
        code_unit_t debug_unit = code_unit_t(nullptr, 0, nullptr);

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        // Returns whether the statement is empty.
        virtual bool is_empty() override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Typedef statement.
    class type_def_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        type_def_statement_t() = default;
        type_def_statement_t(type_def_t * type_def) : type_def(type_def) { }

        type_def_t * type_def = nullptr;

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        // Returns whether the statement is empty.
        virtual bool is_empty() override { return true; }

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Defination statement item.
    class defination_statement_item_t : public eobject_t
    {
    public:

        // Constructors.
        defination_statement_item_t() = default;
        defination_statement_item_t(name_t name, expression_t * expression,
                                    local_variable_t * variable)
            : name(name), expression(expression), variable(variable)
        { }

        name_t         name       = name_t::null;   // Name.
        bool           is_local_function = false;   // The variable is a local function: its lambda may call it (it is shared with it).
        expression_t * expression = nullptr;        // Expression.

        // The type of the item, when it is not that of the statement: (Int32 a, String b) = tuple;
        type_name_t *  type_name  = nullptr;

        // The lengths of an inline array, when the item is one: Byte buf[16] (one), Int32 m[4][8] (two, the outermost first).
        std::vector<expression_t *> length_exps;

        // The brackets of an inline array have no length (Int32 buf[] = { 1, 2 }): the initializer tells it.
        bool infer_length = false;

        // The value of the item is an item of a tuple that another item of the statement holds:
        // the tuple is the variable tuple_source, and the item is Item<tuple_index + 1>.
        name_t         tuple_source = name_t::null;
        int            tuple_index  = -1;

        local_variable_t * variable = nullptr;      // Local variable.

        // The assignment of the field that holds the variable, when it is a field of the state
        // object of an iterator.
        expression_t * hoist_assign = nullptr;

        // The variable is a field of a cell that a lambda shares (see local_variable_t::cell_local): this makes the cell.
        expression_t * cell_new = nullptr;

        // Converts to string.
        X_TO_STRING
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Defination statement.
    class defination_statement_t : public statement_base_t
    {
        typedef al::svector_t<defination_statement_item_t *> items_t;

    public:

        typedef defination_statement_item_t * etype_t;
        typedef etype_t value_type;

        // Constructors.
        defination_statement_t() = default;
        defination_statement_t(type_name_t * type_name) : type_name(type_name) { }

        type_name_t * type_name = nullptr;
        items_t       items;
        bool          constant = false;

        // Appends an item.
        void push_back(defination_statement_item_t * item)
        {
            items.push_back(item);
        }

        // Converts to string.
        X_TO_STRING

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        // Returns whether the statement is empty.
        virtual bool is_empty() override;
    };

    ////////// ////////// ////////// ////////// //////////

    // Break statement.
    class break_statement_t : public statement_base_t
    {
    public:

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Continue statement.
    class continue_statement_t : public statement_base_t
    {
    public:

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Throw statement.
    class throw_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        throw_statement_t() = default;
        throw_statement_t(expression_t * expression) : expression(expression) { }

        expression_t * expression = nullptr;

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Goto statement.
    class goto_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        goto_statement_t() = default;
        goto_statement_t(name_t label) : label(label) { }

        name_t label = name_t::null;        // Label.

        bool is_definition = false;         // The statement that has the label (label: statement), not a jump.
        bool is_case = false;               // goto case constant;
        bool is_default = false;            // goto default;
        expression_t * case_expression = nullptr;   // The constant of goto case.
        statement_t * statement = nullptr;          // The statement that the label is of.

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Returns statement.
    class return_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        return_statement_t() = default;
        return_statement_t(expression_t * expression) : expression(expression) { }

        expression_t * expression = nullptr;    // Return value.

        // The expression is the body of a method that returns nothing (void F() => G();): it is
        // run, and its value is not returned.
        bool discard_value = false;

        // The statements that do it in a method that is a state machine: the task gets the value, and the method returns.
        statement_t * lowered = nullptr;

        // The return is a suspension of an iterator (or of an asynchronous method): the method goes on later from
        // the place where it was, so the finally blocks it is in do not run.
        bool suspend = false;

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Do while statement.
    class do_while_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        do_while_statement_t() = default;
        do_while_statement_t(expression_t * condition, statement_t * body)
            : condition(condition), body(body)
        { }

        expression_t * condition = nullptr;     // Condition
        statement_t  * body      = nullptr;     // Body

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Loop until statement.
    class loop_until_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        loop_until_statement_t() = default;
        loop_until_statement_t(expression_t * condition, statement_t * body)
            : condition(condition), body(body) { }

        expression_t * condition = nullptr;     // Condition
        statement_t  * body      = nullptr;     // Body

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // While statement.
    class while_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        while_statement_t() = default;
        while_statement_t(expression_t * condition, statement_t * body)
            : condition(condition), body(body) { }

        expression_t * condition = nullptr;     // Condition expression
        statement_t  * body      = nullptr;     // Body

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // For statement.
    class for_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        for_statement_t() = default;
        for_statement_t(defination_statement_t * defination_initialize,
            expression_t * initialize, expression_t * condition, expression_t * increase,
            statement_t * body)
            : defination_initialize(defination_initialize)
            , initialize(initialize), condition(condition), increase(increase), body(body)
        { }

        // Defination initialize expression.
        defination_statement_t * defination_initialize = nullptr;
        expression_t * initialize = nullptr;    // Initialize expression.

        expression_t * condition  = nullptr;    // Condition expression.
        expression_t * increase   = nullptr;    // Increase expression.
        statement_t  * body       = nullptr;    // Body.

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Yield statement of an iterator, see type_ast_node_t. yield return x; is:
    //     current = x; state = n; return true; label n:
    // the iterator starts there at the next call.
    class yield_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        yield_statement_t() = default;

        expression_t * expression = nullptr;    // The item.
        bool           is_break   = false;      // yield break;

        // The statements that do the work, made when the method is walked.
        statement_t  * lowered    = nullptr;

        int  state = 0;                         // The state of the iterator after it.
        int  label = -1;                        // The label, made by the dispatch statement.

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // The first statement of the method that does the work of an iterator: it goes to the
    // place of the last yield statement.
    class iterator_dispatch_statement_t : public statement_base_t
    {
    public:

        // The yield statements, their conditions (state == n), and the statement that is done
        // when the iterator has ended: if (state == -1) return false;
        std::vector<yield_statement_t *> yields;
        std::vector<expression_t *>      conditions;
        statement_t *                    end_check = nullptr;

        // The awaits of a state machine, and their conditions (state == n): the method goes on after the await.
        std::vector<checked_expression_t *> awaits;
        std::vector<expression_t *>         await_conditions;

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override
        {
            return statement_exit_type_t::none;
        }

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Using statement: { variable = initializer; try { body } finally { variable.Dispose(); } }
    class using_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        using_statement_t() = default;

        expression_t * initializer = nullptr;       // Initializer.
        type_name_t  * type_name   = nullptr;       // Type name.
        name_t         variable    = name_t::null;  // Variable name.
        statement_t  * body        = nullptr;       // Body.

        // The statements that do the work, made when the node is walked.
        statement_t  * lowered     = nullptr;

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // For...each statement.
    class for_each_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        for_each_statement_t() = default;
        for_each_statement_t(expression_t * iterator, type_name_t * type_name,
            name_t variable, statement_t * body)
            : iterator(iterator), type_name(type_name), variable(variable), body(body)
        { }

        expression_t * iterator  = nullptr;         // Iterator.
        type_name_t  * type_name = nullptr;         // Type name.
        name_t         variable  = name_t::null;    // Variable name.
        statement_t  * body      = nullptr;         // Body.

        // `int item` of the statement as the language wrote it (the debugger stops there for each item); the file is null when the language does not tell.
        code_unit_t item_unit = code_unit_t(nullptr, 0, nullptr);

        // The statements that do the work, made when the node is walked: a for statement
        // that goes through the elements by an index.
        statement_t  * lowered   = nullptr;

        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // If statement.
    class if_statement_t : public statement_base_t
    {
    public:

        // Constructors.
        if_statement_t() = default;
        if_statement_t(expression_t * condition, statement_t * if_body, statement_t * else_body)
            : condition(condition), if_body(if_body), else_body(else_body)
        { }

        expression_t * condition    = nullptr;      // Condition.
        statement_t  * if_body      = nullptr;      // If body.
        statement_t  * else_body    = nullptr;      // Else body.

        // Compiles statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////

    // Case
    struct case_t : public eobject_t
    {
        typedef al::svector_t<expression_t *, 2> __constants_t;

        __constants_t   constants;  // Constant values, A default label when nullptr.
        statements_t  * statements   = nullptr;     // Statements.

        // The conditions of the labels (case 1 when a > b:), nullptr for the label that has none. It is empty when
        // no label has one.
        std::vector<expression_t *> guards;

        // The region of the variables that the labels declare (case String s:), nullptr when they declare none.
        variable_region_t * region = nullptr;

        // The variable that has the value of the switch, and the tests of the labels that are patterns (made when the
        // case is walked, the variables that they declare are used by the conditions and the statements), nullptr for
        // the other labels.
        name_t switch_value = name_t::null;
        expression_t * switch_expression = nullptr;
        type_name_t * switch_type = nullptr;
        std::vector<expression_t *> lowered;

        // Returns whether it contains a default label.
        bool contains_default() const;

        X_TO_STRING
    };

    typedef eobject_ast_t<case_t *> case_ast_t;

    //-------- ---------- ---------- ---------- ----------

    // Switch statement.
    class switch_statement_t : public statement_base_t
    {
        typedef al::svector_t<case_t *, 5> __cases_t;
        typedef typename __cases_t::iterator __case_iterator_t;

    public:

        // Constructors.
        switch_statement_t() = default;
        switch_statement_t(expression_t *  expression) : expression(expression) { }

        expression_t *  expression = nullptr;       // Switch value.
        __cases_t       cases;                      // Cases.

        // A switch of strings is made of the statements that find the index of the case, and a switch of the indexes.
        statement_t *   lowered = nullptr;

        // The switch of the lowered statements that has the cases: the statements before it always pass, so the way that the switch
        // exits is the one of it (a goto case or goto default of a case is not a way out).
        statement_t *   lowered_switch = nullptr;

        // The language has the fall through of the cases (c): the flow check does not ask a case to end.
        bool allow_fall_through = false;

        // The values of the labels of a switch of the indexes, in the order of the indexes (goto case "a";).
        std::vector<cvalue_t> lowered_values;

        // The labels of the cases while the switch is compiled (goto case 1; goto default;).
        std::vector<std::pair<int32_t, local_label_t>> case_labels;
        local_label_t   default_label = 0;

        // Compile statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        // The label that goto case constant; (goto default;) jumps to.
        local_label_t goto_label(statement_compile_context_t & ctx, bool is_default, expression_t * exp);

        X_TO_STRING

    private:

        // Reads a int constant value.
        int32_t __read_const_int(statement_compile_context_t & ctx, expression_t * exp);

        // Returns case counts.
        int     __get_rows();

        // Compiles as a statement.
        void __compile_as_statement(statement_compile_context_t & ctx);

        // Compiles as if statement.
        void __compile_as_if (statement_compile_context_t & ctx);

        // Compiles as switch statement.
        void __compile_as_switch (statement_compile_context_t & ctx, int row_count);

        // Finds case by constant value.
        __case_iterator_t __find_case(cvalue_t value, __case_iterator_t * default_case);

        // Returns exit type of statements.
        statement_exit_type_t __exit_type_of(statement_exit_type_context_t & ctx,
                                             statements_t * statements);
    };

    ////////// ////////// ////////// ////////// //////////

    // Catch.
    struct catch_t : public eobject_t
    {
        // Constructors.
        catch_t() = default;
        catch_t(type_name_t * type_name, name_t name, statement_t * body)
            : type_name(type_name), name(name), body(body)
        { }

        type_name_t *   type_name   =   nullptr;        // Type name.
        name_t          name        =   name_t::null;   // Variable name.
        statement_t *   body        =   nullptr;        // Body.

        variable_t  *   variable    =   nullptr;        // Variable object.

        expression_t *  filter      =   nullptr;        // The condition of the catch: when (condition).
        variable_region_t * region  =   nullptr;        // The region of the variable.

        X_TO_STRING
    };

    typedef eobject_ast_t<catch_t *> catch_ast_t;

    //-------- ---------- ---------- ---------- ----------

    // Try statement.
    class try_statement_t : public statement_base_t
    {
        typedef al::svector_t<catch_t *> __catches_t;

    public:

        // Constructors.
        try_statement_t() = default;
        try_statement_t(statement_t * try_statement, statement_t * finally_statement)
            : try_statement(try_statement), finally_statement(finally_statement)
        { }

        statement_t * try_statement     =   nullptr;    // Try statement.
        __catches_t   catches;                          // Catch statements.
        statement_t * finally_statement =   nullptr;    // Finally statement.

        // Compile this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////
    // empty_statement

    // Empty statement.
    class empty_statement_t : public statement_base_t
    {
    public:

        // Compile this statement.
        virtual void compile(statement_compile_context_t & ctx) override;

        // Returns exit type.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) override;

        // Returns whether the statement is empty.
        virtual bool is_empty() override;

        X_TO_STRING
    };

    ////////// ////////// ////////// ////////// //////////
    // tools

    namespace xilx
    {
        // Appends xilx.
        template<typename _xilx_t, typename ... args_t>
        _xilx_t * append_xilx(__context_t & ctx, args_t && ... args)
        {
            return ctx.append_xilx<_xilx_t>(
                *ctx.current_region(), std::forward<args_t>(args) ...
            );
        }

        // Appends jmp xilx.
        point_jmp_xilx_t * append_jmp(__context_t & ctx, __exit_point_type_t type,
                            xil_jmp_model_t jmp_model = xil_jmp_model_t::none);

        // Appends jmp xilx.
        local_label_jmp_xilx_t * append_jmp(__context_t & ctx, local_label_t label,
                                xil_jmp_model_t jmp_model = xil_jmp_model_t::none);

        // Appends jmp xilx.
        global_label_jmp_xilx_t * append_jmp(__context_t & ctx, name_t name,
                                xil_jmp_model_t jmp_model = xil_jmp_model_t::none);

        // Appends jmp xilx.
        global_label_jmp_xilx_t * append_jmp(__context_t & ctx, const string_t & name,
                                xil_jmp_model_t jmp_model = xil_jmp_model_t::none);

        // Appends global label.
        global_label_xilx_t * append_global_label(__context_t & ctx, name_t name);

        // Appends global label.
        global_label_xilx_t * append_global_label(__context_t & ctx, const string_t & name);

        // Appends local label.
        local_label_xilx_t * append_local_label(__context_t & ctx, local_label_t flag);

        // Sets point.
        local_label_xilx_t * set_point(__context_t & ctx, __exit_point_type_t point_type);

        // Appends expression.
        void append_expression(__context_t & ctx, expression_t * expression,
                                                  bool sealed_parent = true, const code_unit_t * statement_unit = nullptr);
    }

    // Compiles statement.
    void compile_statement(__context_t & ctx, statement_t * statement);

    // Compiles statements.
    void compile_statements(__context_t & ctx, statements_t * statements);

    // The places of the debugger of the body of a method (its braces, or the End of it).
    void debug_body_braces(statement_compile_context_t & ctx, method_body_t * body, bool open);

    // Compiles with region.
    template<typename _region_t>
    void compile_with_region(__context_t & ctx, statement_t * statement)
    {
        if (statement != nullptr)
        {
            ctx.begin_region<_region_t>();
            compile_statement(ctx, statement);
            ctx.end_region();
        }
    }

    // Returns whether the following statements are unreached.
    X_INLINE bool unreached(statement_exit_type_t exit_type)
    {
        typedef statement_exit_type_t       __exit_type_t;
        typedef enum_t<__exit_type_t>       __e_exit_type_t;

        const __exit_type_t until = bit_or(
            __exit_type_t::return_, __exit_type_t::throw_, __exit_type_t::dead_cycle,
            __exit_type_t::break_, __exit_type_t::continue_
        );

        return __e_exit_type_t(exit_type).has_only(until);
    }

    // Returns exit type of statements.
    template<typename _statements_t>
    statement_exit_type_t exit_type_of(statement_exit_type_context_t & ctx,
                                       _statements_t * statements
    )
    {
        typedef statement_exit_type_t       __exit_type_t;
        typedef enum_t<__exit_type_t>       __e_exit_type_t;

        if (statements == nullptr)
            return statement_exit_type_t::none;

        __e_exit_type_t type;
        for (statement_t * statement : *statements)
        {
            __e_exit_type_t et = statement->exit_type(ctx);
            type |= et;

            if (unreached(et))
            {
                type.remove(__exit_type_t::pass);
                break;
            }
        }

        return *type;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

#endif // __COMPILE_STATEMENTS_H__
