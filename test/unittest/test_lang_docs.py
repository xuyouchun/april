#! /usr/bin/python
"""The documents of the languages (docs/lang-command.md): the examples of them are run, and the documents of the languages have the same examples and the same sections."""

import os
import re
import subprocess

import pytest
import common
import lang_docs


DOC_DIRECTORY = os.path.join(common.get_root_path(), 'core_lib', 'System.ScientificComputing', 'Language', 'doc')
DOCUMENTS = ['Scientific.en.md', 'Scientific.zh.md']


@pytest.fixture(scope='module')
def library(tmp_path_factory):
    """System.ScientificComputing.apl, made from core_lib/System.ScientificComputing."""
    out = tmp_path_factory.mktemp('scidocs')
    solution = os.path.join(common.get_root_path(), 'core_lib', 'System.ScientificComputing', 'ScientificComputing.solution')

    r = subprocess.run([common.get_april_path(), 'build', solution, '-o', str(out)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace')
    assert r.returncode == 0, r.stdout

    return str(out / 'System.ScientificComputing.apl')


def _path(name):
    return os.path.join(DOC_DIRECTORY, name)


def _plain(code):
    """The code of an example without its comments (they are in the language of the document)."""
    lines = []
    for line in code:
        line = re.sub(r'//.*$', '', line)
        line = re.sub(r'#.*$', '', line)
        if line.strip():
            lines.append(line.rstrip())

    return lines


def _sections(path):
    return [(m.group(1), m.group(2)) for m in (re.match(r'^(#+) .*\{#([\w-]+)\}\s*$', line) for line in lang_docs.read_lines(path)) if m]


@pytest.mark.parametrize('name', DOCUMENTS)
def test_the_examples_give_their_output(library, name):
    env = dict(os.environ)
    examples, outputs, error = lang_docs.run(_path(name), library, common.get_april_path(), env)
    assert outputs is not None, error
    assert len(examples) >= 20

    wrong = [(e.line, lang_docs.expected_of(e), o) for e, o in zip(examples, outputs) if lang_docs.expected_of(e) != o]
    assert not wrong, wrong


def test_the_languages_have_the_same_examples():
    en = lang_docs.examples_of(lang_docs.read_lines(_path('Scientific.en.md')))
    zh = lang_docs.examples_of(lang_docs.read_lines(_path('Scientific.zh.md')))

    assert len(en) == len(zh)
    for a, b in zip(en, zh):
        assert _plain(a.code) == _plain(b.code), (a.line, b.line)
        assert lang_docs.expected_of(a) == lang_docs.expected_of(b), (a.line, b.line)


def test_the_languages_have_the_same_sections():
    en, zh = _sections(_path('Scientific.en.md')), _sections(_path('Scientific.zh.md'))

    assert en == zh
    ids = [i for _, i in en]
    assert len(ids) == len(set(ids))

    # The sections that every document of a language has (docs/lang-command.md).
    for needed in ('summary', 'quickstart', 'syntax', 'values', 'literals', 'operators', 'indexing', 'statements', 'functions', 'host', 'examples', 'errors', 'limits'):
        assert needed in ids


def test_the_document_is_shown(library):
    """april lang document: the text of the resource, the summary of list, the sections."""
    environment = dict(os.environ)
    environment['APRIL_LANG'] = 'en'

    def run(*args):
        r = subprocess.run((common.get_april_path(), 'lang') + args, stdout=subprocess.PIPE, stderr=subprocess.PIPE, env=environment)
        return r.returncode, r.stdout.decode('utf-8').replace('\r\n', '\n'), r.stderr.decode('utf-8')

    code, out, err = run('list', library)
    assert code == 0, err
    row = [line for line in out.split('\n') if line.startswith('science')][0]
    assert 'numbers, vectors and matrices' in row.lower()

    code, out, err = run('document', 'sci', library, '--section', 'indexing')
    assert code == 0, err
    assert out.startswith('## Indexing\n')
    assert '### Logical indexes' in out and '### Assignments' in out
    assert '## Statements' not in out

    code, out, err = run('document', 'sci', library, '--lang', 'zh', '--section', 'indexing')
    assert code == 0, err
    assert out.startswith('## 下标\n')


# The documents of the languages of the compiler: resources of System.apl (core_lib/System/System.project).
BUILTIN_DIRECTORY = os.path.join(common.get_root_path(), 'core_lib', 'System', 'Compiler', 'Languages', 'doc')
LANGUAGE_DOCS = ['CSharp', 'Async', 'Collections', 'Dynamic', 'Extensions', 'Literals', 'Patterns', 'Ranges', 'Records']
# VisualBasic: its examples are blocks `vb`, which the runner of the documents does not run (the programs of vb are tested in test_vb.py).
BUILTIN = ['Linq', 'Loom', 'C', 'Dialect', 'VisualBasic'] + LANGUAGE_DOCS
BUILTIN_WORDS = {'Linq': 'linq', 'Loom': 'loom', 'C': 'c', 'Dialect': 'dialect', 'CSharp': 'csharp', 'Async': 'async', 'Collections': 'collections',
                 'Dynamic': 'dynamic', 'Extensions': 'extensions', 'Literals': 'literals', 'Patterns': 'patterns', 'Ranges': 'ranges', 'Records': 'records',
                 'VisualBasic': 'visualbasic'}
BUILTIN_SECTIONS = ('summary', 'quickstart', 'syntax', 'host', 'examples', 'errors', 'limits')


def _builtin(name, culture):
    return os.path.join(BUILTIN_DIRECTORY, '%s.%s.md' % (name, culture))


def _dialect_blocks(path):
    """The files of the blocks ```dialect of a document (a block is a whole file)."""
    text = '\n'.join(lang_docs.read_lines(path))
    return re.findall(r'```dialect\n(.*?)```', text, re.S)


@pytest.mark.parametrize('culture', ['en', 'zh'])
@pytest.mark.parametrize('name', ['Linq', 'Loom', 'C'] + LANGUAGE_DOCS)
def test_the_examples_of_a_language_of_the_compiler_give_their_output(name, culture):
    path = _builtin(name, culture)
    examples, outputs, error = lang_docs.run(path, '', common.get_april_path(), dict(os.environ))
    assert outputs is not None, error
    assert len(examples) >= 5

    wrong = [(e.line, lang_docs.expected_of(e), o) for e, o in zip(examples, outputs) if lang_docs.expected_of(e) != o]
    assert not wrong, wrong


@pytest.mark.parametrize('name', BUILTIN)
def test_the_documents_of_a_language_of_the_compiler_are_the_same(name):
    en, zh = _builtin(name, 'en'), _builtin(name, 'zh')

    # The same sections, with the ids that every document has.
    sections_en, sections_zh = _sections(en), _sections(zh)
    assert sections_en == sections_zh
    ids = [i for _, i in sections_en]
    assert len(ids) == len(set(ids))
    for needed in BUILTIN_SECTIONS:
        assert needed in ids

    # The same examples (the comments of them differ), and the same files of dialects.
    a, b = lang_docs.examples_of(lang_docs.read_lines(en)), lang_docs.examples_of(lang_docs.read_lines(zh))
    assert len(a) == len(b)
    for x, y in zip(a, b):
        assert _plain(x.code) == _plain(y.code), (x.line, y.line)
        assert lang_docs.expected_of(x) == lang_docs.expected_of(y)

    # The same declarations of the examples (the blocks ```members and ```types).
    for kind in ('members', 'types'):
        assert [_plain(x) for x in lang_docs.members_of(lang_docs.read_lines(en), kind)] == [_plain(x) for x in lang_docs.members_of(lang_docs.read_lines(zh), kind)]

    assert [_plain(block.split('\n')) for block in _dialect_blocks(en)] == [_plain(block.split('\n')) for block in _dialect_blocks(zh)]


@pytest.mark.parametrize('culture', ['en', 'zh'])
def test_the_dialects_of_the_document_of_dialect_build(tmp_path, culture):
    blocks = _dialect_blocks(_builtin('Dialect', culture))
    assert len(blocks) >= 3

    for k, block in enumerate(blocks):
        source = tmp_path / ('d%d.dialect' % k)
        out = tmp_path / ('out%d' % k)
        source.write_text(block, encoding='utf-8')

        r = subprocess.run([common.get_april_path(), 'build', str(source), '-o', str(out)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors='replace')
        assert r.returncode == 0, (k, r.stdout)


def test_the_documents_of_the_languages_of_the_compiler_are_shown():
    """april lang document: the resources of System.apl, with no file."""
    environment = dict(os.environ)
    environment['APRIL_LANG'] = 'en'

    def run(*args):
        r = subprocess.run((common.get_april_path(), 'lang') + args, stdout=subprocess.PIPE, stderr=subprocess.PIPE, env=environment)
        return r.returncode, r.stdout.decode('utf-8').replace('\r\n', '\n'), r.stderr.decode('utf-8')

    for name, word in BUILTIN_WORDS.items():
        code, out, err = run('document', word, '--section', 'quickstart')
        assert code == 0, (word, err)
        assert out.startswith('## Quick start\n'), (word, out[:40])

        code, out, err = run('document', word, '--lang', 'zh', '--section', 'quickstart')
        assert code == 0, (word, err)
        assert out.startswith('## 快速开始\n'), (word, out[:40])

    # By the alias too, and in the list.
    code, out, err = run('document', 'lq', '--list')
    assert code == 0, err
    assert 'documents: en, zh' in out

    code, out, err = run('list')
    assert code == 0, err
    rows = {line.split()[0]: line for line in out.split('\n')[1:] if line}
    # The summary is the short line that the language gives, not the first paragraph of its document.
    assert 'Queries over collections' in rows['linq']
    assert 'Parallel pipelines' in rows['loom']
    assert 'C code in a block of C#' in rows['c']
    assert 'language that makes languages' in rows['dialect']
    assert 'System.Compiler.Languages.VisualBasic' in rows['visualbasic'] and ' vb ' in rows['visualbasic']
