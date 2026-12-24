// The unit of the JIT as a shared library (a DLL), Windows: reading the symbols of COFF files, the stub that the library needs, the command of the linker.
// See include/os_process.h.

#include <os_process.h>

#include <cstdint>
#include <cstdio>
#include <cstring>
#include <fstream>
#include <iterator>
#include <unordered_map>

namespace X_ROOT_NS::os {

    namespace
    {
        struct __coff_t
        {
            std::string             data;
            size_t                  header = 0;             // the offset of the COFF header
            uint32_t                symbols = 0;            // the offset of the table of symbols
            uint32_t                count = 0;
            std::vector<uint32_t>   section_rvas;           // PE files: the virtual address of each section

            uint16_t u16(size_t at) const { uint16_t v; std::memcpy(&v, data.data() + at, 2); return v; }
            uint32_t u32(size_t at) const { uint32_t v; std::memcpy(&v, data.data() + at, 4); return v; }
        };

        bool __read(const std::string & path, __coff_t & coff)
        {
            std::ifstream in(path, std::ios::binary);
            if (!in)
                return false;

            coff.data.assign(std::istreambuf_iterator<char>(in), std::istreambuf_iterator<char>());
            if (coff.data.size() < 64)
                return false;

            // A PE file starts with "MZ" and tells where "PE\0\0" and the COFF header are; an object file starts with the header.
            if (coff.data[0] == 'M' && coff.data[1] == 'Z')
            {
                uint32_t pe = coff.u32(0x3c);
                if (pe + 24 > coff.data.size() || std::memcmp(coff.data.data() + pe, "PE\0\0", 4) != 0)
                    return false;

                coff.header = pe + 4;
            }

            if (coff.header + 20 > coff.data.size() || coff.u16(coff.header) != 0x8664)
                return false;

            coff.symbols = coff.u32(coff.header + 8);
            coff.count = coff.u32(coff.header + 12);
            if ((uint64_t)coff.symbols + (uint64_t)coff.count * 18 + 4 > coff.data.size())
                return false;

            uint16_t sections = coff.u16(coff.header + 2);
            size_t table = coff.header + 20 + coff.u16(coff.header + 16);
            for (uint16_t k = 0; k < sections; k++)
            {
                size_t at = table + (size_t)k * 40;
                if (at + 40 > coff.data.size())
                    return false;

                coff.section_rvas.push_back(coff.u32(at + 12));
            }

            return true;
        }

        // The name of the symbol at an offset of the table.
        std::string __name(const __coff_t & coff, size_t at)
        {
            const char * p = coff.data.data() + at;
            if (coff.u32(at) != 0)
            {
                size_t n = 0;
                while (n < 8 && p[n] != 0)
                    n++;

                return std::string(p, n);
            }

            size_t strings = (size_t)coff.symbols + (size_t)coff.count * 18;
            size_t offset = strings + coff.u32(at + 4);
            if (offset >= coff.data.size())
                return std::string();

            return std::string(coff.data.data() + offset);
        }

        std::string __ir_string(const std::string & text)
        {
            static const char hex[] = "0123456789ABCDEF";
            std::string r;

            for (unsigned char c : text)
            {
                if (c == '"' || c == '\\' || c < 32 || c > 126)
                {
                    r += '\\';
                    r += hex[c >> 4];
                    r += hex[c & 15];
                }
                else
                {
                    r += (char)c;
                }
            }

            return r;
        }
    }

    bool unit_object_symbols(const std::string & object_path, std::vector<std::string> & defined, std::vector<std::string> & undefined)
    {
        __coff_t coff;
        if (!__read(object_path, coff))
            return false;

        for (uint32_t i = 0; i < coff.count; i++)
        {
            size_t at = (size_t)coff.symbols + (size_t)i * 18;
            uint8_t storage = (uint8_t)coff.data[at + 16];
            uint8_t aux = (uint8_t)coff.data[at + 17];
            int16_t section = (int16_t)coff.u16(at + 12);
            uint32_t value = coff.u32(at + 8);
            i += aux;

            if (storage != 2)       // external
                continue;

            if (section > 0)
                defined.push_back(__name(coff, at));
            else if (section == 0 && value == 0)
                undefined.push_back(__name(coff, at));
        }

        return true;
    }

    std::string unit_stub_ir(const std::vector<std::string> & calls, const std::vector<std::string> & data)
    {
        std::string a = ".text\n";

        for (size_t i = 0; i < calls.size(); i++)
            a += ".globl " + calls[i] + "\n" + calls[i] + ":\n    jmpq *april_unit_slots+" + std::to_string(i * 8) + "(%rip)\n";

        // The function that tells where the exception is, the entry of the library.
        if (!data.empty())
            a += ".globl \"april.exc_slot\"\n\"april.exc_slot\":\n    leaq \"" + data[0] + "\"(%rip), %rax\n    ret\n";

        a += ".globl DllMainCRTStartup\nDllMainCRTStartup:\n    movl $1, %eax\n    ret\n";
        a += ".data\n.globl april_unit_slots\n.align 8\napril_unit_slots:\n    .fill " + std::to_string(calls.empty()? 1 : calls.size()) + ", 8, 0\n";

        for (const std::string & name : data)
            a += ".globl \"" + name + "\"\n\"" + name + "\":\n    .quad 0\n";

        a += ".section .rdata\n.globl april_unit_names\napril_unit_names:\n";
        for (const std::string & name : calls)
            a += "    .asciz \"" + name + "\"\n";

        a += "    .byte 0\n";
        a += ".section .drectve\n.ascii \" -export:april_unit_slots -export:april_unit_names\"\n";

        return "module asm \"" + __ir_string(a) + "\"\n";
    }

    bool unit_absolute_object(const std::string & object_path, const std::vector<std::string> & names, const std::vector<uint32_t> & addresses)
    {
        if (names.size() != addresses.size())
            return false;

        // A COFF file that has only symbols: each one is in no section (absolute), with its address.
        std::string symbols, strings(4, '\0');
        auto put32 = [](std::string & out, uint32_t v) { out.append((const char *)&v, 4); };

        for (size_t k = 0; k < names.size(); k++)
        {
            char name[8] = { 0 };
            if (names[k].size() <= 8)
            {
                std::memcpy(name, names[k].data(), names[k].size());
                symbols.append(name, 8);
            }
            else
            {
                put32(symbols, 0);
                put32(symbols, (uint32_t)strings.size());
                strings += names[k];
                strings += '\0';
            }

            put32(symbols, addresses[k]);
            const uint16_t section = 0xFFFF, type = 0;
            symbols.append((const char *)&section, 2);
            symbols.append((const char *)&type, 2);
            symbols += (char)2;     // external
            symbols += (char)0;
        }

        uint32_t string_size = (uint32_t)strings.size();
        std::memcpy(&strings[0], &string_size, 4);

        std::string file;
        const uint16_t machine = 0x8664, sections = 0, optional = 0, flags = 0;
        const uint32_t stamp = 0;
        file.append((const char *)&machine, 2);
        file.append((const char *)&sections, 2);
        put32(file, stamp);
        put32(file, 20);                            // the table of symbols follows the header
        put32(file, (uint32_t)names.size());
        file.append((const char *)&optional, 2);
        file.append((const char *)&flags, 2);
        file += symbols;
        file += strings;

        std::ofstream out(object_path, std::ios::binary | std::ios::trunc);
        out.write(file.data(), (std::streamsize)file.size());
        return (bool)out;
    }

    std::vector<std::string> unit_link_command(const std::string & linker, const std::string & sysroot, const std::vector<std::string> & object_paths,
                const std::string & stub_path, const std::string & output_path, uint64_t image_base)
    {
        (void)sysroot;
        char base[32];
        std::snprintf(base, sizeof(base), "0x%llx", (unsigned long long)image_base);

        // The library is loaded where it asks for (the units after it have its symbols as absolute addresses); the table of relocations stays, so that
        // the system can still load it somewhere else when it must (the JIT sees that, and does not use the unit).
        std::vector<std::string> argv = { linker, "-m", "i386pep", "-shared", "--exclude-all-symbols", std::string("--image-base=") + base, "--no-dynamicbase", "-o", output_path };
        argv.insert(argv.end(), object_paths.begin(), object_paths.end());
        argv.push_back(stub_path);
        return argv;
    }

    bool unit_library_offsets(const std::string & library_path, const std::vector<std::string> & names, std::vector<unsigned int> & offsets)
    {
        __coff_t coff;
        if (!__read(library_path, coff) || coff.section_rvas.empty())
            return false;

        std::unordered_map<std::string, size_t> wanted;
        for (size_t k = 0; k < names.size(); k++)
            wanted[names[k]] = k;

        offsets.assign(names.size(), 0);
        std::vector<bool> found(names.size(), false);
        size_t n = 0;

        for (uint32_t i = 0; i < coff.count; i++)
        {
            size_t at = (size_t)coff.symbols + (size_t)i * 18;
            uint8_t storage = (uint8_t)coff.data[at + 16];
            uint8_t aux = (uint8_t)coff.data[at + 17];
            int16_t section = (int16_t)coff.u16(at + 12);
            uint32_t value = coff.u32(at + 8);
            i += aux;

            if (storage != 2 || section <= 0 || (size_t)section > coff.section_rvas.size())
                continue;

            auto it = wanted.find(__name(coff, at));
            if (it == wanted.end() || found[it->second])
                continue;

            offsets[it->second] = coff.section_rvas[(size_t)section - 1] + value;
            found[it->second] = true;
            n++;
        }

        return n == names.size();
    }

}   // namespace X_ROOT_NS::os
