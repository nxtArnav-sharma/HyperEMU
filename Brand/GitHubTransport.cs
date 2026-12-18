using System.Net;
using System.Net.Http;
using System.Net.Sockets;

static class GitHubTransport
{
    // Keep the original DNS name for TLS, certificate validation and proxy handling.
    public static SocketsHttpHandler Create() => new()
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectCallback = async (context, token) =>
        {
            var target = context.DnsEndPoint;
            var addresses = await Dns.GetHostAddressesAsync(target.Host, token);
            Exception? last = null;
            foreach (var ip in addresses.OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1))
            {
                var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    using var attempt = CancellationTokenSource.CreateLinkedTokenSource(token);
                    attempt.CancelAfter(TimeSpan.FromMilliseconds(1200));
                    await socket.ConnectAsync(new IPEndPoint(ip, target.Port), attempt.Token);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch (Exception error)
                {
                    socket.Dispose();
                    token.ThrowIfCancellationRequested();
                    last = error;
                }
            }
            throw new HttpRequestException("Unable to connect to " + target.Host, last);
        }
    };
}
