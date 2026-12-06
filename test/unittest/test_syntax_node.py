#! /usr/bin/python

import os
import re
import subprocess
import common


DIRECTORY = os.path.join(common.get_test_path(), 'syntax_node')


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


class TestSyntaxNode:
    """The nodes that a language makes (System.Compiler.Languages.Ast, SyntaxNode): the printer writes their C# with the brackets that the operators need."""

    def test_printer(self):
        code, output = _april('run', '--interpret', 'nodes.cs')
        assert code == 0, output
        with open(os.path.join(DIRECTORY, 'nodes.expected'), encoding='utf-8') as file:
            expected = file.read()
        assert output.replace('\r\n', '\n').strip() == expected.replace('\r\n', '\n').strip(), output

    def test_language_that_makes_nodes(self, tmp_path):
        """A language that overrides TranslateNode (and not Translate): its code is the text of the node."""
        code, output = _april('build', 'lib.cs', '-o', str(tmp_path))
        assert code == 0, output

        code, output = _april('run', '--interpret', 'run.cs', str(tmp_path / 'lib.apl'))
        assert code == 0, output
        assert output.split() == ['2', '8', '512', '18', '5'], output
