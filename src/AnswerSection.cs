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

    public static (AnswerSection, int bytesRead) FromBytes(ReadOnlySpan<byte> bytes, ReadOnlySpan<byte> receivedData)
    {
        // Parse (possibly compressed) name first
        var (name, nameBytesRead) = Name.FromBytes(bytes, receivedData);

        var offset = nameBytesRead;

        var type = BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(offset, 2));
        offset += 2;

        var @class = BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(offset, 2));
        offset += 2;

        var ttl = BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(offset, 4));
        offset += 4;

        var rDataLength = BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(offset, 2));
        offset += 2;

        var rData = bytes.Slice(offset, rDataLength).ToArray();
        offset += rDataLength;

        return (
            new()
            {
                QName = name,
                Type = (DnsType)type,
                Class = (DnsClass)@class,
                Ttl = ttl,
                RData = rData
            },
            offset
        );
    }

}