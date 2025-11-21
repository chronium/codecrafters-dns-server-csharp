using System.Text;

namespace codecrafters_dns_server;

public record Name(List<string> Labels)
{
    public string FullName => string.Join(".", Labels);

    public byte[] ToBytes()
    {
        var len = Labels.Sum(l => l.Length + 1);

        var offset = 0;
        var buffer = new byte[len];
        foreach (var label in Labels)
            offset += WriteLabel(buffer.AsSpan(offset), label);
        
        return buffer;
    }

    public static (Name, int bytesRead) FromBytes(ReadOnlySpan<byte> bytes)
    {
        var offset = 0;
        var labels = new List<string>();

        while (bytes[offset] != 0)
        {
            var label = ReadLabel(bytes[offset..]);
            labels.Add(label);
            offset += label.Length + 1;
        }
        
        return (new(labels), offset + 1);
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