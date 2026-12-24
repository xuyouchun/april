#! /usr/bin/python
"""Makes the packages of april for Windows x64 (docs/packaging.md).

    python tools/package.py                   both editions, in dist/
    python tools/package.py --edition lite    only the one without the JIT and the native toolchain (about 45 MB)
    python tools/package.py --out D:/out --allow-dev-paths

Editions:
    full  everything that is in bin/: the interpreter, the JIT (LLVM), the native executables (the bundled linker and libraries)
    lite  the interpreter only: run, build, check, dump, lang (no -j, no -n)

The package is made from the files that are built (bin/): the script does not build. It is built for a package with
    cmake -S . -B ../april-build-win-release -DAPRIL_PORTABLE=ON -DCMAKE_BUILD_TYPE=Release && ninja
(the binaries have no path of this machine in them), and System.apl, System.ScientificComputing.apl, System.Drawing.apl and System.Forms.apl are built again (tools: README.md).
The script checks that, makes the folder, the zip and SHA256SUMS.txt, then tries the zip in a folder that has a space and Chinese letters in its name,
with an environment that has nothing but the system (the packages must not need anything of this machine).

Signing (optional): the variable APRIL_SIGN_COMMAND is a command that is run for each .exe and .dll of the package, with the file as its last argument
(for example `signtool sign /fd sha256 /a /tr http://timestamp.digicert.com /td sha256`).
"""
import argparse
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BIN = os.path.join(ROOT, 'bin')

# The files of the JIT and of the native executables: the full edition only.
JIT_ROOTS = ['april_jit.dll']
JIT_EXTRA = ['deps/ld.lld.exe']
JIT_DIRECTORIES = ['native']

# What is in the package whatever its edition.
CORE_FILES = ['april.exe', 'jit/april_launcher.exe', 'jit/april_launcher_w.exe', 'april_cli.dll', 'april_base.dll', 'april_compiler.dll', 'april_exec.dll', 'april_native.dll', 'april_runtime.dll', 'april_verify.dll', 'april_docs.dll', 'april_debug.dll']

# The third-party code that is in the package: the name, where the license texts are (the folders of MSYS2, share/licenses), the license, where it is from,
# the packages of MSYS2 (for the version), what of the package it is in, and the note.
THIRD_PARTY = [
    ('LLVM (libLLVM)', ['llvm-libs'], 'Apache-2.0 with LLVM-exception', 'https://llvm.org', ['mingw-w64-clang-x86_64-llvm-libs'], 'libLLVM-23.dll (the JIT)', ''),
    ('LLVM lld', ['lld'], 'Apache-2.0 with LLVM-exception', 'https://lld.llvm.org', ['mingw-w64-clang-x86_64-lld'], 'ld.lld.exe (the linker of the native executables)', ''),
    ('LLVM libc++ and libunwind', ['libc++', 'libunwind'], 'Apache-2.0 with LLVM-exception', 'https://libcxx.llvm.org', ['mingw-w64-clang-x86_64-libc++', 'mingw-w64-clang-x86_64-libunwind'],
     'libc++.dll; libc++.a and libunwind.a of native/lib', ''),
    ('LLVM compiler-rt builtins', ['compiler-rt'], 'Apache-2.0 with LLVM-exception', 'https://compiler-rt.llvm.org', ['mingw-w64-clang-x86_64-compiler-rt'], 'native/lib/libclang_rt.builtins-x86_64.a', ''),
    ('libffi', ['libffi'], 'MIT', 'https://sourceware.org/libffi/', ['mingw-w64-clang-x86_64-libffi'], 'libffi-8.dll; libffi.a of native/lib', ''),
    ('zlib', ['zlib'], 'Zlib', 'https://zlib.net', ['mingw-w64-clang-x86_64-zlib'], 'zlib1.dll', ''),
    ('Zstandard', ['zstd'], 'BSD-3-Clause (the license of the choice of this package)', 'https://facebook.github.io/zstd/', ['mingw-w64-clang-x86_64-zstd'], 'libzstd.dll', ''),
    ('libxml2', ['libxml2'], 'MIT', 'https://gitlab.gnome.org/GNOME/libxml2', ['mingw-w64-clang-x86_64-libxml2'], 'libxml2-16.dll', ''),
    ('libiconv', ['libiconv'], 'LGPL-2.1-or-later (the library); GPL-3.0-or-later (the programs, not in the package)', 'https://www.gnu.org/software/libiconv/',
     ['mingw-w64-clang-x86_64-libiconv'], 'libiconv-2.dll',
     'libiconv is a dynamic library (a DLL) that april does not change: it can be replaced by another build of the same version. The source is at the address above.'),
    ('Boost', ['boost', 'boost-libs'], 'BSL-1.0', 'https://www.boost.org', ['mingw-w64-clang-x86_64-boost-libs'], 'linked into april (statically); the .a files of native/lib', ''),
    ('MinGW-w64 runtime and winpthreads', ['crt', 'libwinpthread'], 'ZPL-2.1, MIT-like and public domain parts (see the files)', 'https://www.mingw-w64.org',
     ['mingw-w64-clang-x86_64-crt-git', 'mingw-w64-clang-x86_64-winpthreads-git'], 'native/lib (crt2.o, libmingw32.a, libmingwex.a, libwinpthread.a ...)', ''),
]

# The software that only the full edition has.
FULL_ONLY = {'LLVM (libLLVM)', 'LLVM lld', 'LLVM compiler-rt builtins', 'zlib', 'Zstandard', 'libxml2', 'libiconv'}

# The licenses of MSYS2 packages are read from here.
LICENSE_ROOTS = ['C:/msys64/clang64/share/licenses']
MSYS_PACMAN = 'C:/msys64/usr/bin/pacman.exe'


def version_of_april():
    text = open(os.path.join(ROOT, 'include', 'modules', 'jc.h'), encoding='utf-8').read()
    m = re.search(r'#define\s+JC_VERSION\s+_T\("([^"]+)"\)', text)
    return m.group(1) if m else '0.0'


def objdump():
    for name in ('objdump', 'llvm-objdump'):
        found = shutil.which(name)
        if found:
            return found

    for path in ('C:/msys64/clang64/bin/objdump.exe', 'C:/msys64/clang64/bin/llvm-objdump.exe'):
        if os.path.isfile(path):
            return path

    return None


def imports_of(path, tool):
    """The names of the DLLs that a file imports."""
    out = subprocess.run([tool, '-p', path], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, universal_newlines=True, errors='replace').stdout
    return [m.group(1) for m in re.finditer(r'DLL Name:\s*(\S+)', out)]


def dll_names():
    """All the DLLs of bin/ and of bin/deps (the paths from bin/)."""
    names = [f for f in os.listdir(BIN) if f.lower().endswith('.dll')]
    deps = os.path.join(BIN, 'deps')
    if os.path.isdir(deps):
        names += ['deps/' + f for f in os.listdir(deps) if f.lower().endswith('.dll')]

    return names


def closure(roots, tool, base):
    """The DLLs of the directory `base` that the roots need (all of them, as far as the imports go)."""
    # The DLLs of april are in bin/, the others (libc++, LLVM ...) in bin/deps (the launcher april.exe tells the directory): the names are paths from `base`.
    present = {name.lower(): name for name in os.listdir(base) if name.lower().endswith('.dll')}
    deps = os.path.join(base, 'deps')
    if os.path.isdir(deps):
        for name in os.listdir(deps):
            present.setdefault(name.lower(), 'deps/' + name)

    needed, stack = set(), list(roots)

    while stack:
        name = stack.pop()
        if name in needed:
            continue

        needed.add(name)
        for imported in imports_of(os.path.join(base, name), tool):
            real = present.get(imported.lower())
            if real and real not in needed and real.lower().endswith('.dll'):
                stack.append(real)

    return needed


def fail(message):
    print('error: ' + message, file=sys.stderr)
    sys.exit(1)


def check_binaries(allow_dev_paths):
    """The binaries are built for a package: there is no path of this machine in them."""
    for name in ('april.exe', 'april_cli.dll', 'april_native.dll', 'april_compiler.dll', 'april_runtime.dll', 'april_verify.dll', 'april_docs.dll', 'april_debug.dll'):
        path = os.path.join(BIN, name)
        if not os.path.isfile(path):
            fail('bin/%s is not there: build april first' % name)

        data = open(path, 'rb').read()
        for needle in (b'april-build-win', b'KevinXu', b'AppData\\Local\\Temp'):
            if needle in data and not allow_dev_paths:
                fail('bin/%s has a path of this machine in it (%s): build with -DAPRIL_PORTABLE=ON (see the head of tools/package.py), '
                     'or give --allow-dev-paths for a package that is only for this machine' % (name, needle.decode()))

    system = os.path.join(BIN, 'lib', 'System.apl')
    if not os.path.isfile(system):
        fail('bin/lib/System.apl is not there: build it (april build core_lib/System/System.project -c Release -o ...)')

    newest = 0
    for base, _, files in os.walk(os.path.join(ROOT, 'core_lib', 'System')):
        for name in files:
            newest = max(newest, os.path.getmtime(os.path.join(base, name)))

    if os.path.getmtime(system) < newest:
        print('warning: bin/lib/System.apl is older than a file of core_lib/System: build it again', file=sys.stderr)


def copy(src, dst):
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    shutil.copy2(src, dst)


def pacman_version(packages):
    if not os.path.isfile(MSYS_PACMAN):
        return ''

    versions = []
    for package in packages:
        out = subprocess.run([MSYS_PACMAN, '-Q', package], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, universal_newlines=True).stdout.strip()
        if out:
            versions.append(out.split()[-1])

    return ', '.join(versions)


def write_licenses(stage, edition):
    """licenses/<name>/ with the texts, and THIRD-PARTY-NOTICES.txt."""
    notices = ['THIRD-PARTY NOTICES', '=' * 19, '',
               'April uses the software below. The texts of the licenses are in the folder licenses/ of this package.', '']

    for name, folders, license_name, home, packages, where, note in THIRD_PARTY:
        if edition == 'lite' and name in FULL_ONLY:
            continue

        slug = re.sub(r'[^A-Za-z0-9_.-]+', '-', name)
        copied = 0

        for folder in folders:
            for root in LICENSE_ROOTS:
                source = os.path.join(root, folder)
                if os.path.isdir(source):
                    for file in os.listdir(source):
                        if os.path.isfile(os.path.join(source, file)):
                            copy(os.path.join(source, file), os.path.join(stage, 'licenses', slug, folder + '-' + file if len(folders) > 1 else file))
                            copied += 1

        if copied == 0:
            print('warning: no license text found for %s' % name, file=sys.stderr)

        version = pacman_version(packages)
        notices += ['%s%s' % (name, ' ' + version if version else ''), '    license: %s' % license_name, '    from:    %s' % home, '    in the package: %s' % where]
        if note:
            notices.append('    note:    %s' % note)
        notices += ['    texts:   licenses/%s/' % slug, '']

    own = [f for f in os.listdir(ROOT) if re.match(r'(?i)^(license|licence|copying)', f) and os.path.isfile(os.path.join(ROOT, f))]
    for f in own:
        copy(os.path.join(ROOT, f), os.path.join(stage, f))

    if not own:
        print('warning: there is no LICENSE file in the root of the repository: the package says nothing about the license of April itself', file=sys.stderr)

    open(os.path.join(stage, 'THIRD-PARTY-NOTICES.txt'), 'w', encoding='utf-8', newline='\r\n').write('\n'.join(notices) + '\n')


README = '''April @VERSION@ (@EDITION@) for Windows x64
==========================================

April is a language and its tools: the compiler, the interpreter@JIT@, and the small languages that a program can have in it (linq, loom, sci, vb ...).

Needs: Windows 10 (version 1903) or Windows 11, x64. Nothing else is installed: no .NET, no Visual C++, no clang.

Install
-------
Unpack the folder where you want it (a path with spaces or Chinese letters is fine; do not use a folder that needs administrator rights if you do not
want to). Then, to call april from any directory, add its bin folder to the PATH of the user:

    powershell -ExecutionPolicy Bypass -File add-to-path.ps1

(open a new terminal after that). To remove: remove-from-path.ps1. Without it, call bin\\april.exe by its path.
@INSTALL@
First steps
-----------
    april run examples\\hello.cs          run a program (C#)
    april run examples\\hello.vb          run a program (Visual Basic)
    april check examples\\hello.cs        only tell the errors
    april lang                            the languages that can be used in a program
    april lang document vb --open         the document of a language, in your browser
    april help                            the commands; april help lang list: one action

The documents of the languages are also here as web pages: docs\\index.html. The text of every command: docs\\cli.txt.

Where the files are
-------------------
    bin\\                 the program and its libraries
    bin\\lib\\             System.apl (the library of the language), System.ScientificComputing.apl, System.Drawing.apl and System.Forms.apl
    bin\\languages\\       the languages that are in April
    docs\\                the documents
    examples\\            small programs
    licenses\\            the licenses of the software that is in this package (THIRD-PARTY-NOTICES.txt tells which)

The builds of the programs that you run are kept in %LOCALAPPDATA%\\april\\cache: april cache shows them, april cache clean removes them.
@LITE@
'''

README_INSTALL = '''
Then run install.cmd once: it makes the precompiled code of System for this machine (about half a minute, about 40 MB in the cache). The programs that you
build or run afterwards start and build faster. It is optional: without it a program compiles what it uses of System itself.
'''

README_LITE = '''
This is the lite edition: it has the interpreter, and no JIT and no native executables (april run -j and -n, april build --native). It is about a fifth of the
size of the full one. Programs that need speed: use the full edition.
'''

README_FULL_JIT = ', the JIT'

HELLO_CS = '''using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("Hello from April");
    }
}
'''

HELLO_VB = '''Imports System

Module Program
    Sub Main()
        Console.WriteLine("Hello from April")
    End Sub
End Module
'''

INSTALL_CMD = '''@echo off
rem Makes the precompiled code of System for this machine (april precompile): the programs that you build or run
rem afterwards compile only their own code, so they build and start faster. It takes about half a minute and about 40 MB
rem in the cache of april (april cache path); the code is made for the processor of this machine, so it is made here and not shipped.
rem Nothing needs it: without it a program compiles what it uses of System itself. It is made again by the same command
rem after another version of april is put here.
"%~dp0bin\\april.exe" precompile %*
if errorlevel 1 (
    echo.
    echo The precompiled code was not made. April works without it.
    exit /b 1
)
echo.
echo Done.
exit /b 0
'''

ADD_TO_PATH = r'''# Adds the folder bin of this package to the PATH of the user.
$bin = Join-Path $PSScriptRoot 'bin'
$path = [Environment]::GetEnvironmentVariable('Path', 'User')
$parts = @()
if ($path) { $parts = $path.Split(';') | Where-Object { $_ -ne '' } }
if ($parts -contains $bin) { Write-Host "Already in the PATH: $bin"; exit 0 }
$parts += $bin
[Environment]::SetEnvironmentVariable('Path', ($parts -join ';'), 'User')
Write-Host "Added to the PATH of the user: $bin"
Write-Host 'Open a new terminal to use it.'
'''

REMOVE_FROM_PATH = r'''# Removes the folder bin of this package from the PATH of the user.
$bin = Join-Path $PSScriptRoot 'bin'
$path = [Environment]::GetEnvironmentVariable('Path', 'User')
if (-not $path) { exit 0 }
$parts = $path.Split(';') | Where-Object { $_ -ne '' -and $_ -ne $bin }
[Environment]::SetEnvironmentVariable('Path', ($parts -join ';'), 'User')
Write-Host "Removed from the PATH of the user: $bin"
'''


def run(args, **kwargs):
    return subprocess.run(args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding='utf-8', errors='replace', **kwargs)


def make_documents(stage):
    """The documents of the languages as web pages, and the text of the help: made by the april of the package."""
    april = os.path.join(stage, 'bin', 'april.exe')
    environment = dict(os.environ)
    environment['APRIL_CACHE'] = tempfile.mkdtemp(prefix='april-pack-cache-')

    r = run([april, 'lang', 'list', '--format', 'json'], env=environment)
    if r.returncode != 0:
        fail('april lang list failed: ' + r.stdout)

    languages = json.loads(r.stdout)
    index = ['<!DOCTYPE html><html><head><meta charset="utf-8"><title>April: the languages</title>',
             '<style>body{font:16px/1.6 "Segoe UI","Microsoft YaHei",sans-serif;max-width:50rem;margin:2rem auto;padding:0 1rem}td,th{padding:.25rem .8rem;text-align:left}</style></head><body>',
             '<h1>April: the languages</h1><table><tr><th>Language</th><th>Alias</th><th>Summary</th><th>Documents</th></tr>']

    for item in languages:
        links = []
        for culture in item.get('documents') or []:
            culture = culture or 'en'
            name = '%s.%s.html' % (item['name'], culture)
            path = os.path.join(stage, 'docs', 'languages', name)
            os.makedirs(os.path.dirname(path), exist_ok=True)

            r = run([april, 'lang', 'document', item['name'], '--lang', culture, '--html', '-o', path], env=environment)
            if r.returncode == 0 and os.path.isfile(path):
                links.append('<a href="languages/%s">%s</a>' % (name, culture))
            else:
                print('warning: the document %s (%s) was not made: %s' % (item['name'], culture, r.stdout.strip()), file=sys.stderr)

        index.append('<tr><td>%s</td><td>%s</td><td>%s</td><td>%s</td></tr>' % (item['name'], ', '.join(item.get('aliases') or []), item.get('summary', ''), ' '.join(links)))

    index.append('</table></body></html>')
    open(os.path.join(stage, 'docs', 'index.html'), 'w', encoding='utf-8').write('\n'.join(index))

    # The help of every command, and of every action of it.
    pages = []
    text = run([april, 'help'], env=environment).stdout
    pages.append(text)

    for command, actions in (('build', []), ('run', []), ('check', []), ('dump', ['ir', 'xil', 'meta']), ('env', []), ('cache', ['list', 'path', 'clean']), ('precompile', []), ('crashes', []),
                             ('lang', ['list', 'check', 'rules', 'info', 'document', 'translate', 'eval', 'tokens', 'new']), ('help', []), ('version', [])):
        pages.append('=' * 100 + '\n' + run([april, 'help', command], env=environment).stdout)
        for action in actions:
            pages.append('-' * 100 + '\n' + run([april, 'help', command, action], env=environment).stdout)

    open(os.path.join(stage, 'docs', 'cli.txt'), 'w', encoding='utf-8', newline='\r\n').write('\n'.join(pages))
    shutil.rmtree(environment['APRIL_CACHE'], ignore_errors=True)


def make_stage(out, edition, version, tool):
    name = 'april-%s-win-x64%s' % (version, '-lite' if edition == 'lite' else '')
    stage = os.path.join(out, name)
    if os.path.isdir(stage):
        shutil.rmtree(stage)

    os.makedirs(os.path.join(stage, 'bin'))

    # The binaries: what the roots need.
    roots = list(CORE_FILES)
    languages = [os.path.join('languages', f) for f in os.listdir(os.path.join(BIN, 'languages')) if f.lower().endswith('.dll')]

    if edition == 'full':
        roots += JIT_ROOTS

    if tool:
        needed = set()
        for root in roots:
            needed |= closure([root], tool, BIN)
        for language in languages:
            for imported in imports_of(os.path.join(BIN, language), tool):
                candidate = [f for f in dll_names() if os.path.basename(f).lower() == imported.lower()]
                if candidate:
                    needed |= closure(candidate, tool, BIN)
    else:
        needed = set(dll_names())
        print('warning: objdump is not found: all the DLLs of bin/ are in the package', file=sys.stderr)

    needed |= set(roots)
    for file in sorted(needed):
        copy(os.path.join(BIN, file), os.path.join(stage, 'bin', file))

    for language in languages:
        copy(os.path.join(BIN, language), os.path.join(stage, 'bin', language))

    for file in os.listdir(os.path.join(BIN, 'lib')):
        copy(os.path.join(BIN, 'lib', file), os.path.join(stage, 'bin', 'lib', file))

    if edition == 'full':
        for file in JIT_EXTRA:
            copy(os.path.join(BIN, file), os.path.join(stage, 'bin', file))

        for directory in JIT_DIRECTORIES:
            shutil.copytree(os.path.join(BIN, directory), os.path.join(stage, 'bin', directory))

    # The text files, the examples, the licenses.
    readme = README.replace('@VERSION@', version).replace('@EDITION@', 'lite' if edition == 'lite' else 'full')
    readme = readme.replace('@JIT@', README_FULL_JIT if edition == 'full' else '').replace('@LITE@', README_LITE if edition == 'lite' else '')
    readme = readme.replace('@INSTALL@', README_INSTALL if edition == 'full' else '')
    open(os.path.join(stage, 'README.txt'), 'w', encoding='utf-8', newline='\r\n').write(readme)
    open(os.path.join(stage, 'add-to-path.ps1'), 'w', encoding='utf-8-sig', newline='\r\n').write(ADD_TO_PATH)
    open(os.path.join(stage, 'remove-from-path.ps1'), 'w', encoding='utf-8-sig', newline='\r\n').write(REMOVE_FROM_PATH)

    if edition == 'full':
        open(os.path.join(stage, 'install.cmd'), 'w', encoding='ascii', newline='\r\n').write(INSTALL_CMD)

    os.makedirs(os.path.join(stage, 'examples'))
    open(os.path.join(stage, 'examples', 'hello.cs'), 'w', encoding='utf-8', newline='\r\n').write(HELLO_CS)
    open(os.path.join(stage, 'examples', 'hello.vb'), 'w', encoding='utf-8', newline='\r\n').write(HELLO_VB)

    for file in ('pi_ramanujan.cs', 'pi_spigot.vb'):
        source = os.path.join(ROOT, 'test', 'unittest', 'math', file)
        if os.path.isfile(source):
            copy(source, os.path.join(stage, 'examples', file))

    write_licenses(stage, edition)
    make_documents(stage)
    return name, stage


def sign(stage):
    command = os.environ.get('APRIL_SIGN_COMMAND')
    if not command:
        return

    for base, _, files in os.walk(stage):
        for file in files:
            if file.lower().endswith(('.exe', '.dll')) and file.lower() not in ('libllvm-23.dll',):
                r = run(command.split() + [os.path.join(base, file)])
                if r.returncode != 0:
                    fail('signing %s failed: %s' % (file, r.stdout))


def make_zip(out, name, stage):
    path = os.path.join(out, name + '.zip')
    if os.path.isfile(path):
        os.remove(path)

    with zipfile.ZipFile(path, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for base, directories, files in os.walk(stage):
            directories.sort()
            for file in sorted(files):
                full = os.path.join(base, file)
                archive.write(full, os.path.join(name, os.path.relpath(full, stage)))

    return path


def smoke_test(zip_path, name, edition):
    """Unpacks the zip into a folder that has a space and Chinese letters in its name, and uses it with nothing but the system around it."""
    folder = os.path.join(tempfile.gettempdir(), 'april 测试 %d' % os.getpid())
    shutil.rmtree(folder, ignore_errors=True)
    os.makedirs(folder)

    try:
        with zipfile.ZipFile(zip_path) as archive:
            archive.extractall(folder)

        root = os.path.join(folder, name)
        april = os.path.join(root, 'bin', 'april.exe')
        system = os.environ.get('SystemRoot', 'C:\\Windows')
        cache = os.path.join(folder, '缓存')

        environment = {'SystemRoot': system, 'PATH': os.path.join(system, 'System32') + ';' + system, 'APRIL_CACHE': cache,
                       'TEMP': folder, 'TMP': folder, 'USERPROFILE': folder, 'LOCALAPPDATA': folder}

        def check(title, args, expected=None, code=0, cwd=root):
            r = run([april] + args, env=environment, cwd=cwd)
            ok = r.returncode == code and (expected is None or expected in r.stdout)
            print('  %-34s %s' % (title, 'ok' if ok else 'FAILED'))
            if not ok:
                print(r.stdout, file=sys.stderr)
                fail('the smoke test failed: ' + title)

            return r.stdout

        env = check('april env', ['env'])
        for bad in ('april-build', 'C:\\Work', 'C:/Work'):
            if bad in env:
                fail('april env tells a path of the machine of the build: ' + bad)

        if folder.split(os.sep)[-1] not in env:
            fail('april env does not tell the folder of the package: it has Chinese letters in it')

        check('run hello.cs (interpreter)', ['run', '-i', 'examples/hello.cs'], 'Hello from April')
        check('run hello.vb', ['run', 'examples/hello.vb'], 'Hello from April')
        bad = os.path.join(folder, 'bad.cs')
        open(bad, 'w').write('using System;\nclass P { static void Main() { Int32 x = "a"; } }\n')
        check('check tells an error (exit 1)', ['check', bad], 'AP5302', 1)
        check('lang list', ['lang', 'list'], 'visualbasic')
        check('lang document', ['lang', 'document', 'vb', '--html'], '<!DOCTYPE html>')
        check('lang eval sci', ['lang', 'eval', 'sci', '1 + 2'], '3')
        check('help lang list', ['help', 'lang', 'list'], 'usage: april lang list')
        check('run a file of a Chinese path', ['run', '-i', os.path.join(folder, '缓存', '..', name, 'examples', 'hello.cs')], 'Hello from April')

        if edition == 'full':
            # install.cmd: the unit of System is made for the cache of the test; the programs that are run after it use it.
            r = run(['cmd', '/c', os.path.join(root, 'install.cmd'), '-q'], env=environment, cwd=root)
            units = os.path.join(cache, 'units')
            made = r.returncode == 0 and os.path.isdir(units) and any(os.path.isfile(os.path.join(units, d, 'program.objects')) for d in os.listdir(units))
            print('  %-34s %s' % ('install.cmd (precompile)', 'ok' if made else 'FAILED'))
            if not made:
                print(r.stdout, file=sys.stderr)
                fail('the smoke test failed: install.cmd')

            check('run -j (JIT)', ['run', '-j', 'examples/hello.cs'], 'Hello from April')
            check('run -n (native, no compiler)', ['run', '-n', 'examples/hello.cs'], 'Hello from April')
            exe = os.path.join(folder, 'hello 程序.exe')
            check('build --native', ['build', '--native', 'examples/hello.cs', '-o', exe], None)
            r = run([exe], env=environment)
            if 'Hello from April' not in r.stdout:
                fail('the native executable does not run: ' + r.stdout)
        else:
            check('run -j is told as not available', ['run', '-j', 'examples/hello.cs'], None, 1)
    finally:
        shutil.rmtree(folder, ignore_errors=True)


def main():
    parser = argparse.ArgumentParser(description='Makes the packages of april for Windows x64.')
    parser.add_argument('--edition', choices=['full', 'lite', 'both'], default='both')
    parser.add_argument('--out', default=os.path.join(ROOT, 'dist'))
    parser.add_argument('--version', default=version_of_april())
    parser.add_argument('--allow-dev-paths', action='store_true', help='accept binaries that have a path of this machine in them')
    parser.add_argument('--skip-smoke', action='store_true')
    args = parser.parse_args()

    if sys.platform != 'win32':
        fail('this script makes the packages for Windows; the other systems are not packaged yet')

    check_binaries(args.allow_dev_paths)
    tool = objdump()
    os.makedirs(args.out, exist_ok=True)
    sums = []

    for edition in (['full', 'lite'] if args.edition == 'both' else [args.edition]):
        print('== %s edition, version %s' % (edition, args.version))
        name, stage = make_stage(args.out, edition, args.version, tool)
        sign(stage)
        path = make_zip(args.out, name, stage)
        size = os.path.getsize(path) / (1024.0 * 1024.0)
        print('  %s (%.1f MB)' % (path, size))

        if not args.skip_smoke:
            smoke_test(path, name, edition)

        digest = hashlib.sha256(open(path, 'rb').read()).hexdigest()
        sums.append('%s  %s' % (digest, os.path.basename(path)))

    open(os.path.join(args.out, 'SHA256SUMS.txt'), 'w', newline='\n').write('\n'.join(sums) + '\n')
    print('done: ' + os.path.join(args.out, 'SHA256SUMS.txt'))


if __name__ == '__main__':
    main()
