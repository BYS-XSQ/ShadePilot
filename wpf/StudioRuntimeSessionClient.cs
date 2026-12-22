using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ShadePilotWpf
{
    internal sealed class StudioRuntimeSessionClient : IDisposable
    {
        private const string ModuleId = "shadepilot";
        private readonly RuntimeLaunchOptions options;
        private readonly Func<string, RuntimeControlResponse> handler;
        private readonly CancellationTokenSource stopping = new CancellationTokenSource();
        private NamedPipeClientStream pipe;
        private StreamReader reader;
        private StreamWriter writer;
        private Task commandLoop;

        public StudioRuntimeSessionClient(RuntimeLaunchOptions options, Func<string, RuntimeControlResponse> handler)
        {
            this.options = options;
            this.handler = handler;
        }

        public async Task ConnectAsync()
        {
            if (!options.HasStudioSession)
                throw new InvalidOperationException("Runtime 模式缺少 --ipc-name 或 --session-token。\n");

            StartupLog.Write("[IPC] Creating/connecting endpoint " + options.IpcName);
            pipe = new NamedPipeClientStream(".", options.IpcName, PipeDirection.InOut, PipeOptions.Asynchronous);
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                await pipe.ConnectAsync(timeout.Token);
            reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, true);
            writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, true) { AutoFlush = true };
            StartupLog.Write("[IPC] Connected");
            StartupLog.Write("[IPC] Sending HELLO");
            await writer.WriteLineAsync(JsonSerializer.Serialize(new
            {
                type = "hello",
                protocolVersion = RuntimeProtocol.Version,
                moduleId = ModuleId,
                moduleVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty,
                pid = Process.GetCurrentProcess().Id,
                sessionToken = options.SessionToken
            }));
            StartupLog.Write("[IPC] Waiting ACK");
            var ack = Deserialize(await reader.ReadLineAsync(stopping.Token));
            if (ack == null || !string.Equals(ack.Type, "ack", StringComparison.OrdinalIgnoreCase)
                || !ack.Accepted || ack.ProtocolVersion != RuntimeProtocol.Version
                || !string.Equals(RuntimeProtocol.NormalizeModuleId(ack.ModuleId), ModuleId, StringComparison.Ordinal)
                || !string.Equals(ack.SessionToken, options.SessionToken, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("IPC ACK 校验失败：" + (ack?.Category ?? "AckFailed") + " " + (ack?.Error ?? string.Empty));
            }

            StartupLog.Write("[IPC] ACK received");
            await writer.WriteLineAsync(JsonSerializer.Serialize(new
            {
                type = "ready",
                protocolVersion = RuntimeProtocol.Version,
                moduleId = ModuleId,
                sessionToken = options.SessionToken
            }));
            commandLoop = Task.Run(CommandLoopAsync);
        }

        private async Task CommandLoopAsync()
        {
            try
            {
                while (!stopping.IsCancellationRequested)
                {
                    var line = await reader.ReadLineAsync(stopping.Token);
                    if (string.IsNullOrWhiteSpace(line)) break;
                    var request = JsonSerializer.Deserialize<RuntimeControlRequest>(line, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    var response = handler(request?.Command ?? string.Empty);
                    await writer.WriteLineAsync(JsonSerializer.Serialize(response));
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { StartupLog.Write("[IPC] Command loop failed", ex); }
        }

        private static StudioSessionMessage Deserialize(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            try { return JsonSerializer.Deserialize<StudioSessionMessage>(line, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
            catch (JsonException) { return null; }
        }

        public void Dispose()
        {
            stopping.Cancel();
            try { commandLoop?.Wait(300); } catch { }
            try { writer?.Dispose(); } catch { }
            try { reader?.Dispose(); } catch { }
            try { pipe?.Dispose(); } catch { }
            stopping.Dispose();
        }
    }

    internal sealed class StudioSessionMessage
    {
        public string Type { get; set; }
        public int ProtocolVersion { get; set; }
        public string ModuleId { get; set; }
        public string SessionToken { get; set; }
        public bool Accepted { get; set; }
        public string Category { get; set; }
        public string Error { get; set; }
    }
}
