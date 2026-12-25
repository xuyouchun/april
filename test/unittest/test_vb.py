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


HELLO = ('Imports Package System\r\nImports System\r\n\r\n\' a comment\r\nModule Program\r\n    <EntryPoint>\r\n    Sub Main()\r\n'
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


def test_the_small_languages_lq_async_lm_patterns_records_c_literals_dynamic_and_extensions_work_in_a_vb_file(tmp_path):
    """M7: `Imports Language x` chooses the languages of the file; their words are read without the case (the environment of vb)."""
    assert _run_sample(tmp_path, 'lang_lq.vb') == ['18']
    assert _run_sample(tmp_path, 'lang_async.vb') == ['42']
    # lm reads its own bar (`|`) between the stages, vb has no such token.
    assert _run_sample(tmp_path, 'lang_lm.vb') == ['20', '9', '7,8']
    # patterns: after Is, in a Switch expression (its own arrow `=>`) and in the labels of Select Case.
    assert _run_sample(tmp_path, 'lang_patterns.vb') == [
        'True', 'True', 'True', 'False', 'False', 'True', 'one,mid,big,other', 'case mid']
    # records: `block: end` of vb gives the end of a declaration (the end of the line, or the members and End Record).
    assert _run_sample(tmp_path, 'lang_records.vb') == ['7', 'ann:30', 'True']
    # c: the pointer type `Integer*`, `&x` (the & of c is read by c, the one of vb is the concatenation), `*p`, SizeOf.
    assert _run_sample(tmp_path, 'lang_c.vb') == ['7', '4']
    # literals: the interpolated string and the suffix u8.
    assert _run_sample(tmp_path, 'lang_literals.vb') == ['n is 7', '3']
    # dynamic, and extensions (`block: end`: the body ends with End Extension).
    assert _run_sample(tmp_path, 'lang_dynamic.vb') == ['ann:30']
    assert _run_sample(tmp_path, 'lang_extensions.vb') == ['abab', '3']


def test_an_array_is_indexed_with_parentheses_in_vb(tmp_path):
    """M5: a(i) reads, a(i) = x and a(i) += x write an element (ArrayHelper.Item, a reference); New T(n) {} (the bound is n, the length n + 1), New T(,) {{..}}, New T(n, m) {}."""
    assert _run_sample(tmp_path, 'array_index.vb') == ['15', '5,8', '2,13', '6,9']
    # the array is a member: Me.Items(i), obj.Items(i).
    assert _run_sample(tmp_path, 'array_index2.vb') == ['10', '3,4']


def test_select_case_has_ranges_and_comparisons_in_vb(tmp_path):
    """M5: Case 1 To 5, Case 6, 7, 10 To 20, Case Is >= 100, Case Is < 0 (a pattern of the label that tests the value of the Select)."""
    assert _run_sample(tmp_path, 'select_case.vb') == ['zero,low,mid,mid', 'huge,negative,other,low']


def test_dim_as_new_in_vb(tmp_path):
    """M5: Dim c As New Counter(5), Dim l As New List(Of Integer)() are Dim c = New ..."""
    assert _run_sample(tmp_path, 'dim_new.vb') == ['7,1']


def test_a_lambda_with_statements_in_vb(tmp_path):
    """M5: Function(x As Integer) ... End Function and Sub() ... End Sub that have several lines."""
    assert _run_sample(tmp_path, 'lambda_block.vb') == ['11', 'hi', 'there']


def test_members_without_access_are_public_in_vb(tmp_path):
    """M5: Sub New, Function and Property of a Class without Public are public (the fields are not)."""
    assert _run_sample(tmp_path, 'default_public.vb') == ['16,8']


def test_a_sub_that_has_no_statement_runs_in_vb(tmp_path):
    """M5: Sub Nothing1() / End Sub is a method that has an empty body (it was a method without a body: the call crashed)."""
    assert _run_sample(tmp_path, 'empty_sub.vb') == ['a']


def test_ranges_and_collections_work_in_a_vb_file(tmp_path):
    """M7: ranges (a(1..3), a(2..), a(^1), a(..^1): the symbols .. and ^ are read by the language) and collections (`index: paren`: a collection
    expression is written in braces, {1, ..a, 9}, {"x": 1})."""
    assert _run_sample(tmp_path, 'lang_ranges.vb') == ['2,20,3,50,4']
    assert _run_sample(tmp_path, 'lang_collections.vb') == ['3,5,2,9,6']


def test_inherits_and_implements_in_vb(tmp_path):
    """M5: Inherits Base, Implements IShape, and the clause Implements IShape.Area of a method (the names may differ: Function GetArea() Implements IShape.Area)."""
    assert _run_sample(tmp_path, 'implements.vb') == ['16,base', '12,12']


def test_a_method_implements_more_than_one_member_in_vb(tmp_path):
    """The clause Implements has a list: Function Get1() As Integer Implements IA.Value, IB.Value."""
    assert _run_sample(tmp_path, 'implements_multi.vb') == ['9,box3', '7,7']


def test_an_indexer_is_called_with_parentheses_in_vb(tmp_path):
    """M5: d("a") = 1, d("b") = d("a") + 4, l(0) = l(1) * 2 of a Dictionary and a List (the calls of get_Item and set_Item), also in a lambda."""
    assert _run_sample(tmp_path, 'indexer.vb') == ['13', '5,16,8', '12,5,10']


def test_power_in_vb(tmp_path):
    """M5: a ^ b is System.Math.Pow(a, b): -2 ^ 2 is -4, 2 ^ 3 ^ 2 goes from left to right, ^ binds closer than +."""
    assert _run_sample(tmp_path, 'power.vb') == ['8,9,-4,64,9']


def test_tuple_literal_in_vb(tmp_path):
    """M5: (1, "two") is a tuple (Item1, Item2); (3 + 4) * 2 is still a group."""
    assert _run_sample(tmp_path, 'tuple.vb') == ['1,two', '14']


def test_an_indexer_of_a_member_and_compound_assignment_in_vb(tmp_path):
    """M5: obj.d(k) and Me.d(k) of a field (read, =, +=), d(k) += v of a variable: get_Item / set_Item."""
    assert _run_sample(tmp_path, 'indexer_member.vb') == ['7,16,7,14', '23']


def test_new_from_and_with_initializers_in_vb(tmp_path):
    """M5: New List(Of Integer) From {1, 2, 3}, a dictionary From {{k, v}}, New Point With {.X = 3}, also after Dim x As."""
    assert _run_sample(tmp_path, 'new_init.vb') == ['3,3,2,34,5,y']


def test_ranges_collections_and_lm_share_the_dots_in_one_vb_file(tmp_path):
    """The dots `..` are one token for ranges, collections and lm: `For i In 0 .. 4 Par` (lm), a(1..3), (..2) (ranges), {0, ..s, 9} (collections)."""
    assert _run_sample(tmp_path, 'lang_dots.vb') == ['9,2,50,2,4']


def test_main_is_the_entry_point_when_nothing_is_marked_in_vb(tmp_path):
    """A Sub Main without <EntryPoint> is the entry point (the compiler gives the attribute to Main when no method has it)."""
    assert _run_sample(tmp_path, 'main_default.vb') == ['vb main']


def test_properties_with_set_and_auto_properties_in_vb(tmp_path):
    """M5: Property with Get/Set, auto properties (Property Age As Integer, = initial value, ReadOnly Property Id As Integer = 7)."""
    assert _run_sample(tmp_path, 'properties.vb') == ['bob,7,7,t']


def test_generic_constraints_and_generic_methods_in_vb(tmp_path):
    """M5: (Of T As IComparable(Of T)), (Of T As {Class, New}), Function F(Of T As ...)(...) (the where of cs)."""
    assert _run_sample(tmp_path, 'generic_constraints.vb') == ['True,4,9']


def test_namespace_new_with_a_dotted_type_and_fields_as_new_in_vb(tmp_path):
    """M5: Namespace ... End Namespace, New Shapes.Pt() (a dotted type), a field Public P As New Pt(), a field As New List(Of Integer) From {1, 2}."""
    assert _run_sample(tmp_path, 'namespace_new.vb') == ['3,3,2']


def test_null_conditional_member_call_and_index_in_vb(tmp_path):
    """M5: a?.Name, a?.Hello(), a?.Items(0) (a?.d(k) is (a?.d)?.get_Item(k)); on Nothing the result is Nothing."""
    assert _run_sample(tmp_path, 'null_conditional.vb') == ['n,hi,True,5,']


def test_with_statement_in_vb(tmp_path):
    """M5: With x ... End With: .Name = v, .Count += 2, .Items.Add(7), .Count = .Count + 1 and a With in a With."""
    assert _run_sample(tmp_path, 'with_statement.vb') == ['bob,10,2,inner,1']


def test_an_array_that_is_declared_by_its_bound_in_vb(tmp_path):
    """Dim a(4) As Integer is New Integer(4) {} (the length is the bound + 1), Dim m(1, 2) As Integer has two dimensions."""
    source = ('Imports Package System\r\nImports System\r\n\r\nModule Program\r\n    <EntryPoint>\r\n    Sub Main()\r\n'
              '        Dim a(4) As Integer\r\n        Dim m(1, 2) As Integer\r\n        a(4) = 9\r\n        m(1, 2) = 7\r\n'
              '        Console.WriteLine(a.Length & "," & a(4) & "," & m.Length & "," & m(1, 2))\r\n    End Sub\r\nEnd Module\r\n')
    out, code = _run(tmp_path, source)
    assert (out, code) == ('5,9,6,7', 0)


def test_a_one_line_if_has_an_else_in_vb(tmp_path):
    """If a Then b = 1 Else b = 2 , If a Then Return 1 Else Return 2 , If a Then Console.WriteLine(..) Else Console.WriteLine(..) ."""
    source = ('Imports Package System\r\nImports System\r\n\r\nModule Program\r\n    <EntryPoint>\r\n    Sub Main()\r\n'
              '        Dim x As Integer = 0\r\n        If x = 0 Then x = 5 Else x = 6\r\n        Console.WriteLine(x)\r\n'
              '        If x = 0 Then x = 5 Else x = 6\r\n        Console.WriteLine(x)\r\n'
              '        If x > 100 Then Console.WriteLine("big") Else Console.WriteLine("small")\r\n'
              '        If x = 6 Then Console.WriteLine("six")\r\n        Console.WriteLine(Pick(3) + Pick(-3))\r\n    End Sub\r\n\r\n'
              '    Function Pick(n As Integer) As Integer\r\n        If n > 0 Then Return 1 Else Return 2\r\n    End Function\r\nEnd Module\r\n')
    out, code = _run(tmp_path, source)
    assert (out.split('\n'), code) == (['5', '6', 'small', 'six', '3'], 0)


def test_the_first_1000_digits_of_pi_are_computed_in_vb(tmp_path):
    """math/pi_spigot.vb: the spigot algorithm, with Dim a(n) As Integer and one-line If ... Else; its output is the digits of math/pi_ramanujan.cs."""
    import re
    math_path = os.path.join(common.get_test_path(), 'math')
    expect = re.search(r'/\* EXPECT(.*?)\*/', open(os.path.join(math_path, 'pi_ramanujan.cs'), encoding='utf-8').read(), re.S).group(1).split()
    source = open(os.path.join(math_path, 'pi_spigot.vb'), encoding='utf-8', newline='').read()
    out, code = _run(tmp_path, source)
    assert code == 0, out
    assert out.split() == expect


def test_a_field_is_declared_by_its_bound_in_vb(tmp_path):
    """Public Cells(3) As Integer is Public Cells As Integer() = New Integer(3) {}; Table(1, 2) has two dimensions; Private works too."""
    source = ('Imports Package System\r\nImports System\r\n\r\nClass Grid\r\n    Public Cells(3) As Integer\r\n    Public Table(1, 2) As Integer\r\n'
              '    Private Names(1) As String\r\n    Public Function Fill() As Integer\r\n        Cells(3) = 8\r\n        Table(1, 2) = 5\r\n'
              '        Names(0) = "a"\r\n        Return Cells.Length + Table.Length + Cells(3) + Table(1, 2)\r\n    End Function\r\n'
              '    Public Function First() As String\r\n        Return Names(0)\r\n    End Function\r\nEnd Class\r\n\r\n'
              'Module Program\r\n    <EntryPoint>\r\n    Sub Main()\r\n        Dim g As Grid = New Grid()\r\n'
              '        Console.WriteLine(g.Fill() & "," & g.First())\r\n    End Sub\r\nEnd Module\r\n')
    out, code = _run(tmp_path, source)
    assert (out, code) == ('23,a', 0)


def test_a_one_line_if_can_have_a_statement_that_ends_by_itself_in_vb(tmp_path):
    """If a Then Dim y As Integer = 3 (the statement is not one of the inline ones) still works."""
    source = ('Imports Package System\r\nImports System\r\n\r\nModule Program\r\n    <EntryPoint>\r\n    Sub Main()\r\n'
              '        Dim x As Integer = 1\r\n        If x = 1 Then Dim y As Integer = 3\r\n        If x = 1 Then x = 5 Else x = 6\r\n'
              '        If x = 6 Then Console.WriteLine("six") Else Console.WriteLine("not six")\r\n    End Sub\r\nEnd Module\r\n')
    out, code = _run(tmp_path, source)
    assert (out, code) == ('not six', 0)


def test_the_first_1000_digits_of_pi_by_the_series_of_ramanujan_in_vb(tmp_path):
    """math/pi_ramanujan_series.vb: fixed point numbers with limbs, a Module without <EntryPoint> and Imports Package; the digits of math/pi_ramanujan.cs."""
    import re
    math_path = os.path.join(common.get_test_path(), 'math')
    expect = re.search(r'/\* EXPECT(.*?)\*/', open(os.path.join(math_path, 'pi_ramanujan.cs'), encoding='utf-8').read(), re.S).group(1).split()
    source = open(os.path.join(math_path, 'pi_ramanujan_series.vb'), encoding='utf-8', newline='').read()
    out, code = _run(tmp_path, source)
    assert code == 0, out
    assert out.split() == expect


def test_a_module_method_is_called_with_a_conversion_of_the_argument_in_vb(tmp_path):
    """A method of a Module is in the type once: Make(5) of Make(value As Long) is not a conflict of the method with itself; a & in the value of an assignment concatenates."""
    source = ('Imports System\r\n\r\nModule Program\r\n    Function Make(value As Long) As Long\r\n        Return value * 2\r\n    End Function\r\n\r\n'
              '    Sub Main()\r\n        Dim m As Long = Make(5)\r\n        Dim text As String = "x"\r\n        text = "0" & text\r\n'
              '        Console.WriteLine(m.ToString() & text)\r\n    End Sub\r\nEnd Module\r\n')
    out, code = _run(tmp_path, source)
    assert (out, code) == ('100x', 0)



def test_a_type_error_in_a_dim_is_told_and_does_not_crash(tmp_path):
    """The statement Dim was committed twice (its items twice): the second error was told at an element that was not there, and april crashed."""
    text = 'Imports Package System\r\nModule M\r\n    <EntryPoint>\r\n    Sub Main()\r\n        Dim x As Integer = "a"\r\n    End Sub\r\nEnd Module\r\n'
    out, code = _build(tmp_path, text)
    assert code == 1 and out.count('AP5302') == 1 and ':5:' in out


MIXED_PROJECT = ('<project><name>Mixed</name><type>console</type><languages>%s</languages>'
                 '<files><file><path>*.cs</path></file><file><path>*.vb</path></file></files></project>')

MIXED_CS = ('using System;\r\npublic static class Program\r\n{\r\n    [EntryPoint]\r\n    public static int Main(string[] args)\r\n    {\r\n'
            '        var box = new VbBox(41);\r\n        Console.WriteLine(box.Bump());\r\n        Console.WriteLine(CsHelper.Twice(21));\r\n        return 0;\r\n    }\r\n}\r\n'
            'public static class CsHelper { public static int Twice(int x) { return x * 2; } }\r\n')

MIXED_VB = ('Public Class VbBox\r\n    Private n As Integer\r\n    Public Sub New(ByVal start As Integer)\r\n        n = start\r\n    End Sub\r\n'
            '    Public Function Bump() As Integer\r\n        Return n + CsHelper.Twice(0) + 1\r\n    End Function\r\nEnd Class\r\n')


def test_a_project_has_files_of_cs_and_of_vb(tmp_path):
    """The files of a project are read by the language of their extension: cs and vb are two languages of the project, each file has the one of its
    extension (with the small languages of the project, which are before it), and the code of one calls the code of the other."""
    for languages in ('', '<language>csharp</language><language>vb</language><language>linq</language>'):
        directory = tmp_path / ('p' + str(len(languages)))
        directory.mkdir()
        (directory / 'Program.cs').write_bytes(MIXED_CS.encode('utf-8'))
        (directory / 'Box.vb').write_bytes(MIXED_VB.encode('utf-8'))
        (directory / 'Mixed.project').write_bytes((MIXED_PROJECT % languages).encode('utf-8'))

        r = subprocess.run([common.get_april_path(), 'run', str(directory / 'Mixed.project')], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors='replace', cwd=str(directory))
        assert (r.stdout.replace('\r', '').strip(), r.returncode) == ('42\n42', 0), r.stdout


def test_each_language_of_a_project_has_its_own_case(tmp_path):
    """The case of the names is the one of the language, not of the file or the project: vb finds `CsHelper.Twice` written as `cshelper.TWICE`, cs does
    not find `vbbox` for `VbBox`, in the same project."""
    def run(cs_text, vb_text):
        directory = tmp_path / ('p%d' % len(list(tmp_path.iterdir())))
        directory.mkdir()
        (directory / 'Program.cs').write_bytes(cs_text.encode('utf-8'))
        (directory / 'Box.vb').write_bytes(vb_text.encode('utf-8'))
        (directory / 'Mixed.project').write_bytes((MIXED_PROJECT % '').encode('utf-8'))
        r = subprocess.run([common.get_april_path(), 'run', str(directory / 'Mixed.project')], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors='replace', cwd=str(directory))
        return r.stdout.replace('\r', '').strip(), r.returncode

    # vb: the names of cs are found without the case.
    out, code = run(MIXED_CS, MIXED_VB.replace('CsHelper.Twice', 'cshelper.TWICE'))
    assert (out, code) == ('42\n42', 0), out

    # cs: the names of vb are found with the case only.
    out, code = run(MIXED_CS.replace('new VbBox', 'new vbbox'), MIXED_VB)
    assert code != 0 and 'vbbox' in out, out


BLOCK_CS = ('using System;\r\npublic static class Program\r\n{\r\n    [EntryPoint]\r\n    public static int Main(string[] args)\r\n    {\r\n'
            '        int x = 20;\r\n%s\r\n        return 0;\r\n    }\r\n}\r\n')


def _run_cs(tmp_path, text):
    path = tmp_path / 'block.cs'
    path.write_bytes(text.encode('utf-8'))
    r = subprocess.run([common.get_april_path(), 'run', str(path)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=str(tmp_path))
    return r.stdout.replace('\r', '').strip(), r.returncode


def test_vb_is_a_block_in_a_file_of_cs(tmp_path):
    """`<%vb ... %>` is statements of vb and ``vb ... is the longest expression of vb that can be read (the names are of the case of vb)."""
    # An expression: it ends where the longest expression ends, the code of cs goes on after it.
    out, code = _run_cs(tmp_path, BLOCK_CS % '        int y = ``vb (X + 2) * 3 - x;\r\n        Console.WriteLine(y);')
    assert (out, code) == ('46', 0), out

    out, code = _run_cs(tmp_path, BLOCK_CS % '        Console.WriteLine(``vb X * 2 + 2);')
    assert (out, code) == ('42', 0), out

    # Statements: many lines, and one line that has no end of line before `%>`.
    block = ('        <%vb\r\n        Dim z As Integer = X + 1\r\n        If Z > 5 Then\r\n            Console.WriteLine("big " & z)\r\n        End If\r\n        %>\r\n'
             '        <%vb Console.WriteLine("one") %>')
    out, code = _run_cs(tmp_path, BLOCK_CS % block)
    assert (out, code) == ('big 21\none', 0), out

    # The names of cs are looked up with the case again after the block.
    out, code = _run_cs(tmp_path, BLOCK_CS % '        <%vb Console.WriteLine(X) %>\r\n        Console.WriteLine(X);')
    assert code != 0 and 'X' in out, out

def test_cs_is_a_block_in_a_file_of_vb(tmp_path):
    """`<%cs ... %>` is statements of cs in a file of vb (the names of the block are of the case of cs, the code of vb goes on after it)."""
    head = 'Imports System\r\n\r\nPublic Module Program\r\n    <EntryPoint>\r\n    Public Function Main(args As String()) As Integer\r\n        Dim x As Integer = 20\r\n'
    tail = '        Return 0\r\n    End Function\r\nEnd Module\r\n'

    block = ('        <%cs\r\n        int y = x + 2;\r\n        for (int i = 0; i < 2; i++) { Console.WriteLine(y + i); }\r\n        %>\r\n'
             '        <%cs Console.WriteLine(x == 20 ? "yes" : "no"); %>\r\n'
             '        console.writeline(X)\r\n')
    out, code = _run(tmp_path, head + block + tail)
    assert (out, code) == ('22\n23\nyes\n20', 0), out

    # The names of vb are not looked up with the case of cs, and the names of cs are.
    out, code = _run(tmp_path, head + '        <%cs Console.writeline(x); %>\r\n' + tail)
    assert code != 0 and 'writeline' in out, out


def test_the_end_of_a_line_of_vb_is_nothing_for_the_other_languages_of_a_file(tmp_path):
    """`using language vb;` in a file of cs: vb reads the end of a line as a token (line_end), cs skips it, the code is read both ways (a fork) and the
    grammar tells: the lines of cs are not broken by the tokens of vb (docs/common-lexer.md)."""
    path = tmp_path / 'both.cs'
    path.write_bytes('using System;\nusing language vb;\n\nclass P\n{\n}\n\n'.encode('utf-8'))
    r = subprocess.run([common.get_april_path(), 'check', str(path)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=str(tmp_path))
    assert r.returncode == 0, r.stdout
