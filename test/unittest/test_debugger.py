#! /usr/bin/python

# The debugger of the interpreter (docs/debugging.md, P1): april run --interpret --debug-port N. A client sets the breakpoints, runs the program and steps.

import json
import socket
import subprocess
import time

import pytest

import common

PROGRAM = """import System;
using System;

public class P
{
    static Int32 Twice(Int32 k)
    {
        Int32 r = k * 2;
        return r;
    }

    [EntryPoint]
    public static void Main()
    {
        Int32 x = 3;
        Int32 y = Twice(x);
        Console.WriteLine(y);
        Console.WriteLine("done");
    }
}
"""


def _free_port():
    s = socket.socket()
    s.bind(('127.0.0.1', 0))
    port = s.getsockname()[1]
    s.close()
    return port


class Session:
    def __init__(self, cwd, args=None):
        self.port = _free_port()
        self.process = subprocess.Popen([common.get_april_path(), 'run', 'a.cs', '--interpret', '--debug-port', str(self.port)] + (args or []),
                                        cwd=str(cwd), stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors='replace')
        self.sock = None
        for _ in range(300):
            try:
                self.sock = socket.create_connection(('127.0.0.1', self.port), timeout=0.2)
                break
            except OSError:
                if self.process.poll() is not None:
                    raise RuntimeError(self.process.stdout.read())
                time.sleep(0.1)

        assert self.sock is not None, 'cannot connect'
        self.sock.settimeout(30)
        self.buffer = b''
        self.events = []
        self.next_id = 1

    def _read(self):
        while b'\n' not in self.buffer:
            data = self.sock.recv(4096)
            if not data:
                return None
            self.buffer += data

        line, self.buffer = self.buffer.split(b'\n', 1)
        return json.loads(line.decode('utf8'))

    def request(self, cmd, **args):
        message = dict(args, cmd=cmd, id=self.next_id)
        self.next_id += 1
        self.sock.sendall((json.dumps(message) + '\n').encode('utf8'))
        while True:
            reply = self._read()
            assert reply is not None, 'connection closed'
            if reply.get('id') == message['id']:
                return reply

            self.events.append(reply)

    def event(self, any_event=False):
        while True:
            e = self.events.pop(0) if self.events else self._read()
            if any_event or e.get('event') != 'breakpoints':
                return e

    def close(self):
        try:
            self.sock.close()
        except OSError:
            pass

        try:
            output = self.process.communicate(timeout=30)[0]
        except subprocess.TimeoutExpired:
            self.process.kill()
            output = self.process.communicate()[0]

        return output


@pytest.fixture
def program(tmp_path):
    (tmp_path / 'a.cs').write_text(PROGRAM)
    return tmp_path


def _run_to_end(session):
    event = session.event()
    while event is not None and event.get('event') != 'terminated':
        event = session.event()

    return event


def test_a_program_without_breakpoints_runs_to_the_end(program):
    s = Session(program)
    assert s.request('run')['ok']
    assert _run_to_end(s)['exitCode'] == 0
    assert '6\ndone' in s.close().replace('\r', '')


def test_breakpoint_stops_at_the_line_and_the_stack_is_told(program):
    s = Session(program)
    source = str(program / 'a.cs')
    assert s.request('setBreakpoints', source=source, lines=[8])['ok']
    s.request('run')

    event = s.event()
    assert event['event'] == 'stopped' and event['reason'] == 'breakpoint'

    frames = s.request('stackTrace')['frames']
    assert [f['line'] for f in frames[:2]] == [8, 16]
    assert frames[0]['name'].endswith('Twice') or 'Twice' in frames[0]['name']
    assert frames[0]['source'].lower().replace('\\', '/') == source.lower().replace('\\', '/')

    s.request('continue')
    assert _run_to_end(s)['exitCode'] == 0
    s.close()


def test_stepping_over_in_and_out(program):
    s = Session(program)
    s.request('setBreakpoints', source=str(program / 'a.cs'), lines=[15])
    s.request('run')
    assert s.event()['reason'] == 'breakpoint'
    assert s.request('stackTrace')['frames'][0]['line'] == 15

    # Over: the call of Twice is one step.
    s.request('next')
    assert s.event()['reason'] == 'step'
    assert s.request('stackTrace')['frames'][0]['line'] == 16

    # In: the next statement is in the method that is called.
    s.request('stepIn')
    assert s.event()['reason'] == 'step'
    frames = s.request('stackTrace')['frames']
    assert frames[0]['line'] == 7 and 'Twice' in frames[0]['name'] and len(frames) == 2      # the { of the method is a step

    s.request('next')
    assert s.event()['reason'] == 'step'
    assert s.request('stackTrace')['frames'][0]['line'] == 8

    s.request('next')
    assert s.event()['reason'] == 'step'
    assert s.request('stackTrace')['frames'][0]['line'] == 9

    s.request('stepOut')
    assert s.event()['reason'] == 'step'
    frames = s.request('stackTrace')['frames']
    assert frames[0]['line'] in (16, 17) and 'Main' in frames[0]['name'] and len(frames) == 1

    s.request('continue')
    assert _run_to_end(s)['exitCode'] == 0
    s.close()


def test_stop_on_entry(program):
    s = Session(program)
    s.request('run', stopOnEntry=True)
    event = s.event()
    assert event['reason'] == 'entry'
    assert s.request('stackTrace')['frames'][0]['line'] == 14       # the { of Main
    s.request('continue')
    assert _run_to_end(s)['exitCode'] == 0
    s.close()


def test_disconnect_lets_the_program_run(program):
    s = Session(program)
    s.request('setBreakpoints', source=str(program / 'a.cs'), lines=[16])
    s.request('run')
    assert s.event()['reason'] == 'breakpoint'
    s.request('disconnect')
    output = s.close()
    assert 'done' in output


VARIABLES_PROGRAM = """import System;
using System;

public class Box
{
    public Int32 Size;
    public String Label;
}

public struct Point
{
    public Int32 X;
    public Int32 Y;
}

public class P
{
    static Int32 Add(Int32 a, Int32 b)
    {
        Int32 sum = a + b;
        return sum;
    }

    [EntryPoint]
    public static void Main()
    {
        Int32 n = 42;
        Boolean flag = true;
        Double d = 2.5;
        String text = "hello";
        Box box = new Box();
        box.Size = 7;
        box.Label = "tag";
        Point pt;
        pt.X = 3;
        pt.Y = 4;
        Int32 total = Add(n, 8);
        Console.WriteLine(total);
    }
}
"""


def _variables(s, frame=0):
    scopes = {x['name']: x['reference'] for x in s.request('scopes', frame=frame)['scopes']}
    return {name: {v['name']: v for v in s.request('variables', reference=ref)['variables']} for name, ref in scopes.items()}


def test_locals_arguments_and_fields_are_shown(program):
    (program / 'a.cs').write_text(VARIABLES_PROGRAM)
    s = Session(program)
    s.request('setBreakpoints', source=str(program / 'a.cs'), lines=[37, 20])
    s.request('run')
    assert s.event()['reason'] == 'breakpoint'
    assert s.request('stackTrace')['frames'][0]['line'] == 37

    local = _variables(s)['Locals']
    assert local['n']['value'] == '42' and local['n']['type'].endswith('Int32')
    assert local['flag']['value'] == 'true'
    assert local['d']['value'] == '2.5'
    assert local['text']['value'] == '"hello"'
    assert local['box']['value'].startswith('{') and 'Box' in local['box']['value']

    fields = {v['name']: v['value'] for v in s.request('variables', reference=local['box']['reference'])['variables']}
    assert fields['Size'] == '7' and fields['Label'] == '"tag"'

    point = {v['name']: v['value'] for v in s.request('variables', reference=local['pt']['reference'])['variables']}
    assert point == {'X': '3', 'Y': '4'}

    # The arguments of the method that is called.
    s.request('continue')
    assert s.event()['reason'] == 'breakpoint'
    frames = s.request('stackTrace')['frames']
    assert 'Add' in frames[0]['name'] and len(frames) == 2

    variables = _variables(s)
    assert variables['Arguments']['a']['value'] == '42' and variables['Arguments']['b']['value'] == '8'
    assert 'sum' in variables['Locals']

    # The variables of the caller.
    assert _variables(s, 1)['Locals']['n']['value'] == '42'

    s.request('continue')
    assert _run_to_end(s)['exitCode'] == 0
    s.close()


THROW_PROGRAM = """import System;
using System;

class P
{
    static void Fail()
    {
        throw new Exception("boom");
    }

    [EntryPoint]
    public static void Main()
    {
        try
        {
            Fail();
        }
        catch (Exception e)
        {
            Console.WriteLine(e.StackTrace);
        }
    }
}
"""


def test_exception_stack_trace_has_the_frames(tmp_path):
    (tmp_path / 'a.cs').write_text(THROW_PROGRAM)
    out = subprocess.run([common.get_april_path(), 'run', 'a.cs', '--interpret'], cwd=str(tmp_path), capture_output=True, text=True, errors='replace').stdout
    assert 'at P.Fail' in out and 'at P.Main' in out


def test_break_when_an_exception_is_thrown(tmp_path):
    (tmp_path / 'a.cs').write_text(THROW_PROGRAM)
    s = Session(tmp_path)
    assert s.request('setExceptionBreakpoints', thrown=True).get('ok', True)
    s.request('run')
    event = s.event()
    assert event['reason'] == 'exception' and 'boom' in event['text']
    frames = s.request('stackTrace')['frames']
    assert 'Fail' in frames[0]['name'] and frames[0]['line'] == 8
    s.request('continue')
    assert _run_to_end(s)['exitCode'] == 0
    output = s.close()
    assert 'at P.Fail' in output


ARRAY_PROGRAM = """import System;
using System;

public class Box
{
    public Int32 Size;
    public String Label;
}

public class P
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] nums = new Int32[3];
        nums[0] = 5;
        nums[1] = 6;
        nums[2] = 7;
        Box[] boxes = new Box[2];
        boxes[1] = new Box();
        boxes[1].Size = 9;
        boxes[1].Label = "nine";
        Console.WriteLine(nums[0]);
    }
}
"""


def test_arrays_are_expanded_and_expressions_evaluated(tmp_path):
    (tmp_path / 'a.cs').write_text(ARRAY_PROGRAM)
    s = Session(tmp_path)
    s.request('setBreakpoints', source=str(tmp_path / 'a.cs'), lines=[23])
    s.request('run')
    assert s.event()['reason'] == 'breakpoint'

    local = _variables(s)['Locals']
    assert 'length=3' in local['nums']['value']
    items = [v['value'] for v in s.request('variables', reference=local['nums']['reference'])['variables']]
    assert items == ['5', '6', '7']

    boxes = s.request('variables', reference=local['boxes']['reference'])['variables']
    assert [v['name'] for v in boxes] == ['[0]', '[1]'] and boxes[0]['value'] == 'null'

    assert s.request('evaluate', expression='nums[1]')['result']['value'] == '6'
    assert s.request('evaluate', expression='boxes[1].Size')['result']['value'] == '9'
    assert s.request('evaluate', expression='boxes[1].Label')['result']['value'] == '"nine"'
    assert s.request('evaluate', expression='nope').get('ok') is False or 'error' in s.request('evaluate', expression='nope')

    s.request('continue')
    assert _run_to_end(s)['exitCode'] == 0
    s.close()


def test_variables_that_are_not_set_yet_are_shown_empty(tmp_path):
    # The first line: the later locals (a string, objects, closures of a query) were not set: they hold null and 0, the debugger does not read garbage.
    (tmp_path / 'a.cs').write_text("""import System;
using System;
using System.Collections;
using language lq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        string s = "hello world";
        List<int> items = new List<int> { 1, 2, 3 };
        var list = from it in items where it > 1 select it;
        Int16 n = 5;
        Console.WriteLine(n);
    }
}
""")
    s = Session(tmp_path)
    s.request('setBreakpoints', source=str(tmp_path / 'a.cs'), lines=[11])
    s.request('run')
    assert s.event()['reason'] == 'breakpoint'
    local = _variables(s)['Locals']
    assert local['s']['value'] == 'null' and local['items']['value'] == 'null' and local['list']['value'] == 'null'
    assert local['n']['value'] == '0'
    assert not any(name.startswith('__') for name in local)
    s.request('continue')
    assert _run_to_end(s)['exitCode'] == 0
    s.close()


def test_breakpoints_are_bound_to_statements_and_snapped_to_code(program):
    s = Session(program)
    source = str(program / 'a.cs')
    # 9 is "}" of Twice (no code), 10 is blank, 99 is beyond the file
    reply = s.request('setBreakpoints', source=source, lines=[8, 99])
    assert [b['requested'] for b in reply['breakpoints']] == [8, 99]
    s.request('run')
    bound = s.event(any_event=True)
    assert bound['event'] == 'breakpoints'
    first, last = bound['breakpoints']
    # the whole statement `Int32 r = k * 2;` is covered
    assert (first['line'], first['column'], first['endLine']) == (8, 9, 8) and first['endColumn'] > first['column']
    assert last['line'] == 0
    assert s.event()['reason'] == 'breakpoint'
    s.request('continue')
    assert _run_to_end(s)['exitCode'] == 0
    s.close()


def test_foreach_variable_and_braces_are_steps(tmp_path):
    (tmp_path / 'a.cs').write_text("""import System;
using System;

public class P
{
    [EntryPoint]
    public static void Main()
    {
        int[] arr = new int[] { 1, 2, 3 };
        foreach (int item in arr)
        {
            if (item >= 2)
            {
                continue;
            }

            Console.WriteLine(item);
        }
    }
}
""")
    s = Session(tmp_path)
    s.request('setBreakpoints', source=str(tmp_path / 'a.cs'), lines=[9])
    s.request('run')
    assert s.event()['reason'] == 'breakpoint'
    seen = []
    for _ in range(14):
        frame = s.request('stackTrace')['frames'][0]
        seen.append((frame['line'], frame['column'], frame['endColumn']))
        s.request('next')
        if s.event().get('event') != 'stopped':
            break

    # the item of foreach is a step at every turn (not only the first), and so are the braces and continue
    assert seen[:12] == [(9, 9, 43), (10, 30, 33), (10, 18, 26), (11, 9, 10), (12, 17, 26), (17, 13, 37), (18, 9, 10), (10, 18, 26), (11, 9, 10), (12, 17, 26), (13, 13, 14), (14, 17, 26)]
    s.request('disconnect')
    s.close()


def test_the_braces_of_a_method_stop_at_their_own_lines(program):
    # Main: { at 14, statements 15..18, } at 19
    s = Session(program)
    reply = s.request('setBreakpoints', source=str(program / 'a.cs'), lines=[14])
    assert reply['ok']
    s.request('run')
    assert s.event(any_event=True)['event'] == 'breakpoints'      # bound at 14, not at the first statement
    assert s.event()['reason'] == 'breakpoint'
    assert s.request('stackTrace')['frames'][0]['line'] == 14

    lines = []
    for _ in range(8):
        s.request('next')
        event = s.event()
        if event.get('event') != 'stopped':
            break

        lines.append(s.request('stackTrace')['frames'][0]['line'])

    # the } is a step too, before the program ends
    assert lines[-1] == 19
    s.close()


def test_the_braces_of_a_block_are_found_when_its_place_ends_in_the_last_statement(tmp_path):
    # a foreach over a list, a body that ends in a statement with an interpolated string: the braces are at 9 and 11
    (tmp_path / 'a.cs').write_text("""import System;
using System;
using System.Collections;

public class P
{
    [EntryPoint]
    public static void Main()
    {
        List<int> items = new List<int> { 1, 2 };
        foreach (int a in items)
        {
            Console.WriteLine("v {" + a + "}");
        }
    }
}
""")
    s = Session(tmp_path)
    reply = s.request('setBreakpoints', source=str(tmp_path / 'a.cs'), lines=[12])
    s.request('run')
    bound = s.event(any_event=True)
    assert bound['breakpoints'][0]['line'] == 12
    assert s.event()['reason'] == 'breakpoint'
    lines = []
    for _ in range(4):
        lines.append(s.request('stackTrace')['frames'][0]['line'])
        s.request('next')
        s.event()

    assert lines == [12, 13, 14, 11]
    s.request('disconnect')
    s.close()
