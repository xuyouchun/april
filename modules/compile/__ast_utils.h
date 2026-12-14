#ifndef __COMPILE_AST_UTILS_H__
#define __COMPILE_AST_UTILS_H__

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    // Converts namespace to multi-name.
    const mname_t * ns_to_full_name(namespace_t * ns);

    ////////// ////////// ////////// ////////// //////////

    // Ascertaint type error codes.
    X_ENUM(ascertain_type_error_t)

        // Unknown type.
        unknown_type,

        // Element type empty.
        element_type_empty,

        // Element type not supported.
        element_type_not_supported,

        // Typedef unsolved.
        type_def_unsolved,

        // The alias is not accessible.
        type_def_inaccessible,

        // The param is a constant (Int32 N): the argument must be one.
        generic_value_expected,

        // The param is a type: the argument is a constant.
        generic_type_expected,

        // The constant does not fit the type of the param.
        generic_value_out_of_range,

        // The type of the value of a param is not supported (numbers, Bool and Char are).
        generic_value_type_not_supported,

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    class general_type_name_t;
    class array_type_name_t;

    // Ascertains type.
    type_t * ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx,
                                            general_type_name_t * type_name);

    // Ascertains type.
    type_t * ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx,
                                            array_type_name_t * type_name);

    // Ascertains the type of a name (throws when there is none).
    type_t * ascertain_type(ast_context_t & cctx, ast_walk_context_t & wctx, name_t name);

    // Walks expression.
    void walk_expression(ast_context_t & cctx, ast_walk_context_t & wctx,
                                            expression_t * expression);

    // new Foo(d), d is dynamic and no constructor takes it: the object is made when the program runs, by Dynamic.CreateInstance<Foo>(d). Returns whether it is
    // lowered (the new expression has `lowered`).
    bool lower_new_with_dynamic_arguments(ast_context_t & cctx, ast_walk_context_t & wctx, new_expression_t * exp, type_t * type);

    // Whether the type is the type of `dynamic` (System.Dynamic).
    bool is_dynamic_type(type_t * type);

    // The value of a dynamic expression: expression.Value (the object that the Dynamic holds).
    expression_t * make_dynamic_value(expression_t * expression);

    // Returns whether the type is a ref struct (ref struct S { }, it can be a generic instance of one).
    bool is_ref_struct_type(type_t * type);

    // Returns whether the operator is a compound assignment (+=, -=, <<=, ...): a type can declare it as an instance method (operator +=).
    bool is_compound_assign_operator(operator_t op);

    // Makes the test of a condition whose type has operator true (T.op_True(condition)), returns nullptr when the type has not it.
    expression_t * make_user_true_test(ast_context_t & cctx, ast_walk_context_t & wctx, expression_t * condition);

    // The generic type or the generic method that a name of a condition is: where Rules.Small<N>, where Small<N>. The qualifier is the names before the last
    // one (a type); a name that is not qualified is looked for in the methods of the types that have the code, the methods of the `using static`, and the types
    // of the namespaces that are used. `count` is how many were found (more than one is a mistake).
    struct condition_definition_t
    {
        general_type_t *    type = nullptr;
        method_t *          method = nullptr;
        size_t              count = 0;
    };

    condition_definition_t find_condition_definition(ast_context_t & cctx, ast_walk_context_t & wctx,
                                const std::vector<name_t> & qualifier, name_t name, size_t arity, size_t host_arity = 0);

    // Gets expression type.
    type_t * get_expression_type(ast_context_t & cctx, expression_t * expression);

    // Picks type from current context.
    type_t * pick_type_from_current_context(expression_t * expression);

    // An error that tells where the type or the member of an expression is lost (a member that is not defined, a type that cannot be determined)
    // is the cause of the errors that the code inside it and the code that uses its result would tell: the errors of the code that is in the
    // place of a cause are not told. `ast_poison` keeps the place of a cause, `ast_is_poisoned` asks if a place is in one.
    void ast_poison(code_element_t * element);
    bool ast_is_poisoned(code_element_t * element);

    // While it is set, the errors are told whatever the places are (the errors that tell the cause).
    bool & ast_poison_bypass();

    // Whether a cause is inside the place (the error of the place is one that the cause made).
    bool ast_has_poison_inside(code_element_t * element);

    // Forgets the places (a compile begins).
    void ast_poison_clear();

    // Whether the errors that are caused by another error are told (april --all-errors).
    bool & ast_all_errors();

    // Logs message.
    template<typename _code_element_t, typename ... _args_t>
    void ast_log(logger_t & logger, _code_element_t * element, _args_t && ... args)
    {
        code_element_t * ce = as<code_element_t *>(element);

        if (ce != nullptr && ast_is_poisoned(ce))
            return;

        log_level_t level = xlogger_t(logger).logf(
            ce, std::forward<_args_t>(args) ...
        );

        if (ce != nullptr && al::in(level, log_level_t::error, log_level_t::warning))
            output_code_description(logger, ce);
    }

    // Logs message.
    template<typename _code_element_t, typename ... _args_t>
    void ast_log(ast_context_t & cctx, _code_element_t * element, _args_t && ... args)
    {
        ast_log(cctx.logger, element, std::forward<_args_t>(args) ...);
    }

    // Logs an error that is the cause of others (a name that is not defined): it is told even when the place is in another cause (the errors
    // that follow are not told), and it is the cause for the code inside of it.
    template<typename _code_element_t, typename ... _args_t>
    void ast_log_root(ast_context_t & cctx, _code_element_t * element, _args_t && ... args)
    {
        ast_poison_bypass() = true;
        ast_log(cctx.logger, element, std::forward<_args_t>(args) ...);
        ast_poison_bypass() = false;

        ast_poison(as<code_element_t *>(element));
    }

    ////////// ////////// ////////// ////////// //////////

    // The expression, in a cast to the type when the types of the two are converted by an implicit operator that the
    // types declare (the cast calls the method of the operator); the same expression if it is not.
    expression_t * insert_user_conversion(expression_t * expression, type_t * to);

    // The arguments that have names (F(b: 1, a: 5)) are put in the order of the params of the method (the skipped params take their
    // default values). It does nothing when no argument has a name, or the names do not fit.
    void arrange_arguments(arguments_t * arguments, method_base_t * method);

    // The same for the arguments of a call: each one that is converted to the type of its param.
    void convert_arguments(arguments_t * arguments, method_base_t * method);

    // Whether the call is left out: the method has [Conditional("X")] and X is not defined for the file of the call.
    bool call_is_conditional_omitted(expression_t * call, method_base_t * method);

    // Whether a param of the method has a caller attribute (CallerMemberName, CallerFilePath, CallerLineNumber): the call needs
    // the arguments (that can be empty) to fill them.
    bool method_has_caller_params(method_base_t * method);

    // Converts the arguments of a call to the types of the params; a tuple literal is made for the
    // type of the param.
    void convert_arguments(ast_context_t & cctx, ast_walk_context_t & wctx,
                                        arguments_t * arguments, method_base_t * method,
                                        expression_t * call = nullptr);

    // The tuple literal is made for the type: an ITuple is made in the heap, a Tuple is a struct.
    void retarget_tuple(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                    expression_t * expression, type_t * type);

    // A collection expression that no type was told for ([1, 2].Length, var a = [1, 2]) is an array of its items: returns whether the expression is
    // one and the array was made (the items have a common type; none for `[]`, pairs and spreads of what is not a collection).
    bool settle_collection_as_array(ast_context_t & cctx, ast_walk_context_t & wctx, expression_t * expression);

    // The type name takes the names of the items of the tuples that the expression is, or has in its generic arguments
    // (var t = list[0]): the names are those of the declarations.
    void take_item_names(ast_context_t & cctx, ast_walk_context_t & wctx, type_name_t * type_name,
                                                                        expression_t * expression);

    // The type name takes the names of the items of the element that a foreach gets from the iterator.
    void take_element_item_names(ast_context_t & cctx, ast_walk_context_t & wctx, type_name_t * type_name,
                                                        expression_t * iterator, type_t * element_type);

    // new T() of a generic param: it is the call of System.Activator.CreateInstance<T>(), that the new expression is
    // lowered to. The param must have the new() or struct constraint. Returns null, or why it cannot be lowered.
    const char_t * lower_new_of_generic_param(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                        new_expression_t * exp, generic_param_t * param);

    // The T of a System.Ref<T> (what a method that returns ref T returns), null when the type is not one.
    type_t * ref_element_type(type_t * type);

    // The ref local variables that keep an address (ref Int32 r = ref a[i];): they are not another name of a variable.
    void set_ref_init(variable_t * variable);
    bool is_ref_init(variable_t * variable);

    // The return statements that are return ref x; : the address of x is returned.
    void mark_ref_return(const void * statement);
    bool is_ref_return(const void * statement);

    // A ref local variable (ref Int32 r = ref x;) is another name of the variable x: the names of r are those of x.
    void set_ref_alias(variable_t * variable, variable_t * target);
    variable_t * ref_alias_of(variable_t * variable);

    // Finds method.
    method_t * find_method(type_t * type, method_trait_t trait, name_t name,
                generic_args_t * generic_args, atypes_t * atypes);

    // Finds method.
    method_t * find_method(type_t * type, method_trait_t trait, name_t name,
                generic_args_t * generic_args, arguments_t * arguments);

    // Finds constructor.
    // Walks the items of a lambda that were kept apart, if the expression is a lambda: its return
    // type is known after that.
    void analyze_lambda_now(ast_walk_context_t & context, expression_t * expression);

    method_t * find_constructor(type_t * type, atypes_t * atypes);

    // Finds constructors.
    method_t * find_constructor(ast_context_t & cctx, type_t * type, arguments_t * arguments);

    // Finds default constructor.
    method_t * find_default_constructor(type_t * type);

    // Returns whether the type has default constructor.
    bool has_default_constructor(type_t * type);

    // Returns whether the type has public default constructor.
    bool has_public_default_constructor(type_t * type);

    // Finds static constructor.
    method_t * find_static_constructor(type_t * type);

    // Finds destructor.
    method_t * find_destructor(type_t * type);

    // Converts to argument types string.
    string_t to_arg_types_str(ast_context_t & cctx, arguments_t * arguments);

    ////////// ////////// ////////// ////////// //////////

    // An element wrapper.
    class code_element_like_t : public code_element_t
    {
        enum __type_t { __type_null, __type_object, __type_element };

    public:

        // Constructors.
        code_element_like_t() : __type(__type_null) { }
        code_element_like_t(std::nullptr_t) : __type(__type_null) { }

        // Constructors.
        explicit code_element_like_t(object_t * object)
            : __object(object), __type(__type_object) { }

        code_element_like_t(code_element_t * element)
            : __element(element), __type(__type_element) { }

        // Converts to bool value.
        operator bool() const { return (code_element_t *)*this != nullptr; }

        // Returns whether it's empty.
        bool operator == (std::nullptr_t) const { return (bool)*this; }

        // Returns whether it's not empty.
        bool operator != (std::nullptr_t) const { return !(bool)*this; }

        // Converts to code_element_t *.
        operator code_element_t *() const
        {
            switch (__type)
            {
                case __type_null:       return nullptr;
                case __type_object:     return as<code_element_t *>(__object);
                case __type_element:    return __element;
                default:                X_UNEXPECTED();
            }
        }

        // Returns code position information.
        virtual const code_unit_t * get_code_unit() override
        {
            code_element_t * element = operator code_element_t *();
            return element != nullptr? element->get_code_unit() : nullptr;
        }

    private:
        union
        {
            object_t       * __object;
            code_element_t * __element;
        };

        __type_t __type;
    };

    //-------- ---------- ---------- ---------- ----------

    // Variable defination util.
    class variable_defination_t : public object_t
    {
        typedef object_t                __super_t;
        typedef variable_defination_t   __self_t;
        typedef code_element_like_t     __code_element_t;

    public:

        // Constructors.
        variable_defination_t(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                      __code_element_t element)
            : __cctx(cctx), __wctx(wctx), __element(element)
        {
            __region = __wctx.current_region();
        }

        // Constructors.
        variable_defination_t(ast_context_t & cctx, ast_walk_context_t & wctx,
                                                      object_t * object)
            : __self_t(cctx, wctx, __code_element_t(object))
        { }

        // The variables are defined with a slot of their own (the variables of expressions).
        void use_own_slot() { __own_slot = true; }

        // Defines local variable.
        local_variable_t * define_local(type_name_t * type_name, name_t name, bool constant = false, 
                    expression_t * expression = nullptr, __code_element_t element = nullptr);

        // Defines local variable.
        local_variable_t * define_local(type_name_t * type_name, name_t name, bool constant,
                    expression_t * expression, object_t * element)
        {
            return define_local(type_name, name, constant, expression, __code_element_t(element));
        }

        // Defines param variable.
        param_variable_t * define_param(param_t * param);

        // Defines field variable.
        field_variable_t * define_field(field_t * field);

        // Defines property variable.
        property_variable_t * define_property(property_t * property);

        // Defines event variable.
        event_variable_t * define_event(event_t * event);

        // Defines method variable.
        method_variable_t * define_method(method_t * method);

        // Returns whether it has no error.
        operator bool() const { return __region != nullptr; }

        X_TO_STRING_IMPL(_T("variable_defination_t"))

    private:
        ast_context_t      & __cctx;
        ast_walk_context_t & __wctx;
        __code_element_t     __element;
        bool                 __own_slot = false;
        variable_region_t  * __region;

        // Logs
        template<typename _code_t>
        void __log(_code_t code, const string_t & name, __code_element_t element = nullptr)
        {
            code_element_t * e = (code_element_t *)element;

            if (e != nullptr)
                e = (code_element_t *)__element;

            ast_log(__cctx, e, code, name);
        }

        // Deals defination error.
        void __deal_error(const logic_error_t<ast_error_t> & e, name_t name,
                                                                __code_element_t element);

        // Deals defination error.
        void __deal_error(const logic_error_t<ast_error_t> & e, name_t name, object_t * element)
        {
            __deal_error(e, name, __code_element_t(element));
        }
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

#endif  // __COMPILE_AST_UTILSH__
