#ifndef __EXEC_DEBUG_H__
#define __EXEC_DEBUG_H__

#include <exec.h>
#include "commands.h"

// The debugger of the interpreter (docs/debugging.md, P1): `april run --interpret --debug-port N` (or april debug) listens on a port of the local machine, a client
// (the IDE, or a test) sets the breakpoints, runs the program, and steps. The places of the statements are the debug information that the compiler wrote (the
// resource `<assembly>.apdb`, compile_debug.h). When it is on, the interpreter makes a command for each xil (no inlining, no superinstructions) and puts a command in
// front of the first command of each statement, that tells the debugger.
namespace X_ROOT_NS::modules::exec {

    struct dbg_method_t;

    // A place of the code where the program can stop: the first xil of a statement.
    struct dbg_point_t
    {
        uint32_t                xil = 0;
        int                     line = 0, column = 0, end_line = 0, end_column = 0;
        bool                    line_start = false;         // The statement before it (by xil) is of another line.
        std::atomic<bool>       breakpoint { false };
        dbg_method_t *          method = nullptr;
    };

    // A method that has debug information and was made to commands.
    struct dbg_method_t
    {
        string_t                name;
        string_t                source;
        exec_method_t *         exec = nullptr;
        command_t **            commands = nullptr;
        std::vector<dbg_point_t *> points;                  // By xil.
    };

    // Whether the debugger is on (the environment APRIL_DEBUG_PORT).
    bool debug_active();

    // A method was made to commands (arr: one for each xil): puts the commands of the debugger in front of the statements.
    void debug_instrument(command_creating_context_t & ctx, exec_method_t * method, command_t ** arr, size_t count);

    // A command of the debugger was reached.
    void debug_hit(command_execute_context_t & ctx, dbg_point_t * point);

    // The program is going to run: waits for the client, and for its `run`.
    void debug_start();

    // The program ended.
    void debug_finish(int exit_code, bool unhandled);

}   // namespace X_ROOT_NS::modules::exec

#endif  // __EXEC_DEBUG_H__
