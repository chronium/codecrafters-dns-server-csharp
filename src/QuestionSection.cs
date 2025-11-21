using System.Buffers.Binary;
using System.Text;

namespace codecrafters_dns_server;

public record QuestionSection
{
    public required List<string> Labels { get; set; }
    public required QuestionType Type { get; set; }
    public required QuestionClass Class { get; set; }
    
    public string FullName => string.Join(".", Labels);

    public byte[] ToBytes()
    {
        var len = Labels.Sum(l => l.Length + 1) + 1 + sizeof(QuestionType) + sizeof(QuestionClass);
        var buffer = new byte[len];

        var offset = 0;
        foreach (var label in Labels)
            offset += WriteLabel(buffer.AsSpan(offset), label);
        buffer[offset++] = 0;
        
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)Type);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)Class);
        return buffer;
    }
    
    public static (QuestionSection, int bytesRead) FromBytes(ReadOnlySpan<byte> bytes)
    {
        var offset = 0;
        var labels = new List<string>();

        while (bytes[offset] != 0)
        {
            var label = ReadLabel(bytes[offset..]);
            labels.Add(label);
            offset += label.Length + 1;
        }
        offset += 1;
        
        var type = BinaryPrimitives.ReadUInt16BigEndian(bytes[offset..]);
        var @class = BinaryPrimitives.ReadUInt16BigEndian(bytes[(offset + 2)..]);
        
        return (new() { Labels = labels, Type = (QuestionType)type, Class = (QuestionClass)@class }, offset + 5);
    }
    
    private static int WriteLabel(Span<byte> buffer, string label)
    {
        var offset = 0;
        buffer[offset++] = (byte)label.Length;
        foreach (var c in label)
        {
            buffer[offset++] = (byte)c;
        }
        return offset;
    }

    private static string ReadLabel(ReadOnlySpan<byte> buffer)
    {
        var label = new StringBuilder();
        var len = buffer[0];
        label.Append(Encoding.UTF8.GetString(buffer[1..(len + 1)]));
        return label.ToString();
    }
}

public enum QuestionType : ushort
{
    A = 1,
    Ns = 2,
    MD = 3,
    MF = 4,
    CName = 5,
    Soa = 6,
    Mb = 7,
    Mg = 8,
    Mr = 9,
    Null = 10,
    Wks = 11,
    Ptr = 12,
    Hinfo = 13,
    Minfo = 14,
    Mx = 15,
    Txt = 16,
}

public enum QuestionClass : ushort
{
    In = 1,
    Cs = 2,
    Ch = 3,
    Hs = 4,
}