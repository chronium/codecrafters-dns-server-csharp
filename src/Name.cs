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

    public static (Name, int bytesRead) FromBytes(ReadOnlySpan<byte> bytes, ReadOnlySpan<byte> receivedData)
    {
        var labels = new List<string>();
        var currentOffset = 0;

        while (true)
        {
            var len = bytes[currentOffset];

            if (len == 0)
            {
                currentOffset++; 
                break;
            }

            if ((len & 0b11000000) == 0b11000000)
            {
                var ptr = ((len & 0b00111111) << 8) | bytes[currentOffset + 1];

                var (referencedName, _) = FromBytes(receivedData[ptr..], receivedData);
                labels.AddRange(referencedName.Labels);
                
                currentOffset += 2;
                break;
            }

            currentOffset++;
            var labelBytes = bytes.Slice(currentOffset, len);
            labels.Add(Encoding.UTF8.GetString(labelBytes));
            currentOffset += len;
        }

        return (new(labels), currentOffset);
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
}