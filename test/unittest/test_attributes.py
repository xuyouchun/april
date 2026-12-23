#! /usr/bin/python

import os
import re
import subprocess
import pytest
import common


def _files():
    path = os.path.join(common.get_test_path(), 'attributes')
    return sorted(f for f in os.listdir(path) if f.endswith('.cs'))


class TestAttributeWarnings:
    """Programs that compile, and warn: the codes of the warnings are those of the comment, in order:
    // EXPECT_WARNING <codes>, and optionally the text of a warning: // EXPECT_TEXT <regex>."""

    @pytest.mark.parametrize('code_file', _files())
    def test_warnings(self, code_file, tmp_path):
        path = os.path.join(common.get_test_path(), 'attributes', code_file)
        text = open(path).read()
        expected = re.search(r'EXPECT_WARNING (.*?)\s*\n', text).group(1).split()

        # A program that was built before is not compiled again: it has no warning then.
        env = dict(os.environ, APRIL_CACHE=str(tmp_path))

        command = [common.get_april_path(), 'run', '--interpret', path]
        result = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                                universal_newlines=True, errors='replace', env=env)

        output = re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)
        assert result.returncode == 0, 'status %d:\n%s' % (result.returncode, output)

        warnings = re.findall(r'warning (?:AP)?(\d+):', output)
        assert warnings == ([] if expected == ['none'] else expected), output

        for pattern in re.findall(r'EXPECT_TEXT (.*?)\n', text):
            assert re.search(pattern, output), output

        assert 'done' in output, output


CONDITIONAL_PROGRAM = """import System;

using System;
using System.Diagnostics;

class Tracer
{
    [Conditional("DEBUG")]
    public static void Debug(String s) { Console.WriteLine("debug " + s); }

    [Conditional("A"), Conditional("B")]
    public static void Either(String s) { Console.WriteLine("either " + s); }

    public static String Side(String s) { Console.WriteLine("side " + s); return s; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Tracer.Debug(Tracer.Side("x"));
        Tracer.Either("e");
        Console.WriteLine("end");
    }
}
"""


class TestConditional:
    """[Conditional("X")]: the calls are left out (their arguments are not run) unless X is defined: -D X, <defines> of the project."""

    @staticmethod
    def _run(tmp_path, *options):
        source = tmp_path / 'cond.cs'
        source.write_text(CONDITIONAL_PROGRAM)

        env = dict(os.environ, APRIL_CACHE=str(tmp_path / 'cache'))
        command = [common.get_april_path(), 'run', '--interpret'] + list(options) + [str(source)]
        result = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                                universal_newlines=True, errors='replace', env=env)

        assert result.returncode == 0, result.stdout
        return result.stdout.split()

    def test_not_defined(self, tmp_path):
        # (Release does not define DEBUG; Debug, the default configuration, does.)
        assert self._run(tmp_path, '-c', 'Release') == ['end']
        assert self._run(tmp_path) == ['side', 'x', 'debug', 'x', 'end']

    def test_defined(self, tmp_path):
        assert self._run(tmp_path, '-D', 'DEBUG') == ['side', 'x', 'debug', 'x', 'end']

    def test_any_of_many(self, tmp_path):
        assert self._run(tmp_path, '-c', 'Release', '-D', 'Z;B') == ['either', 'e', 'end']
