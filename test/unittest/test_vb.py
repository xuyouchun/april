"""The language vb (docs/lang-vb.md): the main language of the files .vb. M1: the lexer (the words, the case, the comments, the lines that continue), the
positions of the errors."""
import os
import subprocess

import common


def _build(tmp_path, text, name='t.vb'):
    """Builds a file .vb that has the text: the output (stdout and stderr) and the code."""
    source = tmp_path / name
    source.write_bytes(text.encode('utf-8'))
    r = subprocess.run([common.get_april_path(), 'build', str(source), '-o', str(tmp_path)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=str(tmp_path))
    return r.stdout, r.returncode


def test_a_word_of_vb_is_a_token_of_the_language(tmp_path):
    out, code = _build(tmp_path, 'Module\r\n')
    assert code != 0
    # The grammar knows the word now: it wants the name of the module after it (the end of the line is at 1:7).
    assert 'expected "name"' in out and ':1:7' in out


def test_the_words_are_not_sensitive_to_the_case(tmp_path):
    out, code = _build(tmp_path, 'mODULE\r\n')
    assert 'expected "name"' in out and ':1:7' in out


def test_the_comments_and_the_lines_that_have_nothing_in_them_are_left_out(tmp_path):
    text = "' a comment\r\n\r\n   \r\nRem another one\r\n\r\nEnd ' the first token\r\n"
    out, code = _build(tmp_path, text)
    assert 'unexpected token "End"' in out and ':6:1' in out


def test_a_line_continues_after_an_underscore(tmp_path):
    out, code = _build(tmp_path, 'End _\r\n   Sub\r\n')
    # `End` is the first token; the lines are one line, so there is no end of a line between End and Sub.
    assert 'unexpected token "End"' in out and 'line_end' not in out


def test_a_character_that_vb_cannot_read_is_told_with_its_line(tmp_path):
    out, code = _build(tmp_path, "' ok\r\n\r\n  @\r\n")
    assert code != 0
    assert ':3:' in out


def test_an_empty_file_is_an_error_as_it_is_in_cs(tmp_path):
    out, code = _build(tmp_path, "' only a comment\r\n")
    assert code != 0 and 'unexpected end of file' in out


def _run(tmp_path, text, name='p.vb'):
    """Runs a file .vb that has the text: the output and the code."""
    source = tmp_path / name
    source.write_bytes(text.encode('utf-8'))
    r = subprocess.run([common.get_april_path(), 'run', '--interpret', str(source)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=str(tmp_path))
    return r.stdout.replace('\r', '').strip(), r.returncode


HELLO = ('Import System\r\nImports System\r\n\r\n\' a comment\r\nModule Program\r\n    <EntryPoint>\r\n    Sub Main()\r\n'
         '        Console.WriteLine("hi")\r\n    End Sub\r\nEnd Module\r\n')


def test_a_module_with_a_sub_runs(tmp_path):
    """M2: Import, Imports, Module (its members are static and public), an attribute, Sub, a call."""
    out, code = _run(tmp_path, HELLO)
    assert (out, code) == ('hi', 0)


def test_the_words_of_vb_are_not_sensitive_to_the_case_in_a_program(tmp_path):
    out, code = _run(tmp_path, HELLO.replace('Module', 'MODULE').replace('Sub', 'sub').replace('Imports', 'imports'))
    assert (out, code) == ('hi', 0)


def test_a_shared_sub_of_a_module_is_fine(tmp_path):
    out, code = _run(tmp_path, HELLO.replace('    Sub Main', '    Public Shared Sub Main'))
    assert (out, code) == ('hi', 0)


def test_the_declarations_of_vb_run(tmp_path):
    """M3: Enum, Interface, Structure, Class (Of T), fields, Const, ReadOnly Property, Function with parameters, Shared, Inherits/Implements, Sub New."""
    source = open(os.path.join(common.get_test_path(), 'vb', 'decl.vb'), encoding='utf-8', newline='').read()
    out, code = _run(tmp_path, source)
    assert code == 0
    assert out.split('\n') == ['10', '7', 'box', 'two', '4', 'Green', 'made', '3']


def _run_sample(tmp_path, name):
    source = open(os.path.join(common.get_test_path(), 'vb', name), encoding='utf-8', newline='').read()
    out, code = _run(tmp_path, source)
    assert code == 0, out
    return out.split('\n')


def test_the_statements_and_the_operators_of_vb_run(tmp_path):
    """M4: Dim, assignment (= and +=), If/ElseIf/Else, While, Exit, Return, Not/Mod/&, the sign - of a number."""
    assert _run_sample(tmp_path, 'stmt.vb') == ['55', '120', 'negzeropos', '1', '9', 'True', '4']


def test_the_loops_and_the_selection_of_vb_run(tmp_path):
    """M4: For (Step, down), Do While/Until, For Each, Select Case, Try/Catch/Finally, Continue, Exit For."""
    assert _run_sample(tmp_path, 'loops.vb') == ['15', '10 7 4 1 ', '33', 'abc', 'onefewmany', 'boom', 'done', '134']


def test_the_operators_Using_SyncLock_and_Const_of_vb_run(tmp_path):
    """M4: \\ Mod & <> And Or Xor AndAlso OrElse Is IsNot, -=, *=, \\=, a one-line If, Exit Sub, Using, SyncLock, Const."""
    assert _run_sample(tmp_path, 'ops.vb') == ['3', '1', 'ab1', 'True', 'False', 'True', 'False', 'True', 'True', '13', '20', 'True', 'False', '4',
                                               'positive', 'not positive', 'inside', 'disposed', 'locked', '3']


def test_the_casts_lambdas_and_arrays_of_vb_run(tmp_path):
    """M5: CType/DirectCast/TryCast, TypeOf Is/IsNot, GetType, If(a,b,c), If(a,b), AddressOf, lambda, New T() {..}."""
    assert _run_sample(tmp_path, 'expr.vb') == ['text', 'text', 'True', 'True', 'False', 'String', 'no', 'default', '42', '8', '3', '4']


def test_the_names_of_vb_are_looked_up_without_the_case(tmp_path):
    """M6: variables, fields, methods, types, namespaces and members are found with any case (the exact name first)."""
    assert _run_sample(tmp_path, 'nocase.vb') == ['5', '5', 'HELLO', '1']


def test_the_small_languages_lq_and_async_work_in_a_vb_file(tmp_path):
    """M7: `Imports Language x` chooses the languages of the file; their words are read without the case (the environment of vb)."""
    assert _run_sample(tmp_path, 'lang_lq.vb') == ['18']
    assert _run_sample(tmp_path, 'lang_async.vb') == ['42']
