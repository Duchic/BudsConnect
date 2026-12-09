using System;
using System.Collections.Generic;

namespace BudsConnect.Core;

public sealed record BudsPacket(byte Id, byte[] Payload, bool Response);

// Samsung SPP, Buds3 generation. See docs/protocol.md for wire format sources.
public sealed class BudsProtocol
{
    private readonly List<byte> buffer = new();
    public static ushort Crc(ReadOnlySpan<byte> bytes)
    {
        ushort crc = 0;
        foreach (byte b in bytes)
        {
            crc ^= (ushort)(b << 8);
            for (int bit = 0; bit < 8; bit++)
                crc = (ushort)((crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1);
        }
        return crc;
    }

    public static byte[] Encode(byte id, ReadOnlySpan<byte> payload, bool response = false)
    {
        int size = payload.Length + 3;
        if (size > 1023) throw new ArgumentOutOfRangeException(nameof(payload));
        var bytes = new byte[size + 4];
        bytes[0] = 0xFD;
        bytes[1] = (byte)size;
        bytes[2] = (byte)((size >> 8) | (response ? 0x10 : 0));
        bytes[3] = id;
        payload.CopyTo(bytes.AsSpan(4));
        ushort crc = Crc(bytes.AsSpan(3, payload.Length + 1));
        bytes[^3] = (byte)crc;
        bytes[^2] = (byte)(crc >> 8);
        bytes[^1] = 0xDD;
        return bytes;
    }

    public IReadOnlyList<BudsPacket> Feed(ReadOnlySpan<byte> data)
    {
        foreach (byte b in data) buffer.Add(b);
        var packets = new List<BudsPacket>();
        while (buffer.Count >= 3)
        {
            if (buffer[0] != 0xFD) { buffer.RemoveAt(0); continue; }
            int header = buffer[1] | buffer[2] << 8;
            int size = header & 0x3FF;
            // Bits 14–15 vary between consecutive Buds3 packets. They are not
            // size bits or invalid-frame flags (e.g. real ACK headers 0x9005/0xD005).
            if (size < 3 || (header & 0x0C00) != 0) { buffer.RemoveAt(0); continue; }
            if (buffer.Count < size + 4) break;
            byte[] frame = buffer.GetRange(0, size + 4).ToArray();
            ushort expected = (ushort)(frame[^3] | frame[^2] << 8);
            if (frame[^1] != 0xDD || Crc(frame.AsSpan(3, size - 2)) != expected)
            { buffer.RemoveAt(0); continue; }
            // Fragmented transfers are not status/control messages; do not interpret them.
            if ((header & 0x2000) == 0)
                packets.Add(new(frame[3], frame.AsSpan(4, size - 3).ToArray(), (header & 0x1000) != 0));
            buffer.RemoveRange(0, size + 4);
        }
        return packets;
    }

    public static BudsState Apply(BudsState previous, BudsPacket packet, DateTimeOffset now)
    {
        byte[] p = packet.Payload;
        if (packet.Id == 0x60 && p.Length >= 7)
            return previous with { Left = Battery(p[1]), Right = Battery(p[2]), Case = Battery(p[6]), Updated = now,
                LeftCharging = Charging(p, 7, 0x10), RightCharging = Charging(p, 7, 0x04), CaseCharging = Charging(p, 7, 0x01) };
        if (packet.Id == 0x61 && p.Length >= 8)
            return previous with { Left = Battery(p[2]), Right = Battery(p[3]), Case = Battery(p[7]),
                Anc = p.Length > 12 ? AncMode(p[12]) : null, Updated = now,
                LeftCharging = Charging(p, 42, 0x10), RightCharging = Charging(p, 42, 0x04), CaseCharging = Charging(p, 42, 0x01) };
        if (packet.Id == 0x77 && p.Length >= 1)
            return previous with { Anc = AncMode(p[0]) };
        // Buds3 universal ACK echoes the applied mode, NOT a zero-success result code.
        if (packet.Id == 0x42 && p.Length >= 2 && p[0] == 0x78)
            return previous with { Anc = AncMode(p[1]) };
        return previous;
    }
    public static bool? AncConfirmation(BudsPacket packet, bool desired)
    {
        var p = packet.Payload;
        if (packet.Id == 0x51 && p.Length >= 2 && p[0] == 0x78) return p[1] == 0;
        if (packet.Id == 0x42 && p.Length >= 2 && p[0] == 0x78)
            return AncMode(p[1]) is { } applied ? applied == desired : null;
        // Notifications may also confirm a command; unrelated/truncated packets may not.
        bool? mode = packet.Id == 0x77 && p.Length >= 1 ? AncMode(p[0])
            : packet.Id == 0x61 && p.Length > 12 ? AncMode(p[12]) : null;
        return mode == desired ? true : null;
    }
    private static int? Battery(byte value) => value <= 100 ? value : null;
    private static bool? Charging(byte[] payload, int offset, byte mask) =>
        payload.Length > offset ? (payload[offset] & mask) != 0 : null;
    private static bool? AncMode(byte value) => value switch { 0 => false, 1 => true, _ => null };
}
