namespace codecrafters_dns_server;

public enum DnsClass : ushort
{
    In = 1,
    Cs = 2,
    Ch = 3,
    Hs = 4,
}

public enum DnsType : ushort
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