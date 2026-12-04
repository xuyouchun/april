
#include "parser.h"

namespace X_ROOT_NS::modules::exec {

    // The lines of the xils of a method body: the index, a tab, and the text of the xil.
    std::vector<string_t> disassemble_method_body(const byte_t * body, size_t length, memory_t * memory)
    {
        std::vector<string_t> lines;
        if (body == nullptr || length == 0)
            return lines;

        // The parts of a body, in the order that they are written: the variables, the switch tables, the blocks, and the xils.
        method_reader_t reader(body, length, memory);

        reader.each_variable([](local_variable_defination_t &) { });
        reader.each_switch_table([](exec_switch_table_t *) { });
        reader.each_xil_block([](method_xil_block_t &) { });

        long long index = 0;
        reader.each_xil([&](const xil_base_t * xil) {
            lines.push_back(string_t(std::to_wstring(index)) + _T("\t") + xil_to_text((const xil_t *)xil, index));
            index++;
        });

        return lines;
    }

}
