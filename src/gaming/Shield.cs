using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;

namespace ZeroRoute;

internal static class Shield
{
    internal static readonly string[] Games = ["VALORANT-Win64-Shipping", "cs2", "League of Legends",
        "FortniteClient-Win64-Shipping", "javaw", "Minecraft.Windows", "TslGame", "r5apex",
        "RainbowSix", "RainbowSix_Vulkan", "GTA5", "GTA5_Enhanced"];

    [DllImport("iphlpapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetExtendedTcpTable(IntPtr table, ref int length,
        bool sort, int family, int tableClass, uint reserved);

    // TCP_TABLE_OWNER_PID_CONNECTIONS for AF_INET. Only loopback proxy peers are inspected.
    internal static string? Owner(int source, int destination)
    {
        int length = 0;
        if (GetExtendedTcpTable(0, ref length, false, 2, 4, 0) != 122 || length is < 4 or > 16777216) return null;
        var buffer = Marshal.AllocHGlobal(length);
        try
        {
            if (GetExtendedTcpTable(buffer, ref length, false, 2, 4, 0) != 0) return null;
            int rows = Math.Min(Marshal.ReadInt32(buffer), (length - 4) / 24);
            for (int i = 0; i < rows; i++)
            {
                var row = buffer + 4 + i * 24;
                if (Marshal.ReadInt32(row, 4) != 0x0100007f || Marshal.ReadInt32(row, 12) != 0x0100007f ||
                    (ushort)IPAddress.NetworkToHostOrder(Marshal.ReadInt16(row, 8)) != source ||
                    (ushort)IPAddress.NetworkToHostOrder(Marshal.ReadInt16(row, 16)) != destination) continue;
                using var p = Process.GetProcessById(Marshal.ReadInt32(row, 20));
                return p.ProcessName;
            }
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception) { }
        finally { Marshal.FreeHGlobal(buffer); }
        return null;
    }

    internal static bool Bypass(Settings s, string? name) => name == null ||
        (s.Protect && Games.Contains(name, StringComparer.OrdinalIgnoreCase)) ||
        s.Exceptions.Contains(name, StringComparer.OrdinalIgnoreCase);
}
