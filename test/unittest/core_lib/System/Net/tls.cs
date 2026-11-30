// X.509 (the fields of a certificate, the names, the signatures, the chain up to a root that is trusted, the host name) and TLS 1.3 (the client
// and the server of this library speak to each other on the loopback: the keys of AES-GCM and ChaCha20, the check of the certificate, the
// errors, the callback, ALPN, a transfer of many records, an https request of HttpClient). The certificates were made by OpenSSL (a root of EC,
// an intermediate of RSA, the leaves of RSA and of EC); the times of the checks are given, so that the test does not depend on the date.

/* EXPECT
names CN=example.test | CN=Test Intermediate, O=Test Org | CN=Test Root, O=Test Org, C=US | Test Org Test Intermediate True
fields 31B0A4DCCE4977B21533F8EF42991738902BC186 3 11/29/2026 14:15:56 11/29/2027 14:15:56 40 864
kinds True True True False sha256RSA sha384ECDSA sha256ECDSA RSA ECC True True True False
san 2 example.test *.wild.test
signatures True False True True True
host True True True False False True False False
chain True 3 | False 65536 | False 65536 | False 1 | True True
rsa TLS_AES_128_GCM_SHA256 12288 CN=example.test alpn=h2 -> got 8 843
server ok True
ec TLS_AES_128_GCM_SHA256 12288 CN=ec.example.test alpn= -> got 11 1075
big TLS_AES_128_GCM_SHA256 12288 CN=example.test alpn= -> got 70003 8747092
wrong host refused: The certificate of the server is not valid (2)
no root refused: The certificate of the server is not valid (4)
expired refused: The certificate of the server is not valid (4)
callback accepts TLS_AES_128_GCM_SHA256 12288 CN=example.test alpn= -> got 6 648
callback refuses refused: The certificate of the server was refused by the callback (0)
https 200 secure
*/

import System;

using System;
using System.Collections;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;

class Program
{
    static String RootPem = "-----BEGIN CERTIFICATE-----\nMIIBrTCCAVKgAwIBAgIUMofgeM5xhdvZdLS6xqinHVeKgrowCgYIKoZIzj0EAwIw\nNDESMBAGA1UEAwwJVGVzdCBSb290MREwDwYDVQQKDAhUZXN0IE9yZzELMAkGA1UE\nBhMCVVMwHhcNMjYxMTI5MTQxNTU0WhcNMzYxMTI2MTQxNTU0WjA0MRIwEAYDVQQD\nDAlUZXN0IFJvb3QxETAPBgNVBAoMCFRlc3QgT3JnMQswCQYDVQQGEwJVUzBZMBMG\nByqGSM49AgEGCCqGSM49AwEHA0IABO6ZMnkeMNyJyrjQvw/na4AjXa7PwdQqd3DP\nV0m+Y9TQYkZ0ZVSyv72hXmsYhJPEUJSK+1ImDfjfH8Rw0LBgsOejQjBAMA8GA1Ud\nEwEB/wQFMAMBAf8wDgYDVR0PAQH/BAQDAgEGMB0GA1UdDgQWBBQD3ydmaaAxJv5l\ne53ykiYY2N6ZnTAKBggqhkjOPQQDAgNJADBGAiEAyjNXvXpewIAJhSEilQU3b/78\nyfFOvgDFcce3MuUXJpcCIQDr2ZDs1OXchO5ALtsTEYYM9A9dtbHkvWwhptozqLk1\n6A==\n-----END CERTIFICATE-----\n";
    static String InterPem = "-----BEGIN CERTIFICATE-----\nMIIClDCCAjmgAwIBAgIUBbqMK/NOuRFEvkmFZkBacqfOARswCgYIKoZIzj0EAwMw\nNDESMBAGA1UEAwwJVGVzdCBSb290MREwDwYDVQQKDAhUZXN0IE9yZzELMAkGA1UE\nBhMCVVMwHhcNMjYxMTI5MTQxNTU1WhcNMzExMTAzMTQxNTU1WjAvMRowGAYDVQQD\nDBFUZXN0IEludGVybWVkaWF0ZTERMA8GA1UECgwIVGVzdCBPcmcwggEiMA0GCSqG\nSIb3DQEBAQUAA4IBDwAwggEKAoIBAQCu5Sopo21gcUg3/RGKJDQGJ77HbJM9xrXl\n8W1iXPGBteoJF+EwscWVraWHZ0aTUezdiivl6rizM80jAA/0ZlqLj6K1kzZgJcxe\nK4OSfYT7bBFzoyf6IWmdDB2M9OTOBFMYLJ1G+OBIIUAaOUAwxF4ktG0MDuEEklc7\nYDEspBTxbOxAHjOpKymrqdPPwtzM08/9RSNuGGY3jv4y4tmHTqBXCAcKsz/IYSwq\ndc4pjnIuSLLA/xWDhc9PBRl1ydLlnqbYv5l2FvCpPYKY2l23PQyO3zHWACif4YUQ\nSIZEw0QcvioVOjIOcaHBaV+gyYDc5UVXvrxTlWxL3jCwc9ze9n9pAgMBAAGjYzBh\nMA8GA1UdEwEB/wQFMAMBAf8wDgYDVR0PAQH/BAQDAgEGMB0GA1UdDgQWBBRjm9UJ\nHmoimHgi1GJJz5VbMmKhKTAfBgNVHSMEGDAWgBQD3ydmaaAxJv5le53ykiYY2N6Z\nnTAKBggqhkjOPQQDAwNJADBGAiEA9GM+Zk0ZTSSm4FrE1MJf5S7kGMMdXYfQIcgY\nzLz1RkICIQCmAQDg0p+cNbeTuC1S98E/DiWEC9ZCETGJGsNjkXtZ8A==\n-----END CERTIFICATE-----\n";
    static String LeafPem = "-----BEGIN CERTIFICATE-----\nMIIDXDCCAkSgAwIBAgIUMbCk3M5Jd7IVM/jvQpkXOJArwYYwDQYJKoZIhvcNAQEL\nBQAwLzEaMBgGA1UEAwwRVGVzdCBJbnRlcm1lZGlhdGUxETAPBgNVBAoMCFRlc3Qg\nT3JnMB4XDTI2MTEyOTE0MTU1NloXDTI3MTEyOTE0MTU1NlowFzEVMBMGA1UEAwwM\nZXhhbXBsZS50ZXN0MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEApA5e\nA6GEJU4cs6c5Lqqn0JnODjUkdvmrptAh8i/u9faSKjq4ftsBesyudNwD0tGdxCkg\nUoEEwb30/AO1nxKeYSU1lAM9pJeRyI8FEtloWkwbrLDzwulbsiqIvy1HAC7+nhvk\nyJZzLyBEZPnn3Ok2LiJUPMsixpHiWQTOlTH22SHQenf3KhCiqJOcmthDhK8cIzi7\nYsNq1/Eo5Gd+XCSstU9sfiDulzJgALfIJUtSgPezCMclF+erRIsk57ZO6Pt+VdQ2\njXYZjv5548fujJKuNazyogtQXJRowhdoTyzZgv328qfBkH3OmbOW0HQT5+jw693A\nDFIOPOxmO0oJ8FhLWwIDAQABo4GHMIGEMAkGA1UdEwQCMAAwKgYDVR0RBCMwIYIM\nZXhhbXBsZS50ZXN0ggsqLndpbGQudGVzdIcECgECAzALBgNVHQ8EBAMCB4AwHQYD\nVR0OBBYEFIiA51w46NoBrqp9ZXxRdH5aSP4YMB8GA1UdIwQYMBaAFGOb1QkeaiKY\neCLUYknPlVsyYqEpMA0GCSqGSIb3DQEBCwUAA4IBAQBMCG7Ps48EBxuqtbtUywje\nEk/k3+m0SMNxNFaig3gQoE91WXzNbVrUcZwIS4mknncehhIuFWaQTt/Li61MaQOl\n+0Uao6XLiTXg1aTMMDnKbf8gZCAvA/ipDVqP6dmsW8+nUQQlXsa59qBeg1fUpgoH\na2swL65BJO+XAMciLysYH9eKnPICTlXJBf05w/ElpubpQ+iPqsaCr7vDbrUGdXvF\ndXfYXFUlG3tKoQbhfkyQdsppOiZ7sXP4G60YkIHcOyDU1hcokjgDa6kMCWb+sVo5\nxuCtlIjpbOgb4opRjv2j/tBzHl38fE9EIHtqcROeDBSJ/pSEEMA69VEX4F/BPA+D\n-----END CERTIFICATE-----\n";
    static String LeafKey = "-----BEGIN PRIVATE KEY-----\nMIIEvQIBADANBgkqhkiG9w0BAQEFAASCBKcwggSjAgEAAoIBAQCkDl4DoYQlThyz\npzkuqqfQmc4ONSR2+aum0CHyL+719pIqOrh+2wF6zK503APS0Z3EKSBSgQTBvfT8\nA7WfEp5hJTWUAz2kl5HIjwUS2WhaTBussPPC6VuyKoi/LUcALv6eG+TIlnMvIERk\n+efc6TYuIlQ8yyLGkeJZBM6VMfbZIdB6d/cqEKKok5ya2EOErxwjOLtiw2rX8Sjk\nZ35cJKy1T2x+IO6XMmAAt8glS1KA97MIxyUX56tEiyTntk7o+35V1DaNdhmO/nnj\nx+6Mkq41rPKiC1BclGjCF2hPLNmC/fbyp8GQfc6Zs5bQdBPn6PDr3cAMUg487GY7\nSgnwWEtbAgMBAAECggEAFM0Di5dPj4FTb03tGKcnpvHRaAjB6lnmszxhiXkdZc9R\nIgyW9vKiweSw2/1HeNP+GnCSehOEvGHu7YM05InyTePvYqh0iOl04QaNQKITMpvC\nyIcZKSX4a+Mrun2tqm7K9tYXkH1O9nMzaNAs31wsc/YDUz/4VVAK8HmFDfKrV0VX\nw2kbqJaW8KGQrnqJmYNb39OiddxW1Jw9NN9+hUSVcJI33/sEgbYqECIA2xuyXHTb\nbcjp5FwETfGt4DPsGodlvF1eqnZMQ0FmTte5M7Cxbkdgom3IRF9piMAlm+ZvqbPJ\nCRlNzMZnaxM/ykSWoyVVnNiZZUCT0B9plhHVg9IIhQKBgQDYaxVnR5h31Td7WXNK\ne2XaAP0sQ75tDoChJLc+fUIhEsxZLi6uKcwJmsvKQF57xaGlVtQ0aKeql9AhKyuK\ntsmRgb/S3rLnLcQp/3oLGrRppv38AujQIwc6/YKST07j0mCzj+qi/tQt741DS/M+\n9NGEJa92k6tQjho3EILtZ9vEbwKBgQDCD6Kr7ewgzmJb4cZS8rxkR18eQXwLHOl5\nIHs7ZThyjV9unxSKnyJZ1uiWe76gqKjid4qqKAk4hACxVBP1+8W/6uPJ5M0QWcB2\ny4SmBB4ZNhHgH0yQNZ4wDt6cO5pByBtqROQAmw2EVlTCGk+6BB0lsbusYqPIBzu9\n5tFKeotV1QKBgQCsoJ4uB9oCnDzpU2y3WL7hqjBIgrD+5LaN02+nlNqO7yO5bzEl\nE4oBj0xHRBkZuYc7D4utUl2LohUOoBTXTP5z5n9QgPtLlCIJLhP3j5GhROcLgnaa\nr5Yw486nTkOrTkB8equ64HH3QkH4EDkzWq1VL4pKl3frha47hhwpqtKOWQKBgC3F\nBEfqoJOIObiUAnOT3o0ELFH1fe0dD4/K8mWq1Opnn4d2q6CaMb7gqhC79NTtko9/\nREwnjy0uLP+l5eNRU22VV85JUXg2wucBzzJcrECj+QlUOHmWu8135FcS06oKKTUi\nNGhUKZb5yZnSHNWxnLJEPhBFX32Q/y0l4FzhlDVVAoGAI8MqlyIWexOUsWCSkMgD\nLuKkvMolW3FQ4O9rfL0Z4swqalGL5GqheHSfoa51cvvW6G5/XjEzcLCLSxFpSy1g\n/49ZRPgGX7f+/t/HlQjgl3sT5/MUcm82MDANwsUvNem8bfVhuVjkePsz+itzI1SS\n5282OYo+oy+rEqe/pvYCj+8=\n-----END PRIVATE KEY-----\n";
    static String EcLeafPem = "-----BEGIN CERTIFICATE-----\nMIIClDCCAXygAwIBAgIUMbCk3M5Jd7IVM/jvQpkXOJArwYcwDQYJKoZIhvcNAQEL\nBQAwLzEaMBgGA1UEAwwRVGVzdCBJbnRlcm1lZGlhdGUxETAPBgNVBAoMCFRlc3Qg\nT3JnMB4XDTI2MTEyOTIxNDIzMloXDTI3MTEyOTIxNDIzMlowGjEYMBYGA1UEAwwP\nZWMuZXhhbXBsZS50ZXN0MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEQT0Djra3\nZlEW0qZYtOYvyKRM+UFUXqPpqwGPSs4Cc9guPH+yrqMFJuTuZ4pQdl501ga63xNW\ndDKaVsRvsG8LwaOBhzCBhDAJBgNVHRMEAjAAMCoGA1UdEQQjMCGCDGV4YW1wbGUu\ndGVzdIILKi53aWxkLnRlc3SHBAoBAgMwCwYDVR0PBAQDAgeAMB0GA1UdDgQWBBT1\nv1AO/OeRDzuMqtn4l79tnT/ccDAfBgNVHSMEGDAWgBRjm9UJHmoimHgi1GJJz5Vb\nMmKhKTANBgkqhkiG9w0BAQsFAAOCAQEAFDTWMnw+vSCCuCGwCci0cEi/5+iQayUn\nrF9/Ejvrz1ydSQEPAZezpXELMwU5bnEk2kANX7Cb1m1OAWWxlbJnDjSvAeS5Ke/l\nPV2UQ0opzSNewM69kFfmg+X8WkDJjTx0Uc6coIpI4dMVaSQcyPYk7J2XgjeXfsle\n+t3MIaHndOxFaXh9ePv0jGGEvzxZg5KvjeQBL89kJYQ0pflxwMPhVNiQJsFn9Q1Y\nDVUsiVXUtRpAO6YdbpoB7tNPvpSKBhilSHmxBWzavXnmUEql/v3YTqywwqr3RluT\nYXA5lIpRcKnMg98F1sTTNn6Ik6Gyi0P8muLmMp2uITQg5nZEdMrTEw==\n-----END CERTIFICATE-----\n";
    static String EcLeafKey = "-----BEGIN PRIVATE KEY-----\nMIGHAgEAMBMGByqGSM49AgEGCCqGSM49AwEHBG0wawIBAQQgjpSOZpyLg+uYsewX\ndtJljGg1/M9YpCu6QPvjgyVrB8ahRANCAARBPQOOtrdmURbSpli05i/IpEz5QVRe\no+mrAY9KzgJz2C48f7KuowUm5O5nilB2XnTWBrrfE1Z0MppWxG+wbwvB\n-----END PRIVATE KEY-----\n";

    static DateTime Now = new DateTime(2027, 1, 15, 12, 0, 0);

    static TcpListener Listener;
    static X509Certificate2 ServerCertificate;
    static X509Certificate2Collection ServerChain;
    static List<String> ServerProtocols;
    static String ServerResult = "";
    static Int32 Port = 0;

    static X509Certificate2Collection Roots()
    {
        X509Certificate2Collection roots = new X509Certificate2Collection();
        roots.Add(X509Certificate2.CreateFromPem(RootPem));
        return roots;
    }

    // The server: it accepts one connection, and echoes what it reads until the end (the request of HTTP is answered).
    static Void Serve()
    {
        try
        {
            TcpClient c = Listener.AcceptTcpClient();
            SslStream s = new SslStream(c.GetStream());
            s.AuthenticateAsServer(ServerCertificate, ServerChain, ServerProtocols);

            UInt8[] buffer = new UInt8[8192];
            Int32 total = 0;
            Int64 sum = 0;
            Boolean http = false;

            while (true)
            {
                Int32 n = s.Read(buffer, 0, buffer.Length);
                if (n <= 0)
                    break;

                total += n;
                for (Int32 i = 0; i < n; i++)
                    sum += buffer[i];

                // A request of HTTP ends with an empty line, the other data end with the text "end".
                if (total == n && n > 4 && Encoding.UTF8.GetString(buffer, 0, 4) == "GET ")
                {
                    http = true;
                    break;
                }

                if (n >= 3 && Encoding.UTF8.GetString(buffer, n - 3, 3) == "end")
                    break;
            }

            if (http)
            {
                UInt8[] reply = Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 6\r\nConnection: close\r\n\r\nsecure");
                s.Write(reply, 0, reply.Length);
            }
            else
            {
                UInt8[] reply = Encoding.UTF8.GetBytes("got " + total + " " + sum);
                s.Write(reply, 0, reply.Length);
            }

            s.Close();
            ServerResult = "ok";
        }
        catch (Exception e)
        {
            ServerResult = "server failed";
        }
    }

    static Thread Start(X509Certificate2 cert, List<String> protocols)
    {
        ServerCertificate = cert;
        ServerProtocols = protocols;
        ServerChain = new X509Certificate2Collection();
        ServerChain.Add(X509Certificate2.CreateFromPem(InterPem));
        ServerResult = "";

        Listener = new TcpListener(IPAddress.Loopback, 0);
        Listener.Start();
        Port = ((IPEndPoint)Listener.LocalEndpoint).Port;

        Thread t = new Thread(Serve);
        t.Start();
        return t;
    }

    static String Client(String host, SslClientAuthenticationOptions options, UInt8[] data)
    {
        TcpClient tcp = new TcpClient("127.0.0.1", Port);
        SslStream ssl = new SslStream(tcp.GetStream());
        options.TargetHost = host;

        try
        {
            ssl.AuthenticateAsClient(options);
        }
        catch (AuthenticationException e)
        {
            tcp.Close();
            return "refused: " + e.Message.Substring(0, e.Message.IndexOf(")") + 1);
        }

        ssl.Write(data, 0, data.Length);

        String text = "";
        UInt8[] buffer = new UInt8[1024];
        while (true)
        {
            Int32 n = ssl.Read(buffer, 0, buffer.Length);
            if (n <= 0)
                break;

            text += Encoding.UTF8.GetString(buffer, 0, n);
        }

        String result = ssl.NegotiatedCipherSuite + " " + (Int32)ssl.SslProtocol + " " + ssl.RemoteCertificate.Subject + " alpn=" + ssl.NegotiatedApplicationProtocol + " -> " + text;
        ssl.Close();
        return result;
    }

    static SslClientAuthenticationOptions Options()
    {
        SslClientAuthenticationOptions o = new SslClientAuthenticationOptions();
        o.TrustedRoots = Roots();
        o.VerificationTime = Now;
        return o;
    }

    static UInt8[] Text(String s) => Encoding.UTF8.GetBytes(s);

    [EntryPoint]
    public static void Main()
    {
        X509Certificate2 root = X509Certificate2.CreateFromPem(RootPem);
        X509Certificate2 inter = X509Certificate2.CreateFromPem(InterPem);
        X509Certificate2 leaf = X509Certificate2.CreateFromPem(LeafPem);
        X509Certificate2 ecLeaf = X509Certificate2.CreateFromPem(EcLeafPem);

        Console.WriteLine("names " + leaf.Subject + " | " + leaf.Issuer + " | " + root.Subject + " | " + inter.SubjectName.Get("O") + " " + inter.SubjectName.Get("CN") + " " + (inter.SubjectName.Get("C") == null));
        Console.WriteLine("fields " + leaf.SerialNumber + " " + leaf.Version + " " + leaf.NotBefore + " " + leaf.NotAfter + " " + leaf.Thumbprint.Length + " " + leaf.RawData.Length);
        Console.WriteLine("kinds " + root.IsSelfSigned + " " + root.IsCertificateAuthority + " " + inter.IsCertificateAuthority + " " + leaf.IsCertificateAuthority + " " + leaf.SignatureAlgorithm.FriendlyName + " "
            + inter.SignatureAlgorithm.FriendlyName + " " + root.SignatureAlgorithm.FriendlyName + " " + leaf.PublicKeyAlgorithm.FriendlyName + " " + ecLeaf.PublicKeyAlgorithm.FriendlyName
            + " " + (leaf.GetRSAPublicKey() != null) + " " + (leaf.GetECDsaPublicKey() == null) + " " + (ecLeaf.GetECDsaPublicKey() != null) + " " + leaf.HasPrivateKey);
        Console.WriteLine("san " + leaf.DnsNames.Count + " " + leaf.DnsNames[0] + " " + leaf.DnsNames[1]);
        Console.WriteLine("signatures " + leaf.VerifySignature(inter) + " " + leaf.VerifySignature(root) + " " + inter.VerifySignature(root) + " " + root.VerifySignature(root) + " " + ecLeaf.VerifySignature(inter));
        Console.WriteLine("host " + leaf.MatchesHostname("example.test") + " " + leaf.MatchesHostname("EXAMPLE.test") + " " + leaf.MatchesHostname("a.wild.test") + " " + leaf.MatchesHostname("wild.test")
            + " " + leaf.MatchesHostname("a.b.wild.test") + " " + leaf.MatchesHostname("10.1.2.3") + " " + leaf.MatchesHostname("10.1.2.4") + " " + leaf.MatchesHostname("other.test"));

        X509Chain chain = new X509Chain();
        chain.TrustedRoots = Roots();
        chain.ExtraStore.Add(inter);
        chain.VerificationTime = Now;
        X509Chain without = new X509Chain();
        without.TrustedRoots = Roots();
        without.VerificationTime = Now;
        X509Chain unknown = new X509Chain();
        unknown.TrustedRoots = new X509Certificate2Collection();
        unknown.ExtraStore.Add(inter);
        unknown.VerificationTime = Now;
        X509Chain late = new X509Chain();
        late.TrustedRoots = Roots();
        late.ExtraStore.Add(inter);
        late.VerificationTime = new DateTime(2040, 1, 1);
        Console.WriteLine("chain " + chain.Build(leaf) + " " + chain.ChainElements.Count + " | " + without.Build(leaf) + " " + (Int32)without.ChainStatus[0].Status
            + " | " + unknown.Build(leaf) + " " + (Int32)unknown.ChainStatus[0].Status + " | " + late.Build(leaf) + " " + (Int32)late.ChainStatus[0].Status
            + " | " + chain.Build(ecLeaf) + " " + chain.Build(root));

        // TLS: the leaf of RSA (PSS), the leaf of EC (ECDSA).
        X509Certificate2 rsaServer = X509Certificate2.CreateFromPem(LeafPem, LeafKey);
        X509Certificate2 ecServer = X509Certificate2.CreateFromPem(EcLeafPem, EcLeafKey);
        List<String> h2 = new List<String>();
        h2.Add("h2");

        SslClientAuthenticationOptions o1 = Options();
        o1.ApplicationProtocols = new List<String>();
        o1.ApplicationProtocols.Add("http/1.1");
        o1.ApplicationProtocols.Add("h2");
        Thread t = Start(rsaServer, h2);
        Console.WriteLine("rsa " + Client("example.test", o1, Text("helloend")));
        t.Join();
        Listener.Stop();
        Console.WriteLine("server " + ServerResult + " " + rsaServer.HasPrivateKey);

        t = Start(ecServer, null);
        Console.WriteLine("ec " + Client("example.test", Options(), Text("hello ecend")));
        t.Join();
        Listener.Stop();

        // A transfer of many records, in both ways.
        UInt8[] big = new UInt8[70000];
        for (Int32 i = 0; i < big.Length; i++)
            big[i] = (UInt8)(i % 251);
        UInt8[] bigEnd = new UInt8[big.Length + 3];
        for (Int32 i = 0; i < big.Length; i++)
            bigEnd[i] = big[i];
        bigEnd[big.Length] = (UInt8)'e';
        bigEnd[big.Length + 1] = (UInt8)'n';
        bigEnd[big.Length + 2] = (UInt8)'d';
        t = Start(rsaServer, null);
        Console.WriteLine("big " + Client("example.test", Options(), bigEnd));
        t.Join();
        Listener.Stop();

        // The errors, and the callback that decides.
        t = Start(rsaServer, null);
        Console.WriteLine("wrong host " + Client("other.test", Options(), Text("xend")));
        t.Join();
        Listener.Stop();

        SslClientAuthenticationOptions noRoots = Options();
        noRoots.TrustedRoots = new X509Certificate2Collection();
        t = Start(rsaServer, null);
        Console.WriteLine("no root " + Client("example.test", noRoots, Text("xend")));
        t.Join();
        Listener.Stop();

        SslClientAuthenticationOptions expired = Options();
        expired.VerificationTime = new DateTime(2040, 1, 1);
        t = Start(rsaServer, null);
        Console.WriteLine("expired " + Client("example.test", expired, Text("xend")));
        t.Join();
        Listener.Stop();

        SslClientAuthenticationOptions accept = Options();
        accept.TrustedRoots = new X509Certificate2Collection();
        accept.RemoteCertificateValidationCallback = (Object sender, X509Certificate2 certificate, X509Chain c, SslPolicyErrors errors) => (Int32)errors == 4 && certificate.Subject == "CN=example.test";
        t = Start(rsaServer, null);
        Console.WriteLine("callback accepts " + Client("example.test", accept, Text("yesend")));
        t.Join();
        Listener.Stop();

        SslClientAuthenticationOptions reject = Options();
        reject.RemoteCertificateValidationCallback = (Object sender, X509Certificate2 certificate, X509Chain c, SslPolicyErrors errors) => false;
        t = Start(rsaServer, null);
        Console.WriteLine("callback refuses " + Client("example.test", reject, Text("noend")));
        t.Join();
        Listener.Stop();

        // https by HttpClient: the name of the host is the address, that the certificate has not: the callback accepts that error only.
        SslClientAuthenticationOptions web = Options();
        web.RemoteCertificateValidationCallback = (Object sender, X509Certificate2 certificate, X509Chain c, SslPolicyErrors errors) => (Int32)errors == 2;
        t = Start(rsaServer, null);
        HttpClient http = new HttpClient();
        http.SslOptions = web;
        HttpResponseMessage response = http.GetAsync("https://127.0.0.1:" + Port + "/").Result;
        Console.WriteLine("https " + response.StatusCode + " " + response.Content.ReadAsStringAsync().Result);
        t.Join();
        Listener.Stop();
    }
}
