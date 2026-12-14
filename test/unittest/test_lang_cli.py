#! /usr/bin/python

import json
import os
import re
import subprocess
import pytest
import common


DIALECT = '''import System;
using System;

dialect Docs.Languages.DocsLang
{
    name "docs";
    alias "dc";
    info { author "Ann"; version "2.0"; description "A language that has documents."; }
    %s
    tokens { space skip = [ \\t\\r\\n]+ ; number = [0-9]+ ; }
    rule atom { number => number + "L" ; }
    root atom ;
}
'''

PROJECT = '''<?xml version="1.0" encoding="utf-8" ?>
<project>
    <name>Docs</name>
    <files> <file><path>*.dialect</path></file> </files>
    <resources>
        <resource><path>Docs.en.md</path><name>Docs.en.md</name></resource>
        <resource><path>Docs.zhcn.md</path><name>Docs.zhcn.md</name></resource>
    </resources>
</project>
'''

DOC_EN = '''<!-- the comment before the summary -->
# The language docs {#summary}

The language `docs` is a number
in a line.

## Syntax {#syntax}

```text
# this is not a heading
42
```

### Numbers {#numbers}

A number is digits.

## Examples {#examples}

One: `<%docs 1 %>`.
'''

DOC_ZH = '''# 语言 docs {#summary}

语言 `docs` 是一个数。

## 语法 {#syntax}

数是一串数字。
'''


def _run(*args, env=None, cwd=None):
    environment = dict(os.environ)
    environment.pop('LANG', None)
    environment.pop('LC_ALL', None)
    environment.pop('LANGUAGE', None)
    environment['APRIL_LANG'] = 'en'
    environment.update(env or {})

    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.PIPE, env=environment, cwd=cwd)
    return result.returncode, result.stdout.decode('utf-8', errors='replace').replace('\r\n', '\n'), result.stderr.decode('utf-8', errors='replace').replace('\r\n', '\n')


def _make(directory, doc_line, en=DOC_EN, zh=DOC_ZH):
    # The assembly has the name of the directory of the project.
    directory = directory / 'Docs'
    directory.mkdir(parents=True, exist_ok=True)
    (directory / 'docs.dialect').write_text(DIALECT % doc_line, encoding='utf-8')
    (directory / 'docs.project').write_text(PROJECT, encoding='utf-8')
    (directory / 'Docs.en.md').write_text(en, encoding='utf-8')
    (directory / 'Docs.zhcn.md').write_text(zh, encoding='utf-8')

    out = directory / 'out'
    out.mkdir(exist_ok=True)
    code, stdout, stderr = _run('build', str(directory / 'docs.project'), '-o', str(out))
    return code, stdout + stderr, str(out / 'Docs.apl')


@pytest.fixture(scope='module')
def lib(tmp_path_factory):
    code, output, path = _make(tmp_path_factory.mktemp('langdocs'), 'doc { en "Docs.en.md"; "zh-CN" "Docs.zhcn.md"; }')
    assert code == 0, output
    return path


class TestLangList:
    def test_list(self, lib):
        code, out, err = _run('lang', 'list', lib)
        assert code == 0, err

        lines = out.split('\n')
        assert lines[0].split() == ['NAME', 'ALIASES', 'SOURCE', 'SUMMARY']

        names = [line.split()[0] for line in lines[1:] if line]
        assert names == ['dialect', 'linq', 'loom', 'c', 'csharp', 'async', 'collections', 'dynamic', 'extensions', 'literals', 'patterns', 'ranges', 'records', 'docs']

        # The summary is the first paragraph of the document, in a line (the comment and the title are not in it).
        row = [line for line in lines if line.startswith('docs')][0]
        assert 'The language `docs` is a number in a line.' in row
        assert 'Docs' in row

    def test_list_in_another_language(self, lib):
        code, out, err = _run('lang', 'list', lib, env={'APRIL_LANG': 'zh_CN.UTF-8'})
        assert code == 0, err
        assert '语言 `docs` 是一个数。' in out

    def test_list_without_summary_takes_the_description(self, tmp_path):
        code, output, path = _make(tmp_path, '')
        assert code == 0, output

        code, out, err = _run('lang', 'list', path)
        assert code == 0, err
        assert 'A language that has documents.' in out

    def test_list_json(self, lib):
        code, out, err = _run('lang', 'list', lib, '--format', 'json')
        assert code == 0, err

        items = json.loads(out)
        docs = [item for item in items if item['name'] == 'docs'][0]
        assert docs['aliases'] == ['dc']
        assert docs['class'] == 'Docs.Languages.DocsLang'
        assert docs['source'] == 'Docs'
        assert docs['documents'] == ['en', 'zh-cn']
        assert docs['summary'].startswith('The language `docs`')

    def test_list_without_files_has_the_languages_of_the_compiler(self):
        code, out, err = _run('lang', 'list')
        assert code == 0, err
        assert [line.split()[0] for line in out.split('\n')[1:5]] == ['dialect', 'linq', 'loom', 'c']


class TestLangInfo:
    def test_info(self, lib):
        code, out, err = _run('lang', 'info', 'docs', lib)
        assert code == 0, err

        assert out.split('\n')[0] == 'docs'
        assert re.search(r'full name:\s+Docs\.Languages\.DocsLang', out)
        assert re.search(r'aliases:\s+dc', out)
        assert re.search(r'source:\s+Docs', out)
        assert re.search(r'author:\s+Ann', out)
        assert re.search(r'version:\s+2\.0', out)
        assert re.search(r'documents:\s+en, zh-cn', out)

        # Only the details: the text of the document is not shown.
        assert 'A number is digits' not in out

    @pytest.mark.parametrize('name', ['docs', 'dc', 'Docs.Languages.DocsLang'])
    def test_names(self, lib, name):
        code, out, err = _run('lang', 'info', name, lib)
        assert code == 0, err
        assert out.startswith('docs\n')

    def test_json(self, lib):
        code, out, err = _run('lang', 'info', 'dc', lib, '--format', 'json')
        assert code == 0, err

        info = json.loads(out)
        assert info['info']['author'] == 'Ann'
        assert info['documents'] == ['en', 'zh-cn']

    def test_builtin(self):
        # The name is `linq`, its alias `lq` is the short one (and the extension of its files); both tell it.
        for word in ('linq', 'lq'):
            code, out, err = _run('lang', 'info', word)
            assert code == 0, err
            assert out.startswith('linq\n')
            assert re.search(r'aliases:\s+lq', out)
            assert 'built-in' in out
            assert re.search(r'documents:\s+en, zh', out)

    def test_dialect_has_a_short_alias(self):
        for word in ('dialect', 'dl'):
            code, out, err = _run('lang', 'info', word)
            assert code == 0, err
            assert out.startswith('dialect\n')
            assert re.search(r'aliases:\s+dl', out)

    def test_unknown(self, lib):
        code, out, err = _run('lang', 'info', 'nothing', lib)
        assert code == 1
        assert "there is no language 'nothing'" in err
        assert 'docs' in err


class TestLangDocument:
    def test_default_is_the_language_of_the_system(self, lib):
        code, out, err = _run('lang', 'document', 'docs', lib)
        assert code == 0, err
        assert out.startswith('# The language docs\n')

        # The ids of the headings are for --section: they are not shown; nor is a comment of one line.
        assert '{#' not in out
        assert '<!--' not in out
        assert err == ''

        code, out, err = _run('lang', 'document', 'docs', lib, env={'APRIL_LANG': 'zh-CN'})
        assert out.startswith('# 语言 docs\n')

    @pytest.mark.parametrize('wish, first', [('zh', '# 语言 docs'), ('zh-cn', '# 语言 docs'), ('ZH_cn', '# 语言 docs'), ('en-US', '# The language docs'), ('en', '# The language docs')])
    def test_lang(self, lib, wish, first):
        code, out, err = _run('lang', 'document', 'docs', lib, '--lang', wish)
        assert code == 0, err
        assert out.startswith(first)
        assert err == ''

    def test_lang_that_is_not_there(self, lib):
        code, out, err = _run('lang', 'document', 'docs', lib, '--lang', 'fr')
        assert code == 0
        assert out.startswith('# The language docs')
        assert "no document in 'fr'" in err

    def test_section_by_id_and_by_title(self, lib):
        code, by_id, err = _run('lang', 'document', 'docs', lib, '--section', 'syntax')
        assert code == 0, err

        # The section has its sub sections; a `#` in a block of code is not a heading.
        assert by_id.startswith('## Syntax\n')
        assert '# this is not a heading' in by_id
        assert '### Numbers' in by_id
        assert 'A number is digits.' in by_id
        assert '## Examples' not in by_id

        code, by_title, err = _run('lang', 'document', 'docs', lib, '--section', 'Synt')
        assert by_title == by_id

        code, sub, err = _run('lang', 'document', 'docs', lib, '--section', 'numbers')
        assert sub == '### Numbers\n\nA number is digits.\n\n'

    def test_section_that_is_not_there(self, lib):
        code, out, err = _run('lang', 'document', 'docs', lib, '--section', 'nothing')
        assert code == 1
        assert "no section 'nothing'" in err
        assert 'syntax' in err

    def test_list(self, lib):
        code, out, err = _run('lang', 'document', 'docs', lib, '--list')
        assert code == 0, err

        assert out.split('\n')[0] == 'documents: en, zh-cn   (shown: en)'
        sections = [line.split() for line in out.split('\n')[2:] if line]
        assert [s[0] for s in sections] == ['summary', 'syntax', 'numbers', 'examples']

        code, out, err = _run('lang', 'document', 'docs', lib, '--list', '--format', 'json')
        data = json.loads(out)
        assert [s['id'] for s in data['sections']] == ['summary', 'syntax', 'numbers', 'examples']
        assert [s['level'] for s in data['sections']] == [1, 2, 3, 2]

    def test_json(self, lib):
        code, out, err = _run('lang', 'document', 'docs', lib, '--lang', 'zh', '--format', 'json', '--section', 'syntax')
        assert code == 0, err

        data = json.loads(out)
        assert data['culture'] == 'zh-cn'
        assert data['resource'] == 'Docs.zhcn.md'
        assert data['text'] == '## 语法\n\n数是一串数字。\n'

    def test_language_without_a_document(self, tmp_path):
        code, output, path = _make(tmp_path, '')
        assert code == 0, output

        code, out, err = _run('lang', 'document', 'docs', path)
        assert code == 1
        assert "has no document" in err

    def test_resource_that_is_not_there(self, tmp_path):
        code, output, path = _make(tmp_path, 'doc "Missing.md";')
        assert code == 0, output

        code, out, err = _run('lang', 'document', 'docs', path)
        assert code == 1
        assert 'Missing.md' in err

    def test_one_document_without_a_language(self, tmp_path):
        code, output, path = _make(tmp_path, 'doc "Docs.en.md";')
        assert code == 0, output

        for wish in ('en', 'zh'):
            code, out, err = _run('lang', 'document', 'docs', path, '--lang', wish)
            assert code == 0, err
            assert out.startswith('# The language docs')

        code, out, err = _run('lang', 'info', 'docs', path)
        assert re.search(r'documents:\s+-', out)


class TestLangCheck:
    def test_the_documents_are_there(self, lib):
        code, out, err = _run('lang', 'check', lib)
        assert code == 0, err
        assert re.search(r'^docs\s+ok\s+en, zh-cn$', out, re.M), out
        assert re.search(r'^linq\s+ok\s+en, zh$', out, re.M), out
        assert out.rstrip().endswith('0 errors, 0 warnings')

    def test_without_files_the_languages_of_the_compiler_and_the_libraries_are_checked(self):
        code, out, err = _run('lang', 'check')
        assert code == 0, out + err
        assert 'errors' in out and ' 0 errors' in out

    def test_a_resource_that_is_not_there_is_an_error(self, tmp_path):
        code, output, path = _make(tmp_path, 'doc "Missing.md";')
        assert code == 0, output

        code, out, err = _run('lang', 'check', path)
        assert code == 1
        assert re.search(r'^docs\s+ERROR', out, re.M), out
        assert "error: the document 'Missing.md' (no language) cannot be read" in out
        assert '1 errors' in out
        assert 'the check found 1 errors' in err

    def test_a_language_without_a_document_is_a_warning(self, tmp_path):
        code, output, path = _make(tmp_path, '')
        assert code == 0, output

        code, out, err = _run('lang', 'check', path)
        assert code == 0, err
        assert re.search(r'^docs\s+warning', out, re.M), out
        assert 'warning: declares no document' in out

    def test_a_document_without_a_summary_is_a_warning(self, tmp_path):
        code, output, path = _make(tmp_path, 'doc "Docs.en.md";', en='# Title\n\n## Section\n')
        assert code == 0, output

        code, out, err = _run('lang', 'check', path)
        assert code == 0, err
        assert 'has no summary' in out

    def test_json(self, tmp_path):
        code, output, path = _make(tmp_path, 'doc { en "Docs.en.md"; zh "Missing.md"; }')
        assert code == 0, output

        code, out, err = _run('lang', 'check', path, '--format', 'json')
        assert code == 1
        data = json.loads(out)
        assert data['errors'] == 1
        docs = [language for language in data['languages'] if language['name'] == 'docs'][0]
        assert docs['problems'][0]['level'] == 'error'
        assert 'Missing.md' in docs['problems'][0]['message']


class TestLangUsage:
    @pytest.mark.parametrize('args', [
        ['lang', 'nothing'],
        ['lang', 'info'],
        ['lang', 'document'],
        ['lang', 'list', '--format', 'xml'],
        ['lang', 'info', 'lq', '--section', 'x'],
        ['lang', 'document', 'lq', '--list', '--section', 'x'],
    ])
    def test_usage_errors(self, args):
        code, out, err = _run(*args)
        assert code == 2, (out, err)
        assert err.startswith('ERROR:')

    def test_help(self):
        code, out, err = _run('lang', '--help')
        assert code == 0
        assert '--section' in out and '--lang' in out

        code, out, err = _run('help')
        assert re.search(r'^\s+lang\s', out, re.M)


class TestDialectDoc:
    """The block `doc` of a .dialect file (docs/dialect.md)."""

    @pytest.mark.parametrize('doc_line, message', [
        ('doc { en "A.md"; en "B.md"; }', "the document of the language 'en' is told twice"),
        ('doc "A.md"; doc "B.md";', 'doc is told twice'),
        ('doc { "e n" "A.md"; }', 'the language of a document is a culture'),
        ('doc { en ""; }', 'the name of the resource of a document is not empty'),
        ('doc { en "A;B.md"; }', 'the name of the resource of a document is not empty'),
        ('doc { en "A=B.md"; }', 'the name of the resource of a document is not empty'),
    ])
    def test_errors(self, tmp_path, doc_line, message):
        (tmp_path / 'bad.dialect').write_text(DIALECT % doc_line, encoding='utf-8')
        code, out, err = _run('build', str(tmp_path / 'bad.dialect'), '-o', str(tmp_path))
        assert code == 1, out + err
        assert message in re.sub(r'\x1b\[[0-9;]*m', '', out + err)


BASE_DIALECT = '''import System;
using System;

dialect Base.Languages.BaseLang
{
    name "basel";
    tokens base csharp;
    rule atom { name => name + "L" ; }
    root atom ;
}
'''


@pytest.fixture(scope='module')
def block_libs(tmp_path_factory):
    """Two libraries: `docs` (a lexicon of its own: it has numbers) and `basel` (the lexicon of C#)."""
    directory = tmp_path_factory.mktemp('langblocks')
    result = {}

    code, output, path = _make(directory, '')
    assert code == 0, output
    result['docs'] = path

    base = directory / 'Base'
    base.mkdir()
    (base / 'base.dialect').write_text(BASE_DIALECT, encoding='utf-8')
    (base / 'base.project').write_text('<?xml version="1.0" encoding="utf-8" ?>\n<project><name>Base</name><files><file><path>*.dialect</path></file></files></project>\n', encoding='utf-8')
    (base / 'out').mkdir()

    code, out, err = _run('build', str(base / 'base.project'), '-o', str(base / 'out'))
    assert code == 0, out + err
    result['base'] = str(base / 'out' / 'Base.apl')
    return result


class TestLangBlocks:
    """translate, eval and tokens (docs/lang-command.md): the compiler is asked what it makes of a block."""

    def test_translate(self, block_libs):
        code, out, err = _run('lang', 'translate', 'docs', '42', block_libs['docs'])
        assert code == 0, err
        assert out == '42L\n'

    def test_translate_by_alias_and_file(self, block_libs, tmp_path):
        source = tmp_path / 'code.txt'
        source.write_text('7', encoding='utf-8')

        code, out, err = _run('lang', 'translate', 'dc', '--file', str(source), block_libs['docs'])
        assert code == 0, err
        assert out == '7L\n'

    def test_translate_from_the_standard_input(self, block_libs):
        result = subprocess.run((common.get_april_path(), 'lang', 'translate', 'docs', '--file', '-', block_libs['docs']),
                                input=b'8', stdout=subprocess.PIPE, stderr=subprocess.PIPE)
        assert result.returncode == 0, result.stderr
        assert result.stdout.decode().replace('\r\n', '\n') == '8L\n'

    def test_translate_an_error_of_the_code(self, block_libs):
        code, out, err = _run('lang', 'translate', 'docs', '4 5', block_libs['docs'])
        assert code == 1
        assert 'unexpected token "5"' in out + err

    def test_translate_code_that_the_lexicon_cannot_read(self, block_libs):
        # The compiler goes on after the error with a token that has no kind: it did crash.
        code, out, err = _run('lang', 'translate', 'docs', 'x', block_libs['docs'])
        assert code == 1, (out, err)
        assert 'AP0006' in out + err

    def test_eval(self, block_libs):
        code, out, err = _run('lang', 'eval', 'docs', '42', block_libs['docs'])
        assert code == 0, out + err
        assert out.strip() == '42'

    def test_eval_with_the_code_before_the_block(self, block_libs):
        code, out, err = _run('lang', 'eval', 'docs', '--with', 'Console.WriteLine("before");', '42', block_libs['docs'])
        assert code == 0, out + err
        assert out.split() == ['before', '42']

    def test_translate_with_a_variable(self, block_libs):
        code, out, err = _run('lang', 'translate', 'docs', '--with', 'Int32 x = 1;', '5', block_libs['docs'])
        assert code == 0, out + err
        assert out == '5L\n'

    def test_tokens_of_a_lexicon(self, block_libs):
        code, out, err = _run('lang', 'tokens', 'docs', '12 345', block_libs['docs'])
        assert code == 0, err
        assert out.split('\n')[:2] == ["number '12' 1:1", "number '345' 1:4"]

    def test_tokens_have_the_line_and_the_column(self, block_libs):
        code, out, err = _run('lang', 'tokens', 'docs', '1\n23', block_libs['docs'])
        assert code == 0, err
        assert "'1' 1:1" in out and "'23' 2:1" in out

    def test_tokens_of_a_language_that_reads_csharp(self, block_libs):
        code, out, err = _run('lang', 'tokens', 'basel', 'abc', block_libs['base'])
        assert code == 0, err
        assert "'abc' 1:1" in out

    def test_unknown_language(self, block_libs):
        code, out, err = _run('lang', 'translate', 'nothing', '1', block_libs['docs'])
        assert code == 1
        assert "there is no language 'nothing'" in err

    def test_languages_of_the_compiler(self):
        code, out, err = _run('lang', 'translate', 'lq', 'x')
        assert code == 1
        assert 'language of the compiler' in err

    @pytest.mark.parametrize('args', [
        ['lang', 'translate', 'docs'],
        ['lang', 'eval', 'docs'],
        ['lang', 'tokens'],
        ['lang', 'tokens', 'docs', '1', '--statement'],
        ['lang', 'tokens', 'docs', '1', '--with', 'x'],
        ['lang', 'info', 'docs', '--file', 'x'],
        ['lang', 'list', '--statement'],
        ['lang', 'translate', 'docs', '--file', 'missing-file.txt'],
    ])
    def test_usage_errors(self, args):
        code, out, err = _run(*args)
        assert code == 2, (out, err)
        assert err.startswith('ERROR:')

    def test_the_probe_is_removed(self, block_libs):
        import tempfile
        before = {name for name in os.listdir(tempfile.gettempdir()) if name.startswith('april-lang-')}
        _run('lang', 'translate', 'docs', '1', block_libs['docs'])
        _run('lang', 'eval', 'docs', '1', block_libs['docs'])
        after = {name for name in os.listdir(tempfile.gettempdir()) if name.startswith('april-lang-')}
        assert after <= before


class TestLangNew:
    """`april lang new`: the files of a new language (docs/lang-command.md)."""

    @pytest.fixture(scope='class')
    @classmethod
    def made(cls, tmp_path_factory):
        directory = tmp_path_factory.mktemp('langnew')
        code, out, err = _run('lang', 'new', 'Tools.Calc', '--dir', str(directory))
        assert code == 0, err

        project = directory / 'Tools'
        build = directory / 'build'
        code, out, err = _run('build', str(project / 'Tools.project'), '-o', str(build))
        assert code == 0, out + err

        return directory, project, str(build / 'Tools.apl'), out

    def test_files(self, made):
        directory, project, library, _ = made
        names = sorted(path.relative_to(project).as_posix() for path in project.rglob('*') if path.is_file())
        assert names == ['Calc.dialect', 'Tools.project', 'doc/Calc.en.md', 'doc/Calc.zh.md', 'test/Calc.cs']

    def test_the_output_tells_what_to_do_next(self, tmp_path):
        code, out, err = _run('lang', 'new', 'Tools.Calc', '--dir', str(tmp_path))
        assert code == 0, err
        assert out.count('\n') >= 8
        assert 'april build' in out and 'april run' in out and 'april lang document calc' in out

    def test_the_test_program_runs(self, made):
        directory, project, library, _ = made
        code, out, err = _run('run', '--interpret', str(project / 'test' / 'Calc.cs'), library)
        assert code == 0, out + err

        expect = re.search(r'/\* EXPECT\n\n(.*?)\n\n\*/', (project / 'test' / 'Calc.cs').read_text(encoding='utf-8'), re.S).group(1)
        assert out.strip().replace('\r', '') == expect

    def test_the_language_is_listed_with_its_documents(self, made):
        directory, project, library, _ = made

        code, out, err = _run('lang', 'list', library)
        assert code == 0, err
        row = [line for line in out.split('\n') if line.startswith('calc')][0]
        assert 'is a small language for arithmetic' in row
        assert '<!--' not in row

        code, out, err = _run('lang', 'document', 'calc', library, '--list')
        assert code == 0, err
        ids = [line.split()[0] for line in out.split('\n')[2:] if line]
        assert ids == ['summary', 'quickstart', 'syntax', 'values', 'literals', 'operators', 'indexing', 'statements', 'functions', 'host', 'examples', 'errors', 'limits']

        code, out, err = _run('lang', 'document', 'calc', library, '--lang', 'zh', '--section', 'operators')
        assert code == 0, err
        assert out.startswith('## 运算符')

    def test_the_documents_examples_are_right(self, made):
        import lang_docs

        directory, project, library, _ = made
        for name in ('Calc.en.md', 'Calc.zh.md'):
            examples, outputs, error = lang_docs.run(str(project / 'doc' / name), library, common.get_april_path(), dict(os.environ))
            assert outputs is not None, error
            assert len(examples) == 2
            assert [lang_docs.expected_of(e) for e in examples] == outputs

    def test_the_language_works(self, made):
        directory, project, library, _ = made
        code, out, err = _run('lang', 'eval', 'calc', '(1 + 2) * 7', library)
        assert code == 0, out + err
        assert out.strip() == '21'

        code, out, err = _run('lang', 'translate', 'calc', '7 / 0', library)
        assert code == 1
        assert 'division by zero' in out + err

    def test_a_file_that_is_there_is_not_written_again(self, tmp_path):
        assert _run('lang', 'new', 'Tools.Calc', '--dir', str(tmp_path))[0] == 0

        marker = tmp_path / 'Tools' / 'Calc.dialect'
        marker.write_text('mine', encoding='utf-8')

        code, out, err = _run('lang', 'new', 'Tools.Calc', '--dir', str(tmp_path))
        assert code == 1
        assert 'is there' in err and '--force' in err
        assert marker.read_text(encoding='utf-8') == 'mine'

        code, out, err = _run('lang', 'new', 'Tools.Calc', '--dir', str(tmp_path), '--force')
        assert code == 0, err
        assert marker.read_text(encoding='utf-8') != 'mine'

    def test_name_of_the_language(self, tmp_path):
        code, out, err = _run('lang', 'new', 'Fancy.Language.MyCalc', '--name', 'fancy', '--dir', str(tmp_path))
        assert code == 0, err

        text = (tmp_path / 'Fancy.Language' / 'MyCalc.dialect').read_text(encoding='utf-8')
        assert 'name "fancy";' in text
        assert 'dialect Fancy.Language.MyCalc' in text

        code, out, err = _run('lang', 'new', 'MyCalc', '--dir', str(tmp_path))
        assert code == 0, err
        assert 'name "mycalc";' in (tmp_path / 'MyCalc' / 'MyCalc.dialect').read_text(encoding='utf-8')

    @pytest.mark.parametrize('args, message', [
        (['Tools..Calc'], 'is not Namespace.Class'),
        (['1Calc'], 'is not Namespace.Class'),
        (['Tools.Ca-lc'], 'is not Namespace.Class'),
        (['Tools.C4'], None),
        (['Tools.X1', '--name', 'Bad'], 'lowercase letters'),
        (['Tools._1'], 'tell one with --name'),
    ])
    def test_names_that_are_wrong(self, tmp_path, args, message):
        code, out, err = _run('lang', 'new', *args, '--dir', str(tmp_path))
        if message is None:
            assert code == 0, err
        else:
            assert code == 1
            assert message in err

    @pytest.mark.parametrize('args', [
        ['lang', 'new'],
        ['lang', 'new', 'A.B', 'extra'],
        ['lang', 'list', '--dir', 'x'],
        ['lang', 'info', 'lq', '--force'],
    ])
    def test_usage_errors(self, args):
        code, out, err = _run(*args)
        assert code == 2, (out, err)
        assert err.startswith('ERROR:')


class TestLangNewCsharp:
    """`april lang new --kind csharp`: the language is a class of April that derives from Language."""

    @pytest.fixture(scope='class')
    @classmethod
    def made(cls, tmp_path_factory):
        directory = tmp_path_factory.mktemp('langnewcs')
        code, out, err = _run('lang', 'new', 'Tools.Calc', '--kind', 'csharp', '--dir', str(directory))
        assert code == 0, err

        project = directory / 'Tools'
        build = directory / 'build'
        code, out, err = _run('build', str(project / 'Tools.project'), '-o', str(build))
        assert code == 0, out + err

        return directory, project, str(build / 'Tools.apl')

    def test_files(self, made):
        directory, project, _ = made
        names = sorted(path.relative_to(project).as_posix() for path in project.rglob('*') if path.is_file() and 'build' not in path.parts)
        assert names == ['Calc.cs', 'Tools.project', 'doc/Calc.en.md', 'doc/Calc.zh.md', 'test/CalcTest.cs']

    def test_the_test_program_runs(self, made):
        directory, project, library = made
        code, out, err = _run('run', '--interpret', str(project / 'test' / 'CalcTest.cs'), library)
        assert code == 0, out + err
        assert out.split() == ['7', '2', '42']

    def test_the_language_has_its_documents_and_is_checked(self, made):
        directory, project, library = made

        code, out, err = _run('lang', 'check', library)
        assert code == 0, out + err
        assert re.search(r'^calc\s+ok\s+en, zh$', out, re.M), out

        code, out, err = _run('lang', 'document', 'calc', library, '--lang', 'zh', '--section', 'operators')
        assert code == 0, err
        assert out.startswith('## 运算符')

    def test_the_language_works(self, made):
        directory, project, library = made
        code, out, err = _run('lang', 'eval', 'calc', '(1 + 2) * 7', library)
        assert code == 0, out + err
        assert out.strip() == '21'

        code, out, err = _run('lang', 'translate', 'calc', '7 / 0', library)
        assert code == 1
        assert 'division by zero' in out + err

    def test_the_documents_examples_are_right(self, made):
        import lang_docs

        directory, project, library = made
        for name in ('Calc.en.md', 'Calc.zh.md'):
            examples, outputs, error = lang_docs.run(str(project / 'doc' / name), library, common.get_april_path(), dict(os.environ))
            assert outputs is not None, error
            assert [lang_docs.expected_of(e) for e in examples] == outputs

    def test_the_kind_that_is_wrong(self, tmp_path):
        code, out, err = _run('lang', 'new', 'Tools.Calc', '--kind', 'python', '--dir', str(tmp_path))
        assert code == 1
        assert 'dialect or csharp' in err

    def test_kind_is_only_for_new(self):
        code, out, err = _run('lang', 'list', '--kind', 'csharp')
        assert code == 2
