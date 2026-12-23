#ifndef __COMPILE_DEBUG_H__
#define __COMPILE_DEBUG_H__

#include <core.h>

// The debug information (april build --debug): for each method that is compiled, the places of its statements (the first xil, the lines and the columns of the
// code) and its local variables. It is a text (docs/debugging.md), kept as the resource `<assembly>.apdb` of the assembly (embed), or in the file `<path>.apdb`
// next to it (file).
namespace X_ROOT_NS::modules::compile {

    // Starts the collection of a build: mode is none, embed or file (empty: none). The hooks of the compiler are set only when something is collected.
    void debug_begin_project(const string_t & mode);

    // Writes the information in a file next to the assembly (the mode file), when the assembly is written to `assembly_path`.
    void debug_write_file(core::assembly_t * assembly, const string_t & assembly_path);

    // The name of the resource (or of the file extension) that has the information.
    string_t debug_resource_name(const string_t & assembly_name);

}   // namespace X_ROOT_NS::modules::compile

#endif  // __COMPILE_DEBUG_H__
