// WebSocket (RFC 6455): the handshake (the key of the RFC), text and binary messages of every length of the header (7, 16 and 64 bits), messages in many frames, the pieces of
// a message that is longer than the buffer, pings, the close handshake of both sides, the frames of the RFC (masked and not), the protocol errors, a server that is
// not a WebSocket one, and the protocols.

/* EXPECT

uri ws True False 443 /chat?x=1
state 0
connected 2 v2
text 8 19990 30028
binary Binary 000102fdfeff
empty Text 0
size 125 True
size 500 True
size 2000 True
size 8000 True
size 32000 True
size 128000 True
frames one-two-three
pieces 700,300,700,300,500! 2500
ping after ping
closed by server True 5 1008 asked to
no protocol []
closed by client 5 1000 
send after close True
handshake HTTP/1.1 101 Switching Protocols | Upgrade: websocket | Connection: Upgrade | Sec-WebSocket-Accept: s3pPLMBiTxaQ9kYGzzhZRbK+xOo=
rfc 810548656c6c6f
unmasked 880203ea
not upgraded the server did not upgrade the connection: HTTP/1.1 200 OK
plain 426 upgrade required
done

*/

import System;

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using language async;
using language csharp;

class Program
{
    static String Hex(UInt8[] bytes, Int32 count)
    {
        StringBuilder sb = new StringBuilder();
        for (Int32 k = 0; k < count; k++)
            sb.Append(((Int32)bytes[k]).ToString("x2"));

        return sb.ToString();
    }

    // The server: echoes what it gets (text and binary), "close-me" makes it close, "bye" ends the echo.
    static Task Echo(HttpListenerContext context)
    {
        if (!context.IsWebSocketRequest)
        {
            context.Response.StatusCode = 426;
            context.Response.Write("upgrade required");
            return;
        }

        String? protocol = null;
        String[] requested = context.RequestedSubProtocols;
        if (requested.Length > 0)
            protocol = requested[requested.Length - 1];

        WebSocket socket = await context.AcceptWebSocketAsync(protocol);
        UInt8[] buffer = new UInt8[1000];

        for (;;)
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, 0, buffer.Length);
            if (result.MessageType == WebSocketMessageType.Close)
                return;

            // The text "close-me" is answered by a close from the server.
            if (result.MessageType == WebSocketMessageType.Text && result.Count == 8 && Encoding.UTF8.GetString(buffer, 0, 8) == "close-me")
            {
                await socket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "asked to");
                return;
            }

            await socket.SendAsync(buffer, 0, result.Count, result.MessageType, result.EndOfMessage);
        }
    }

    static Task Plain(HttpListenerContext context)
    {
        context.Response.Write("hi");
        return Task.CompletedTask;
    }

    static Task<String> Run()
    {
        HttpListener listener = new HttpListener();
        listener.Prefixes.Add("http://127.0.0.1:0/");
        listener.Start();

        CancellationTokenSource stop = new CancellationTokenSource();
        Task serving = listener.Serve(Echo, stop.Token);
        Int32 port = listener.Port;

        // The ws address.
        Uri address = new Uri("ws://127.0.0.1:" + port + "/chat?x=1");
        Console.WriteLine("uri " + address.Scheme + " " + (address.Port == port) + " " + address.IsDefaultPort + " " + new Uri("wss://example.com/a").Port + " " + address.PathAndQuery);

        // Text, binary and the sizes of the headers.
        ClientWebSocket client = new ClientWebSocket();
        client.Options.AddSubProtocol("v1");
        client.Options.AddSubProtocol("v2");
        client.Options.SetRequestHeader("Origin", "http://example.com");
        Console.WriteLine("state " + (Int32)client.State);
        await client.ConnectAsync(address);
        Console.WriteLine("connected " + (Int32)client.State + " " + client.SubProtocol);

        await client.SendTextAsync("hello 世界");
        String echoed = await client.ReceiveTextAsync();
        Console.WriteLine("text " + echoed.Length + " " + (Int32)echoed[6] + " " + (Int32)echoed[7]);

        UInt8[] binary = new UInt8[] { 0, 1, 2, 253, 254, 255 };
        await client.SendBinaryAsync(binary);
        WebSocketMessage message = await client.ReceiveMessageAsync();
        Console.WriteLine("binary " + message.MessageType + " " + Hex(message.Data, message.Data.Length));

        String empty = "";
        await client.SendTextAsync(empty);
        WebSocketMessage emptyMessage = await client.ReceiveMessageAsync();
        Console.WriteLine("empty " + emptyMessage.MessageType + " " + emptyMessage.Data.Length);

        for (Int32 size = 125; size <= 130000; size = size * 4)
        {
            UInt8[] big = new UInt8[size];
            for (Int32 k = 0; k < size; k++)
                big[k] = (UInt8)((k * 7 + size) & 255);

            await client.SendBinaryAsync(big);
            WebSocketMessage back = await client.ReceiveMessageAsync();

            Boolean same = back.Data.Length == size;
            for (Int32 k = 0; same && k < size; k++)
                same = back.Data[k] == big[k];

            Console.WriteLine("size " + size + " " + same);
        }

        // A message in many frames: the server gets the pieces and sends them back.
        UInt8[] a = Encoding.UTF8.GetBytes("one-"), b = Encoding.UTF8.GetBytes("two-"), c = Encoding.UTF8.GetBytes("three");
        await client.SendAsync(a, 0, a.Length, WebSocketMessageType.Text, false);
        await client.SendAsync(b, 0, b.Length, WebSocketMessageType.Text, false);
        await client.SendAsync(c, 0, c.Length, WebSocketMessageType.Text, true);
        Console.WriteLine("frames " + await client.ReceiveTextAsync());

        // A message that is longer than the buffer comes in pieces.
        UInt8[] long1 = new UInt8[2500];
        for (Int32 k = 0; k < long1.Length; k++)
            long1[k] = (UInt8)(65 + k % 26);

        await client.SendAsync(long1, 0, long1.Length, WebSocketMessageType.Text, true);
        UInt8[] small = new UInt8[700];
        String pieces = "";
        Int32 total = 0;
        for (;;)
        {
            WebSocketReceiveResult piece = await client.ReceiveAsync(small, 0, small.Length);
            total = total + piece.Count;
            pieces = pieces + piece.Count + (piece.EndOfMessage? "!" : ",");

            if (piece.EndOfMessage)
                break;
        }

        Console.WriteLine("pieces " + pieces + " " + total);

        // A ping is answered with a pong (it is dropped): the next message is the one of the program.
        await client.SendPingAsync(new UInt8[] { 1, 2, 3 });
        await client.SendTextAsync("after ping");
        Console.WriteLine("ping " + await client.ReceiveTextAsync());

        // The server closes: the text "close-me" makes it send a close frame.
        await client.SendTextAsync("close-me");
        WebSocketMessage closed = await client.ReceiveMessageAsync();
        Console.WriteLine("closed by server " + (closed == null) + " " + (Int32)client.State + " " + client.CloseStatus + " " + client.CloseStatusDescription);
        client.Dispose();

        // The client closes: the handshake is done.
        ClientWebSocket second = new ClientWebSocket();
        await second.ConnectAsync(address);
        Console.WriteLine("no protocol [" + second.SubProtocol + "]");
        await second.SendTextAsync("x");
        await second.ReceiveTextAsync();
        await second.CloseAsync(WebSocketCloseStatus.NormalClosure, "done");
        Console.WriteLine("closed by client " + (Int32)second.State + " " + second.CloseStatus + " " + second.CloseStatusDescription);

        Boolean refused = false;
        try
        {
            await second.SendTextAsync("late");
        }
        catch (WebSocketException e)
        {
            refused = true;
        }

        Console.WriteLine("send after close " + refused);

        // The frames of the RFC (5.7): a masked "Hello", and the answer is not masked.
        Socket raw = new Socket();
        await raw.ConnectAsync(new IPEndPoint(IPAddress.Loopback, port));
        NetworkStream rawStream = new NetworkStream(raw, true);

        String request = "GET /chat HTTP/1.1\r\nHost: 127.0.0.1\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\nSec-WebSocket-Version: 13\r\n\r\n";
        UInt8[] requestBytes = Encoding.UTF8.GetBytes(request);
        await rawStream.WriteAsync(requestBytes, 0, requestBytes.Length);

        // The head of the answer ends with an empty line.
        StringBuilder head = new StringBuilder();
        UInt8[] one = new UInt8[1];
        while (!head.ToString().EndsWith("\r\n\r\n"))
        {
            Int32 n = await rawStream.ReadAsync(one, 0, 1);
            if (n == 0)
                break;

            head.Append(((Char)one[0]).ToString());
        }

        String[] headLines = head.ToString().Replace("\r", "").Split('\n');
        Console.WriteLine("handshake " + headLines[0] + " | " + headLines[1] + " | " + headLines[2] + " | " + headLines[3]);

        UInt8[] hello = new UInt8[] { 0x81, 0x85, 0x37, 0xfa, 0x21, 0x3d, 0x7f, 0x9f, 0x4d, 0x51, 0x58 };
        await rawStream.WriteAsync(hello, 0, hello.Length);
        UInt8[] answer = new UInt8[7];
        Int32 got = 0;
        while (got < 7)
            got = got + await rawStream.ReadAsync(answer, got, 7 - got);

        Console.WriteLine("rfc " + Hex(answer, 7));

        // A frame of a client that is not masked is a protocol error: the server closes with 1002.
        UInt8[] unmasked = new UInt8[] { 0x81, 0x05, 0x48, 0x65, 0x6c, 0x6c, 0x6f };
        await rawStream.WriteAsync(unmasked, 0, unmasked.Length);
        UInt8[] closing = new UInt8[4];
        got = 0;
        while (got < 4)
        {
            Int32 n = await rawStream.ReadAsync(closing, got, 4 - got);
            if (n == 0)
                break;

            got = got + n;
        }

        Console.WriteLine("unmasked " + Hex(closing, got));
        rawStream.Close();

        // A server that does not upgrade: the answer is not 101. A request that is not an upgrade is answered by the echo server with 426.
        HttpListener other = new HttpListener();
        other.Prefixes.Add("http://127.0.0.1:0/");
        other.Start();
        Task otherServing = other.Serve(Plain, stop.Token);

        String failure = "none";
        try
        {
            ClientWebSocket attempt = new ClientWebSocket();
            await attempt.ConnectAsync(new Uri("ws://127.0.0.1:" + other.Port + "/"));
        }
        catch (WebSocketException e)
        {
            failure = e.Message;
        }

        Console.WriteLine("not upgraded " + failure);

        HttpClient http = new HttpClient();
        HttpResponseMessage response = await http.GetAsync("http://127.0.0.1:" + port + "/plain");
        Console.WriteLine("plain " + (Int32)response.StatusCode + " " + await response.Content.ReadAsStringAsync());

        other.Stop();
        stop.Cancel();
        listener.Stop();
        return "done";
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Run().Result);
    }
}
