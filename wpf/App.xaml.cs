using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DisplayPresetPrototype;
namespace ShadePilotWpf {
 public partial class App : Application {
  private FileStream instanceLock;
  private ShadePilotRuntimeHost runtime;
  private UiSingleInstanceEndpoint uiEndpoint;
  private RuntimeLaunchOptions launchOptions;
  public static bool IsPanelMode { get; private set; }
  public static bool IsRuntimeMode { get; private set; }
  public App(){DispatcherUnhandledException+=OnDispatcherUnhandledException;AppDomain.CurrentDomain.UnhandledException+=(_,e)=>StartupLog.Write("AppDomain.UnhandledException",e.ExceptionObject as System.Exception);TaskScheduler.UnobservedTaskException+=(_,e)=>StartupLog.Write("TaskScheduler.UnobservedTaskException",e.Exception);}
  void OnDispatcherUnhandledException(object sender,DispatcherUnhandledExceptionEventArgs e)=>StartupLog.Write("DispatcherUnhandledException",e.Exception);
  protected override async void OnStartup(StartupEventArgs e) {
   StartupLog.Write("[BOOT] PID=" + Environment.ProcessId);
   StartupLog.Write("[BOOT] Args=" + string.Join(" ", e.Args));
   launchOptions = RuntimeLaunchOptions.Parse(e.Args);
   IsRuntimeMode = launchOptions.RuntimeMode;
   IsPanelMode = e.Args.Any(x => string.Equals(x, "--open-ui", StringComparison.OrdinalIgnoreCase)) && !IsRuntimeMode;
   StartupLog.Write("[BOOT] RuntimeMode=" + IsRuntimeMode + " PanelMode=" + IsPanelMode + " HasStudioSession=" + launchOptions.HasStudioSession);
   var lockPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShadePilot", IsRuntimeMode ? "runtime.lock" : "panel.lock");
   try { Directory.CreateDirectory(Path.GetDirectoryName(lockPath)); instanceLock = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
   catch (UnauthorizedAccessException)
   {
    var fallback = Path.Combine(Path.GetTempPath(), "PilotStudio", IsRuntimeMode ? "shadepilot.runtime.lock" : "shadepilot.panel.lock");
    try { Directory.CreateDirectory(Path.GetDirectoryName(fallback)); instanceLock = new FileStream(fallback, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
    catch (Exception ex) { StartupLog.Write("[BOOT] InstanceLockFailed", ex); if(!IsRuntimeMode) await UiSingleInstanceEndpoint.ActivateExistingAsync("shadepilot");Shutdown();return; }
   }
   catch (IOException ex) { StartupLog.Write("[BOOT] InstanceLockUnavailable", ex); if(!IsRuntimeMode) await UiSingleInstanceEndpoint.ActivateExistingAsync("shadepilot");Shutdown();return; }
   ThemeManager.Load(); StartupLog.Write("[BOOT] ThemeLoaded"); base.OnStartup(e); 
   if (IsRuntimeMode)
   {
    ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
    StartupLog.Write("[RUNTIME] Enter runtime mode");
    try { runtime = new ShadePilotRuntimeHost(launchOptions); await runtime.StartAsync(); }
    catch(Exception ex){ StartupLog.Write("[RUNTIME] StartFailed", ex); Shutdown(1); }
    return;
   }
   var window=new MainWindow(); StartupLog.Write("MainWindowCreated"); window.Show();
   if (!IsRuntimeMode)
   {
    uiEndpoint = new UiSingleInstanceEndpoint("shadepilot", () => Dispatcher.BeginInvoke(new Action(() => { window.Show(); window.WindowState = WindowState.Normal; window.Activate(); }))); uiEndpoint.Start();
   }
  }
  protected override void OnExit(ExitEventArgs e){uiEndpoint?.Dispose();runtime?.Dispose();instanceLock?.Dispose();base.OnExit(e);}
 }
}
