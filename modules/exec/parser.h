#ifndef __EXEC_PARSER_H__
#define __EXEC_PARSER_H__

#include <exec.h>
#include "utils.h"
#include "commands.h"

namespace X_ROOT_NS::modules::core {
    size_t __size_of(const xil_t * xil) _NE;
}

namespace X_ROOT_NS::modules::exec {

    ////////// ////////// ////////// ////////// //////////

    // Method reader.
    class method_reader_t : public object_t
    {
    public:

        // Constructor.
        // Whether the body is not there (a method that has no code).
        bool empty() const { return __bytes == nullptr || __bytes_end == __bytes; }

        method_reader_t(const byte_t * bytes, size_t length, memory_t * memory)
            : __memory(memory), __bytes(bytes), __bytes_end(bytes + length)
        { }

        // Enums variables.
        template<typename f_t> void each_variable(f_t f)
        {
            method_variable_stub_t * stub = __read_stub<method_variable_stub_t>();
            if (stub == nullptr)
                return;

            int variable_count = stub->count();
            for (int k = 0; k < variable_count; k++)
            {
                ref_t type = __read<ref_t>();
                msize_t index = __read<uint16_t>();

                // The highest bit of the index tells a temporary variable of the compiler.
                local_variable_defination_t def = {
                    type, (msize_t)(index & ~local_variable_defination_t::temp_flag),
                    (index & local_variable_defination_t::temp_flag) != 0
                };

                f(def);
            }
        }

        // Enums switch tables.
        template<typename f_t> void each_switch_table(f_t f)
        {
            method_switch_table_stub_t * stub = __read_stub<method_switch_table_stub_t>();
            if (stub == nullptr)
                return;

            int tbl_count = stub->count();

            for (int k = 0; k < tbl_count; k++)
            {
                switch_table_header_t header = __read<switch_table_header_t>();

                exec_switch_table_t * tbl = new (__memory->alloc(
                    sizeof(exec_switch_table_t) + sizeof(exec_switch_row_t) * header.count
                )) exec_switch_table_t(header.count, __read<int32_t>());

                exec_switch_row_t * rows = (exec_switch_row_t *)tbl->rows;
                for (int row_idx = 0, row_count =  header.count; row_idx < row_count; row_idx++)
                {
                    *rows++ = __read<exec_switch_row_t>();
                }

                f(tbl);
            }
        }

        // Enums xil blocks.
        template<typename f_t> void each_xil_block(f_t f)
        {
            method_xil_block_stub_t * stub = __read_stub<method_xil_block_stub_t>();
            if (stub == nullptr)
                return;

            int tbl_count = stub->count();

            for (int k = 0; k < tbl_count; k++)
            {
                method_xil_block_t block = __read<method_xil_block_t>();
                f(block);
            }
        }

        // Enums all xils.
        template<typename f_t> void each_xil(f_t f)
        {
            method_xil_stub_t * stub = __read_stub<method_xil_stub_t>();
            if (stub == nullptr)
                return;

            xil_reader_t reader(__bytes, __bytes_end);

            const xil_base_t * xil;
            while (reader.read(&xil))
            {
                f(xil);
            }
        }

        // Enums all xils of a body that is not trusted: a xil that is not complete, or has no known command, is an error.
        template<typename f_t> void each_xil_checked(f_t f)
        {
            method_xil_stub_t * stub = __read_stub<method_xil_stub_t>();
            if (stub == nullptr)
                return;

            const byte_t * bytes = __bytes;
            while (bytes < __bytes_end)
            {
                const xil_base_t * xil = (const xil_base_t *)bytes;
                size_t size = core::__size_of(xil);

                if (size == 0 || size > (size_t)(__bytes_end - bytes))
                    throw _EC(overflow, _T("a xil is not complete"));

                f(xil);
                bytes += size;
            }
        }

        X_TO_STRING_IMPL(_T("method_reader_t"))

    private:
        memory_t * __memory;                        // Memory management.
        const byte_t * __bytes, * __bytes_end;      // Buffer.

        // Reads next entity.
        template<typename t> t __read()
        {
            if (__bytes_end - __bytes < sizeof(t))
                throw _EC(overflow, _T("read method body overflow"));

            t value = *(t *)__bytes;
            __bytes += sizeof(t);
            return value;
        }

        // Reads next stub.
        template<typename _stub_t> _stub_t * __read_stub()
        {
            if (__bytes >= __bytes_end)
                return nullptr;

            method_stub_t * stub = (method_stub_t *)__bytes;
            if (stub->type() == _stub_t::__type__)
            {
                __bytes += sizeof(method_stub_t);
                return (_stub_t *)stub;
            }

            return nullptr;
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Dynamic method reader.
    class dynamic_method_reader_t : public object_t
    {
    public:
        dynamic_method_reader_t(const byte_t * bytes, size_t length, memory_t * memory)
            : __memory(memory), __bytes(bytes), __bytes_end(bytes + length)
        {
            _A(bytes != nullptr);
        }

        // Read next command, returns nullptr when reached end.
        rt_command_t * read_next();

    private:

        memory_t * __memory;                        // Memory management.
        const byte_t * __bytes, * __bytes_end;      // Buffer.
    };

    //-------- ---------- ---------- ---------- ----------

    struct inline_state_t;

    // Method parser.
    class method_parser_t : public object_t
    {
    public:
        // Constructors.
        // readonly: the parser reads the method and makes its layouts, it does not set the values of the exec method (the callers
        // that inline the method use such a parser).
        method_parser_t(exec_method_t * exec_method, executor_env_t & env, rt_method_t * method, bool readonly = false);
        method_parser_t(exec_method_t * exec_method, executor_env_t & env,
                                                            rt_generic_method_t * generic_method, bool readonly = false);
        method_parser_t(exec_method_t * exec_method, executor_env_t & env,
                                                            rt_dynamic_method_t * dynamic_method, bool readonly = false);

        // The context of the commands of the method, valid until the parser is deleted.
        command_creating_context_t * creating_context() { return __creating_ctx; }

        // Reads the xils of the body (once: after initialize). has_blocks is true when the method has protected blocks.
        void read_body(std::vector<const core::xil_base_t *> * xils, bool * has_blocks);

        // Initialize.
        void initialize();

        // Parse this method. fast: with the superinstructions (nullptr when it has none).
        command_t ** parse_commands(bool fast = false);

        // Makes the second version of the commands (see exec_osr_t), nullptr when nothing is changed.
        command_t ** parse_osr(exec_osr_t * osr);

        // Deconstructor.
        virtual ~method_parser_t() override;

    private:

        void __initialize();                // Initialize.
        void __initialize_ex();             // Initialize with method body and method reader.
        void __parse_normal_info();         // Parse method info (for general/generic methods).
        void __parse_dynamic_info();        // Parse method info (for dynamic methods).

        command_t ** __parse_dynamic_commands();    // Parse dynamic commands.
        command_t ** __parse_normal_commands(bool fast);     // Parse commands.
        command_t ** __parse_normal_commands_(bool fast, exec_osr_t * osr = nullptr);    // Parse commands.

        // The generic code of a number (T is an Int32 in this instance): the value of a param is loaded as a number, not copied through
        // an address into a place of the stack (stack_alloc, push argument_addr, generic copy => push argument): the xils, the blocks and
        // the switch tables are changed. (The number is what the operators of the number, that are inlined, take.)
        void __specialize_generics(std::vector<const core::xil_base_t *> & xils, al::svector_t<core::method_xil_block_t, 10> & blocks,
                                   std::deque<std::vector<byte_t>> & storage);

        // Puts the body of the callees of the calls in the xils (the inlining): the xils, the blocks and the switch tables are changed.
        void __expand_calls(std::vector<const core::xil_base_t *> & xils, al::svector_t<core::method_xil_block_t, 10> & blocks,
                            inline_state_t & state, exec_osr_t * osr);

        executor_env_t &            __env;
        assembly_analyzer_t *       __analyzer;
        rt_method_base_t *          __raw_method;
        rt_type_t *                 __host_type = nullptr;
        rt_assembly_t *             __assembly;
        generic_param_manager_t *    __gp_manager = nullptr;
        command_creating_context_t * __creating_ctx;

        union
        {
            // For general & generic methods.
            struct
            {
                rt_method_t *       __method;
                method_reader_t *   __method_reader;
            };

            // For dynamic methods.
            struct
            {
                rt_dynamic_method_t *       __dynamic_method;
                dynamic_method_reader_t *   __dynamic_method_reader;
            };
        };

        exec_method_t *             __exec_method;
        pool_t                      __pool;
        bool                        __readonly = false;
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::exec

#endif // __EXEC_PARSER_H__
