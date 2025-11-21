using System;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using codecrafters_dns_server;

// You can use print statements as follows for debugging, they'll be visible when running tests.
Console.WriteLine("Logs from your program will appear here!");

// Resolve UDP address
var ipAddress = IPAddress.Parse("127.0.0.1");
var port = 2053;
var udpEndPoint = new IPEndPoint(ipAddress, port);

// Create UDP socket
var udpClient = new UdpClient(udpEndPoint);

while (true)
{
    // Receive data
    var sourceEndPoint = new IPEndPoint(IPAddress.Any, 0);
    var receivedData = udpClient.Receive(ref sourceEndPoint);
    var receivedHeader = DnsHeader.FromBytes(receivedData);

    Console.WriteLine($"Received {receivedData.Length} bytes from {sourceEndPoint}: {receivedHeader}");

    var questions = new List<QuestionSection>();

    var offset = 12;
    for (var i = 0; i < receivedHeader.QuestionCount; i++)
    {
        var (question, bytesRead) = QuestionSection.FromBytes(receivedData.AsSpan()[(offset)..], receivedData);
        questions.Add(question);
        offset += bytesRead;
    }
    
    foreach (var question in questions)
        Console.WriteLine($"Question: {question}");
    
    var answers = new List<AnswerSection>();

    foreach (var question in questions)
    {
        answers.Add(new()
        {
            QName = question.QName,
            Class = question.Class,
            Type = question.Type,
            Ttl = 60,
            RData = [0x08, 0x08, 0x08, 0x08],
        });
    }

    var header = new DnsHeader
    {
        Id = receivedHeader.Id,
        QueryResponseIndicator = true,
        Opcode = receivedHeader.Opcode,
        RecursionDesired = receivedHeader.RecursionDesired,
        ResponseCode = receivedHeader.Opcode == 0 ? 0 : 4,
        QuestionCount = (ushort)questions.Count,
        AnswerRecordCount = (ushort)answers.Count,
    };

    // Create an empty response
    byte[] response = [..header.ToBytes(), ..questions.SelectMany(q => q.ToBytes()), ..answers.SelectMany(a => a.ToBytes())];
    
    // Send response
    udpClient.Send(response, response.Length, sourceEndPoint);
}

