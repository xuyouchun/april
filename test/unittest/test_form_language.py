#! /usr/bin/python

import os
import re
import subprocess
import pytest
import common


DIRECTORY = os.path.join(common.get_test_path(), 'form_language')

EXPECTED = """4 2 Top 8,4 3 Your name 3 1 True Left, Right * auto|auto *
parts 6 openDlg Open ticker 250 name True 3 300 Type it True False 1 Ctrl+Q 1 True tray
clicks 2
frame 1"""


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY, timeout=180)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout).replace('\r', '').strip('\n')


class TestFormLanguage:
    """The language `form` of System.Forms (core_lib/System.Forms/Language/Form.dialect): the files `.form` of a project make partial classes
    that the `.cs` files of the project complete. The project uses the System.Forms.apl that is next to System.apl."""

    @pytest.mark.parametrize('mode', ['interpret', 'native'])
    def test_project(self, mode):
        args = ['run'] + (['--interpret'] if mode == 'interpret' else []) + ['App.project']
        code, output = _april(*args)
        assert code == 0, output[-3000:]
        assert output == EXPECTED

    def test_resource_reference(self):
        code, output = _april('lang', 'translate', 'form', 'form A : Window { title: @hello Label l (text: @greeting_text) }')
        assert code == 0, output
        assert 'Resources.hello' in output
        assert 'l.Text = Resources.greeting_text;' in output

    def test_image_list(self):
        code, output = _april('lang', 'translate', 'form', 'form A : Window { ImageList imgs (images: [@logo @save]) TreeView t (imageList: imgs) }')
        assert code == 0, output
        assert 'imgs.Add("logo", Resources.logo); imgs.Add("save", Resources.save);' in output
        assert 't.ImageList = imgs;' in output

    def test_enum_values_are_qualified(self):
        code, output = _april('lang', 'translate', 'form', 'form A : Window { ToolStrip t (dock: top) { ToolSplitButton i (icon: Tool) } Chart c (chartType: Bar) { ChartSeries s (kind: Line) } ListView l (view: Tile) }')
        assert code == 0, output
        assert 'i.Icon = System.Forms.IconKind.Tool;' in output
        assert 'private ToolSplitButton i = new ToolSplitButton();' in output
        assert 'c.ChartType = System.Forms.ChartType.Bar;' in output
        assert 's.Kind = System.Forms.ChartType.Line;' in output
        assert 'l.View = System.Forms.ListViewMode.Tile;' in output

    def test_tool_item_width_has_no_height(self):
        code, output = _april('lang', 'translate', 'form', 'form A : Window { ToolStrip t { ToolTextBox i (width: 100) } Button b (width: 50) }')
        assert code == 0, output
        assert 'i.Width = 100;' in output
        assert 'i.Height' not in output
        assert 'b.SetSize(50, b.Height);' in output

    def test_tool_item_menu(self):
        code, output = _april('lang', 'translate', 'form', 'form A : Window { ToolStrip t { ToolSplitButton i () { MenuItem m (text: "Hi") } } }')
        assert code == 0, output
        assert 'FormBuilder.Place(i, m);' in output

    def test_tool_item_classes(self):
        # the old way of writing an item (kind:, a text "-") makes the class of the kind
        code, output = _april('lang', 'translate', 'form', 'form A : Window { ToolStrip t { ToolItem a (kind: ComboBox, width: 90) ToolItem b (text: "-") ToolItem c (icon: Run) ToolSeparator d () } }')
        assert code == 0, output
        assert 'private ToolComboBox a = new ToolComboBox();' in output
        assert 'private ToolSeparator b = new ToolSeparator();' in output
        assert 'private ToolButton c = new ToolButton();' in output
        assert 'private ToolSeparator d = new ToolSeparator();' in output
        assert 'a.Width = 90;' in output
        assert 'ToolItemKind' not in output
        assert 'using System.Forms.ToolItems;' in output

    def test_project_resource_reference(self):
        code, output = _april('lang', 'translate', 'form', 'form A : Window { ToolStrip t { ToolItem i (image: @AppResources.save) } PictureBox p (image: @logo) }')
        assert code == 0, output
        assert 'i.Image = AppResources.Resources.save;' in output
        assert 'p.Image = Resources.logo;' in output

    def test_translate(self):
        code, output = _april('lang', 'translate', 'form', 'form A : Window { title: "x" size: 4 x 5 Label l (text: "x" dock: top) }')
        assert code == 0, output
        assert 'public A() : base("x", 4, 5)' in output
        assert 'private Label l = new Label();' in output
        assert 'l.Dock = System.Forms.Dock.Top;' in output
        assert 'FormBuilder.Place(this, l);' in output

    def test_unknown_property_is_an_error_of_the_compiler(self, tmp_path):
        (tmp_path / 'App.project').write_text(open(os.path.join(DIRECTORY, 'App.project')).read())
        (tmp_path / 'A.form').write_text('form A : Window\n{\n    Button b (textt: "x")\n}\n')
        (tmp_path / 'P.cs').write_text('using System;\npublic static class P { [EntryPoint] public static int Main(string[] a) { return 0; } }\n')
        code, output = _april('check', str(tmp_path / 'App.project'))
        assert code == 1
        assert 'Textt' in output
        assert 'A.form:3:' in output.replace('\\', '/').replace('//', '/') or 'A.form:3:' in output
