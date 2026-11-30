/*
 *  System.dll
 *
 *  HttpClient: HTTP/1.1 requests over TCP, and over TLS 1.3 for https (the certificate of the server is checked: SslOptions says what is trusted).
 */

using IO;
using IO.Compression;
using Net.Security;
using Net.Sockets;
using Text;
using Threading;
using Threading.Tasks;

namespace Net.Http;

////////// ////////// ////////// ////////// //////////

// Sends requests and gets the responses. A request opens a connection and closes it when the response was read (Connection: close),
// the body of the response is read all (the limit is MaxResponseContentBufferSize). The redirects (301, 302, 303, 307, 308) are
// followed up to MaxAutomaticRedirections times. A request that lasts more than Timeout is canceled (OperationCanceledException).
public class HttpClient : IDisposable
{
    private Uri? __baseAddress;
    private TimeSpan __timeout = new TimeSpan(1000000000);        // 100 seconds (ticks of 100 ns).
    private HttpHeaders __defaultHeaders = new HttpHeaders();
    private Int32 __maxRedirects = 10;
    private Int32 __maxBuffer = 16777216;
    private SslClientAuthenticationOptions? __sslOptions;
    private Boolean __decompress = true;

    // The bodies that are gzip or deflate (the header Content-Encoding) are decoded, and the requests say that they accept them. true by default.
    public Boolean AutomaticDecompression
    {
        get { return __decompress; }
        set { __decompress = value; }
    }

    // How the https connections are made: the roots that are trusted, the callback that decides about a certificate. null is the roots of the system.
    public SslClientAuthenticationOptions? SslOptions
    {
        get { return __sslOptions; }
        set { __sslOptions = value; }
    }

    public HttpClient()
    {
    }

    public HttpClient(Uri baseAddress)
    {
        __baseAddress = baseAddress;
    }

    // The address that the relative addresses are resolved against.
    public Uri? BaseAddress
    {
        get { return __baseAddress; }
        set { __baseAddress = value; }
    }

    public TimeSpan Timeout
    {
        get { return __timeout; }
        set { __timeout = value; }
    }

    // The headers that every request has (the ones that the request sets are not replaced).
    public HttpHeaders DefaultRequestHeaders => __defaultHeaders;

    public Int32 MaxAutomaticRedirections
    {
        get { return __maxRedirects; }
        set { __maxRedirects = value; }
    }

    public Int32 MaxResponseContentBufferSize
    {
        get { return __maxBuffer; }
        set { __maxBuffer = value; }
    }

    public Void Dispose()
    {
    }

    private Uri __Resolve(String address)
    {
        if (__baseAddress != null && !address.StartsWith("http://") && !address.StartsWith("https://"))
            return new Uri(__baseAddress, address);

        return new Uri(address);
    }

    public Task<HttpResponseMessage> GetAsync(String address)
    {
        return await SendAsync(new HttpRequestMessage(HttpMethod.Get, __Resolve(address)));
    }

    public Task<HttpResponseMessage> DeleteAsync(String address)
    {
        return await SendAsync(new HttpRequestMessage(HttpMethod.Delete, __Resolve(address)));
    }

    public Task<HttpResponseMessage> PostAsync(String address, HttpContent? content)
    {
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, __Resolve(address));
        request.Content = content;

        return await SendAsync(request);
    }

    public Task<HttpResponseMessage> PutAsync(String address, HttpContent? content)
    {
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Put, __Resolve(address));
        request.Content = content;

        return await SendAsync(request);
    }

    // The body of the response as text; HttpRequestException when the status is not a success.
    public Task<String> GetStringAsync(String address)
    {
        HttpResponseMessage response = await GetAsync(address);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public Task<UInt8[]> GetByteArrayAsync(String address)
    {
        HttpResponseMessage response = await GetAsync(address);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync();
    }

    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        return await SendAsync(request, CancellationToken.None);
    }

    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        CancellationTokenSource timeout = new CancellationTokenSource();
        timeout.CancelAfter(__timeout);

        CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        CancellationToken token = linked.Token;

        HttpMethod method = request.Method;
        Uri uri = request.RequestUri;
        HttpContent? content = request.Content;
        HttpResponseMessage response;

        for (Int32 redirects = 0;; redirects++)
        {
            response = await __Exchange(method, uri, request.Headers, content, token);

            Int32 status = response.StatusCode;
            String? location = response.Headers.GetValue("Location");

            Boolean redirect = status == 301 || status == 302 || status == 303 || status == 307 || status == 308;
            if (!redirect || location == null || redirects >= __maxRedirects)
                break;

            uri = new Uri(uri, location);

            // 301, 302 and 303 go on with a GET without a body, 307 and 308 repeat the request.
            if (status == 301 || status == 302 || status == 303)
            {
                method = HttpMethod.Get;
                content = null;
            }
        }

        return response;
    }

    // The bytes of a body that gzip or deflate made: the deflate of HTTP is the format of ZLib (some servers send the raw one).
    private static UInt8[] __Decompress(String encoding, UInt8[] data)
    {
        MemoryStream source = new MemoryStream(data);
        Stream decoder;

        if (encoding == "deflate")
        {
            Boolean zlib = data.Length >= 2 && (data[0] & 0x0F) == 8 && ((data[0] << 8) | data[1]) % 31 == 0;
            decoder = zlib ? new ZLibStream(source, CompressionMode.Decompress) : new DeflateStream(source, CompressionMode.Decompress);
        }
        else
        {
            decoder = new GZipStream(source, CompressionMode.Decompress);
        }

        MemoryStream result = new MemoryStream();
        UInt8[] buffer = new UInt8[4096];
        while (true)
        {
            Int32 n = decoder.Read(buffer, 0, buffer.Length);
            if (n <= 0)
                break;

            result.Write(buffer, 0, n);
        }

        return result.ToArray();
    }

    // The connection that is made safe by TLS: the handshake is done when it is called (the thread waits).
    private Stream __Secure(Stream network, String host)
    {
        SslStream ssl = new SslStream(network, true);

        SslClientAuthenticationOptions options = new SslClientAuthenticationOptions();
        options.TargetHost = host;

        if (__sslOptions != null)
        {
            options.TrustedRoots = __sslOptions.TrustedRoots;
            options.RemoteCertificateValidationCallback = __sslOptions.RemoteCertificateValidationCallback;
            options.VerificationTime = __sslOptions.VerificationTime;
        }

        try
        {
            ssl.AuthenticateAsClient(options);
        }
        catch (AuthenticationException e)
        {
            throw new HttpRequestException("the TLS connection to " + host + " failed: " + e.Message);
        }

        return ssl;
    }

    // One request and its response, on a connection of its own.
    private Task<HttpResponseMessage> __Exchange(HttpMethod method, Uri uri, HttpHeaders headers, HttpContent? content,
                                                 CancellationToken token)
    {
        IPAddress address = await Dns.GetHostAddressAsync(uri.Host);
        Socket socket = new Socket();

        try
        {
            socket.NoDelay = true;
            await socket.ConnectAsync(new IPEndPoint(address, uri.Port), token);

            Stream stream = new NetworkStream(socket, false);

            if (uri.Scheme == "https")
                stream = __Secure(stream, uri.Host);

            // The head and the body of the request.
            UInt8[] body = content == null ? new UInt8[0] : content.ToArray();

            HttpHeaders sent = new HttpHeaders();
            sent.Add("Host", uri.IsDefaultPort ? uri.Host : uri.Host + ":" + uri.Port);
            sent.Add("Connection", "close");

            if (content != null || method.Method == "POST" || method.Method == "PUT" || method.Method == "PATCH")
                sent.Add("Content-Length", body.Length.ToString());

            if (content != null)
            {
                for (Int32 k = 0; k < content.Headers.Count; k++)
                    sent.Add(content.Headers.NameAt(k), content.Headers.ValueAt(k));
            }

            for (Int32 k = 0; k < headers.Count; k++)
                sent.Set(headers.NameAt(k), headers.ValueAt(k));

            for (Int32 k = 0; k < __defaultHeaders.Count; k++)
            {
                if (!sent.Contains(__defaultHeaders.NameAt(k)))
                    sent.Add(__defaultHeaders.NameAt(k), __defaultHeaders.ValueAt(k));
            }

            if (__decompress && !sent.Contains("Accept-Encoding"))
                sent.Add("Accept-Encoding", "gzip, deflate");

            UInt8[] head = HttpText.Head(method.Method + " " + uri.PathAndQuery + " HTTP/1.1", sent);
            await stream.WriteAsync(head, 0, head.Length, token);

            if (body.Length > 0)
                await stream.WriteAsync(body, 0, body.Length, token);

            // The response.
            WireReader reader = new WireReader(stream, token);
            String? status = await reader.ReadLine();
            if (status == null)
                throw new HttpRequestException("the server closed the connection without a response");

            // "HTTP/1.1 200 OK"
            Int32 first = status.IndexOf(' ');
            if (first < 0 || !status.StartsWith("HTTP/"))
                throw new HttpRequestException("the status line is not valid: " + status);

            String rest = status.Substring(first + 1);
            Int32 second = rest.IndexOf(' ');
            String code = second < 0 ? rest : rest.Substring(0, second);

            Int64 number = HttpText.FromDecimal(code);
            if (number < 100 || number > 599)
                throw new HttpRequestException("the status code is not valid: " + status);

            HttpResponseMessage response = new HttpResponseMessage();
            response.StatusCode = (Int32)number;
            response.ReasonPhrase = second < 0 ? "" : rest.Substring(second + 1);

            HttpHeaders received = await reader.ReadHeaders();
            for (Int32 k = 0; k < received.Count; k++)
                response.Headers.Add(received.NameAt(k), received.ValueAt(k));

            // HEAD, 1xx, 204 and 304 have no body.
            Int32 s = response.StatusCode;
            UInt8[] data;

            if (method.Method == "HEAD" || s < 200 || s == 204 || s == 304)
                data = new UInt8[0];
            else
                data = await reader.ReadBody(received, true, __maxBuffer);

            // A body that is gzip or deflate is decoded: the headers of its encoding and of its length are not those of the data that the program gets.
            Boolean decoded = false;
            if (__decompress && data.Length > 0)
            {
                String encoding = "";
                for (Int32 k = 0; k < received.Count; k++)
                {
                    if (received.NameAt(k).ToLower() == "content-encoding")
                        encoding = received.ValueAt(k).Trim().ToLower();
                }

                if (encoding == "gzip" || encoding == "x-gzip" || encoding == "deflate")
                {
                    try
                    {
                        data = __Decompress(encoding, data);
                        decoded = true;
                    }
                    catch (InvalidDataException e)
                    {
                        throw new HttpRequestException("the body of the response is not valid " + encoding + " data: " + e.Message);
                    }
                }
            }

            response.Content = new ByteArrayContent(data);
            for (Int32 k = 0; k < received.Count; k++)
            {
                String lower = received.NameAt(k).ToLower();
                if (!lower.StartsWith("content-"))
                    continue;

                if (decoded && (lower == "content-encoding" || lower == "content-length"))
                    continue;

                response.Content.Headers.Add(received.NameAt(k), received.ValueAt(k));
            }

            if (decoded)
                response.Content.Headers.Add("Content-Length", data.Length.ToString());

            return response;
        }
        finally
        {
            socket.Close();
        }
    }
}
