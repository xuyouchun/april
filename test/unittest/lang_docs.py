#! /usr/bin/python
"""The examples of the documents of the languages (docs/lang-command.md): a block of code that is followed by a block `output` is run, and its output is the
text of the block `output`.

    ```csharp
    Console.WriteLine(<%sci 1 + 2 %>);
    ```
    ```output
    3
    ```

The document tells what its programs need in a comment at its top:

    <!-- test: import System; import System.ScientificComputing; using System; using System.ScientificComputing; -->

All the examples of a document are the methods of one program (a compile is slow); the output of each is found by a mark.

    python lang_docs.py fill <document.md> [library.apl]       writes the output of the examples into the document (look at it: it is the one that the program gave)
    python lang_docs.py check <document.md> [library.apl]      runs them
"""

import os
import re
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
APRIL = os.path.join(ROOT, 'bin', 'april.exe' if os.name == 'nt' else 'april')


class Example:
    def __init__(self, code, line, output_range, expected):
        self.code = code                    # The lines of the block of code.
        self.line = line                    # The line of the block (from 1).
        self.output_range = output_range    # The lines of the block `output`: (first, end) of the lines that are in it, not the fences.
        self.expected = expected


def read_lines(path):
    with open(path, encoding='utf-8', newline='') as f:
        return f.read().replace('\r\n', '\n').split('\n')


def header_of(lines):
    for line in lines:
        m = re.match(r'\s*<!--\s*test:(.*?)-->\s*$', line)
        if m:
            return m.group(1).strip()

    return ''


def examples_of(lines):
    """The blocks of code that are followed by a block `output`."""
    found = []
    k = 0

    while k < len(lines):
        m = re.match(r'^```(\w+)\s*$', lines[k])
        if not m:
            k += 1
            continue

        # The end of the block.
        end = k + 1
        while end < len(lines) and not lines[end].startswith('```'):
            end += 1

        kind, code, start = m.group(1), lines[k + 1:end], k + 1
        k = end + 1

        if kind != 'csharp':
            continue

        # The block `output` follows (blank lines may be between).
        n = k
        while n < len(lines) and lines[n].strip() == '':
            n += 1

        if n < len(lines) and re.match(r'^```output\s*$', lines[n]):
            stop = n + 1
            while stop < len(lines) and not lines[stop].startswith('```'):
                stop += 1

            found.append(Example(code, start + 1, (n + 1, stop), lines[n + 1:stop]))
            k = stop + 1

    return found


def members_of(lines, kind='members'):
    """The blocks ```members: declarations (types, methods) that the examples of the document use; they are members of the class of the program.
    The blocks ```types are types of the file, before the class of the program (a static class of extension methods cannot be nested)."""
    found = []
    k = 0

    while k < len(lines):
        m = re.match(r'^```(\w+)\s*$', lines[k])
        if not m:
            k += 1
            continue

        end = k + 1
        while end < len(lines) and not lines[end].startswith('```'):
            end += 1

        if m.group(1) == kind:
            found.append(lines[k + 1:end])

        k = end + 1

    return found


def program_of(header, examples, members=(), types=()):
    """The program: the header (the lines of import and using), a method for each example, and a Main that calls them with their marks."""
    text = [part.strip() + ';' if not part.strip().endswith(';') else part.strip() for part in header.split(';') if part.strip()]
    lines = list(text)

    for block in types:
        lines += list(block)
        lines.append('')

    lines += ['class Program', '{']

    for block in members:
        lines += ['    ' + line if line.strip() else '' for line in block]
        lines.append('')

    for k, example in enumerate(examples):
        lines.append('    static void Example%d()' % k)
        lines.append('    {')
        lines += ['        ' + line for line in example.code]
        lines.append('    }')
        lines.append('')

    lines += ['    [EntryPoint]', '    public static void Main()', '    {']
    for k in range(len(examples)):
        lines.append('        Console.WriteLine("@@%d");' % k)
        lines.append('        Example%d();' % k)

    lines += ['    }', '}', '']
    return '\n'.join(lines)


def run(path, library, april=APRIL, env=None):
    """Runs the examples of the document: the list of what each wrote, or (None, the output of the compiler)."""
    lines = read_lines(path)
    examples = examples_of(lines)
    program = program_of(header_of(lines), examples, members_of(lines), members_of(lines, 'types'))

    with tempfile.TemporaryDirectory() as directory:
        source = os.path.join(directory, 'examples.cs')
        with open(source, 'w', encoding='utf-8') as f:
            f.write(program)

        args = [april, 'run', '--interpret', '--diagnostics', 'text', '--color', 'never', source] + ([library] if library else [])
        result = subprocess.run(args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, env=env)
        output = result.stdout.decode('utf-8', errors='replace').replace('\r\n', '\n')

        if result.returncode != 0:
            return examples, None, output + '\n' + program

    outputs = [[] for _ in examples]
    current = -1

    for line in output.split('\n'):
        m = re.match(r'^@@(\d+)$', line)
        if m:
            current = int(m.group(1))
        elif current >= 0:
            outputs[current].append(line.rstrip())

    # The empty lines at the end are not part of an output.
    for out in outputs:
        while out and out[-1] == '':
            out.pop()

    return examples, outputs, ''


def expected_of(example):
    out = [line.rstrip() for line in example.expected]
    while out and out[-1] == '':
        out.pop()

    return out


def fill(path, library):
    examples, outputs, error = run(path, library)
    if outputs is None:
        print(error)
        return 1

    lines = read_lines(path)

    # From the end: the lines of the output change the numbers of the lines after them.
    for example, output in sorted(zip(examples, outputs), key=lambda p: -p[0].output_range[0]):
        first, end = example.output_range
        lines[first:end] = output

    with open(path, 'w', encoding='utf-8', newline='') as f:
        f.write('\n'.join(lines))

    print('%d examples' % len(examples))
    return 0


def check(path, library):
    examples, outputs, error = run(path, library)
    if outputs is None:
        print(error)
        return 1

    bad = 0
    for example, output in zip(examples, outputs):
        if output != expected_of(example):
            bad += 1
            print('%s:%d: the output is different' % (path, example.line))
            print('  expected: %r' % expected_of(example))
            print('  got:      %r' % output)

    print('%d examples, %d wrong' % (len(examples), bad))
    return 1 if bad else 0


if __name__ == '__main__':
    command, document = sys.argv[1], sys.argv[2]
    library = sys.argv[3] if len(sys.argv) > 3 else os.path.join(ROOT, 'System.ScientificComputing.apl')
    sys.exit(fill(document, library) if command == 'fill' else check(document, library))
