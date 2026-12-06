#! /usr/bin/python

import os
import re
import subprocess
import pytest
import common


DIRECTORY = os.path.join(common.get_test_path(), 'pattern_extend')


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


class TestPatternExtend:
    """`$+name: ... ;` in a pattern adds alternatives to a public rule (a rule that is read before `%public_end`) (`$+:` the root; the rules that begin with _ cannot be extended):
    the alternatives that were first have the priority, and the ones that are added do not hide those of the rule."""

    def test_extended_rules(self, tmp_path):
        code, output = _april('build', 'lib.cs', '-o', str(tmp_path))
        assert code == 0, output

        code, output = _april('run', '--interpret', 'run.cs', str(tmp_path / 'lib.apl'))
        assert code == 0, output
        assert output.split('\n')[:9] == ['name', 'cvalue', 'one', 'one', 'cvalue', 'x', '( x )', 'name', 'pair'], output


@pytest.fixture(scope='module')
def lib(tmp_path_factory):
    path = tmp_path_factory.mktemp('owners')
    code, output = _april('build', 'lib2.cs', '-o', str(path))
    assert code == 0, output
    return path / 'lib2.apl'


class TestPatternOwners:
    """`%language name` begins the rules of a language: they are private to it (two owners can have a rule of the same name, one cannot refer to
    a private rule of the other), the public rules are those of the common patterns."""

    def test_same_name_in_two_owners(self, lib):
        code, output = _april('run', '--interpret', 'run2.cs', str(lib))
        assert code == 0, output
        assert output.split('\n')[:2] == ['name', 'cvalue'], output

    @pytest.mark.parametrize('language', ['pp', 'pq', 'pr', 'ps'])
    def test_errors(self, lib, tmp_path, language):
        # pp: a rule of the other owner is not found; pq: a rule is defined twice; pr: a public rule is defined again; ps: %language before %public_end.
        source = tmp_path / 'err.cs'
        source.write_text('import System;\nusing System;\nclass Program { [EntryPoint] public static void Main() { Console.WriteLine(<%' + language + ' x %>); } }\n')

        code, output = _april('run', '--interpret', str(source), str(lib))
        assert code != 0, output
