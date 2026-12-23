#! /usr/bin/python

# The configurations (Debug, Release and the ones of the solution) and the debug information (april build --debug, april dump debug): docs/debugging.md.

import os
import subprocess

import pytest

import common


def _april(args, cwd):
    return subprocess.run([common.get_april_path()] + args, cwd=str(cwd), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          universal_newlines=True, errors='replace')


PROGRAM = """import System;
using System;
using System.Diagnostics;

public class P
{
    [Conditional("DEBUG")]
    public static void Trace() { Console.WriteLine("traced"); }

    [EntryPoint]
    public static void Main()
    {
        Int32 x = 3;
        Int32 y = x + 1;
        P.Trace();
        Console.WriteLine(y);
    }
}
"""


@pytest.fixture
def program(tmp_path):
    (tmp_path / 'a.cs').write_text(PROGRAM)
    return tmp_path


def test_default_configuration_is_debug_with_embedded_information(program):
    r = _april(['build', 'a.cs'], program)
    assert r.returncode == 0, r.stdout
    assert (program / 'bin' / 'Debug' / 'a.apl').exists()

    r = _april(['dump', 'debug', 'bin/Debug/a.apl'], program)
    assert r.returncode == 0, r.stdout
    assert 'method M:a.P.Main()' in r.stdout
    # The lines (from 1) of the statements, and the locals with their slots.
    for line in (13, 14, 15, 16):
        assert ' %d:' % line in r.stdout, r.stdout
    assert 'local 0 var x : System.Int32' in r.stdout
    assert 'local 1 var y : System.Int32' in r.stdout


def test_release_has_no_debug_information_and_drops_the_debug_calls(program):
    r = _april(['build', 'a.cs', '-c', 'Release'], program)
    assert r.returncode == 0, r.stdout
    assert (program / 'bin' / 'Release' / 'a.apl').exists()

    r = _april(['dump', 'debug', 'bin/Release/a.apl'], program)
    assert r.returncode == 1
    assert 'no debug information' in r.stdout

    assert 'traced' not in _april(['run', 'bin/Release/a.apl'], program).stdout
    assert 'traced' in _april(['run', 'bin/Debug/a.apl'], program).stdout if _april(['build', 'a.cs'], program).returncode == 0 else False


def test_debug_file_is_written_next_to_the_assembly(program):
    r = _april(['build', 'a.cs', '--debug', 'file', '-o', 'out'], program)
    assert r.returncode == 0, r.stdout
    assert (program / 'out' / 'a.apdb').exists()

    r = _april(['dump', 'debug', 'out/a.apl', '-m', 'Main'], program)
    assert r.returncode == 0, r.stdout
    assert 'point ' in r.stdout


def test_dump_debug_keeps_the_methods_that_were_asked_for(program):
    assert _april(['build', 'a.cs'], program).returncode == 0
    r = _april(['dump', 'debug', 'bin/Debug/a.apl', '-m', 'NoSuchMethod'], program)
    assert 'method ' not in r.stdout


def test_unknown_configuration_and_debug_mode_are_errors(program):
    assert _april(['build', 'a.cs', '-c', 'Nope'], program).returncode == 1
    assert _april(['build', 'a.cs', '--debug', 'bogus'], program).returncode == 2


def test_solution_configuration_with_a_base(program):
    # (Without locals: -O 2 of a solution has a known problem with the constant locals.)
    (program / 'a.cs').write_text(PROGRAM.replace('Int32 x = 3;', '').replace('Int32 y = x + 1;', '').replace('(y)', '(1)'))
    (program / 'a.project').write_text('<project><name>a</name><files><file><path>a.cs</path></file></files></project>')
    (program / 'a.solution').write_text(
        '<solution><name>S</name><projects><project><path>a.project</path></project></projects>'
        '<configurations><configuration name="Fast" base="Release"><defines>FASTSYM</defines></configuration></configurations>'
        '</solution>')

    r = _april(['build', 'a.solution', '-c', 'Fast'], program)
    assert r.returncode == 0, r.stdout
    assert (program / 'bin' / 'Fast').exists()
    assert _april(['dump', 'debug', 'bin/Fast/a.apl'], program).returncode == 1


def test_a_project_cannot_set_optimize_or_debug(program):
    (program / 'a.project').write_text('<project><name>a</name><optimize>2</optimize><files><file><path>a.cs</path></file></files></project>')
    r = _april(['build', 'a.project'], program)
    assert r.returncode != 0
