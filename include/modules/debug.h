#ifndef __DEBUG_H__
#define __DEBUG_H__

#include <common.h>
#include <atomic>
#include <map>
#include <string>
#include <vector>
#include <os_platform.h>

namespace X_ROOT_NS::modules::debug {

    #ifdef APRIL_DEBUG_BUILD
        #define X_DEBUG_API     X_OS_DLL_EXPORT
    #else
        #define X_DEBUG_API     X_OS_DLL_IMPORT
    #endif

    ////////// ////////// ////////// ////////// //////////
    // The debugger of April (the library april_debug, docs/debugging.md): the breakpoints, the steps, the protocol with the client (the IDE, a test). It knows nothing of
    // the interpreter: it works on the debug information of the compiler (the text apdb, compile_debug.h) and on what the interpreter tells (target_t); the interpreter
    // (modules/exec/debug.cpp) tells it which methods it made and when a statement is reached.

    // A place of the code where the program can stop: the first xil of a statement.
    struct method_info_t;

    struct point_t
    {
        uint32_t                xil = 0;
        int                     line = 0, column = 0, end_line = 0, end_column = 0;
        bool                    line_start = false;         // The statement before it (by xil) is of another line.
        bool                    stmt_start = false;         // The statement before it (by xil) is another place (the line or the column differs): a place to stop at by a step.
        std::atomic<bool>       breakpoint { false };
        method_info_t *         method = nullptr;
    };

    // A frame of the stack of a thread, as the interpreter has it.
    struct raw_frame_t
    {
        void *                  method = nullptr;           // The handle of the method that instrument was given (the interpreter's, or null: no information).
        uint32_t                xil = 0;                    // The xil that the frame is at (for a frame that called, the call).
        string_t                name;
    };

    // A value that is shown: a variable, an argument, a field, an item of an array.
    struct variable_t
    {
        string_t                name;
        string_t                type;
        string_t                value;
        int                     reference = 0;              // The children of it (target_t::children), 0: it has none.
    };

    // What the interpreter gives the debugger.
    struct target_t
    {
        virtual ~target_t() { }

        // The depth of the stack of a thread (the frames that have a method).
        virtual int depth(void * thread) = 0;

        // The frames of a thread, the innermost first.
        virtual std::vector<raw_frame_t> frames(void * thread) = 0;

        // A local variable (the slot of the debug information) or an argument (the index, from 0; 0 is this of an instance method) of a frame.
        virtual bool local(void * thread, int frame, int slot, variable_t & out) = 0;
        virtual bool argument(void * thread, int frame, int index, variable_t & out) = 0;

        // The children of a value that has them (the fields of an object, the items of an array); the references are valid while the thread is stopped.
        virtual std::vector<variable_t> children(void * thread, int reference) = 0;
    };

    // The debugger, for the interpreter.
    struct engine_t
    {
        virtual ~engine_t() { }

        // A method was made: its places (by xil), from the debug information of its assembly (apdb: the bytes, null when the assembly has none). `key` names the
        // method in the information; `count` is the number of its xils. The points are the engine's.
        virtual std::vector<point_t *> instrument(const string_t & assembly, const byte_t * apdb, size_t length,
                                                  const string_t & key, void * method, uint32_t count) = 0;

        // A statement is reached by a thread.
        virtual void hit(void * thread, point_t * point) = 0;

        // Where a place of a method is written (the source file and the line); false when it has no debug information.
        virtual bool locate(void * method, uint32_t xil, string_t & source, int & line) = 0;

        // An exception is thrown by a thread (before a handler is looked for): the debugger stops there when the client asked for it.
        virtual void exception(void * thread, const string_t & type, const string_t & message) = 0;

        // Waits for the client and for its `run`, before the program runs.
        virtual void start() = 0;

        // The program ended.
        virtual void finish(int exit_code, bool unhandled) = 0;
    };

    // Makes the debugger: it listens on the port of the local machine. The target is the interpreter's, it lives as long as the engine.
    X_DEBUG_API engine_t * create_engine(target_t * target, int port);

}   // namespace X_ROOT_NS::modules::debug

#endif  // __DEBUG_H__
