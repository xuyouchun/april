# System.Forms: the controls that are still missing

What the toolbox of the designer offers today (see `ToolboxCatalog`):

| Group | Has |
|---|---|
| Common Controls | Button, CheckBox, ComboBox, DateTimePicker, Label, LinkLabel, ListBox, ListView, MonthCalendar, NumericUpDown, PictureBox, ProgressBar, RadioButton, TextBox, TrackBar, TreeView |
| Containers | GroupBox, Panel, Grid, StackPanel, SplitContainer, TabControl |
| Menus & Toolbars | MenuBar, ContextMenu, ToolStrip (items edited over the strip), ToolStripContainer, StatusBar |
| Dialogs | OpenFileDialog, SaveFileDialog, FolderBrowserDialog, ColorDialog, FontDialog |
| Components | Timer, NotifyIcon, ImageList, ToolTip, BackgroundWorker |

What follows is the plan for what is not there, in the order that I would do it. Each step says what the runtime needs (`core_lib/System.Forms`) and what the designer needs (`devtools/designer`).
A control is "done" when: it has `[Property]` attributes, an icon (`IconKind.Ctl*`), an entry in `ToolboxCatalog`, a case in `FormLoader.KnownControl`, default sizes in `FormDesignerView.DefaultsOf`, events in `FormEvents`, and a test in `test/unittest/devtools`.

## Step 1: small controls that the forms of a program need at once

| Control | Runtime | Designer |
|---|---|---|
| **RichTextBox** (done: colors, background, bold, underline, strikeout; no italic, no RTF) | TextBox with runs of font/color/bold (`SelectionFont`, `SelectionColor`), `Rtf`-less: `Document` of runs; reuse the text engine of the code editor | plain properties (text, readOnly, wordWrap); no editor |
| **CheckedListBox** (done) | ListBox with a box in each row (`CheckedIndices`, `ItemCheck`, `SetItemChecked`) | `items: [...]` as ListBox; `checked: [0 2]` |
| **MaskedTextBox** (done) | TextBox with a `Mask` ("(000) 000-0000"), `PromptChar`, `MaskCompleted` | `mask` property |
| **ErrorProvider / HelpProvider** | components: `SetError(control, text)` draws an icon at the right of the control; `HelpProvider` keeps help text by control (F1) | component nodes with `ErrorProvider ep`; no per-control extender yet (see step 5) |
| **LinkLabel with links** | `Links` (several spans of one text) | `links` list |
| **Splitter**, **FlowPanel (FlowLayoutPanel) (FlowPanel done)**, **TableLayout** | FlowPanel: StackPanel that wraps (`WrapContents`); TableLayout is `Grid` already, so it is only documented | FlowPanel is a container like StackPanel (no x/y) |
| **UpDown (DomainUpDown)**, **HScrollBar/VScrollBar** | ScrollBar exists, give it a toolbox entry; DomainUpDown = ComboBox-like with arrows | entries only |

## Step 2: data controls

| Control | Runtime | Designer |
|---|---|---|
| **DataGridView** (name: `DataGrid`, done: text/check columns, sort, edit, virtual mode, `SetDataSource`, column editor; open: combo/button/image columns, BindingSource) | the big one: columns (text, check, combo, button, image), rows from a list of objects or a `DataTable`-like `RowSet`, sorting, selection, in-place editing, virtual mode (`RowCount` + `CellValueNeeded`). Build on `RowsControl` (the one of the property grid and ListView) | column editor (like the item editor of ToolStrip: columns are child nodes `GridColumn`), `dataSource` is set in code |
| **BindingSource** (done: list, position, sort/filter, `Bind`, `DataGrid.DataSource`; open: designer-side binding rows, `dataSource:` in form files is the code's) | component: list + current item + `CurrentChanged`; controls get `DataBindings.Add("text", source, "Name")` | component node; binding rows in the property grid (later) |
| **DataSet/DataTable** | not planned: `System.Data` is not part of the library; the grid works with lists of objects through reflection | – |
| **ListView views** (done: Details/List/SmallIcon/LargeIcon/Tile, groups, check boxes, `ListViewColumn` editor; open: header sort/resize, in-place label edit, item editor with groups in the designer) | `View` = Details/List/SmallIcon/LargeIcon/Tile, groups, check boxes | `view`, `columns` editor shared with DataGrid |
| **TreeView extras** (done: check boxes + cascade, in-place rename, drag and drop, `TreeNode` components with a node editor; open: tri-state boxes, drag between trees, node context menus per node) | check boxes, `ImageList` already, drag and drop of nodes, in-place rename | `nodes` editor (child nodes `TreeNode`), the same way as ToolItem |

## Step 3: text and picture helpers

- **PropertyGrid** control (done: moved to `core_lib/System.Forms/PropertyGrid/` with `PropertyHub`, `ObjectPropertySource`, the editors; `SelectedObject`, `Source`, `ValueChanged`, `ToolbarVisible`, `HelpVisible`; open: property tabs, sort options, collection editors).
- **WebBrowser**: not planned (needs an engine). A `HtmlView` that shows a small subset (headings, text, links, images) is possible on top of the drawing layer.
- **Chart** (done: Line/Bar/Area/Scatter/Pie, series editor bar in the designer (`ChartSeriesEditor`), series as components, own kind per series, rounded axis, legend, hover tip, click; open: stacked bars, secondary axis, zoom/pan, rotated axis text, data binding to BindingSource).
- **Printing** (done, `core_lib/System.Forms/Printing/`): PrintDocument (BeginPrint/PrintPage/EndPrint, pages rendered as bitmaps), PageSettings/PaperSize/Margins, PrinterSettings (page range, copies), PdfWriter (one Flate image per page), PrintPreviewControl, PrintPreviewDialog, PrintDialog, PageSetupDialog; the only printer is "Print to PDF". Open: real system printers through the `os/` layer, selectable text in the PDF, preview in the page setup, print selection.
- **SoundPlayer**, **SerialPort**, **FileSystemWatcher**, **EventLog**, **Process**: components of Visual Studio's Components group. Process and FileSystemWatcher exist in System (non-visual): they only need `Component` bases and toolbox entries (Process already is one for the designer's needs: low value).

## Step 4: containers and layout

- **TabControl editor**: pages are child nodes `TabPage` (they are already `Panel`s): add the in-place tabs strip (text of a tab by typing, plus to add), as MenuEditor/ToolStripEditor do.
- **SplitContainer**: drop into Panel1/Panel2 (today the two panels are not targets of a drop).
- **ToolStripContainer** (done: strips of an edge flow in rows and wrap, a strip is docked at the top by default, dragged to another edge in the designer, items dragged to reorder, add cell with the menu of kinds; open: remembering the place of each strip (`ToolStripManager`-like), dragging a strip to a given row).
- **ToolStripPanel / ToolStripDropDown / ToolStripComboBox / ToolStripTextBox**: items that are not buttons (combo, text box, label, progress bar, drop-down button with a menu). Done: `ToolItem` is an abstract base, the kinds are classes of the namespace `System.Forms.ToolItems` (ToolButton, ToolSplitButton, ToolDropDownButton, ToolLabel, ToolSeparator, ToolComboBox, ToolTextBox, ToolProgressBar; a derived class measures/draws/clicks itself: `Measure`, `Paint`, `Release`), the editor chooses the class from the plus (as the "Add" drop-down of Visual Studio). The old `ToolItem x (kind: SplitButton)` is still read.
- **StatusBar editor**: panels (`StatusItem` child nodes) edited the same way as ToolStrip.
- **MenuBar as ToolStrip item**: MenuStrip = ToolStrip whose items are menus; today MenuBar is a component with its own editor, kept.
- **Dock / Anchor editors** in the property grid (the little picture of Visual Studio).
- **Tab order** mode of the designer (numbers over the controls; click in order).

## Step 5: extender properties

Visual Studio's providers add properties to other controls (`ToolTip on button1`, `ErrorProvider`, `HelpProvider`). Today ToolTip works through the property `toolTipText` of every control. Plan: a component may declare `[Extends(typeof(Control))]` properties; the designer shows them in the grid of every control as `ToolTip on <name>`, written in the form file as a property of the control with the provider name (`toolTip1.text: "..."`); the loader calls `provider.SetX(control, value)`. This needs a compiler-free design only (no new language feature).

## Order and size

1. ToolStrip kinds + StatusBar editor + TabControl editor (finish the editors that the designer already has: about the size of the work that was done for ToolStrip).
2. CheckedListBox, MaskedTextBox, FlowPanel, RichTextBox (each small, independent).
3. DataGrid (large: plan it on its own, with virtual mode and the column editor).
4. Extender properties, ErrorProvider/HelpProvider.
5. Printing, Chart, the others, as the OS layer and the libraries allow.
