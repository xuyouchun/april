#! /usr/bin/python

import os
import re
import subprocess
import pytest
import common


SOURCE = 'using System;\nclass P { static void Main() { Console.WriteLine("值=中文😀"); } }\n'

ENCODINGS = {
    'utf8_bom': b'\xef\xbb\xbf' + SOURCE.encode('utf-8'),
    'utf8_nobom': SOURCE.encode('utf-8'),
    'utf16le': b'\xff\xfe' + SOURCE.encode('utf-16-le'),
    'utf16be': b'\xfe\xff' + SOURCE.encode('utf-16-be'),
    'utf32le': b'\xff\xfe\0\0' + SOURCE.encode('utf-32-le'),
    'utf32be': b'\0\0\xfe\xff' + SOURCE.encode('utf-32-be'),
}


def _run(directory, name, data):
    path = os.path.join(str(directory), name + '.cs')
    with open(path, 'wb') as f:
        f.write(data)
    result = subprocess.run([common.get_april_path(), 'run', '--interpret', path], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            timeout=180)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout.decode('utf-8', errors='replace')).replace('\r', '').strip('\n')


class TestSourceEncoding:
    """The compiler reads a source by its byte order mark (UTF-8, UTF-16, UTF-32); a file without one is UTF-8."""

    @pytest.mark.parametrize('name', sorted(ENCODINGS))
    def test_encodings(self, tmp_path, name):
        code, output = _run(tmp_path, name, ENCODINGS[name])
        assert code == 0, output
        assert output == '值=中文😀'

    def test_invalid_utf8_warns(self, tmp_path):
        code, output = _run(tmp_path, 'gbk', SOURCE.replace('😀', '').encode('gbk'))
        assert 'warning AP4010' in output
        assert 'not valid UTF-8' in output


READER = """using System;
using System.IO;
class P { static void Main(String[] args) {
    Console.WriteLine(File.ReadAllText(args[0]));
    Console.WriteLine(File.ReadAllLines(args[0]).Length);
} }
"""


class TestRuntimeEncoding:
    """File.ReadAllText and ReadAllLines read UTF-16 and UTF-32 (little endian) files by their byte order mark."""

    @pytest.mark.parametrize('name', ['utf8_bom', 'utf8_nobom', 'utf16le', 'utf16be', 'utf32le'])
    def test_read_text(self, tmp_path, name):
        reader = tmp_path / 'reader.cs'
        reader.write_text(READER)
        data = tmp_path / 'data.txt'
        data.write_bytes(ENCODINGS[name])
        result = subprocess.run([common.get_april_path(), 'run', '--interpret', str(reader), '--', str(data)], stdout=subprocess.PIPE,
                                stderr=subprocess.STDOUT, timeout=180)
        output = result.stdout.decode('utf-8', errors='replace').replace('\r', '')
        assert '值=中文😀' in output, output
        assert output.rstrip().endswith('2'), output


CS_IDENTS = """using System;
namespace 命名空间 {
class 类型 { public Int32 数值 = 3; public Int32 加(Int32 变量1, Int32 b) { return 变量1 + b + 数值; }
  public String Ünï { get; set; } = "ü"; }
class P { static void Main() { var 对象 = new 类型(); Int32 𠀀x = 4; Console.WriteLine(对象.加(1, 2) + 𠀀x + " " + 对象.Ünï + @对象.数值); } }
}
"""

VB_IDENTS = """Imports System
Module 模块
    Class 类型
        Public 数值 As Integer = 3
        Public Function 加(变量 As Integer) As Integer
            Return 变量 + 数值
        End Function
    End Class
    Sub Main()
        Dim 对象 As New 类型()
        Dim 𠀀x As Integer = 4
        Console.WriteLine(对象.加(1) + 𠀀x)
        Console.WriteLine(对象.加(2) + éa)
    End Sub
    Dim ÉA As Integer = 1
End Module
"""


class TestUnicodeIdentifiers:
    """Identifiers may be letters of any language (Unicode letters, marks, digits, the supplementary planes); VB compares them without the case."""

    @pytest.mark.parametrize('mode', ['interpret', 'native'])
    def test_csharp(self, tmp_path, mode):
        path = tmp_path / 'ids.cs'
        path.write_bytes(b'\xef\xbb\xbf' + CS_IDENTS.encode('utf-8'))
        args = [common.get_april_path(), 'run'] + (['--interpret'] if mode == 'interpret' else []) + [str(path)]
        result = subprocess.run(args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=300)
        output = result.stdout.decode('utf-8', errors='replace').replace('\r', '').strip()
        assert output == '10 ü3', output

    @pytest.mark.parametrize('mode', ['interpret', 'native'])
    def test_visual_basic(self, tmp_path, mode):
        path = tmp_path / 'ids.vb'
        path.write_bytes(b'\xef\xbb\xbf' + VB_IDENTS.encode('utf-8'))
        args = [common.get_april_path(), 'run'] + (['--interpret'] if mode == 'interpret' else []) + [str(path)]
        result = subprocess.run(args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=300)
        output = result.stdout.decode('utf-8', errors='replace').replace('\r', '').strip()
        assert output == '8\n6', output

    def test_res_names(self):
        result = subprocess.run([common.get_april_path(), 'lang', 'translate', 'res', 'resources A { 标题 string "你好" }'],
                                stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=120)
        output = result.stdout.decode('utf-8', errors='replace')
        assert 'public static String 标题' in output, output
