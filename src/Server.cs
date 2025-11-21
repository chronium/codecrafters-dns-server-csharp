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

var resolver = args[0] == "--resolver";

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

    if (!resolver)
    {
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
    }
    else
    {
        var resolverIpArg = args[1].Split(":");
        var resolverPort = int.Parse(resolverIpArg[1]);

        var resolverClient = new UdpClient();
        
        foreach (var question in questions)
        {

            var resolverHeader = new DnsHeader
            {
                Id = receivedHeader.Id,
                QueryResponseIndicator = false,
                Opcode = receivedHeader.Opcode,
                RecursionDesired = receivedHeader.RecursionDesired,
                ResponseCode = receivedHeader.Opcode == 0 ? 0 : 4,
                QuestionCount = 1,
            };
            
            resolverClient.Send([..resolverHeader.ToBytes(), ..question.ToBytes()], resolverIpArg[0], resolverPort);
            
            var addr =new IPEndPoint(IPAddress.Parse(resolverIpArg[0]), resolverPort) ;
            var answer = resolverClient.Receive(ref addr);

            var resHeader = DnsHeader.FromBytes(answer);
            
            var qs = resHeader.QuestionCount;
            var off = 12;
            while (qs > 0)
            {
                var (q, bytesRead) = QuestionSection.FromBytes(answer.AsSpan()[(off)..], answer);
                off += bytesRead;
                qs--;
            }

            var answs = resHeader.AnswerRecordCount;
            while (answs > 0)
            {
                var (a, bytesRead) = AnswerSection.FromBytes(answer.AsSpan()[(off)..], answer);
                answers.Add(a);
                off += bytesRead;
                answs--;
            }
        }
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

