# System.Net: TCP sockets

TCP over IPv4, in `core_lib/System/Net` (`Net`, `Net.Sockets`); the system calls are in `modules/rtlib/socket.cpp` (WinSock on Windows,
BSD sockets elsewhere).

| | |
|---|---|
| `IPAddress`, `IPEndPoint` | `Parse`, `TryParse`, `Loopback`, `Any`, `ToString` |
| `Dns` | `GetHostAddress(name)`, `GetHostAddressAsync(name)` (an address as text is the address; the first IPv4 address of a name) |
| `Socket` | `Bind`, `Listen`, `Accept`, `Connect`, `Send`, `Receive`, `Shutdown`, `Close`; `NoDelay`, `KeepAlive`, `ReuseAddress`, `LocalEndPoint`, `RemoteEndPoint` |
| `TcpListener` | `Start`, `Stop`, `AcceptSocket`, `AcceptTcpClient`, `LocalEndpoint` (the port that the system gave when 0 was asked) |
| `TcpClient` | `Connect(host, port)`, `GetStream()`, `Close`, `Connected`, `NoDelay`, `Client` |
| `NetworkStream` | a `Stream` on a socket: `Write` sends all the bytes, `Read` returns 0 when the other side closed the connection |
| `SocketException` | `ErrorCode`: -2 refused, -3 reset or closed, -4 other, -5 address in use, -6 timed out |

Each method that waits has an `Async` version (`AcceptAsync`, `AcceptTcpClientAsync`, `ConnectAsync`, `SendAsync`, `ReceiveAsync`,
`NetworkStream.ReadAsync/WriteAsync`; a `CancellationToken` ends the wait with `OperationCanceledException`).

```
TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start();
for (;;)
{
    TcpClient client = await listener.AcceptTcpClientAsync();
    Serve(client);                    // a Task method: it goes on while the loop accepts the next one
}
```

## How the waits are made

The sockets do not block: a call that cannot go on returns the code "would block", and the library waits for the socket and calls again.

* The methods without `Async` wait in the thread that called them (`Socket_Poll` for the one socket); the lock of the runtime is
  given back while they wait, so the other threads run, also in the native programs that run threads in parallel.
* The `Async` methods are state machines (`docs/async.md`): when the call would block, they `await` a task of the **reactor**. The
  reactor is one background thread that waits for all the sockets that wait (`poll`, or `WSAPoll` on Windows) and ends the tasks of the
  ones that are ready; a byte that is sent to a socket of the loopback wakes it when a wait is added. So a connection that waits does
  **not** hold a thread: the test `test/unittest/core_lib/System/Net/tcp.cs` has 200 connections open at the same time, and the thread pool has
  64 threads at most.
* `Close` ends the waits for the socket (the callers get `ObjectDisposedException`). A `TcpListener.Stop` does the same to
  `Accept`.

The files use the pool (`docs/io.md`): a file is not a thing that can be waited for in the same way on every system.

## Limits

* IPv4 only (`Dns` returns the first IPv4 address); no UDP, no unix sockets, no `SocketOptions` other than the three above. TLS is `SslStream` on top of a
  `NetworkStream` (docs/crypto.md).
* HTTP on top of them: `docs/http.md`.
* `Socket` has no timeouts: use a `CancellationToken` with the `Async` methods.
* The name of a machine is resolved by a call that blocks (in the pool for `GetHostAddressAsync`).
* A stream does not do two operations of the same kind at the same time (two `ReceiveAsync` on one socket).

## WebSockets: `System.Net.WebSockets`

RFC 6455, in `core_lib/System/Net/WebSockets/WebSocket.cs`.

```
ClientWebSocket client = new ClientWebSocket();
client.Options.AddSubProtocol("chat");
await client.ConnectAsync(new Uri("wss://example.com/socket"));        // ws:// and wss:// (TLS: docs/crypto.md)
await client.SendTextAsync("hello");
String answer = await client.ReceiveTextAsync();                        // null when the other side closed
await client.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye");
```

* The names of .NET: `WebSocket` (`State`, `SubProtocol`, `CloseStatus`, `SendAsync(buffer, offset, count, type, endOfMessage, token)`,
  `ReceiveAsync(buffer, offset, count, token)` that gives a `WebSocketReceiveResult` (`Count`, `MessageType`, `EndOfMessage`, `CloseStatus`,
  `CloseStatusDescription`), `CloseAsync`, `CloseOutputAsync`, `Abort`, `Dispose`), `ClientWebSocket` (`Options.AddSubProtocol`, `SetRequestHeader`, `SslOptions`),
  `WebSocketState`, `WebSocketMessageType`, `WebSocketCloseStatus`, `WebSocketException`. The helpers that .NET has not: `SendTextAsync`, `SendBinaryAsync`,
  `SendPingAsync`, `ReceiveMessageAsync` (a whole message, null at the close; `MaxMessageSize` 16 MB), `ReceiveTextAsync`.
* The server: `HttpListenerContext.IsWebSocketRequest`, `RequestedSubProtocols`, `await context.AcceptWebSocketAsync(subProtocol)` (answers 101 and gives the
  `WebSocket`; use it in the handler of `HttpListener.Serve`, the connection belongs to the socket after it).
* A frame of a client is masked and one of a server is not; a frame that is not as the RFC says (reserved bits, a control frame that is long or in pieces, a
  frame of the client that is not masked) is answered by a close with 1002, and the connection is given a second to be closed by the other side.
  The pings are answered, the pongs are dropped. Checked with the frames of the RFC (5.7), and with `wss://ws.postman-echo.com` and `wss://echo.websocket.org`.
* No extensions (`permessage-deflate`), no automatic pings (`KeepAliveInterval` is not there), one send and one receive at a time.
