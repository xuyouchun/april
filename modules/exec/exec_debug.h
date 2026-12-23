#ifndef __EXEC_DEBUG_H__
#define __EXEC_DEBUG_H__

#include <exec.h>
#include <debug.h>
#include "commands.h"

// The debugger of the interpreter (docs/debugging.md, P1): `april run --interpret --debug-port N` (or april debug) listens on a port of the local machine, a client
// (the IDE, or a test) sets the breakpoints, runs the program, and steps. The debugger is the library april_debug (include/modules/debug.h); this is what the
// interpreter does for it (debug_target.cpp). The places of the statements are the debug information that the compiler wrote (the resource `<assembly>.apdb`,
// compile_debug.h). When it is on, the interpreter makes a command for each xil (no inlining, no superinstructions) and puts a command in front of the first command
// of each statement, that tells the debugger.
namespace X_ROOT_NS::modules::exec {

    // Whether the debugger is on (the environment APRIL_DEBUG_PORT).
    bool debug_active();

    // A method was made to commands (arr: one for each xil): puts the commands of the debugger in front of the statements.
    void debug_instrument(command_creating_context_t & ctx, exec_method_t * method, command_t ** arr, size_t count);

    // A command of the debugger was reached.
    void debug_hit(command_execute_context_t & ctx, debug::point_t * point);

    // Where a place of a method is written, when the debugger knows it: `at` is the command after the one that the method is at.
    bool debug_locate(exec_method_t * method, command_t ** at, string_t & source, int & line);

    // An exception is thrown: the debugger may stop.
    void debug_exception(command_execute_context_t & ctx, rt_ref_t exception);

    // The program is going to run: waits for the client, and for its `run`.
    void debug_start();

    // The program ended.
    void debug_finish(int exit_code, bool unhandled);

}   // namespace X_ROOT_NS::modules::exec

#endif  // __EXEC_DEBUG_H__
