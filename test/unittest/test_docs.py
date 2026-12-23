#! /usr/bin/python

# The documents of the types and of the members (`/// <summary>`): the comments of the code that is compiled, the ones of a library (a resource of its assembly, or
# a file next to it: april build --doc embed|xml), the languages (--doc-lang, APRIL_DOC_LANG), and what the symbol query tells (the editors show it in the lists).

import json
import os
import re
import subprocess
import sys

import pytest

import common


def _april(args, cwd, env_extra=None):
    env = dict(os.environ)
    env.update(env_extra or {})
    return subprocess.run([common.get_april_path()] + args, cwd=str(cwd), env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          universal_newlines=True, errors='replace')


LIBRARY = """import System;
using System;

/// <summary>A box of things.</summary>
public class Box
{
    /// <summary>The size.</summary>
    public int Size;

    /// <summary>Doubles a number.</summary>
    /// <summary lang="zh">把数加倍。</summary>
    /// <param name="k">The number to double.</param>
    /// <returns>Twice <paramref name="k"/>; see <see cref="Size"/>.</returns>
    public int Twice(int k) { return k * 2; }

    /// Only a text: it is the summary.
    [Obsolete]
    public int Plain(int a, String s) { return a; }

    public int Silent() { return 0; }
}
"""

USER = """import System;
import Box;
using System;
using Box;

class P
{
    static void Main()
    {
        Box b = new Box();
        b.__april_complete__;
    }
}
"""


def _members(path, type_name):
    for line in open(str(path), encoding='utf8'):
        item = json.loads(line)
        if item.get('kind') == 'members' and (item.get('type') == type_name or item.get('type', '').endswith('.' + type_name)):
            return {i['name']: i for i in item['items']}

    return {}


def _symbols(sources, tmp_path, env_extra=None, args=()):
    out = tmp_path / 'symbols.json'
    if out.exists():
        out.unlink()

    env = {'APRIL_SYMBOLS': str(out)}
    env.update(env_extra or {})
    _april(['check'] + list(args) + [str(s) for s in sources], tmp_path, env)
    return out


def test_project_comments(tmp_path):
    """The comments of the code that is compiled: summary, params, returns; text is the summary; an attribute between is skipped; no comment, no document."""
    src = tmp_path / 'a.cs'
    src.write_text(LIBRARY + "\nclass P { static void Main() { Box b = new Box(); b.__april_complete__; } }\n", encoding='utf8')

    members = _members(_symbols([src], tmp_path), 'Box')
    assert members['Size']['doc'] == {'summary': 'The size.'}
    twice = members['Twice']['doc']
    assert twice['summary'] == 'Doubles a number.'
    assert twice['params'] == [['k', 'The number to double.']]
    assert twice['returns'] == 'Twice k; see Size.'
    assert members['Plain']['doc'] == {'summary': 'Only a text: it is the summary.'}
    assert 'doc' not in members['Silent']


def test_languages(tmp_path):
    """A part that says lang is read for that language (zh-CN reads zh); the other parts are the default language."""
    src = tmp_path / 'a.cs'
    src.write_text(LIBRARY + "\nclass P { static void Main() { Box b = new Box(); b.__april_complete__; } }\n", encoding='utf8')

    for tag in ('zh', 'zh-CN'):
        twice = _members(_symbols([src], tmp_path, {'APRIL_DOC_LANG': tag}), 'Box')['Twice']['doc']
        assert twice['summary'] == '把数加倍。'
        assert twice['returns'] == 'Twice k; see Size.'

    # The option is the same as the environment.
    twice = _members(_symbols([src], tmp_path, None, ['--doc-lang', 'zh']), 'Box')['Twice']['doc']
    assert twice['summary'] == '把数加倍。'

    twice = _members(_symbols([src], tmp_path, {'APRIL_DOC_LANG': 'fr'}), 'Box')['Twice']['doc']
    assert twice['summary'] == 'Doubles a number.'


def test_library_embed(tmp_path):
    """april build --doc embed: the documents are a resource of the assembly, and a program that uses the library gets them."""
    lib = tmp_path / 'lib'
    lib.mkdir()
    (lib / 'Box.cs').write_text(LIBRARY, encoding='utf8')
    out = tmp_path / 'out'
    out.mkdir()

    r = _april(['build', 'Box.cs', '--doc', 'embed', '-o', str(out)], lib)
    assert r.returncode == 0, r.stdout
    apl = out / 'Box.apl'
    data = apl.read_bytes()
    assert b'Box.xmldoc' in data and b'Box.xmldoc.zh' in data

    user = tmp_path / 'user.cs'
    user.write_text(USER, encoding='utf8')
    members = _members(_symbols([user, apl], tmp_path), 'Box')
    assert members['Twice']['doc']['summary'] == 'Doubles a number.'
    assert members['Twice']['doc']['params'] == [['k', 'The number to double.']]
    assert members['Plain']['doc']['summary'] == 'Only a text: it is the summary.'
    assert 'doc' not in members['Silent']

    members = _members(_symbols([user, apl], tmp_path, {'APRIL_DOC_LANG': 'zh-CN'}), 'Box')
    assert members['Twice']['doc']['summary'] == '把数加倍。'


def test_library_default_no_documents(tmp_path):
    """Without --doc nothing is written (the default is none)."""
    lib = tmp_path / 'lib'
    lib.mkdir()
    (lib / 'Box.cs').write_text(LIBRARY, encoding='utf8')
    out = tmp_path / 'out'
    out.mkdir()

    assert _april(['build', 'Box.cs', '-o', str(out)], lib).returncode == 0
    assert b'xmldoc' not in (out / 'Box.apl').read_bytes()
    assert not list(out.glob('*.xml'))

    user = tmp_path / 'user.cs'
    user.write_text(USER, encoding='utf8')
    members = _members(_symbols([user, out / 'Box.apl'], tmp_path), 'Box')
    assert 'Twice' in members and 'doc' not in members['Twice']


def test_library_xml_file(tmp_path):
    """april build --doc xml: a file next to the assembly (the default language), and one for each other language."""
    lib = tmp_path / 'lib'
    lib.mkdir()
    (lib / 'Box.cs').write_text(LIBRARY, encoding='utf8')
    out = tmp_path / 'out'
    out.mkdir()

    r = _april(['build', 'Box.cs', '--doc', 'xml', '-o', str(out)], lib)
    assert r.returncode == 0, r.stdout
    assert b'xmldoc' not in (out / 'Box.apl').read_bytes()

    text = (out / 'Box.xml').read_text(encoding='utf8')
    assert '<name>Box</name>' in text
    assert re.search(r'<member name="M:Box\.Box\.Twice\(System\.Int32\)">\s*<summary>Doubles a number\.</summary>\s*<param name="k">', text)
    assert 'T:Box.Box' in text and '<param name="k">The number to double.</param>' in text

    zh = (out / 'Box.zh.xml').read_text(encoding='utf8')
    assert '把数加倍。' in zh and 'Doubles' not in zh


def test_library_xml_file_is_read(tmp_path):
    """A program that uses a library gets the documents from the files next to the assembly (<name>.xml, <name>.<lang>.xml), as it does from the resource."""
    lib = tmp_path / 'lib'
    lib.mkdir()
    (lib / 'Box.cs').write_text(LIBRARY, encoding='utf8')
    out = tmp_path / 'out'
    out.mkdir()
    assert _april(['build', 'Box.cs', '--doc', 'xml', '-o', str(out)], lib).returncode == 0

    user = tmp_path / 'user.cs'
    user.write_text(USER, encoding='utf8')
    members = _members(_symbols([user, out / 'Box.apl'], tmp_path), 'Box')
    assert members['Twice']['doc']['summary'] == 'Doubles a number.'
    assert members['Twice']['doc']['params'] == [['k', 'The number to double.']]

    members = _members(_symbols([user, out / 'Box.apl'], tmp_path, {'APRIL_DOC_LANG': 'zh-CN'}), 'Box')
    assert members['Twice']['doc']['summary'] == '把数加倍。'

    # A translation that someone else wrote is a file next to it too.
    (out / 'Box.fr.xml').write_text('<doc><members><member name="M:Box.Box.Twice(System.Int32)"><summary>Double un nombre.</summary></member></members></doc>', encoding='utf8')
    members = _members(_symbols([user, out / 'Box.apl'], tmp_path, {'APRIL_DOC_LANG': 'fr'}), 'Box')
    assert members['Twice']['doc']['summary'] == 'Double un nombre.'
    assert members['Twice']['doc']['params'] == [['k', 'The number to double.']]


PROJECT = """<?xml version="1.0" encoding="utf-8" ?>
<project>
    <name>Box</name>
    <type>library</type>
    <doc>embed</doc>
    <docs>
        <doc><lang>fr</lang><path>fr.xml</path></doc>
    </docs>
    <files><file><path>Box.cs</path></file></files>
</project>
"""

FRENCH = """<doc><members>
<member name="M:Box.Box.Twice(System.Int32)"><summary>Double un nombre.</summary></member>
<member name="M:Box.Box.Gone()"><summary>Nothing has it.</summary></member>
</members></doc>
"""


def test_project_file_doc_and_translations(tmp_path):
    """<doc> in the project file chooses the mode; <docs> adds the files of the translations; a translation of a declaration that is not there is a warning."""
    lib = tmp_path / 'Box'    # (the assembly of a project is named after its directory, and the ids have the name)
    lib.mkdir()
    (lib / 'Box.cs').write_text(LIBRARY, encoding='utf8')
    (lib / 'Box.project').write_text(PROJECT, encoding='utf8')
    (lib / 'fr.xml').write_text(FRENCH, encoding='utf8')
    out = tmp_path / 'out'
    out.mkdir()

    r = _april(['build', 'Box.project', '-o', str(out)], lib)
    assert r.returncode == 0, r.stdout
    assert 'AP4041' in r.stdout and 'M:Box.Box.Gone()' in r.stdout and 'Twice' not in r.stdout

    data = (out / 'Box.apl').read_bytes()
    assert b'Box.xmldoc' in data and b'Box.xmldoc.fr' in data

    user = tmp_path / 'user.cs'
    user.write_text(USER, encoding='utf8')
    members = _members(_symbols([user, out / 'Box.apl'], tmp_path, {'APRIL_DOC_LANG': 'fr'}), 'Box')
    assert members['Twice']['doc']['summary'] == 'Double un nombre.'

    # The command line wins over the file.
    out2 = tmp_path / 'out2'
    out2.mkdir()
    assert _april(['build', 'Box.project', '--doc', 'none', '-o', str(out2)], lib).returncode == 0
    assert b'xmldoc' not in (out2 / 'Box.apl').read_bytes()


def test_types_and_params(tmp_path):
    """The list of the types carries their documents; a method tells its params (name, type, mode) for the help of a call."""
    src = tmp_path / 'a.cs'
    src.write_text(LIBRARY + "\nclass P { static void Main() { Box b = new Box(); b.__april_complete__; } }\n", encoding='utf8')
    out = _symbols([src], tmp_path)
    members = _members(out, 'Box')
    assert members['Plain']['parameters'] == [['a', 'Int32', ''], ['s', 'String', '']]
    assert members['Silent']['parameters'] == []
    assert 'parameters' not in members['Size']

    marker = tmp_path / 'b.cs'
    marker.write_text(LIBRARY + "\nclass P { static void Main() { Console.WriteLine(1); `\n } }\n", encoding='utf8')
    out = _symbols([marker], tmp_path)
    types = [json.loads(line) for line in open(str(out), encoding='utf8')]
    rows = [row for item in types if item.get('kind') == 'types' for row in item['items']]
    box = [row for row in rows if row[0] == 'Box'][0]
    assert box[4] == {'summary': 'A box of things.'}


def test_doc_option_is_checked(tmp_path):
    src = tmp_path / 'a.cs'
    src.write_text(LIBRARY, encoding='utf8')
    r = _april(['build', 'a.cs', '--doc', 'bogus', '-o', str(tmp_path)], tmp_path)
    assert r.returncode == 2 and '--doc' in r.stdout + ''


def _system_has_documents():
    path = os.path.join(os.path.dirname(common.get_april_path()), 'lib', 'System.apl')
    return os.path.isfile(path) and b'System.xmldoc' in open(path, 'rb').read()


@pytest.mark.skipif(not _system_has_documents(), reason='System.apl was not built with --doc embed')
def test_system_console(tmp_path):
    """The documents of System (built with --doc embed): the members of Console."""
    src = tmp_path / 'a.cs'
    src.write_text("import System;\nusing System;\nclass P { static void Main() { Console.__april_complete__; } }\n", encoding='utf8')

    members = _members(_symbols([src], tmp_path), 'Console')
    assert members['ReadLine']['doc']['summary'] == 'Reads a line of text from the standard input.'
    assert members['Out']['doc']['summary'].startswith('The standard output writer')
    assert members['SetOut']['doc']['params'][0][0] == 'writer'
