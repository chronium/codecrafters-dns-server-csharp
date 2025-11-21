using System;
using System.Buffers.Binary;

public record DnsHeader
{
    // Packet Identifier (ID) - 16 bits
    public ushort Id { get; set; }

    // Flags
    public bool QueryResponseIndicator { get; set; } // QR: 1 = Response, 0 = Query
    public int Opcode { get; set; }                  // OPCODE: 4 bits
    public bool AuthoritativeAnswer { get; set; }    // AA
    public bool Truncation { get; set; }             // TC
    public bool RecursionDesired { get; set; }       // RD
    public bool RecursionAvailable { get; set; }     // RA
    public int Reserved { get; set; }                // Z: 3 bits
    public int ResponseCode { get; set; }            // RCODE: 4 bits

    // Counts - 16 bits each
    public ushort QuestionCount { get; set; }
    public ushort AnswerRecordCount { get; set; }
    public ushort AuthorityRecordCount { get; set; }
    public ushort AdditionalRecordCount { get; set; }

    /// <summary>
    /// Serializes the header to a 12-byte array in Big-Endian format.
    /// </summary>
    public byte[] ToBytes()
    {
        var buffer = new byte[12];

        // Write ID (bytes 0-1)
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(0, 2), Id);

        // Write Flags (bytes 2-3)
        // Byte 2: [QR(1) | Opcode(4) | AA(1) | TC(1) | RD(1)]
        byte flags1 = 0;
        if (QueryResponseIndicator) flags1 |= 0x80; // Bit 7
        flags1 |= (byte)((Opcode & 0x0F) << 3);     // Bits 3-6
        if (AuthoritativeAnswer)    flags1 |= 0x04; // Bit 2
        if (Truncation)             flags1 |= 0x02; // Bit 1
        if (RecursionDesired)       flags1 |= 0x01; // Bit 0
        buffer[2] = flags1;

        // Byte 3: [RA(1) | Z(3) | RCODE(4)]
        byte flags2 = 0;
        if (RecursionAvailable)     flags2 |= 0x80; // Bit 7
        flags2 |= (byte)((Reserved & 0x07) << 4);   // Bits 4-6
        flags2 |= (byte)(ResponseCode & 0x0F);      // Bits 0-3
        buffer[3] = flags2;

        // Write Counts (bytes 4-11)
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(4, 2), QuestionCount);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(6, 2), AnswerRecordCount);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(8, 2), AuthorityRecordCount);
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(10, 2), AdditionalRecordCount);

        return buffer;
    }

    public static DnsHeader FromBytes(ReadOnlySpan<byte> bytes)
    {
        var id = BinaryPrimitives.ReadUInt16BigEndian(bytes[..2]);

        return new DnsHeader
        {
            Id = id,
            QueryResponseIndicator = (bytes[2] & 0x80) != 0,
            Opcode = (bytes[2] & 0x78) >> 3,
            AuthoritativeAnswer = (bytes[2] & 0x04) != 0,
            Truncation = (bytes[2] & 0x02) != 0,
            RecursionDesired = (bytes[2] & 0x01) != 0,
            RecursionAvailable = (bytes[3] & 0x80) != 0,
            Reserved = (bytes[3] & 0x70) >> 4,
            ResponseCode = bytes[3] & 0x0F,
            QuestionCount = BinaryPrimitives.ReadUInt16BigEndian(bytes[4..6]),
            AnswerRecordCount = BinaryPrimitives.ReadUInt16BigEndian(bytes[6..8]),
            AuthorityRecordCount = BinaryPrimitives.ReadUInt16BigEndian(bytes[8..10]),
            AdditionalRecordCount = BinaryPrimitives.ReadUInt16BigEndian(bytes[10..12])
        };
    }
}