using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace Gateway_API.Services;

public class MicroservicesOrchestratorService : IHostedService, IDisposable
{
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<MicroservicesOrchestratorService> _logger;
    private readonly List<Process> _spawned = new();
    private readonly IntPtr _windowsJobHandle;

    private static readonly (string FolderName, string DbSuffix, int Port)[] Microservices =
    {
        ("Auth Service.API", "AuthDb", 7006),
        ("Notification Service.API", "NotificationDb", 7004),
        ("Car Service.API", "CarDb", 7001),
        ("Payment Service.API", "PaymentDb", 7002),
        ("Message Service.API", "MessageDb", 7003),
        ("Analysis Service.API", "AnalysisDb", 7005),
    };

    public MicroservicesOrchestratorService(
        IConfiguration config,
        IWebHostEnvironment env,
        ILogger<MicroservicesOrchestratorService> logger)
    {
        _config = config;
        _env = env;
        _logger = logger;
        if (OperatingSystem.IsWindows())
            _windowsJobHandle = WindowsKillOnCloseJob.Create();
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (string.Equals(_config["OrchestrateMicroservices"], "false", StringComparison.OrdinalIgnoreCase))
            return;

        var solutionRoot = Path.GetFullPath(Path.Combine(_env.ContentRootPath, ".."));
        var prebuiltRoot = Environment.GetEnvironmentVariable("KARAJAK_PREBUILT_ROOT");
        var dbPrefix = Environment.GetEnvironmentVariable("KARAJAK_DB_PREFIX");
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

        foreach (var (folder, dbSuffix, port) in Microservices)
        {
            if (IsPortListening(port))
            {
                _logger.LogInformation("[Gateway Orchestrator] {Service} already listening on :{Port}", folder, port);
                continue;
            }

            var projDir = Path.Combine(solutionRoot, folder);
            if (!Directory.Exists(projDir))
            {
                _logger.LogWarning("[Gateway Orchestrator] Project folder not found: {Dir}", projDir);
                continue;
            }

            var dllName = $"{folder}.dll";
            string? dllPath = null;

            if (!string.IsNullOrWhiteSpace(prebuiltRoot))
            {
                var candidate = Path.Combine(prebuiltRoot, folder, dllName);
                if (File.Exists(candidate)) dllPath = candidate;
            }

            if (dllPath == null)
            {
                var debugDll = Path.Combine(projDir, "bin", "Debug", "net10.0", dllName);
                var releaseDll = Path.Combine(projDir, "bin", "Release", "net10.0", dllName);
                if (File.Exists(debugDll)) dllPath = debugDll;
                else if (File.Exists(releaseDll)) dllPath = releaseDll;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                WorkingDirectory = projDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            if (dllPath != null)
            {
                psi.ArgumentList.Add(dllPath);
                psi.ArgumentList.Add($"--urls=http://localhost:{port}");
            }
            else
            {
                psi.ArgumentList.Add("run");
                psi.ArgumentList.Add("--no-launch-profile");
                psi.ArgumentList.Add("--project");
                psi.ArgumentList.Add(Path.Combine(projDir, $"{folder}.csproj"));
                psi.ArgumentList.Add($"--urls=http://localhost:{port}");
            }

            psi.Environment["ASPNETCORE_ENVIRONMENT"] = _env.EnvironmentName;
            psi.Environment["SharedWebRoot"] = webRoot;

            // Forward SMTP / Google / Gemini overrides from Gateway config if user set them in Gateway appsettings.Development.json
            ForwardConfigIfSet(psi, "Google:ClientId", "Google__ClientId");
            ForwardConfigIfSet(psi, "Smtp:Host", "Smtp__Host");
            ForwardConfigIfSet(psi, "Smtp:Port", "Smtp__Port");
            ForwardConfigIfSet(psi, "Smtp:EnableSsl", "Smtp__EnableSsl");
            ForwardConfigIfSet(psi, "Smtp:SenderEmail", "Smtp__SenderEmail");
            ForwardConfigIfSet(psi, "Smtp:SenderName", "Smtp__SenderName");
            ForwardConfigIfSet(psi, "Smtp:Password", "Smtp__Password");
            ForwardConfigIfSet(psi, "Gemini:ApiKey", "Gemini__ApiKey");

            if (!string.IsNullOrWhiteSpace(dbPrefix))
            {
                psi.Environment["ConnectionStrings__DefaultConnection"] =
                    $"Server=(localdb)\\mssqllocaldb;Database={dbPrefix}_{dbSuffix};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";
            }

            var proc = Process.Start(psi);
            if (proc != null)
            {
                if (OperatingSystem.IsWindows() && _windowsJobHandle != IntPtr.Zero)
                    WindowsKillOnCloseJob.Assign(_windowsJobHandle, proc.Handle);
                _spawned.Add(proc);
                var tag = folder.Replace(".API", "");
                proc.OutputDataReceived += (_, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Data))
                    {
                        Console.WriteLine($"[{tag}] {e.Data}");
                        Console.Out.Flush();
                    }
                };
                proc.ErrorDataReceived += (_, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(e.Data))
                    {
                        Console.Error.WriteLine($"[{tag}] {e.Data}");
                        Console.Error.Flush();
                    }
                };
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                _logger.LogInformation("[Gateway Orchestrator] Launched {Service} on http://localhost:{Port}", tag, port);
            }
        }

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow.AddSeconds(45);
        foreach (var (folder, _, port) in Microservices)
        {
            while (DateTime.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var resp = await http.GetAsync($"http://localhost:{port}/health", cancellationToken);
                    if (resp.IsSuccessStatusCode) break;
                }
                catch
                {
                    // wait until ready
                }
                await Task.Delay(250, cancellationToken);
            }
        }
    }

    private void ForwardConfigIfSet(ProcessStartInfo psi, string configKey, string envKey)
    {
        var val = _config[configKey];
        if (!string.IsNullOrWhiteSpace(val))
            psi.Environment[envKey] = val;
    }

    private static bool IsPortListening(int port)
    {
        try
        {
            using var tcp = new TcpClient();
            var result = tcp.BeginConnect("127.0.0.1", port, null, null);
            var ok = result.AsyncWaitHandle.WaitOne(TimeSpan.FromMilliseconds(150));
            if (!ok) return false;
            tcp.EndConnect(result);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        StopChildren();
        return Task.CompletedTask;
    }

    public void Dispose() => StopChildren();

    private void StopChildren()
    {
        foreach (var proc in _spawned)
        {
            try
            {
                if (!proc.HasExited)
                    proc.Kill(entireProcessTree: true);
            }
            catch
            {
                // ignore shutdown race
            }
        }
        _spawned.Clear();
    }
}

internal static class WindowsKillOnCloseJob
{
    private const int JobObjectExtendedLimitInformation = 9;
    private const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x00002000;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string? lpName);

    [DllImport("kernel32.dll")]
    private static extern bool SetInformationJobObject(IntPtr hJob, int infoType, IntPtr lpJobObjectInfo, uint cbJobObjectInfoLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount;
        public ulong ReadTransferCount, WriteTransferCount, OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }

    public static IntPtr Create()
    {
        try
        {
            var handle = CreateJobObject(IntPtr.Zero, null);
            if (handle == IntPtr.Zero) return IntPtr.Zero;

            var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION
            {
                BasicLimitInformation = new JOBOBJECT_BASIC_LIMIT_INFORMATION
                {
                    LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                }
            };

            var length = Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
            var ptr = Marshal.AllocHGlobal(length);
            try
            {
                Marshal.StructureToPtr(info, ptr, false);
                SetInformationJobObject(handle, JobObjectExtendedLimitInformation, ptr, (uint)length);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }

            return handle;
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    public static void Assign(IntPtr jobHandle, IntPtr processHandle)
    {
        try
        {
            AssignProcessToJobObject(jobHandle, processHandle);
        }
        catch
        {
            // ignore if nested job restriction applies
        }
    }
}
