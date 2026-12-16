using Microsoft.Win32.SafeHandles;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;


namespace ZeroRoute;


internal sealed class Worker : IDisposable
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint id);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint id);

    // Verify the executable without enumerating parent modules or reading parent memory.
    private const uint LimitedQuery = 0x1000, Synchronize = 0x00100000, WaitTimeout = 0x102;
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern SafeProcessHandle OpenProcess(uint rights, bool inherit, int pid);
    [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageNameW(SafeProcessHandle handle, uint flags, [Out] char[] path, ref int count);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);

    private static bool SameImage(SafeProcessHandle handle)
    {
        if (handle.IsInvalid || Environment.ProcessPath is not { } own) return false;
        int length = own.Length + 1;
        var path = new char[length];
        return QueryFullProcessImageNameW(handle, 0, path, ref length) && length == own.Length &&
            own.AsSpan().Equals(path.AsSpan(0, length), StringComparison.OrdinalIgnoreCase);
    }

    private const PipeOptions Options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
    private readonly string name = "ZeroRoute-" + Guid.NewGuid().ToString("N");
    private readonly NamedPipeServerStream pipe;
    private Process? process;
    public Process Process => process ?? throw new InvalidOperationException();
    public Status? State { get; private set; }
    private bool disposed, useDiscordDns;
    internal DiscordUpdates? Updates { get; private set; }

    public void OpenClient(bool desktop, string host = "discord.com")
    {
        var status = State ?? throw new InvalidOperationException();
        if (desktop && useDiscordDns)
        {
            Updates?.Dispose();
            Updates = new DiscordUpdates(status);
            try { Updates.Arm(); Launch.Open(status, true); }
            catch { Updates.Dispose(); Updates = null; throw; }
        }
        else Launch.Open(status, desktop, host);
    }

    private static async Task Write(Stream stream, byte[] payload, CancellationToken ct)
    {
        if (payload.Length > 65536) throw new InvalidDataException();
        await stream.WriteAsync(BitConverter.GetBytes(payload.Length), ct);
        await stream.WriteAsync(payload, ct);
    }
    private static async Task<byte[]> Read(Stream stream, CancellationToken ct)
    {
        var header = new byte[4];
        await stream.ReadExactlyAsync(header, ct);
        int length = BitConverter.ToInt32(header);
        if (length is <= 0 or > 65536) throw new InvalidDataException();
        var data = new byte[length];
        await stream.ReadExactlyAsync(data, ct);
        return data;
    }

    public Worker() => pipe = new(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, Options);
    public async Task StartAsync(Settings s, string? executable = null)
    {
        useDiscordDns = s.DiscordDoh;
        using var timeout = new CancellationTokenSource(10000);
        var ct = timeout.Token;
        var start = new ProcessStartInfo(executable ?? Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        start.ArgumentList.Add("--worker");
        start.ArgumentList.Add(name);
        start.ArgumentList.Add(Environment.ProcessId.ToString());
        process = Process.Start(start) ?? throw new IOException();
        await pipe.WaitForConnectionAsync(ct);
        if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle, out uint id) || id != process.Id) throw new UnauthorizedAccessException();
        await Write(pipe, ControlFrames.Encode(s), ct);
        State = ControlFrames.State(await Read(pipe, ct));
    }

    public async Task Poll()
    {
        using var timeout = new CancellationTokenSource(4000);
        await pipe.WriteAsync(new byte[] { 1 }, timeout.Token);
        State = ControlFrames.State(await Read(pipe, timeout.Token));
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Updates?.Dispose();
        pipe.Dispose();
        if (process is not null)
        {
            try { if (!process.WaitForExit(750)) process.Kill(); }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            process.Dispose();
        }
    }

    public static async Task<int> Serve(string name, int expectedParent)
    {
        try
        {
            if (!name.StartsWith("ZeroRoute-", StringComparison.Ordinal) || !Guid.TryParseExact(name[10..], "N", out _)) return 2;
            using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, Options);
            using var lease = new CancellationTokenSource(10000);
            var ct = lease.Token;
            await pipe.ConnectAsync(ct);
            if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle, out uint id) || id != expectedParent) return 3;
            using var parent = OpenProcess(LimitedQuery | Synchronize, false, expectedParent);
            if (!SameImage(parent)) return 4;
            var s = ControlFrames.Config(await Read(pipe, ct));
            await using var relay = new Relay(s);
            var command = new byte[1];
            try
            {
                do
                {
                    await Write(pipe, ControlFrames.Encode(relay.Snapshot()), ct);
                    lease.CancelAfter(20000);
                }
                while (await pipe.ReadAsync(command, ct) == 1 && command[0] == 1 && WaitForSingleObject(parent, 0) == WaitTimeout);
                return 0;
            }
            finally { if (s.DiscordDoh) DiscordEndpoint.Current.Restore(relay.Snapshot().Path); }
        }
        catch (Exception) { return 5; } // IPC EOF, stale lease or corrupt configuration: always exit.
    }
}
