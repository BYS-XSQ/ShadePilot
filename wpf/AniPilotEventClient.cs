using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ShadePilotWpf
{
    internal sealed class AniPilotEventClient : IDisposable
    {
        private static readonly Uri Endpoint = new Uri("ws://127.0.0.1:17342/events");
        private static readonly int[] ReconnectDelayMilliseconds = { 1000, 2000, 5000, 10000 };
        private const string Protocol = "anipilot.event.v1";
        private const string Source = "shadepilot";
        private const int ConnectTimeoutMilliseconds = 5000;
        private const int KeepAliveSeconds = 10;
        private const int MaxIncomingMessageBytes = 8192;
        private const int MaxPendingEvents = 64;

        private readonly object stateLock = new object();
        private readonly Queue<string> pendingEvents = new Queue<string>();
        private readonly SemaphoreSlim outboundSignal = new SemaphoreSlim(0);
        private readonly CancellationTokenSource stopping = new CancellationTokenSource();
        private readonly Task worker;
        private bool crosshairEnabled;
        private bool filterEnabled;
        private bool connected;
        private bool disposed;

        public AniPilotEventClient()
        {
            worker = Task.Run(RunAsync);
        }

        public void SetCrosshairEnabled(bool enabled) => SetState("crosshair", enabled);

        public void SetFilterEnabled(bool enabled) => SetState("filter", enabled);

        private void SetState(string feature, bool enabled)
        {
            lock (stateLock)
            {
                if (disposed) return;
                if (feature == "crosshair")
                {
                    if (crosshairEnabled == enabled) return;
                    crosshairEnabled = enabled;
                }
                else
                {
                    if (filterEnabled == enabled) return;
                    filterEnabled = enabled;
                }

                if (!connected) return;
                if (pendingEvents.Count >= MaxPendingEvents)
                {
                    pendingEvents.Clear();
                    pendingEvents.Enqueue(EventName("crosshair", crosshairEnabled));
                    pendingEvents.Enqueue(EventName("filter", filterEnabled));
                }
                else pendingEvents.Enqueue(EventName(feature, enabled));
                outboundSignal.Release();
            }
        }

        private async Task RunAsync()
        {
            var failures = 0;
            var offlineLogged = false;
            while (!stopping.IsCancellationRequested)
            {
                try
                {
                    using (var socket = new ClientWebSocket())
                    using (var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(stopping.Token))
                    {
                        socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(KeepAliveSeconds);
                        connectTimeout.CancelAfter(ConnectTimeoutMilliseconds);
                        await socket.ConnectAsync(Endpoint, connectTimeout.Token);
                        await SendJsonAsync(socket, new
                        {
                            type = "hello",
                            protocol = Protocol,
                            source = Source,
                            client_version = ClientVersion()
                        }, stopping.Token);
                        await ValidateAcceptedHelloAsync(socket, connectTimeout.Token);

                        lock (stateLock)
                        {
                            connected = true;
                            pendingEvents.Clear();
                            if (crosshairEnabled) pendingEvents.Enqueue(EventName("crosshair", true));
                            if (filterEnabled) pendingEvents.Enqueue(EventName("filter", true));
                            if (pendingEvents.Count > 0) outboundSignal.Release();
                        }
                        failures = 0;
                        StartupLog.Write("[AniPilot] Connected and accepted; current enabled states synchronized.");
                        offlineLogged = false;
                        await PumpConnectionAsync(socket, stopping.Token);
                    }
                }
                catch (OperationCanceledException) when (stopping.IsCancellationRequested) { break; }
                catch (AniPilotRejectedException ex)
                {
                    if (!offlineLogged) StartupLog.Write("[AniPilot] " + ex.Stage + " rejected: " + ex.Message);
                    offlineLogged = true;
                }
                catch (Exception ex)
                {
                    if (!offlineLogged) StartupLog.Write("[AniPilot] Offline; reconnecting.", ex);
                    offlineLogged = true;
                }
                finally
                {
                    lock (stateLock)
                    {
                        connected = false;
                        pendingEvents.Clear();
                    }
                }

                if (stopping.IsCancellationRequested) break;
                var delay = ReconnectDelayMilliseconds[Math.Min(failures, ReconnectDelayMilliseconds.Length - 1)];
                failures++;
                try { await Task.Delay(delay, stopping.Token); }
                catch (OperationCanceledException) { break; }
            }
        }

        private async Task PumpConnectionAsync(ClientWebSocket socket, CancellationToken cancellationToken)
        {
            using (var connectionLifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                var connectionToken = connectionLifetime.Token;
                var receiveTask = ReceiveMessageAsync(socket, connectionToken);
                var signalTask = outboundSignal.WaitAsync(connectionToken);
                try
                {
                    while (!connectionToken.IsCancellationRequested)
                    {
                        var completed = await Task.WhenAny(receiveTask, signalTask);
                        if (completed == receiveTask)
                        {
                            var message = await receiveTask;
                            if (message == null) throw new WebSocketException("AniPilot closed the WebSocket.");
                            ValidateEventAcknowledgement(message);
                            receiveTask = ReceiveMessageAsync(socket, connectionToken);
                            continue;
                        }

                        await signalTask;
                        await DrainPendingEventsAsync(socket, connectionToken);
                        signalTask = outboundSignal.WaitAsync(connectionToken);
                    }
                }
                finally { connectionLifetime.Cancel(); }
            }
        }

        private async Task DrainPendingEventsAsync(ClientWebSocket socket, CancellationToken cancellationToken)
        {
            while (true)
            {
                string eventName;
                lock (stateLock)
                {
                    if (!connected || pendingEvents.Count == 0) return;
                    eventName = pendingEvents.Dequeue();
                }
                await SendJsonAsync(socket, new { type = "event", @event = eventName, data = new { } }, cancellationToken);
            }
        }

        private static async Task ValidateAcceptedHelloAsync(ClientWebSocket socket, CancellationToken cancellationToken)
        {
            var message = await ReceiveMessageAsync(socket, cancellationToken);
            if (message == null) throw new WebSocketException("AniPilot closed before accepting hello.");
            using (var document = JsonDocument.Parse(message))
            {
                var root = document.RootElement;
                if (ReadString(root, "type") == "rejected")
                    throw new AniPilotRejectedException("hello", ReadString(root, "reason"));
                if (ReadString(root, "type") != "accepted"
                    || ReadString(root, "protocol") != Protocol
                    || ReadString(root, "source") != Source)
                    throw new InvalidDataException("AniPilot returned an invalid hello acknowledgement.");
            }
        }

        private static void ValidateEventAcknowledgement(string message)
        {
            using (var document = JsonDocument.Parse(message))
            {
                var root = document.RootElement;
                if (ReadString(root, "type") == "rejected")
                    throw new AniPilotRejectedException("event", ReadString(root, "reason"));
                if (ReadString(root, "type") != "accepted")
                    throw new InvalidDataException("AniPilot returned an invalid event acknowledgement.");
            }
        }

        private static async Task<string> ReceiveMessageAsync(ClientWebSocket socket, CancellationToken cancellationToken)
        {
            var buffer = new byte[2048];
            using (var message = new MemoryStream())
            {
                WebSocketReceiveResult result;
                do
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                    if (result.MessageType == WebSocketMessageType.Close) return null;
                    if (result.MessageType != WebSocketMessageType.Text)
                        throw new InvalidDataException("AniPilot must use text JSON WebSocket messages.");
                    if (message.Length + result.Count > MaxIncomingMessageBytes)
                        throw new InvalidDataException("AniPilot control message exceeded the size limit.");
                    message.Write(buffer, 0, result.Count);
                }
                while (!result.EndOfMessage);
                return System.Text.Encoding.UTF8.GetString(message.ToArray());
            }
        }

        private static Task SendJsonAsync(ClientWebSocket socket, object payload, CancellationToken cancellationToken)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(payload);
            return socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
        }

        private static string ReadString(JsonElement element, string propertyName) =>
            element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : string.Empty;

        private static string EventName(string feature, bool enabled) =>
            "shadepilot." + feature + (enabled ? ".enabled" : ".disabled");

        private static string ClientVersion() =>
            typeof(AniPilotEventClient).GetTypeInfo().Assembly.GetName().Version?.ToString() ?? "0.5.0";

        private sealed class AniPilotRejectedException : Exception
        {
            public string Stage { get; }
            public AniPilotRejectedException(string stage, string reason) : base(reason) { Stage = stage; }
        }

        public void Dispose()
        {
            lock (stateLock)
            {
                if (disposed) return;
                disposed = true;
            }
            stopping.Cancel();
            try { outboundSignal.Release(); } catch (SemaphoreFullException) { }
            _ = worker.ContinueWith(task =>
            {
                if (task.IsFaulted) _ = task.Exception;
                stopping.Dispose();
                outboundSignal.Dispose();
            }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
    }
}
