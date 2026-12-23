#! /usr/bin/python

import json
import os
import re
import subprocess
import pytest
import common


DIRECTORY = os.path.join(common.get_test_path(), 'language_embed')


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


@pytest.fixture(scope='module')
def libs(tmp_path_factory):
    """The libraries of the languages that are written in April, built once."""
    directory = tmp_path_factory.mktemp('languages')

    result = {}
    for name in ('lib', 'lib_dup'):
        out = directory / name
        out.mkdir()

        code, output = _april('build', name + '.cs', '-o', str(out))
        assert code == 0, output
        result[name] = str(out / (name + '.apl'))

    return result


def _compile(libs_used, program, tmp_path):
    return _april('build', program + '.cs', *libs_used, '-o', str(tmp_path))


class TestLanguageEmbed:
    """The code of a language that is written in April is found in the code of C#: its names are those of the class (the name, the
    aliases, the full name), the code is read with its lexicon, analyzed with its pattern, and translated by the language to C#."""

    @pytest.mark.parametrize('program', ['ok_calc', 'block_calc', 'alias_calc', 'fullname_calc', 'words'])
    def test_language_is_translated(self, libs, program, tmp_path):
        # ``calc, <%calc ... %>, the alias ``cc, the full name ``Calc, and ``Words.Words (the lexer of C#).
        code, output = _compile([libs['lib']], program, tmp_path)
        assert code == 0, output
        assert 'error AP' not in output, output

    def test_run(self, libs):
        code, output = _april('run', '--interpret', 'run_languages.cs', libs['lib'])
        assert code == 0, output
        assert output.split() == ['20', '14', '9000000000', 'hello', 'world', '6', '(7)'], output

    def test_error_of_the_translation(self, libs, tmp_path):
        code, output = _compile([libs['lib']], 'div_zero', tmp_path)
        assert code == 1, output
        assert re.search(r'error AP0034: division by zero\s+\S*div_zero\.cs:8:', output), output

    def test_syntax_error_of_the_pattern(self, libs, tmp_path):
        code, output = _compile([libs['lib']], 'bad_syntax', tmp_path)
        assert code == 1, output
        assert re.search(r'error AP0003: expected "number"\s+\S*bad_syntax\.cs:8:37', output), output

    def test_char_that_the_lexicon_cannot_read(self, libs, tmp_path):
        code, output = _compile([libs['lib']], 'bad_char', tmp_path)
        assert code == 1, output
        assert re.search(r'error AP0002: unexpected token "\$"', output), output
        assert re.search(r'bad_char\.cs:8:36', output), output

    def test_unknown_without_the_library(self, tmp_path):
        code, output = _compile([], 'no_lib', tmp_path)
        assert code == 1, output
        assert 'error AP0030: unknown embedded language "calc"' in output, output

    def test_languages_that_are_built_in_have_a_full_name(self, tmp_path):
        code, output = _compile([], 'builtin_full', tmp_path)
        assert code == 0, output

    def test_name_used_twice(self, libs, tmp_path):
        code, output = _compile([libs['lib'], libs['lib_dup']], 'ok_calc', tmp_path)
        assert code == 1, output
        assert 'the name "calc" is used by another language' in output, output


class TestUsingLang:
    """`using lang xx = Full.Name;` at the head of a file: the file calls the language `xx`, and the name and the aliases of the language are not
    its names in the file any more (the full name is)."""

    @pytest.mark.parametrize('program', ['using_lang_xx', 'using_lang_full'])
    def test_names_that_are_valid(self, libs, program, tmp_path):
        code, output = _compile([libs['lib']], program, tmp_path)
        assert code == 0, output
        assert 'error AP' not in output, output

    @pytest.mark.parametrize('program, name', [
        ('using_lang_old_name',     'calc'),
        ('using_lang_old_alias',    'cc'),
        ('using_lang_builtin_old',  'lq'),
    ])
    def test_names_that_are_not_valid_any_more(self, libs, program, name, tmp_path):
        code, output = _compile([libs['lib']], program, tmp_path)
        assert code == 1, output
        assert 'error AP0030: unknown embedded language "%s"' % name in output, output

    def test_built_in_language(self, tmp_path):
        code, output = _compile([], 'using_lang_builtin', tmp_path)
        assert code == 0, output

    @pytest.mark.parametrize('program, message', [
        ('using_lang_bad_name', 'using lang: the name "Xx" is not right'),
        ('using_lang_unknown',  'using lang: the language "Nothing.Here" is not known'),
    ])
    def test_wrong_directive(self, libs, program, message, tmp_path):
        code, output = _compile([libs['lib']], program, tmp_path)
        assert code == 1, output
        assert message in output, output

    def test_alias_of_a_namespace_that_is_named_lang(self, tmp_path):
        code, output = _april('run', '--interpret', 'using_lang_namespace_alias.cs')
        assert code == 0, output
        assert output.strip() == '7', output


class TestCompletion:
    """What can be written at a place of the code (april check, APRIL_SYMBOLS): the grammar of the language that has the place tells the tokens and the rules, and a language
    of April can add and take away (Language.AdjustCompletion)."""

    def test_expected_of_a_language_of_april(self, tmp_path):
        out = tmp_path / 'lib'
        out.mkdir()
        code, output = _april('build', 'lib_complete.cs', '-o', str(out))
        assert code == 0, output

        symbols = tmp_path / 'use.symbols'
        env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
        subprocess.run((common.get_april_path(), 'check', 'use_complete.cs', str(out / 'lib_complete.apl')), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=DIRECTORY, env=env)

        line = [l for l in symbols.read_text(encoding='utf-8').splitlines() if '"kind":"expected"' in l][0]
        assert '"lang":"calcx"' in line, line
        assert '{"text":"number","kind":"class"}' in line, line
        assert '{"text":"sqrt","kind":"token"}' in line and '{"text":"function","kind":"rule"}' in line, line
        assert '{"text":"(","kind":"token"}' not in line, line
        assert '"as":' in line, line   # the rules of the pattern carry [complete: ...]

    def test_expected_of_csharp(self, tmp_path):
        source = tmp_path / 'a.cs'
        source.write_text('class A { int x __april_complete__; }', encoding='utf-8')
        symbols = tmp_path / 'a.symbols'
        env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
        subprocess.run((common.get_april_path(), 'check', str(source)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT, env=env)

        line = [l for l in symbols.read_text(encoding='utf-8').splitlines() if '"kind":"expected"' in l][0]
        assert '"lang":"cs"' in line, line
        for token in ('=', ';', '('):
            assert '{"text":"%s","kind":"token"}' % token in line, line

    def test_expected_where_a_name_is_taken(self, tmp_path):
        # The start of a statement takes a name, so the name __april_complete__ tells nothing there; the sign ` is taken nowhere, and what the grammar takes in its place shows.
        source = tmp_path / 'a.cs'
        source.write_text('class A { void F() { int a = 1; ` } }', encoding='utf-8')
        symbols = tmp_path / 'a.symbols'
        env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
        subprocess.run((common.get_april_path(), 'check', str(source)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT, env=env)

        line = [l for l in symbols.read_text(encoding='utf-8').splitlines() if '"kind":"expected"' in l][0]
        for token in ('if', 'for', 'return', 'int'):
            assert '{"text":"%s","kind":"token"}' % token in line, line

        # The rules that are wider than the language (the modifiers of a typedef in a body) are accepted and not offered: [hide: ...] in text.src.
        for token in ('abstract', 'override', 'virtual', 'sealed', 'public', 'volatile'):
            assert '{"text":"%s","kind":"token"}' % token not in line, token

    def test_hidden_words_of_the_place_of_a_member(self, tmp_path):
        # In a class a modifier is offered, in the accessors of a property only the access ones.
        def expected(code):
            source = tmp_path / 'b.cs'
            source.write_text(code, encoding='utf-8')
            symbols = tmp_path / 'b.symbols'
            if symbols.exists():
                symbols.unlink()
            env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
            subprocess.run((common.get_april_path(), 'check', str(source)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT, env=env)
            return [l for l in symbols.read_text(encoding='utf-8').splitlines() if '"kind":"expected"' in l][0]

        member = expected('class A { ` }')
        assert '{"text":"abstract","kind":"token"}' in member, member
        accessor = expected('class A { int P { ` } }')
        assert '{"text":"get","kind":"token"}' in accessor and '{"text":"private","kind":"token"}' in accessor, accessor
        assert '{"text":"abstract","kind":"token"}' not in accessor, accessor

    def test_a_pattern_with_hide_marks_is_read(self, tmp_path):
        # A word that is hidden is still taken by the grammar.
        source = tmp_path / 'c.cs'
        source.write_text('class A { void F() { typedef I = int; } }', encoding='utf-8')
        completed = subprocess.run((common.get_april_path(), 'check', str(source)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors='replace')
        assert completed.returncode == 0, completed.stdout


class TestLanguagesOfAFile:
    """The languages that a file can name (<%x ... %>, using language x): april check writes a line `languages` for each file (APRIL_SYMBOLS)."""

    def _languages(self, tmp_path, source, *extra):
        file = tmp_path / 'a.cs'
        file.write_text(source, encoding='utf-8')
        symbols = tmp_path / 'a.symbols'
        env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
        subprocess.run((common.get_april_path(), 'check', str(file)) + extra, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=DIRECTORY, env=env)
        lines = [l for l in symbols.read_text(encoding='utf-8').splitlines() if '"kind":"languages"' in l]
        assert len(lines) == 1, lines
        return json.loads(lines[0])

    def test_the_registered_languages_with_all_their_names(self, tmp_path):
        o = self._languages(tmp_path, 'import System; using System; class P { }')
        items = {item['name']: item for item in o['items']}
        assert items['lq']['aliases'] == ['linq'] and 'System.Compiler.Languages.Linq' in items['lq']['full'], items['lq']
        assert 'block' not in items['lq'] and 'cs' in items and 'rec' in items and 'dialect' in items      # every language can be a block
        assert 'modern' in o['packages']
        assert o['given'] == [] and o['hidden'] == []
        assert 'sci' not in items and 'science' not in items      # its assembly is not referenced

    def test_the_namespaces_that_the_file_can_name(self, tmp_path):
        # `using x`: the editors complete the namespaces, one part at a time.
        file = tmp_path / 'a.cs'
        file.write_text('class P { }', encoding='utf-8')      # no import, no using: System is imported by every file
        symbols = tmp_path / 'a.symbols'
        env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
        subprocess.run((common.get_april_path(), 'check', str(file)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=DIRECTORY, env=env)
        lines = [json.loads(l) for l in symbols.read_text(encoding='utf-8').splitlines() if '"kind":"namespaces"' in l]
        assert len(lines) == 1, lines
        items = lines[0]['items']
        assert 'System' in items and 'System.Collections' in items and 'System.Linq' in items, items

    def test_the_words_that_the_grammars_took_as_keywords(self, tmp_path):
        # The editors paint exactly the words that the grammars took as keywords: `get`, `value` and `where` are names where the grammar takes names.
        file = tmp_path / 'a.cs'
        file.write_text('using language linq;\nclass P {\n    int get = 1;\n    int Q { get; set; }\n    void M(List<int> items) {\n'
                        '        var value = 2;\n        var r = from it in items where it > value select it;\n    }\n}\n', encoding='utf-8')
        symbols = tmp_path / 'a.symbols'
        env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
        subprocess.run((common.get_april_path(), 'check', str(file)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=DIRECTORY, env=env)
        lines = [json.loads(l) for l in symbols.read_text(encoding='utf-8').splitlines() if '"kind":"keywords"' in l]
        assert len(lines) == 1, lines
        text = file.read_text(encoding='utf-8').split('\n')
        words = sorted((line, text[line - 1][col - 1:col - 1 + length]) for line, col, length in lines[0]['items'])
        assert (1, 'language') in words and (4, 'get') in words and (4, 'set') in words and (7, 'where') in words and (7, 'select') in words, words
        assert (3, 'get') not in words and (6, 'value') not in words and (7, 'value') not in words, words

    def test_a_file_with_a_syntax_error_is_analyzed_too(self, tmp_path):
        # The types of the lines that are right are known (the editors paint them), and the line of the error is told once.
        file = tmp_path / 'a.cs'
        file.write_text('using System.Collections;\nclass P {\n    void M() {\n        List<int> items = new List<int>();\n'
                        '        var r = from it in items where it > 1 select it;\n    }\n}\n', encoding='utf-8')
        symbols = tmp_path / 'a.symbols'
        env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
        r = subprocess.run((common.get_april_path(), 'check', str(file)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors='replace', cwd=DIRECTORY, env=env)
        assert r.stdout.count('* error') == 1 and 'AP0009' in r.stdout, r.stdout
        uses = [json.loads(l) for l in symbols.read_text(encoding='utf-8').splitlines() if l.startswith('{"file"')]
        assert [u for u in uses if u['kind'] == 'type' and u['line'] == 4], uses

    def test_a_vb_file_is_told_the_language_it_needs(self, tmp_path):
        # Every language of a file is tried with the others: vb is told `Imports Language lq`.
        file = tmp_path / 'a.vb'
        file.write_text('Imports System\nModule M\n  Sub Main()\n    Dim xs As Integer() = New Integer() {1, 2}\n'
                        '    Dim q = From x In xs Where x > 1 Select x\n  End Sub\nEnd Module\n', encoding='utf-8')
        r = subprocess.run((common.get_april_path(), 'check', str(file)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors='replace', cwd=DIRECTORY)
        assert r.stdout.count('* error') == 1 and 'AP0009' in r.stdout and 'add `Imports Language lq`' in r.stdout, r.stdout

    def test_the_hint_is_told_where_the_word_is_said_again(self, tmp_path):
        # Two linq lines: the hint is in both (the word in a string or after a dot is not one of them).
        file = tmp_path / 'a.cs'
        file.write_text('using System.Collections;\nclass P {\n    void M() {\n        List<int> items = new List<int>();\n'
                        '        var a = from it in items where it > 1 select it;\n        string s = "from";\n'
                        '        var b = from it in items where it > 2 select it;\n    }\n}\n', encoding='utf-8')
        r = subprocess.run((common.get_april_path(), 'check', str(file)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors='replace', cwd=DIRECTORY)
        assert r.stdout.count('* error') == 2 and r.stdout.count('AP0009') == 2, r.stdout
        assert 'a.cs:5:' in r.stdout and 'a.cs:7:' in r.stdout, r.stdout

    def test_the_words_of_the_language_that_is_missing_are_pending(self, tmp_path):
        # The words that only the missing language reads as keywords are told apart (the editors paint them dimmer), and the fix says where the language is written.
        file = tmp_path / 'a.cs'
        file.write_text('using System.Collections;\nclass P {\n    void M() {\n        List<int> items = new List<int>();\n'
                        '        var a = from it in items where it > 1 select it;\n    }\n}\n', encoding='utf-8')
        symbols = tmp_path / 'a.symbols'
        env = dict(os.environ, APRIL_SYMBOLS=str(symbols))
        subprocess.run((common.get_april_path(), 'check', str(file)), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=DIRECTORY, env=env)
        lines = [json.loads(l) for l in symbols.read_text(encoding='utf-8').splitlines() if l.startswith('{"kind"')]
        keywords = [l for l in lines if l['kind'] == 'keywords'][0]
        assert [e[2] for e in keywords['pending'] if e[0] == 5] == [4, 2, 5, 6], keywords
        assert [e for e in keywords['items'] if e[0] == 5 and e[1] >= 18] == [], keywords
        assert [e[1] for e in keywords['items'] if e[0] == 5] == [9], keywords      # `var` is a keyword of the file
        fixes = [l for l in lines if l['kind'] == 'fixes'][0]['items']
        assert len(fixes) == 1 and fixes[0]['line'] == 5 and fixes[0]['insertLine'] == 2, fixes
        assert fixes[0]['options'] == [{'title': 'using language lq;', 'text': 'using language lq;'}], fixes

    def test_the_names_that_the_file_gives(self, tmp_path):
        o = self._languages(tmp_path, 'import System; using System; using language qq = System.Compiler.Languages.Linq; class P { }')
        assert o['given'] == [{'name': 'qq', 'language': 'lq'}], o['given']
        assert sorted(o['hidden']) == ['linq', 'lq'], o['hidden']

    def test_a_language_of_a_library_is_there_when_it_is_referenced(self, tmp_path):
        out = tmp_path / 'lib'
        out.mkdir()
        code, output = _april('build', 'lib_complete.cs', '-o', str(out))
        assert code == 0, output

        without = self._languages(tmp_path, 'class P { }')
        assert 'calcx' not in [item['name'] for item in without['items']]

        o = self._languages(tmp_path, 'class P { }', str(out / 'lib_complete.apl'))
        item = [item for item in o['items'] if item['name'] == 'calcx'][0]


class TestTolerance:
    """A word that a [hide: ...] mark names is accepted, and it does not win when another rule takes the same code (before the order of the rules and of the languages)."""

    def test_the_hidden_word_does_not_win(self, tmp_path):
        out = tmp_path / 'lib'
        out.mkdir()
        code, output = _april('build', 'lib_tolerance.cs', '-o', str(out))
        assert code == 0, output

        code, output = _april('run', '--interpret', 'use_tolerance.cs', str(out / 'lib_tolerance.apl'))
        assert code == 0, output
        assert output.strip() == 'second', output
