using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace ZeroRoute;

internal static class TlsRecord
{
    [DllImport("zr_core.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]
    private static extern nuint zr_split([In] byte[] data, nuint length, [In] byte[] host, nuint size, byte profile);

    public static int Split(byte[] record, int length, string host, int profile)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)length, (uint)record.Length);
        var domain = Encoding.ASCII.GetBytes(host);
        int split = checked((int)zr_split(record, (nuint)length, domain, (nuint)domain.Length, checked((byte)profile)));
        return split > 5 && split < length ? split : 0;
    }

    // The second record header fits in the caller's five spare bytes.
    public static int Frame(byte[] record, int length, int split)
    {
        if (split == 0) return length;
        if (split <= 5 || split >= length || length > 16389 || record.Length < length + 5) throw new ArgumentException();
        Array.Copy(record, split, record, split + 5, length - split);
        Array.Copy(record, 0, record, split, 3);
        BinaryPrimitives.WriteUInt16BigEndian(record.AsSpan(3), (ushort)(split - 5));
        BinaryPrimitives.WriteUInt16BigEndian(record.AsSpan(split + 3), (ushort)(length - split));
        return length + 5;
    }
}
