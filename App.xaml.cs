using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Forms = System.Windows.Forms;

namespace XMRiGUI
{
public partial class App : Application
{
    private MainWindow _window;
    private Mutex _instance;
    private bool _ownsInstance;
    private readonly CancellationTokenSource _shutdown = new();

    protected override void OnLaunched(LaunchActivatedEventArgs e)
    {
        var english = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture =
            english;
        CultureInfo.DefaultThreadCurrentUICulture =
            CultureInfo.CurrentUICulture = english;
        var args = Environment.GetCommandLineArgs().Skip(1);
        using var identity = WindowsIdentity.GetCurrent();
        using var process = Process.GetCurrentProcess();
        var name = $"XMRiGUI-{identity.User.Value}-{process.SessionId}";
        byte command = args.Contains("stop")      ? (byte)2
                       : args.Contains("start")   ? (byte)1
                       : args.Contains("--close") ? (byte)3
                                                  : (byte)0;
        _instance = new Mutex(true, @"Local\" + name, out _ownsInstance);
        if (!_ownsInstance)
        {
            try
            {
                using var client =
                    new NamedPipeClientStream(".", name, PipeDirection.Out);
                client.Connect(2500);
                client.WriteByte(command);
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or
                                           UnauthorizedAccessException)
            {
                Trace.TraceError("Could not contact the running instance: {0}",
                                 ex);
                Forms.MessageBox.Show(
                    "Could not contact the running instance. " +
                        "Close it and try again.",
                    "XMRiGUI");
                Environment.ExitCode = 1;
                Exit();
                return;
            }
            Exit();
            return;
        }

        MainWindow window;
        try
        {
            window = new MainWindow();
        }
        catch (Exception ex) when (
            ex is IOException or InvalidDataException or
                UnauthorizedAccessException or Newtonsoft.Json.JsonException)
        {
            Trace.TraceError("Could not load settings: {0}", ex);
            Forms.MessageBox.Show(
                "Could not load settings. Check that the settings file is " +
                    "readable and contains valid JSON.",
                "XMRiGUI");
            Environment.ExitCode = 1;
            ReleaseInstance();
            Exit();
            return;
        }
        _window = window;
        window.Closed += (_, _) => ReleaseInstance();
        if (command is 1 or 2)
            window.HandleCommand(0);
        window.CheckMinerOnStartup();
        window.HandleCommand(command);
        _ = ListenAsync(name, window, window.DispatcherQueue, _shutdown.Token);
    }

    private async Task
    ListenAsync(string name, MainWindow window,
                Microsoft.UI.Dispatching.DispatcherQueue dispatcher,
                CancellationToken cancellation)
    {
        while (!cancellation.IsCancellationRequested)
        {
            using var server = new NamedPipeServerStream(
                name, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await server.WaitForConnectionAsync(cancellation)
                    .ConfigureAwait(false);
                using var deadline =
                    CancellationTokenSource.CreateLinkedTokenSource(
                        cancellation);
                deadline.CancelAfter(TimeSpan.FromSeconds(2));
                var buffer = new byte[1];
                if (await server.ReadAsync(buffer.AsMemory(), deadline.Token)
                            .ConfigureAwait(false) == 1 &&
                    buffer[0] <= 3)
                    dispatcher.TryEnqueue(
                        () =>
                        {
                            if (!cancellation.IsCancellationRequested)
                                window.HandleCommand(buffer[0]);
                        });
            }
            catch (OperationCanceledException)
            {
            }
            catch (IOException)
            {
            }
        }
    }

    private void ReleaseInstance()
    {
        _shutdown.Cancel();
        _shutdown.Dispose();
        if (_ownsInstance)
            _instance.ReleaseMutex();
        _instance?.Dispose();
        _window = null;
    }
}
}
