#! /usr/bin/python
"""A sampling profiler for april on Windows: it runs a command, stops its threads every half millisecond, and counts the function that each one is in.

    python tools/sample_profile.py -- bin/april.exe build a.cs -o out
    python tools/sample_profile.py --repeat 10 --top 60 -- bin/april.exe build a.cs -o out     # 10 runs, one report

The functions are found with the symbol tables of the modules (llvm-nm), so there is no need of debug information. The thread that works the most
is the one that is reported (the others wait). The code of the system (ntdll, the C runtime) has no symbols here: its time is told by the first
function of april that is on the stack (the stack is read for the addresses of the code: a guess, a value that is left on the stack from a call that
ended may be taken for a caller, so the part "by caller" is a guide, the `self` part is exact).

Needs: Windows, Python with ctypes, llvm-nm (C:/msys64/clang64/bin).
"""

import argparse
import bisect
import collections
import ctypes
import ctypes.wintypes as wt
import os
import re
import struct
import subprocess
import time

NM = r"C:\msys64\clang64\bin\llvm-nm.exe"
OBJDUMP = r"C:\msys64\clang64\bin\llvm-objdump.exe"

k32 = ctypes.WinDLL("kernel32", use_last_error=True)
psapi = ctypes.WinDLL("psapi", use_last_error=True)

THREAD_ACCESS = 0x0002 | 0x0008 | 0x0010 | 0x0040      # suspend/resume, get context, query information, (set) information
PROCESS_ACCESS = 0x0400 | 0x0010                        # query information, vm read
CONTEXT_CONTROL = 0x100001
TH32CS_SNAPTHREAD = 0x4

k32.OpenThread.restype = ctypes.c_void_p
k32.OpenProcess.restype = ctypes.c_void_p
k32.CreateToolhelp32Snapshot.restype = ctypes.c_void_p


class THREADENTRY32(ctypes.Structure):
    _fields_ = [("dwSize", wt.DWORD), ("cntUsage", wt.DWORD), ("th32ThreadID", wt.DWORD), ("th32OwnerProcessID", wt.DWORD),
                ("tpBasePri", wt.LONG), ("tpDeltaPri", wt.LONG), ("dwFlags", wt.DWORD)]


class PROCESS_MEMORY_COUNTERS(ctypes.Structure):
    _fields_ = [("cb", wt.DWORD), ("PageFaultCount", wt.DWORD), ("PeakWorkingSetSize", ctypes.c_size_t), ("WorkingSetSize", ctypes.c_size_t),
                ("QuotaPeakPagedPoolUsage", ctypes.c_size_t), ("QuotaPagedPoolUsage", ctypes.c_size_t),
                ("QuotaPeakNonPagedPoolUsage", ctypes.c_size_t), ("QuotaNonPagedPoolUsage", ctypes.c_size_t),
                ("PagefileUsage", ctypes.c_size_t), ("PeakPagefileUsage", ctypes.c_size_t)]


class MODULEINFO(ctypes.Structure):
    _fields_ = [("base", ctypes.c_void_p), ("size", wt.DWORD), ("entry", ctypes.c_void_p)]


def thread_ids(pid):
    snapshot = k32.CreateToolhelp32Snapshot(TH32CS_SNAPTHREAD, 0)
    ids = []
    entry = THREADENTRY32()
    entry.dwSize = ctypes.sizeof(entry)

    if k32.Thread32First(ctypes.c_void_p(snapshot), ctypes.byref(entry)):
        while True:
            if entry.th32OwnerProcessID == pid:
                ids.append(entry.th32ThreadID)
            if not k32.Thread32Next(ctypes.c_void_p(snapshot), ctypes.byref(entry)):
                break

    k32.CloseHandle(ctypes.c_void_p(snapshot))
    return ids


def modules_of(process):
    needed = wt.DWORD()
    handles = (ctypes.c_void_p * 1024)()
    psapi.EnumProcessModulesEx(ctypes.c_void_p(process), handles, ctypes.sizeof(handles), ctypes.byref(needed), 3)

    result = []
    for k in range(needed.value // ctypes.sizeof(ctypes.c_void_p)):
        info = MODULEINFO()
        psapi.GetModuleInformation(ctypes.c_void_p(process), ctypes.c_void_p(handles[k]), ctypes.byref(info), ctypes.sizeof(info))
        name = ctypes.create_unicode_buffer(1024)
        psapi.GetModuleFileNameExW(ctypes.c_void_p(process), ctypes.c_void_p(handles[k]), name, 1024)
        result.append((name.value, info.base, info.size))

    return result


def is_system(path):
    return "\\windows\\" in path.lower()


class Symbols:
    """The symbols of a module (by the relative address), read once for each file."""

    cache = {}

    def __init__(self, path):
        self.path = path
        self.name = os.path.basename(path).lower()
        self.system = is_system(path)
        self.starts, self.names = [], []
        self.sections, self.data = [], b""

        if self.system:
            # The code of the system has no symbols, but the names that it exports tell the neighbourhood of an address (the nearest name before it).
            out = subprocess.run([OBJDUMP, "-p", path], capture_output=True, text=True, errors="replace").stdout
            items, listing = [], False
            for line in out.splitlines():
                if line.startswith("Export Table"):
                    listing = True
                elif listing:
                    parts = line.split()
                    if len(parts) == 3 and parts[1].startswith("0x"):
                        items.append((int(parts[1], 16), parts[2]))

            items.sort()
            self.starts = [a for a, _ in items]
            self.names = [n for _, n in items]

        if not self.system:
            with open(path, "rb") as f:
                self.data = f.read()

            head = self.data[:4096]
            pe = struct.unpack_from("<I", head, 0x3C)[0]
            image_base = struct.unpack_from("<Q", head, pe + 24 + 24)[0]

            # The sections: where the bytes of the code are in the file (a return address is checked: it is after a call).
            count = struct.unpack_from("<H", head, pe + 6)[0]
            optional = struct.unpack_from("<H", head, pe + 20)[0]
            for k in range(count):
                at = pe + 24 + optional + k * 40
                virtual_size, virtual_address, raw_size, raw_pointer = struct.unpack_from("<IIII", head, at + 8)
                self.sections.append((virtual_address, max(virtual_size, raw_size), raw_pointer))

            out = subprocess.run([NM, "-C", "-n", "--defined-only", path], capture_output=True, text=True, errors="replace").stdout
            items = []
            for line in out.splitlines():
                parts = line.split(None, 2)
                if len(parts) == 3 and parts[1] in "tTwW":
                    try:
                        items.append((int(parts[0], 16) - image_base, parts[2]))
                    except ValueError:
                        pass

            items.sort()
            self.starts = [a for a, _ in items]
            self.names = [n for _, n in items]

    @classmethod
    def of(cls, path):
        if path not in cls.cache:
            cls.cache[path] = cls(path)
        return cls.cache[path]

    def after_call(self, rva):
        """Whether the code before the address is a call (so the address can be a return address)."""
        for address, size, pointer in self.sections:
            if address <= rva < address + size:
                at = pointer + rva - address
                d = self.data
                if at < 6:
                    return False

                if d[at - 5] == 0xE8:                                   # call rel32
                    return True

                if d[at - 6] == 0xFF and d[at - 5] in (0x15, 0x90, 0x91, 0x92, 0x93, 0x94, 0x95, 0x96, 0x97):     # call [rip+d32], call [reg+d32]
                    return True

                if d[at - 3] == 0xFF and 0x50 <= d[at - 2] <= 0x57:     # call [reg+d8]
                    return True

                if d[at - 2] == 0xFF and 0xD0 <= d[at - 1] <= 0xD7:     # call reg
                    return True

                if d[at - 3] == 0x41 and d[at - 2] == 0xFF and 0xD0 <= d[at - 1] <= 0xD7:     # call r8-r15
                    return True

                if d[at - 3] == 0xFF and 0x10 <= d[at - 2] <= 0x17:     # call [reg]
                    return True

                return False

        return False

    def find(self, rva):
        if self.system:
            k = bisect.bisect_right(self.starts, rva) - 1
            return "[" + self.name + "] " + self.names[k] if k >= 0 else "[" + self.name + "]"

        k = bisect.bisect_right(self.starts, rva) - 1
        return self.names[k] if k >= 0 else self.name + "+0x%x" % rva


class Sample:
    __slots__ = ("tid", "rip", "stack", "at")

    def __init__(self, tid, rip, stack, at):
        self.tid, self.rip, self.stack, self.at = tid, rip, stack, at     # the addresses as (path, rva) of a module, or None; the time from the start


def run_once(command, samples, options):
    child = subprocess.Popen(command, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    process = k32.OpenProcess(PROCESS_ACCESS, False, child.pid)

    buffer = ctypes.create_string_buffer(1232 + 64)
    address = ctypes.addressof(buffer)
    context = address + (-address % 16)
    data = ctypes.create_string_buffer(options.depth * 8)

    handles = {}
    idle = collections.Counter()        # the samples of a thread that were in the system, in a row
    tids, last_threads = [], -1.0
    bases, infos, last_modules = [], {}, -1.0
    started = time.perf_counter()
    memory = options.memory

    def locate(address):
        k = bisect.bisect_right(bases, address) - 1
        if k >= 0:
            path, base, size = infos[bases[k]]
            if address < base + size:
                return path, address - base

        return None

    while child.poll() is None:
        now = time.perf_counter()

        # The modules and the threads are listed now and then (the list of the threads is slow: all the threads of the system are in it).
        if now - last_modules > 0.05:
            last_modules = now
            counters = PROCESS_MEMORY_COUNTERS()
            counters.cb = ctypes.sizeof(counters)
            if psapi.GetProcessMemoryInfo(ctypes.c_void_p(process), ctypes.byref(counters), counters.cb):
                memory[0], memory[1] = counters.PageFaultCount, counters.PeakWorkingSetSize
            infos = {base: (path, base, size) for path, base, size in modules_of(process) if size}
            bases = sorted(infos)

        if now - last_threads > 0.25:
            last_threads = now
            tids = thread_ids(child.pid)
            idle.clear()

        for tid in tids:
            # A thread that waits (it is in the system in all its samples) is not sampled again until the list of the threads is made again.
            if idle[tid] >= 40:
                continue

            handle = handles.get(tid)
            if handle is None:
                handle = handles[tid] = k32.OpenThread(THREAD_ACCESS, False, tid)
                if not handle:
                    continue

            if k32.SuspendThread(ctypes.c_void_p(handle)) == 0xFFFFFFFF:
                continue

            try:
                ctypes.memset(context, 0, 1232)
                ctypes.c_uint32.from_address(context + 0x30).value = CONTEXT_CONTROL
                if not k32.GetThreadContext(ctypes.c_void_p(handle), ctypes.c_void_p(context)):
                    continue

                rip = ctypes.c_uint64.from_address(context + 0xF8).value
                rsp = ctypes.c_uint64.from_address(context + 0x98).value

                got = ctypes.c_size_t()
                words = ()
                if k32.ReadProcessMemory(ctypes.c_void_p(process), ctypes.c_void_p(rsp), data, len(data), ctypes.byref(got)):
                    words = struct.unpack_from("<%dQ" % (got.value // 8), data.raw, 0)
            finally:
                k32.ResumeThread(ctypes.c_void_p(handle))

            where = locate(rip)
            idle[tid] = idle[tid] + 1 if where is not None and is_system(where[0]) else 0
            stack = []
            for v in words:
                if v > 0x10000:
                    w = locate(v)
                    if w is not None and (is_system(w[0]) or Symbols.of(w[0]).after_call(w[1])):
                        stack.append(w)

            samples.append(Sample(tid, where, stack, time.perf_counter() - started))

        # A wait that is exact (the sleep of Windows has a step of 15 ms).
        until = time.perf_counter() + 0.0003
        while time.perf_counter() < until:
            pass

    return time.perf_counter() - started


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--top", type=int, default=40)
    parser.add_argument("--repeat", type=int, default=1, help="the command is run this many times, the report is of all the runs")
    parser.add_argument("--from", dest="start", type=float, default=0.0, help="only the samples after this time (seconds from the start of the process)")
    parser.add_argument("--to", dest="stop", type=float, default=1e9, help="only the samples before this time")
    parser.add_argument("--depth", type=int, default=256, help="qwords of the stack that are read")
    parser.add_argument("--all-threads", action="store_true", help="the report is of all the threads, not of the one that works the most")
    parser.add_argument("--callers", action="append", default=[], metavar="REGEX",
                        help="also report who calls the functions whose name matches (the first function above them that does not match): for the calls of "
                             "a library that is everywhere, `__dynamic_cast|__cxxabiv1`, or `operator new`")
    parser.add_argument("command", nargs=argparse.REMAINDER)
    options = parser.parse_args()

    command = [c for c in options.command if c != "--"]
    if not command:
        parser.error("a command is needed")

    ctypes.WinDLL("winmm").timeBeginPeriod(1)

    per_run = []
    elapsed = 0.0
    options.memory = [0, 0]
    faults = []
    for _ in range(options.repeat):
        samples = []
        elapsed += run_once(command, samples, options)
        faults.append(tuple(options.memory))

        # The thread that works the most in this run.
        work = collections.Counter()
        for s in samples:
            if s.rip is not None and not Symbols.of(s.rip[0]).system:
                work[s.tid] += 1

        busiest = work.most_common(1)[0][0] if work else None
        per_run += [s for s in samples if (options.all_threads or s.tid == busiest) and options.start <= s.at <= options.stop]

    selfs, by_module, system_by_caller, inclusive = collections.Counter(), collections.Counter(), collections.Counter(), collections.Counter()

    def name_of(where):
        if where is None:
            return "(unknown)", None

        symbols = Symbols.of(where[0])
        return symbols.find(where[1]), symbols

    for s in per_run:
        name, symbols = name_of(s.rip)
        selfs[name] += 1
        by_module[symbols.name if symbols else "(unknown)"] += 1

        if symbols is not None and symbols.system:
            for where in s.stack:
                caller, caller_symbols = name_of(where)
                if not caller_symbols.system:
                    system_by_caller[caller] += 1
                    break
            else:
                system_by_caller["(no caller found)"] += 1

        seen = {name}
        for where in s.stack:
            caller, caller_symbols = name_of(where)
            if not caller_symbols.system and caller not in seen:
                seen.add(caller)
                inclusive[caller] += 1

        inclusive[name] += 1

    total = max(len(per_run), 1)
    print("%d run(s), %.2f s, %d samples of the working thread (%.0f per second)\n" % (options.repeat, elapsed, len(per_run), len(per_run) / max(elapsed, 1e-9)))

    if faults:
        print("page faults per run: %d, peak working set: %.0f MB\n" % (sum(f[0] for f in faults) / len(faults), max(f[1] for f in faults) / 1048576.0))

    print("by module:")
    for module, count in by_module.most_common(10):
        print("  %5.1f%%  %s" % (count * 100.0 / total, module))

    print("\nself (the function that the thread was in):")
    for name, count in selfs.most_common(options.top):
        print("  %5.1f%%  %s" % (count * 100.0 / total, name[:170]))

    if system_by_caller:
        print("\nthe time in the system (ntdll, kernel, the C runtime), by the first function of april on the stack:")
        for name, count in system_by_caller.most_common(options.top):
            print("  %5.1f%%  %s" % (count * 100.0 / total, name[:170]))

    print("\non the stack, with the callees (a guide, see the top of the file):")
    for name, count in inclusive.most_common(options.top):
        print("  %5.1f%%  %s" % (count * 100.0 / total, name[:170]))

    for pattern in options.callers:
        regex = re.compile(pattern)
        callers = collections.Counter()
        for s in per_run:
            frames = [name_of(s.rip)] + [name_of(where) for where in s.stack]
            inside = False
            for name, symbols in frames:
                if regex.search(name) is not None:
                    inside = True
                elif inside and symbols is not None and not symbols.system:
                    callers[name] += 1
                    break

        print("\ncallers of the functions that match %r (the samples that were in them, or below them):" % pattern)
        for name, count in callers.most_common(options.top):
            print("  %5.1f%%  %s" % (count * 100.0 / total, name[:170]))


if __name__ == "__main__":
    main()
