/*
 *  System.dll
 *
 *  WebSocket (RFC 6455): the messages over a connection that was upgraded from HTTP. ClientWebSocket connects to a ws:// or wss:// address;
 *  HttpListenerContext.AcceptWebSocketAsync makes the one of a server. The names are those of .NET (System.Net.WebSockets).
 *
 *  A message is sent in one frame (or in the frames that the program sends with endOfMessage false); a message that is received is given in the
 *  pieces that the buffer holds. The pings are answered, the pongs are dropped, and the close handshake is done (CloseAsync, or the close frame
 *  of the other side that ReceiveAsync gives as a message of the type Close). The extensions (permessage-deflate) are not offered.
 */

using Collections;
using IO;
using Net.Http;
using Net.Security;
using Net.Sockets;
using Security.Cryptography;
using Text;
using Threading;
using Threading.Tasks;

namespace Net.WebSockets;

////////// ////////// ////////// ////////// //////////

public enum WebSocketState : Int32
{
    None = 0,
    Connecting = 1,
    Open = 2,
    CloseSent = 3,
    CloseReceived = 4,
    Closed = 5,
    Aborted = 6,
}

public enum WebSocketMessageType : Int32
{
    Text = 0,
    Binary = 1,
    Close = 2,
}

public enum WebSocketCloseStatus : Int32
{
    NormalClosure = 1000,
    EndpointUnavailable = 1001,
    ProtocolError = 1002,
    InvalidMessageType = 1003,
    Empty = 1005,
    InvalidPayloadData = 1007,
    PolicyViolation = 1008,
    MessageTooBig = 1009,
    MandatoryExtension = 1010,
    InternalServerError = 1011,
}

public class WebSocketException : Exception
{
    public WebSocketException() { }

    public WebSocketException(String? message) : base(message) { }
}

////////// ////////// ////////// ////////// //////////

// What ReceiveAsync gives: the bytes that were put in the buffer, whether they end the message, its type (Close: the other side closes, and
// CloseStatus and CloseStatusDescription tell why; CloseStatus is 1005 when the frame has no code).
public class WebSocketReceiveResult
{
    public WebSocketReceiveResult(Int32 count, WebSocketMessageType messageType, Boolean endOfMessage)
    {
        __count = count;
        __type = messageType;
        __end = endOfMessage;
        __status = 0;
        __description = null;
    }

    public WebSocketReceiveResult(Int32 count, WebSocketMessageType messageType, Boolean endOfMessage, Int32 closeStatus, String? closeStatusDescription)
    {
        __count = count;
        __type = messageType;
        __end = endOfMessage;
        __status = closeStatus;
        __description = closeStatusDescription;
    }

    public Int32 Count => __count;

    public WebSocketMessageType MessageType => __type;

    public Boolean EndOfMessage => __end;

    // The code of the close frame (0 when the message is not a close).
    public Int32 CloseStatus => __status;

    public String? CloseStatusDescription => __description;

    private Int32 __count;
    private WebSocketMessageType __type;
    private Boolean __end;
    private Int32 __status;
    private String? __description;
}

// A whole message (ReceiveMessageAsync).
public class WebSocketMessage
{
    public WebSocketMessage(WebSocketMessageType type, UInt8[] data)
    {
        __type = type;
        __data = data;
    }

    public WebSocketMessageType MessageType => __type;

    public UInt8[] Data => __data;

    // The text of a message of the type Text (UTF-8).
    public String Text => Encoding.UTF8.GetString(__data, 0, __data.Length);

    private WebSocketMessageType __type;
    private UInt8[] __data;
}

////////// ////////// ////////// ////////// //////////

// The bytes that came with the head of the upgrade, then the stream.
internal class PrefixedStream : Stream
{
    private Stream __inner;
    private UInt8[] __prefix;
    private Int32 __at;

    public PrefixedStream(Stream inner, UInt8[] prefix)
    {
        __inner = inner;
        __prefix = prefix;
    }

    public override Boolean CanRead => true;

    public override Boolean CanWrite => true;

    public override Boolean CanSeek => false;

    public override Int64 Length { get { throw new NotSupportedException(); } }

    public override Int64 Position
    {
        get { throw new NotSupportedException(); }
        set { throw new NotSupportedException(); }
    }

    public override Int32 Read(UInt8[] buffer, Int32 offset, Int32 count)
    {
        if (__at < __prefix.Length && count > 0)
        {
            Int32 n = __prefix.Length - __at;
            if (n > count)
                n = count;

            for (Int32 k = 0; k < n; k++)
                buffer[offset + k] = __prefix[__at + k];

            __at = __at + n;
            return n;
        }

        return __inner.Read(buffer, offset, count);
    }

    public override Void Write(UInt8[] buffer, Int32 offset, Int32 count) => __inner.Write(buffer, offset, count);

    public override Void Flush() => __inner.Flush();

    public override Int64 Seek(Int64 offset, SeekOrigin origin) { throw new NotSupportedException(); }

    public override Void SetLength(Int64 value) { throw new NotSupportedException(); }

    public override Void Close() => __inner.Close();
}

////////// ////////// ////////// ////////// //////////

// A connection of the WebSocket protocol: one that the program connected (ClientWebSocket) or accepted (AcceptWebSocketAsync). One send and one
// receive can run at the same time (the program does not start two sends, or two receives, together).
public class WebSocket : IDisposable
{
    internal WebSocket(Stream stream, Boolean isServer, String? subProtocol)
    {
        __stream = stream;
        __server = isServer;
        __subProtocol = subProtocol;
        __state = WebSocketState.Open;
        __sendLock = new SemaphoreSlim(1);
        __random = new RandomNumberGenerator();
    }

    // An object that is not connected (ClientWebSocket connects it).
    internal WebSocket()
    {
        __server = false;
        __state = WebSocketState.None;
        __sendLock = new SemaphoreSlim(1);
        __random = new RandomNumberGenerator();
    }

    public WebSocketState State => __state;

    public String? SubProtocol => __subProtocol;

    // How the other side closed: null while it has not (and 1005 when its frame had no code); CloseStatusDescription is its reason.
    public Int32? CloseStatus => __closeStatus;

    public String? CloseStatusDescription => __closeDescription;

    // The limit of the frames that a peer may send for ReceiveMessageAsync (a message that is longer is a close with the code 1009).
    public Int32 MaxMessageSize
    {
        get { return __maxMessage; }
        set { __maxMessage = value; }
    }

    internal Void Attach(Stream stream, String? subProtocol)
    {
        __stream = stream;
        __subProtocol = subProtocol;
        __state = WebSocketState.Open;
    }

    internal Void SetState(WebSocketState state)
    {
        __state = state;
    }

    ////////// ////////// ////////// ////////// //////////
    // Sending

    public Task SendAsync(UInt8[] buffer, Int32 offset, Int32 count, WebSocketMessageType messageType, Boolean endOfMessage, CancellationToken cancellationToken)
    {
        if (buffer == null || offset < 0 || count < 0 || offset > buffer.Length || count > buffer.Length - offset)
            throw new OutOfRangeException();

        if (messageType == WebSocketMessageType.Close)
            throw new ArgumentException("a close is sent by CloseAsync");

        if (__state != WebSocketState.Open && __state != WebSocketState.CloseReceived)
            throw new WebSocketException("the connection is not open (" + ((Int32)__state).ToString() + ")");

        Int32 opcode = __continuing? 0 : (messageType == WebSocketMessageType.Text? 1 : 2);
        __continuing = !endOfMessage;

        await __SendFrame(opcode, endOfMessage, buffer, offset, count, cancellationToken);
    }

    public Task SendAsync(UInt8[] buffer, Int32 offset, Int32 count, WebSocketMessageType messageType, Boolean endOfMessage)
    {
        await SendAsync(buffer, offset, count, messageType, endOfMessage, CancellationToken.None);
    }

    // A whole message in one frame.
    public Task SendTextAsync(String text, CancellationToken cancellationToken)
    {
        UInt8[] bytes = Encoding.UTF8.GetBytes(text);
        await SendAsync(bytes, 0, bytes.Length, WebSocketMessageType.Text, true, cancellationToken);
    }

    public Task SendTextAsync(String text)
    {
        await SendTextAsync(text, CancellationToken.None);
    }

    public Task SendBinaryAsync(UInt8[] data, CancellationToken cancellationToken)
    {
        await SendAsync(data, 0, data.Length, WebSocketMessageType.Binary, true, cancellationToken);
    }

    public Task SendBinaryAsync(UInt8[] data)
    {
        await SendBinaryAsync(data, CancellationToken.None);
    }

    // A ping: the other side answers with a pong (the answer is dropped by ReceiveAsync). The data is at most 125 bytes.
    public Task SendPingAsync(UInt8[] data, CancellationToken cancellationToken)
    {
        if (data.Length > 125)
            throw new ArgumentException("the data of a ping is at most 125 bytes");

        if (__state != WebSocketState.Open && __state != WebSocketState.CloseReceived)
            throw new WebSocketException("the connection is not open (" + ((Int32)__state).ToString() + ")");

        await __SendFrame(9, true, data, 0, data.Length, cancellationToken);
    }

    public Task SendPingAsync(UInt8[] data)
    {
        await SendPingAsync(data, CancellationToken.None);
    }

    // Sends a frame: the header, the key of the mask and the masked data (the frames of a client are masked).
    private Task __SendFrame(Int32 opcode, Boolean fin, UInt8[] data, Int32 offset, Int32 count, CancellationToken token)
    {
        Int32 headSize = 2 + (count < 126? 0 : (count <= 65535? 2 : 8)) + (__server? 0 : 4);
        UInt8[] frame = new UInt8[headSize + count];

        frame[0] = (UInt8)((fin? 128 : 0) | opcode);

        Int32 at = 2;
        Int32 maskBit = __server? 0 : 128;

        if (count < 126)
        {
            frame[1] = (UInt8)(maskBit | count);
        }
        else if (count <= 65535)
        {
            frame[1] = (UInt8)(maskBit | 126);
            frame[2] = (UInt8)(count >> 8);
            frame[3] = (UInt8)(count & 255);
            at = 4;
        }
        else
        {
            frame[1] = (UInt8)(maskBit | 127);
            frame[6] = (UInt8)((count >> 24) & 255);
            frame[7] = (UInt8)((count >> 16) & 255);
            frame[8] = (UInt8)((count >> 8) & 255);
            frame[9] = (UInt8)(count & 255);
            at = 10;
        }

        if (__server)
        {
            for (Int32 k = 0; k < count; k++)
                frame[at + k] = data[offset + k];
        }
        else
        {
            UInt8[] key = new UInt8[4];
            __random.GetBytes(key);

            for (Int32 k = 0; k < 4; k++)
                frame[at + k] = key[k];

            at = at + 4;
            for (Int32 k = 0; k < count; k++)
                frame[at + k] = (UInt8)(data[offset + k] ^ key[k & 3]);
        }

        await __sendLock.WaitAsync();

        try
        {
            await __stream.WriteAsync(frame, 0, frame.Length, token);
        }
        catch (OperationCanceledException e)
        {
            throw e;
        }
        catch (Exception e)
        {
            __Fail();
            throw new WebSocketException("the frame could not be sent: " + e.Message);
        }
        finally
        {
            __sendLock.Release();
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Receiving

    // Reads a piece of a message into the buffer. A message of the type Close is the end: the answer to it is sent. A ping is answered and the
    // next frame is read. The result tells the number of bytes, the type, and whether the message ends with them.
    public Task<WebSocketReceiveResult> ReceiveAsync(UInt8[] buffer, Int32 offset, Int32 count, CancellationToken cancellationToken)
    {
        if (buffer == null || offset < 0 || count <= 0 || offset > buffer.Length || count > buffer.Length - offset)
            throw new OutOfRangeException();

        if (__state != WebSocketState.Open && __state != WebSocketState.CloseSent)
            throw new WebSocketException("the connection is not open (" + ((Int32)__state).ToString() + ")");

        for (;;)
        {
            if (__remaining == 0 && !__inFrame)
            {
                WebSocketReceiveResult? control = await __ReadHead(cancellationToken);
                if (control != null)
                    return control;

                // A control frame was handled: the next one. A frame of data that has no bytes is a result of 0 bytes.
                if (!__inFrame)
                    continue;

                if (__remaining == 0)
                {
                    __inFrame = false;
                    Boolean last = __final;
                    WebSocketMessageType kind = __messageType == 1? WebSocketMessageType.Text : WebSocketMessageType.Binary;

                    if (last)
                        __messageType = 0;

                    return new WebSocketReceiveResult(0, kind, last);
                }
            }

            Int32 want = count;
            if ((Int64)want > __remaining)
                want = (Int32)__remaining;

            Int32 got = await __stream.ReadAsync(buffer, offset, want, cancellationToken);
            if (got <= 0)
            {
                __Fail();
                throw new WebSocketException("the connection was closed without a close frame");
            }

            // The frames of a client are masked (the ones of a server are not).
            if (__server)
            {
                for (Int32 k = 0; k < got; k++)
                {
                    buffer[offset + k] = (UInt8)(buffer[offset + k] ^ __mask[__maskAt & 3]);
                    __maskAt = __maskAt + 1;
                }
            }

            __remaining = __remaining - (Int64)got;

            Boolean end = false;
            WebSocketMessageType type = __messageType == 1? WebSocketMessageType.Text : WebSocketMessageType.Binary;

            if (__remaining == 0)
            {
                __inFrame = false;
                end = __final;

                if (end)
                    __messageType = 0;
            }

            return new WebSocketReceiveResult(got, type, end);
        }
    }

    public Task<WebSocketReceiveResult> ReceiveAsync(UInt8[] buffer, Int32 offset, Int32 count)
    {
        return await ReceiveAsync(buffer, offset, count, CancellationToken.None);
    }

    // The whole next message (null when the other side closed, after the answer was sent): the pieces are put together, up to MaxMessageSize.
    public Task<WebSocketMessage?> ReceiveMessageAsync(CancellationToken cancellationToken)
    {
        MemoryStream message = new MemoryStream();
        UInt8[] buffer = new UInt8[4096];
        WebSocketMessageType type = WebSocketMessageType.Binary;

        for (;;)
        {
            WebSocketReceiveResult result = await ReceiveAsync(buffer, 0, buffer.Length, cancellationToken);

            if (result.MessageType == WebSocketMessageType.Close)
                return null;

            type = result.MessageType;
            message.Write(buffer, 0, result.Count);

            if (message.Length > (Int64)__maxMessage)
            {
                await CloseOutputAsync(WebSocketCloseStatus.MessageTooBig, "the message is too long", cancellationToken);
                throw new WebSocketException("the message is longer than MaxMessageSize");
            }

            if (result.EndOfMessage)
                return new WebSocketMessage(type, message.ToArray());
        }
    }

    public Task<WebSocketMessage?> ReceiveMessageAsync()
    {
        return await ReceiveMessageAsync(CancellationToken.None);
    }

    // The text of the next message (null when the other side closed). A message that is not text is a WebSocketException.
    public Task<String?> ReceiveTextAsync(CancellationToken cancellationToken)
    {
        WebSocketMessage? message = await ReceiveMessageAsync(cancellationToken);
        if (message == null)
            return null;

        if (message.MessageType != WebSocketMessageType.Text)
            throw new WebSocketException("the message is not text");

        return message.Text;
    }

    public Task<String?> ReceiveTextAsync()
    {
        return await ReceiveTextAsync(CancellationToken.None);
    }

    // Reads the head of the next frame. A control frame is handled and null is given; a close gives the result. For a frame of data the state of
    // the frame is set (__inFrame, __remaining, __final, __mask).
    private Task<WebSocketReceiveResult?> __ReadHead(CancellationToken token)
    {
        UInt8[] head = new UInt8[2];
        await __ReadExactly(head, 2, token);

        Int32 first = (Int32)head[0], second = (Int32)head[1];
        Boolean fin = (first & 128) != 0;
        Int32 opcode = first & 15;
        Boolean masked = (second & 128) != 0;
        Int64 length = (Int64)(second & 127);

        if ((first & 112) != 0)
            await __ProtocolError(token, "a frame has reserved bits");

        if (masked != __server)
            await __ProtocolError(token, __server? "a frame of the client is not masked" : "a frame of the server is masked");

        if (length == 126)
        {
            UInt8[] extra = new UInt8[2];
            await __ReadExactly(extra, 2, token);
            length = (Int64)((Int32)extra[0] * 256 + (Int32)extra[1]);
        }
        else if (length == 127)
        {
            UInt8[] extra = new UInt8[8];
            await __ReadExactly(extra, 8, token);

            length = 0;
            for (Int32 k = 0; k < 8; k++)
                length = length * 256 + (Int64)extra[k];

            if (length < 0)
                await __ProtocolError(token, "the length of a frame is not valid");
        }

        if (masked)
        {
            __mask = new UInt8[4];
            await __ReadExactly(__mask, 4, token);
            __maskAt = 0;
        }

        // The control frames: at most 125 bytes, never in pieces.
        if (opcode >= 8)
        {
            if (!fin || length > 125 || opcode > 10 || opcode < 8)
                await __ProtocolError(token, "a control frame is not valid");

            UInt8[] payload = new UInt8[(Int32)length];
            await __ReadExactly(payload, payload.Length, token);

            if (masked)
            {
                for (Int32 k = 0; k < payload.Length; k++)
                    payload[k] = (UInt8)(payload[k] ^ __mask[k & 3]);
            }

            if (opcode == 9)
            {
                // The ping: the same data comes back (a pong), unless the connection is closing.
                if (__state == WebSocketState.Open)
                    await __SendFrame(10, true, payload, 0, payload.Length, token);

                return null;
            }

            if (opcode == 10)
                return null;

            return await __OnClose(payload, token);
        }

        // The frames of data: the first one has the type of the message, the next ones continue it.
        if (opcode == 0)
        {
            if (__messageType == 0)
                await __ProtocolError(token, "a frame continues a message that was not started");
        }
        else if (opcode == 1 || opcode == 2)
        {
            if (__messageType != 0)
                await __ProtocolError(token, "a message is started before the last one ended");

            __messageType = opcode;
        }
        else
        {
            await __ProtocolError(token, "the opcode of a frame is not known");
        }

        __inFrame = true;
        __remaining = length;
        __final = fin;
        return null;
    }

    // The close frame of the other side: its code and reason are kept, the answer is sent when the connection was open.
    private Task<WebSocketReceiveResult> __OnClose(UInt8[] payload, CancellationToken token)
    {
        Int32 status = 1005;
        String reason = "";

        if (payload.Length >= 2)
        {
            status = (Int32)payload[0] * 256 + (Int32)payload[1];
            reason = Encoding.UTF8.GetString(payload, 2, payload.Length - 2);
        }

        __closeStatus = status;
        __closeDescription = reason;

        if (__state == WebSocketState.Open)
        {
            __state = WebSocketState.CloseReceived;

            try
            {
                await __SendClose(status == 1005? 1000 : status, "", token);
            }
            catch (Exception e)
            {
            }

            __state = WebSocketState.Closed;
            __Shut();
        }
        else
        {
            // The answer to the close that this side sent.
            __state = WebSocketState.Closed;
            __Shut();
        }

        return new WebSocketReceiveResult(0, WebSocketMessageType.Close, true, status, reason);
    }

    private Task __SendClose(Int32 status, String reason, CancellationToken token)
    {
        UInt8[] text = Encoding.UTF8.GetBytes(reason);
        if (text.Length > 123)
            throw new ArgumentException("the reason of a close is at most 123 bytes");

        UInt8[] payload = new UInt8[2 + text.Length];
        payload[0] = (UInt8)(status >> 8);
        payload[1] = (UInt8)(status & 255);

        for (Int32 k = 0; k < text.Length; k++)
            payload[2 + k] = text[k];

        await __SendFrame(8, true, payload, 0, payload.Length, token);
    }

    // The frame is not valid: a close with the code 1002 is sent, the other side gets a second to read it and close (the connection is not reset
    // under it), and the exception is thrown.
    private Task __ProtocolError(CancellationToken token, String message)
    {
        try
        {
            if (__state == WebSocketState.Open)
            {
                await __SendClose(1002, "", token);
                __state = WebSocketState.CloseSent;

                CancellationTokenSource limit = new CancellationTokenSource();
                limit.CancelAfter(1000);

                UInt8[] drop = new UInt8[512];
                while (true)
                {
                    Int32 n = await __stream.ReadAsync(drop, 0, drop.Length, limit.Token);
                    if (n <= 0)
                        break;
                }
            }
        }
        catch (Exception e)
        {
        }

        __Fail();
        throw new WebSocketException(message);
    }

    // Reads exactly count bytes.
    private Task __ReadExactly(UInt8[] buffer, Int32 count, CancellationToken token)
    {
        Int32 done = 0;
        while (done < count)
        {
            Int32 n = await __stream.ReadAsync(buffer, done, count - done, token);
            if (n <= 0)
            {
                __Fail();
                throw new WebSocketException("the connection was closed without a close frame");
            }

            done = done + n;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Closing

    // The close handshake: sends the close frame, then waits for the one of the other side (the messages that come before it are dropped). The
    // connection is closed when it came.
    public Task CloseAsync(WebSocketCloseStatus closeStatus, String? statusDescription, CancellationToken cancellationToken)
    {
        if (__state == WebSocketState.Closed || __state == WebSocketState.Aborted)
            return;

        if (__state == WebSocketState.Open)
        {
            await __SendClose((Int32)closeStatus, statusDescription == null? "" : statusDescription, cancellationToken);
            __state = WebSocketState.CloseSent;
        }
        else if (__state == WebSocketState.CloseReceived)
        {
            await __SendClose((Int32)closeStatus, statusDescription == null? "" : statusDescription, cancellationToken);
            __state = WebSocketState.Closed;
            __Shut();
            return;
        }

        UInt8[] drop = new UInt8[1024];
        while (__state == WebSocketState.CloseSent)
        {
            WebSocketReceiveResult result = await ReceiveAsync(drop, 0, drop.Length, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
                break;
        }
    }

    public Task CloseAsync(WebSocketCloseStatus closeStatus, String? statusDescription)
    {
        await CloseAsync(closeStatus, statusDescription, CancellationToken.None);
    }

    // Sends the close frame and does not wait for the answer (ReceiveAsync gives it).
    public Task CloseOutputAsync(WebSocketCloseStatus closeStatus, String? statusDescription, CancellationToken cancellationToken)
    {
        if (__state != WebSocketState.Open && __state != WebSocketState.CloseReceived)
            throw new WebSocketException("the connection is not open (" + ((Int32)__state).ToString() + ")");

        await __SendClose((Int32)closeStatus, statusDescription == null? "" : statusDescription, cancellationToken);

        if (__state == WebSocketState.Open)
        {
            __state = WebSocketState.CloseSent;
        }
        else
        {
            __state = WebSocketState.Closed;
            __Shut();
        }
    }

    // The connection is closed at once, without the handshake.
    public Void Abort()
    {
        __Fail();
    }

    public Void Dispose()
    {
        if (__state != WebSocketState.Closed)
            __state = WebSocketState.Aborted;

        __Shut();
    }

    private Void __Fail()
    {
        __state = WebSocketState.Aborted;
        __Shut();
    }

    private Void __Shut()
    {
        Stream? stream = __stream;
        if (stream == null)
            return;

        try
        {
            stream.Close();
        }
        catch (Exception e)
        {
        }
    }

    private Stream? __stream;
    private Boolean __server;
    private String? __subProtocol;
    private WebSocketState __state;
    private SemaphoreSlim __sendLock;
    private RandomNumberGenerator __random;
    private Boolean __continuing;
    private Int32? __closeStatus;
    private String? __closeDescription;
    private Int32 __maxMessage = 16777216;

    // The frame that is being read.
    private Boolean __inFrame;
    private Int64 __remaining;
    private Boolean __final;
    private Int32 __messageType;
    private UInt8[] __mask = new UInt8[4];
    private Int32 __maskAt;
}

////////// ////////// ////////// ////////// //////////

// What a client adds to the request of the upgrade, and how it checks the certificate of a server of wss.
public class ClientWebSocketOptions
{
    private List<String> __subProtocols = new List<String>();
    private HttpHeaders __headers = new HttpHeaders();
    private SslClientAuthenticationOptions? __ssl;

    // A protocol that is offered (the server chooses one: ClientWebSocket.SubProtocol).
    public Void AddSubProtocol(String subProtocol)
    {
        __subProtocols.Add(subProtocol);
    }

    // A header of the request (Origin, Authorization, a cookie).
    public Void SetRequestHeader(String name, String value)
    {
        __headers.Set(name, value);
    }

    // What is trusted for wss (the same as HttpClient.SslOptions).
    public SslClientAuthenticationOptions? SslOptions
    {
        get { return __ssl; }
        set { __ssl = value; }
    }

    internal List<String> SubProtocols => __subProtocols;

    internal HttpHeaders Headers => __headers;
}

// The client: ConnectAsync makes the connection and the upgrade; then the methods of WebSocket.
public class ClientWebSocket : WebSocket
{
    public ClientWebSocket()
    {
        __options = new ClientWebSocketOptions();
    }

    public ClientWebSocketOptions Options => __options;

    // Connects to a ws:// or wss:// address (the scheme http and https is accepted too). A server that does not upgrade is a WebSocketException.
    public Task ConnectAsync(Uri uri, CancellationToken cancellationToken)
    {
        if (State != WebSocketState.None)
            throw new InvalidOperationException("the socket was used");

        if (uri.Scheme != "ws" && uri.Scheme != "wss" && uri.Scheme != "http" && uri.Scheme != "https")
            throw new ArgumentException("the address is not a ws or wss one");

        SetState(WebSocketState.Connecting);
        Boolean secure = uri.Scheme == "wss" || uri.Scheme == "https";

        Socket socket = new Socket();

        try
        {
            IPAddress address = await Dns.GetHostAddressAsync(uri.Host);
            socket.NoDelay = true;
            await socket.ConnectAsync(new IPEndPoint(address, uri.Port), cancellationToken);

            Stream stream = new NetworkStream(socket, true);

            if (secure)
            {
                SslStream ssl = new SslStream(stream, true);
                SslClientAuthenticationOptions options = new SslClientAuthenticationOptions();
                options.TargetHost = uri.Host;

                SslClientAuthenticationOptions? given = __options.SslOptions;
                if (given != null)
                {
                    options.TrustedRoots = given.TrustedRoots;
                    options.RemoteCertificateValidationCallback = given.RemoteCertificateValidationCallback;
                    options.VerificationTime = given.VerificationTime;
                }

                try
                {
                    ssl.AuthenticateAsClient(options);
                }
                catch (AuthenticationException e)
                {
                    throw new WebSocketException("the TLS connection to " + uri.Host + " failed: " + e.Message);
                }

                stream = ssl;
            }

            // The request of the upgrade.
            UInt8[] keyBytes = new UInt8[16];
            new RandomNumberGenerator().GetBytes(keyBytes);
            String key = Convert.ToBase64String(keyBytes);

            HttpHeaders sent = new HttpHeaders();
            sent.Add("Host", uri.IsDefaultPort? uri.Host : uri.Host + ":" + uri.Port);
            sent.Add("Upgrade", "websocket");
            sent.Add("Connection", "Upgrade");
            sent.Add("Sec-WebSocket-Key", key);
            sent.Add("Sec-WebSocket-Version", "13");

            if (__options.SubProtocols.Count > 0)
                sent.Add("Sec-WebSocket-Protocol", String.Join(", ", __options.SubProtocols.ToArray()));

            for (Int32 k = 0; k < __options.Headers.Count; k++)
                sent.Set(__options.Headers.NameAt(k), __options.Headers.ValueAt(k));

            UInt8[] head = HttpText.Head("GET " + uri.PathAndQuery + " HTTP/1.1", sent);
            await stream.WriteAsync(head, 0, head.Length, cancellationToken);

            // The answer: 101, the proof that the server knows the protocol (the hash of the key), the protocol that it chose.
            WireReader reader = new WireReader(stream, cancellationToken);
            String? status = await reader.ReadLine();
            if (status == null)
                throw new WebSocketException("the server closed the connection without an answer");

            String[] parts = status.Split(' ');
            if (parts.Length < 2 || parts[1] != "101")
                throw new WebSocketException("the server did not upgrade the connection: " + status);

            HttpHeaders received = await reader.ReadHeaders();

            String? upgrade = received.GetValue("Upgrade");
            String? connection = received.GetValue("Connection");
            String? accept = received.GetValue("Sec-WebSocket-Accept");

            if (upgrade == null || upgrade.ToLower() != "websocket" || connection == null || !connection.ToLower().Contains("upgrade"))
                throw new WebSocketException("the answer is not an upgrade to a WebSocket");

            if (accept == null || accept.Trim() != WebSocketHandshake.AcceptKey(key))
                throw new WebSocketException("the Sec-WebSocket-Accept of the answer is not the one of the key");

            String? chosen = received.GetValue("Sec-WebSocket-Protocol");
            if (chosen != null)
            {
                chosen = chosen.Trim();
                if (!__options.SubProtocols.Contains(chosen))
                    throw new WebSocketException("the server chose a protocol that was not offered: " + chosen);
            }

            Attach(new PrefixedStream(stream, reader.TakeBuffered()), chosen);
        }
        catch (Exception e)
        {
            socket.Close();
            SetState(WebSocketState.Closed);
            throw e;
        }
    }

    public Task ConnectAsync(Uri uri)
    {
        await ConnectAsync(uri, CancellationToken.None);
    }

    private ClientWebSocketOptions __options;
}

////////// ////////// ////////// ////////// //////////

internal static class WebSocketHandshake
{
    // The proof of the server: the hash of the key and of a constant of the protocol.
    public static String AcceptKey(String key)
    {
        UInt8[] bytes = Encoding.UTF8.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11");
        return Convert.ToBase64String(SHA1.HashData(bytes));
    }
}
