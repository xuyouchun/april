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

    def event(self):
        if self.events:
            return self.events.pop(0)

        return self._read()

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
    assert frames[0]['source'].lower() == source.lower()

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
    assert frames[0]['line'] == 8 and 'Twice' in frames[0]['name'] and len(frames) == 2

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
    assert s.request('stackTrace')['frames'][0]['line'] == 15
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
