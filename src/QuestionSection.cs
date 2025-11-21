using System.Buffers.Binary;
using System.Text;

namespace codecrafters_dns_server;

public record QuestionSection
{
    public required Name QName { get; set; }
    public required DnsType Type { get; set; }
    public required DnsClass Class { get; set; }
    
    public byte[] ToBytes()
    {
        var nameBytes = QName.ToBytes();
        var len = nameBytes.Length + 1 + sizeof(DnsType) + sizeof(DnsClass);
        var buffer = new byte[len];

        nameBytes.CopyTo(buffer, 0);
        var offset = nameBytes.Length + 1;
        
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)Type);
        offset += 2;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(offset, 2), (ushort)Class);
        return buffer;
    }
    
    public static (QuestionSection, int bytesRead) FromBytes(ReadOnlySpan<byte> bytes, ReadOnlySpan<byte> receivedData)
    {
        var (name, bytesRead) = Name.FromBytes(bytes, receivedData);

        var type = BinaryPrimitives.ReadUInt16BigEndian(bytes[bytesRead..]);
        var @class = BinaryPrimitives.ReadUInt16BigEndian(bytes[(bytesRead + 2)..]);
        
        return (new() { QName = name, Type = (DnsType)type, Class = (DnsClass)@class }, bytesRead + 4);
    }
}