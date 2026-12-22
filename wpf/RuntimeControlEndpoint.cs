using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ShadePilotWpf
{
    internal static class RuntimeProtocol
    {
        public const int Version = 1;

        public static string RuntimePipeName(string moduleId) =>
            "pilotstudio.runtime." + NormalizeModuleId(moduleId) + ".v1";

        public static string UiPipeName(string moduleId) =>
            "pilotstudio.ui." + NormalizeModuleId(moduleId) + ".v1";

        public static string NormalizeModuleId(string moduleId) =>
            (moduleId ?? string.Empty).Trim().ToLowerInvariant();
    }

    internal sealed class RuntimeControlEndpoint : IDisposable
    {
        private readonly string moduleId;
        private readonly string pipeName;
        private readonly Func<string, RuntimeControlResponse> handler;
        private readonly CancellationTokenSource stopping = new CancellationTokenSource();
        private Task loop;

        public RuntimeControlEndpoint(string moduleId, Func<string, RuntimeControlResponse> handler)
        {
            this.moduleId = RuntimeProtocol.NormalizeModuleId(moduleId);
            pipeName = RuntimeProtocol.RuntimePipeName(moduleId);
            this.handler = handler;
        }

        public void Start()
        {
            StartupLog.Write("Runtime.IPC.Start " + pipeName);
            loop = Task.Run(ListenAsync);
        }

        private async Task ListenAsync()
        {
            while (!stopping.IsCancellationRequested)
            {
                try
                {
                    using (var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
                    {
                        StartupLog.Write("Runtime.IPC.Listening " + pipeName);
                        await pipe.WaitForConnectionAsync(stopping.Token);
                        StartupLog.Write("Runtime.IPC.Connected " + pipeName);
                        await HandleConnectionAsync(pipe, stopping.Token);
                    }
                }
                catch (OperationCanceledException) { break; }
                catch (IOException) when (!stopping.IsCancellationRequested) { }
                catch (Exception ex) { StartupLog.Write("Runtime IPC failed", ex); }
            }
        }

        private async Task HandleConnectionAsync(NamedPipeServerStream pipe, CancellationToken cancellationToken)
        {
            using (var reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, true))
            using (var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, true) { AutoFlush = true })
            {
                await writer.WriteLineAsync(JsonSerializer.Serialize(new
                {
                    type = "hello",
                    protocolVersion = RuntimeProtocol.Version,
                    moduleId
                }));

                var ackLine = await reader.ReadLineAsync(cancellationToken);
                var ack = DeserializeHandshakeForClient(ackLine);
                if (ack == null || !string.Equals(ack.Type, "ack", StringComparison.OrdinalIgnoreCase)
                    || ack.ProtocolVersion != RuntimeProtocol.Version
                    || !string.Equals(RuntimeProtocol.NormalizeModuleId(ack.ModuleId), moduleId, StringComparison.Ordinal))
                {
                    StartupLog.Write("Runtime.IPC.InvalidAck " + pipeName);
                    await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "fault", error = "Invalid HELLO/ACK handshake." }));
                    return;
                }

                await writer.WriteLineAsync(JsonSerializer.Serialize(new
                {
                    type = "ready",
                    protocolVersion = RuntimeProtocol.Version,
                    moduleId
                }));
                StartupLog.Write("Runtime.IPC.Handshake " + pipeName);

                var line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line)) return;
                var request = JsonSerializer.Deserialize<RuntimeControlRequest>(line);
                var response = handler(request?.Command ?? string.Empty);
                await writer.WriteLineAsync(JsonSerializer.Serialize(response));
            }
        }

        internal static RuntimeHandshakeMessage DeserializeHandshakeForClient(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            try { return JsonSerializer.Deserialize<RuntimeHandshakeMessage>(line); }
            catch { return null; }
        }

        public void Dispose()
        {
            stopping.Cancel();
            try { loop?.Wait(300); } catch { }
            stopping.Dispose();
        }
    }

    internal sealed class RuntimeHandshakeMessage
    {
        public string Type { get; set; }
        public int ProtocolVersion { get; set; }
        public string ModuleId { get; set; }
    }

    internal sealed class RuntimeControlRequest
    {
        public string Type { get; set; }
        public string Command { get; set; }
    }

    internal sealed class RuntimeControlResponse
    {
        public bool Ok { get; set; }
        public string State { get; set; }
        public string Error { get; set; }

        public static RuntimeControlResponse Running(string state) => new RuntimeControlResponse { Ok = true, State = state };
        public static RuntimeControlResponse Failed(string error) => new RuntimeControlResponse { Ok = false, State = "faulted", Error = error };
    }

    internal static class RuntimeControlClient
    {
        public static async Task<bool> SendAsync(string command)
        {
            try
            {
                using (var pipe = new NamedPipeClientStream(".", RuntimeProtocol.RuntimePipeName("shadepilot"), PipeDirection.InOut, PipeOptions.Asynchronous))
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                {
                    await pipe.ConnectAsync(timeout.Token);
                    using (var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, true) { AutoFlush = true })
                    using (var reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, true))
                    {
                        if (!await CompleteHandshakeAsync(reader, writer, timeout.Token)) return false;
                        await writer.WriteLineAsync(JsonSerializer.Serialize(new { type = "command", command }));
                        var response = await reader.ReadLineAsync(timeout.Token);
                        return !string.IsNullOrWhiteSpace(response);
                    }
                }
            }
            catch { return false; }
        }

        private static async Task<bool> CompleteHandshakeAsync(StreamReader reader, StreamWriter writer, CancellationToken cancellationToken)
        {
            var hello = RuntimeControlEndpoint.DeserializeHandshakeForClient(await reader.ReadLineAsync(cancellationToken));
            if (hello == null || !string.Equals(hello.Type, "hello", StringComparison.OrdinalIgnoreCase)
                || hello.ProtocolVersion != RuntimeProtocol.Version
                || !string.Equals(RuntimeProtocol.NormalizeModuleId(hello.ModuleId), "shadepilot", StringComparison.Ordinal)) return false;
            await writer.WriteLineAsync(JsonSerializer.Serialize(new
            {
                type = "ack",
                protocolVersion = RuntimeProtocol.Version,
                moduleId = "shadepilot"
            }));
            var ready = RuntimeControlEndpoint.DeserializeHandshakeForClient(await reader.ReadLineAsync(cancellationToken));
            return ready != null && string.Equals(ready.Type, "ready", StringComparison.OrdinalIgnoreCase)
                && ready.ProtocolVersion == RuntimeProtocol.Version
                && string.Equals(RuntimeProtocol.NormalizeModuleId(ready.ModuleId), "shadepilot", StringComparison.Ordinal);
        }
    }

    internal sealed class UiSingleInstanceEndpoint : IDisposable
    {
        private readonly string pipeName;
        private readonly Action activate;
        private readonly CancellationTokenSource stopping = new CancellationTokenSource();
        private Task loop;

        public UiSingleInstanceEndpoint(string moduleId, Action activate)
        {
            pipeName = RuntimeProtocol.UiPipeName(moduleId);
            this.activate = activate;
        }

        public void Start() { loop = Task.Run(ListenAsync); }

        private async Task ListenAsync()
        {
            while (!stopping.IsCancellationRequested)
            {
                try
                {
                    using (var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
                    {
                        await pipe.WaitForConnectionAsync(stopping.Token);
                        using (var reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, true))
                        using (var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, true) { AutoFlush = true })
                        {
                            await reader.ReadLineAsync(stopping.Token);
                            activate();
                            await writer.WriteLineAsync("{\"ok\":true}");
                        }
                    }
                }
                catch (OperationCanceledException) { break; }
                catch (IOException) when (!stopping.IsCancellationRequested) { }
            }
        }

        public static async Task<bool> ActivateExistingAsync(string moduleId)
        {
            try
            {
                using (var pipe = new NamedPipeClientStream(".", RuntimeProtocol.UiPipeName(moduleId), PipeDirection.InOut, PipeOptions.Asynchronous))
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1)))
                {
                    await pipe.ConnectAsync(timeout.Token);
                    using (var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, true) { AutoFlush = true })
                    using (var reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, true))
                    {
                        await writer.WriteLineAsync("{\"command\":\"activate\"}");
                        await reader.ReadLineAsync(timeout.Token);
                        return true;
                    }
                }
            }
            catch { return false; }
        }

        public void Dispose()
        {
            stopping.Cancel();
            try { loop?.Wait(300); } catch { }
            stopping.Dispose();
        }
    }
}
