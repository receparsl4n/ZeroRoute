using System.Text;

namespace ZeroRoute;

// Binary payloads are local to one executable version. The outer stream limits the
// length before allocation. Only network options travel to the worker.
internal static class ControlFrames
{
    private const int ConfigV1 = 0x0143525a;
    private const int StateV1 = 0x0153525a;
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    private static void PutList(BinaryWriter w, string[] list)
    {
        w.Write(checked((byte)list.Length));
        foreach (var item in list) w.Write(item);
    }

    private static string[] GetList(BinaryReader r)
    {
        int count = r.ReadByte();
        if (count > 64) throw new InvalidDataException();
        var list = new string[count];
        for (int i = 0; i < count; i++) list[i] = r.ReadString();
        return list;
    }

    public static byte[] Encode(Settings s)
    {
        if (!s.Valid()) throw new InvalidDataException();
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream, Utf8);
        w.Write(ConfigV1);
        w.Write((byte)s.Mode);
        w.Write((byte)s.Profile);
        w.Write((byte)((s.Shield ? 1 : 0) | (s.DiscordDoh ? 2 : 0)));
        PutList(w, s.Domains);
        PutList(w, s.Exceptions);
        return stream.ToArray();
    }

    public static Settings Config(byte[] bytes)
    {
        using var r = new BinaryReader(new MemoryStream(bytes, false), Utf8);
        if (r.ReadInt32() != ConfigV1) throw new InvalidDataException();
        var mode = (Mode)r.ReadByte();
        var profile = r.ReadByte();
        var flags = r.ReadByte();
        if (flags > 3) throw new InvalidDataException();
        var s = new Settings
        {
            Mode = mode,
            Profile = profile,
            Shield = (flags & 1) != 0,
            DiscordDoh = (flags & 2) != 0,
            Domains = GetList(r),
            Exceptions = GetList(r)
        };
        if (!s.Valid() || r.BaseStream.Position != bytes.Length) throw new InvalidDataException();
        return s;
    }

    public static byte[] Encode(Status state)
    {
        using var stream = new MemoryStream(128);
        using var w = new BinaryWriter(stream, Utf8);
        w.Write(StateV1);
        w.Write(state.Port);
        w.Write(state.Path);
        w.Write(state.Open);
        w.Write(state.Changed);
        w.Write(state.Errors);
        w.Write(state.Micros ?? -1d);
        w.Write(state.Last);
        w.Write(state.DnsFailures);
        return stream.ToArray();
    }

    public static Status State(byte[] bytes)
    {
        using var r = new BinaryReader(new MemoryStream(bytes, false), Utf8);
        if (r.ReadInt32() != StateV1) throw new InvalidDataException();
        int port = r.ReadInt32();
        var path = r.ReadString();
        int open = r.ReadInt32();
        long changed = r.ReadInt64(), errors = r.ReadInt64();
        double us = r.ReadDouble();
        int last = r.ReadInt32();
        var failures = r.ReadInt64();
        if (r.BaseStream.Position != bytes.Length || port is < 1 or > 65535 || path.Length != 37 ||
            path[0] != '/' || !path.EndsWith(".pac", StringComparison.Ordinal) ||
            !Guid.TryParseExact(path.AsSpan(1, 32), "N", out _) ||
            open is < 0 or > 128 || last is < 0 or > 3 || changed < 0 || errors < 0 || failures < 0 ||
            !double.IsFinite(us) || (us < 0 && us != -1)) throw new InvalidDataException();
        return new(port, path, open, changed, errors, us < 0 ? null : us, last, failures);
    }
}
