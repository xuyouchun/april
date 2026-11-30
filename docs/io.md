# System.IO: files, streams, text

The first I/O of the library: the files and the directories, the streams, the text of a stream, and the console input.
The names are those of .NET, the code is in `core_lib/System/IO`, the system calls are in `modules/rtlib/file.cpp`.

| | |
|---|---|
| `Stream` | the base: `Read`, `Write`, `Seek`, `Flush`, `SetLength`, `Length`, `Position`, `CopyTo`, `ReadByte`, `WriteByte` |
| `FileStream` | the bytes of a file: `FileMode` (CreateNew, Create, Open, OpenOrCreate, Truncate, Append), `FileAccess` |
| `MemoryStream` | the bytes in memory (`ToArray`) |
| `StreamReader` / `StreamWriter` | text (UTF-8 by default, or an `Encoding`): `Read`, `ReadLine`, `ReadToEnd`; `Write`, `WriteLine`, `Flush` |
| `File` | `Exists`, `Delete`, `Move`, `Copy`, `Open*`, `Create`, `ReadAllBytes/Text/Lines`, `WriteAllBytes/Text/Lines`, `AppendAllText` |
| `Directory` | `Exists`, `CreateDirectory` (with the parents), `Delete` (`recursive`), `GetFiles`, `GetDirectories`, `GetCurrentDirectory` |
| `Path` | `Combine`, `GetFileName`, `GetDirectoryName`, `GetExtension`, `GetFileNameWithoutExtension`, `ChangeExtension` |
| `Console.ReadLine()` | the next line of the input, `null` at the end |

The errors are exceptions: `FileNotFoundException`, `DirectoryNotFoundException`, `UnauthorizedAccessException` (a directory used as a
file, no permission), `IOException` (the file exists, the directory is not empty, any other error), `ObjectDisposedException` (a closed
stream). `File.Delete` of a file that does not exist does nothing.

## Asynchronous I/O

Every operation has an `Async` version that returns a `Task`: `Stream.ReadAsync/WriteAsync/FlushAsync/CopyToAsync` (a
`CancellationToken` cancels what has not begun), `StreamReader.ReadLineAsync/ReadToEndAsync`, `StreamWriter.WriteAsync/WriteLineAsync/FlushAsync`,
`File.ReadAllBytesAsync/WriteAllBytesAsync/ReadAllTextAsync/WriteAllTextAsync/AppendAllTextAsync/ReadAllLinesAsync`.

```
String text = await File.ReadAllTextAsync(path);
await source.CopyToAsync(target);
```

They are made by the thread pool: the operation of the stream (the system call) is the work that the pool runs, the method that
awaits it goes on when it ends (`docs/async.md`). So a waiting operation holds a thread of the pool, and the program that makes many at
once is limited by the maximum of the pool. The calls are the same ones that the other back ends use, so the interpreter, the JIT
and the native programs give the same results; the sockets (`docs/net.md`) use a reactor instead, because a connection can wait for a very long time.

A call that waits for the system gives the lock of the runtime back while it waits (`thread_manager_t::blocking`), so the other threads
run (also in the native programs that run the threads in parallel): a thread that reads a file does not stop the others.

A stream does not do two operations at the same time: wait for the one that was started before starting another.

## Limits

* `StreamReader` of UTF-8 (the default) reads the stream in chunks of 4 KB as the text is asked: a line is given as soon as its end has come, so a pipe
  (`Process.StandardOutput`) or a socket can be read while the other side still writes (the bytes of a character that is cut wait for the next chunk).
  The other encodings are decoded at once when the first read is made (the whole stream is read). `ReadToEnd` of a very big file is a big string.
* `StreamWriter` keeps the text until `Flush` or `Close` (`AutoFlush` flushes after each write). Close it (or use `using`): the
  text that is not flushed is lost.
* No sockets, no pipes, no `FileShare`, no file attributes, no `FileInfo` / `DirectoryInfo`, no file watchers.
* The file names are the ones of the system (the paths of Windows have `\`, `Path` accepts both separators).

## `Process`: a process that runs along the program

```
ProcessStartInfo info = new ProcessStartInfo("sort");
info.RedirectStandardInput = true;
info.RedirectStandardOutput = true;
Process p = Process.Start(info);                    // it does not wait
p.StandardInput.WriteLine("pear");
p.StandardInput.WriteLine("apple");
p.StandardInput.Close();                            // the process reads the end of its input
String sorted = await p.StandardOutput.ReadToEndAsync();
await p.WaitForExitAsync();                         // p.ExitCode
```

* The command (`FileName` and `Arguments`) is run by the shell (`cmd /c` on Windows, `sh -c`). `Process.Start(file)` and `Start(file, arguments)` redirect the
  output; `Start(ProcessStartInfo)` redirects what its flags say (`RedirectStandardInput/Output/Error`; the others are the ones of the program).
  `WorkingDirectory`.
* `StandardInput` (a `StreamWriter` that flushes after each write), `StandardOutput`, `StandardError` (`StreamReader`s: `ReadLine` gives a line as soon as the
  process wrote it), `BeginOutputReadLine` / `BeginErrorReadLine` with the events `OutputDataReceived`, `ErrorDataReceived` (the last one has a null `Data`),
  `Exited` with `EnableRaisingEvents`, `HasExited`, `ExitCode` (an `InvalidOperationException` while it runs), `WaitForExit()`, `WaitForExit(ms)`,
  `WaitForExitAsync(token)`, `Kill()` (the process and what it started: a job on Windows, the process group elsewhere), `Close`/`Dispose` (the process goes on).
* The natives are `Process_Start/Read/Write/CloseInput/Wait/ExitCode/Kill/Id/Close` (`modules/rtlib/system.cpp`); a read or a wait gives the lock of the
  runtime back. The code for Unix (fork, pipes, `waitpid`) is written but was tested on Windows only.
* Not done: environment variables of the child (`ProcessStartInfo.Environment`), `UseShellExecute`/`CreateNoWindow` (they have no effect), `Process.GetProcesses`.

## `Marshal` and `GCHandle`: `System.Runtime.InteropServices`

* `Marshal.AllocHGlobal(size)` / `FreeHGlobal` (`Ptr`, memory that is not collected), `ReadByte/Int16/Int32/Int64(ptr, offset)` and `Write...`, `SizeOf<T>()`,
  `Copy` between `UInt8[]`, `Int16[]`, `Int32[]`, `Int64[]`, `Double[]`, `Char[]` and the memory (both ways), `StringToHGlobalUTF8/Ansi/Uni` (with the 0 at the end),
  `PtrToStringUTF8/Ansi/Uni` (up to the 0, or a length). The strings of "Ansi" are UTF-8. No `StructureToPtr`/`PtrToStructure` (a pointer to a generic param
  is not supported: use `Ptr<T>.Value` of a struct), no `GetFunctionPointerForDelegate`, no marshaling attributes.
* `GCHandle.Alloc(obj [, GCHandleType])`: `Normal` keeps the object alive, `Weak` does not (`Target` is null after the object was collected), `Pinned`
  gives `AddrOfPinnedObject()` of a string or of an array of numbers, `Char`, `Boolean`. The collector does not move the objects, so a pinned object is only kept
  alive. `ToPtr()`/`GCHandle.FromPtr(ptr)` is the number of the handle (to give to native code and get back), `Free()`, `IsAllocated`.
