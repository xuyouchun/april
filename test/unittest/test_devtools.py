#! /usr/bin/python

import os
import re
import subprocess

import pytest
import common


def _devtools_path():
    return os.path.join(common.get_root_path(), "devtools")


def _build(solution, out, system):
    r = subprocess.run([common.get_april_path(), "build", solution] + system + ["-o", str(out)], stdout=subprocess.PIPE,
                       stderr=subprocess.STDOUT, universal_newlines=True, errors="replace")
    assert r.returncode == 0, r.stdout


@pytest.fixture(scope="module")
def libraries(tmp_path_factory):
    """The .apl files of devtools/common/Common.solution and devtools/ide/Ide.solution (the last has the first ones too): the second set is given to the
    programs, with System.Drawing.apl and System.Forms.apl."""
    system = [os.path.join(common.get_root_path(), "bin", "lib", "System.Drawing.apl"), os.path.join(common.get_root_path(), "bin", "lib", "System.Forms.apl"),
              os.path.join(common.get_root_path(), "bin", "lib", "System.Resources.apl")]

    _build(os.path.join(_devtools_path(), "common", "Common.solution"), tmp_path_factory.mktemp("common"), system)

    out = tmp_path_factory.mktemp("ide")
    _build(os.path.join(_devtools_path(), "ide", "Ide.solution"), out, system)

    return sorted(str(out / f) for f in os.listdir(str(out)) if f.endswith(".apl") and f != "April.Ide.apl") + system


def _tests_path():
    return os.path.join(common.get_test_path(), "devtools")


def _cases():
    return sorted(f for f in os.listdir(_tests_path()) if f.endswith(".cs"))


def _expect(path):
    lines, inside = [], False

    with open(path, "r", encoding="utf-8") as f:
        for line in f:
            if re.match(r"\s*/\*\s*EXPECT", line):
                inside = True
            elif inside and re.match(r"\s*\*/", line):
                break
            elif inside:
                lines.append(line.rstrip("\r\n"))

    assert inside, "no EXPECT block in " + path
    return "\n".join(lines).strip("\n")


_DEMO_LANGUAGE = """import System;
import April.DevTools.Languages;
using System;
using April.DevTools.Languages;
using System.Compiler.Languages;

[Language("demo", Support = "DemoSupport")]
public class Demo : Language
{
    public override String GetPattern() => "root = expr ;";
    public override String Translate(ParseTree tree, LanguageContext context) => "1";
}

public class DemoSupport : LanguageSupport
{
    public DemoSupport() : base("demo")
    {
        Extensions = new string[] { ".demo" };
        AddKeywords("foo bar");
    }
}
"""


_DEMO_PLUGIN = """import System;
import April.Ide.Api;
using System;
using April.Ide.Api;

public class DemoPlugin : IdePlugin
{
    public override String Name => "demo";

    public override void Start(IIdeHost host)
    {
        host.AddCommand("demo.hello", "Hello", () => { host.ShowMessage("hello from the plugin, api " + host.ApiVersion); });
    }
}
"""


class TestDevTools:
    """devtools: the programs of test/unittest/devtools run against the libraries built from the solutions (null backend, built-in font)."""

    @pytest.fixture(params=_cases())
    def code_file(self, request):
        return request.param

    def test_devtools(self, code_file, libraries, tmp_path):
        path = os.path.join(_tests_path(), code_file)
        command = [common.get_april_path(), "run", "--interpret", path] + libraries

        # The programs run in the interpreter, in the process of the compiler: the analysis of april is made with the process of april here (the analysis in the process is
        # tested by test_session, in a program that has no other assemblies).
        env = dict(os.environ, APRIL_EXE=common.get_april_path(), APRIL_IDE_PROCESS="1")
        # (the programs make their folders in the current folder: it is a folder of the test, not the one of the sources)
        r = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=300, env=env, cwd=str(tmp_path))
        assert r.returncode == 0, r.stdout[-4000:]

        result = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout).replace("\r", "").strip("\n")
        assert result == _expect(path), result


    def test_external_language_support(self, libraries, tmp_path):
        """A language written in April tells the IDE what it needs (LanguageAttribute.Support, april lang list --format json, ExternalLanguages)."""
        source = tmp_path / "Demo.cs"
        source.write_text(_DEMO_LANGUAGE)
        out = tmp_path / "out"
        r = subprocess.run([common.get_april_path(), "build", str(source)] + libraries + ["-o", str(out) + os.sep], stdout=subprocess.PIPE,
                           stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=300)
        assert r.returncode == 0, r.stdout[-4000:]
        demo = str(out / "Demo.apl")
        assert os.path.exists(demo), r.stdout

        loader = os.path.join(_tests_path(), "external", "loader.cs")
        env = dict(os.environ, APRIL_EXE=common.get_april_path(), APRIL_IDE_PROCESS="1")
        r = subprocess.run([common.get_april_path(), "run", "--interpret", loader] + libraries + ["--", demo] + libraries, stdout=subprocess.PIPE,
                           stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=300, env=env)
        assert r.returncode == 0, r.stdout[-4000:]
        lines = r.stdout.replace("\r", "").split("\n")[:4]
        # (the supports of the form and res languages are loaded too when the designer is built in bin/devtools)
        assert lines[1].startswith("loaded ") and int(lines[1][7:]) >= 1, r.stdout
        assert [lines[0]] + lines[2:] == ["before True", "demo True False", "demo"], r.stdout

    def test_plugin(self, libraries, tmp_path):
        """A plugin is an apl in the folder of the plugins with a file `.plugin`: the IDE loads it and gives it the host (PluginService, April.Ide.Api)."""
        source = tmp_path / "DemoPlugin.cs"
        source.write_text(_DEMO_PLUGIN)
        plugins = tmp_path / "plugins"
        plugins.mkdir()
        r = subprocess.run([common.get_april_path(), "build", str(source)] + libraries + ["-o", str(plugins) + os.sep], stdout=subprocess.PIPE,
                           stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=300)
        assert r.returncode == 0, r.stdout[-4000:]
        assert os.path.exists(str(plugins / "DemoPlugin.apl")), r.stdout
        (plugins / "demo.plugin").write_text("DemoPlugin.apl:DemoPlugin\n")

        loader = os.path.join(_tests_path(), "external", "plugin_loader.cs")
        env = dict(os.environ, APRIL_EXE=common.get_april_path(), APRIL_IDE_PROCESS="1")
        r = subprocess.run([common.get_april_path(), "run", "--interpret", loader] + libraries + ["--", str(plugins)], stdout=subprocess.PIPE,
                           stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=300, env=env, cwd=str(tmp_path))
        assert r.returncode == 0, r.stdout[-4000:]
        assert r.stdout.replace("\r", "").strip("\n").split("\n") == ["before 0 True", "loaded 1 demo", "command Hello", "message [hello from the plugin, api 1]"], r.stdout

    def test_session(self):
        """april_session_run: the compiler in the process of the program, one analysis after the other (errors, symbols, members)."""
        path = os.path.join(_tests_path(), "session", "session_check.cs")
        r = subprocess.run([common.get_april_path(), "run", "--interpret", path], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True,
                           errors="replace", timeout=300)
        assert r.returncode == 0, r.stdout[-4000:]

        result = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout).replace("\r", "").strip("\n")
        assert result == _expect(path), result

    def test_new_projects_build(self, libraries, tmp_path):
        """The projects that the wizard makes (ProjectCreator) are built by the compiler: C#, Visual Basic, both languages in one project, a library, and a project that is added to a solution."""
        path = os.path.join(_tests_path(), "project_creator.cs")
        out = tmp_path / "made"
        r = subprocess.run([common.get_april_path(), "run", "--interpret", path] + libraries + ["--", str(out)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors="replace", timeout=300)
        assert r.returncode == 0, r.stdout[-4000:]

        system = [os.path.join(common.get_root_path(), "bin", "lib", "System.Drawing.apl"), os.path.join(common.get_root_path(), "bin", "lib", "System.Forms.apl"),
                  os.path.join(common.get_root_path(), "bin", "lib", "System.ScientificComputing.apl")]
        projects = {"Con1": "Con1", "Con2": "Con2", "Win1": "Win1", "Win2": "Win2", "Sci1": "Sci1", "S1": "S1/S1", "S2": "S1/S2"}
        for name, folder in projects.items():
            project = out / folder / (name + ".project")
            assert project.exists(), str(project)
            r = subprocess.run([common.get_april_path(), "build", str(project)] + system + ["-o", str(tmp_path / "built" / name)], stdout=subprocess.PIPE,
                               stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=300)
            assert r.returncode == 0, name + ": " + r.stdout[-2000:]

        r = subprocess.run([common.get_april_path(), "run", str(out / "Con2" / "Con2.project")], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True,
                           errors="replace", timeout=300)
        assert "Hello, April!" in r.stdout, r.stdout
