using System.Buffers.Binary;

namespace codecrafters_dns_server;

public record AnswerSection
{
    public required Name QName { get; set; }
    public required DnsType Type { get; set; }
    public required DnsClass Class { get; set; }
    public required uint Ttl { get; set; }
    public required byte[] RData { get; set; }

    public byte[] ToBytes()
    {
        var nameBytes = QName.ToBytes();

        var rDataLen = Type switch
        {
            DnsType.A => 4,
            _ => throw new NotImplementedException(),
        };

        var len = nameBytes.Length + 1 + sizeof(DnsType) + sizeof(DnsClass) + sizeof(uint) + 2 + rDataLen;
        var buffer = new byte[len];
        
        nameBytes.CopyTo(buffer, 0);
        var offset = nameBytes.Length + 1;
        
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)Type);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)Class);
        offset += 2;
        BinaryPrimitives.WriteUInt32BigEndian(buffer.AsSpan(offset, 4), Ttl);
        offset += 4;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)RData.Length);
        offset += 2;
        RData.CopyTo(buffer, offset);
        
        return buffer;
    }
}