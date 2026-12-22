using System;

namespace ShadePilotWpf
{
    internal sealed class RuntimeLaunchOptions
    {
        public bool RuntimeMode { get; private set; }
        public string IpcName { get; private set; } = string.Empty;
        public string SessionToken { get; private set; } = string.Empty;

        public bool HasStudioSession => RuntimeMode
            && !string.IsNullOrWhiteSpace(IpcName)
            && !string.IsNullOrWhiteSpace(SessionToken);

        public static RuntimeLaunchOptions Parse(string[] args)
        {
            var options = new RuntimeLaunchOptions();
            for (var index = 0; index < args.Length; index++)
            {
                var argument = args[index] ?? string.Empty;
                if (string.Equals(argument, "--runtime", StringComparison.OrdinalIgnoreCase))
                {
                    options.RuntimeMode = true;
                    continue;
                }
                if (string.Equals(argument, "--ipc-name", StringComparison.OrdinalIgnoreCase) && index + 1 < args.Length)
                {
                    options.IpcName = args[++index] ?? string.Empty;
                    continue;
                }
                if (string.Equals(argument, "--session-token", StringComparison.OrdinalIgnoreCase) && index + 1 < args.Length)
                    options.SessionToken = args[++index] ?? string.Empty;
            }
            return options;
        }
    }
}
