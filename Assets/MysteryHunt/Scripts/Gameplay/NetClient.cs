using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MysteryHunt.Gameplay
{
    /// <summary>Conexión con el servidor. Lee y escribe fuera del hilo del juego; el juego solo toma lo que ya llegó.</summary>
    public sealed class NetClient : IDisposable
    {
        public enum LinkState { Connecting, Open, Closed }

        private const int ConnectTimeoutMs = 12000;

        private struct Outgoing
        {
            public byte[] Data;
            public WebSocketMessageType Kind;
        }

        private readonly ClientWebSocket socket = new ClientWebSocket();
        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private readonly ConcurrentQueue<Outgoing> outgoing = new ConcurrentQueue<Outgoing>();
        private readonly SemaphoreSlim pending = new SemaphoreSlim(0);
        private volatile LinkState state = LinkState.Connecting;

        public readonly ConcurrentQueue<string> Texts = new ConcurrentQueue<string>();
        public readonly ConcurrentQueue<byte[]> Packets = new ConcurrentQueue<byte[]>();

        public LinkState State { get { return state; } }
        public string Failure { get; private set; }

        public NetClient(string url)
        {
            Task.Run(delegate { return Run(new Uri(url)); });
        }

        private async Task Run(Uri uri)
        {
            try
            {
                using (CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
                {
                    limit.CancelAfter(ConnectTimeoutMs);
                    await socket.ConnectAsync(uri, limit.Token).ConfigureAwait(false);
                }
                state = LinkState.Open;
                Task writing = Write();
                await Read().ConfigureAwait(false);
                stop.Cancel();
                await writing.ConfigureAwait(false);
            }
            catch (Exception error)
            {
                Failure = error.GetType().Name + ": " + error.Message;
            }
            state = LinkState.Closed;
            socket.Dispose();
        }

        private async Task Read()
        {
            byte[] chunk = new byte[8192];
            using (MemoryStream whole = new MemoryStream())
            {
                while (socket.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult part = await socket.ReceiveAsync(new ArraySegment<byte>(chunk), stop.Token).ConfigureAwait(false);
                    if (part.MessageType == WebSocketMessageType.Close) return;
                    whole.Write(chunk, 0, part.Count);
                    if (!part.EndOfMessage) continue;
                    if (part.MessageType == WebSocketMessageType.Text) Texts.Enqueue(Encoding.UTF8.GetString(whole.GetBuffer(), 0, (int)whole.Length));
                    else Packets.Enqueue(whole.ToArray());
                    whole.SetLength(0);
                }
            }
        }

        private async Task Write()
        {
            try
            {
                while (!stop.IsCancellationRequested)
                {
                    await pending.WaitAsync(stop.Token).ConfigureAwait(false);
                    Outgoing next;
                    if (!outgoing.TryDequeue(out next)) continue;
                    await socket.SendAsync(new ArraySegment<byte>(next.Data), next.Kind, true, stop.Token).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                // El lector detecta el cierre; aquí solo se deja de escribir.
            }
        }

        public void Send(string text)
        {
            Enqueue(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text);
        }

        public void Send(byte[] data)
        {
            Enqueue(data, WebSocketMessageType.Binary);
        }

        private void Enqueue(byte[] data, WebSocketMessageType kind)
        {
            // Si la red se traba, los comandos viejos ya no sirven: no se acumulan.
            if (state == LinkState.Closed || outgoing.Count > 60) return;
            outgoing.Enqueue(new Outgoing { Data = data, Kind = kind });
            pending.Release();
        }

        public void Dispose()
        {
            stop.Cancel();
        }
    }
}
