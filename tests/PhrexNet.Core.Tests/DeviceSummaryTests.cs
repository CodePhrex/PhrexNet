using System.Linq;
using System.Net;
using PhrexNet.Core;
using Xunit;

public class DeviceSummaryTests
{
    [Fact]
    public void GroupsDistinctServicesWithoutInventingIdentity()
    {
        var a = IPAddress.Parse("192.0.2.2");
        var b = IPAddress.Parse("192.0.2.3");
        var https = new ServiceEvidence(a, 443, "tcp");
        var dns = new ServiceEvidence(a, 53, "udp");
        var rows = DeviceSummaries.Build(new[] { https, dns, https, new ServiceEvidence(b, 80, "tcp") });
        Assert.Equal(2, rows.Count);
        Assert.Equal(a, rows[0].Address);
        Assert.Equal(new[] { dns, https }, rows[0].Services.ToArray());
        Assert.Equal(b, rows[1].Address);
    }

    [Fact]
    public void EmptyEvidenceProducesNoDevices() =>
        Assert.Empty(DeviceSummaries.Build(Array.Empty<ServiceEvidence>()));

    [Fact]
    public void RejectsOversizedFixtureBeforeDeduplication()
    {
        var row = new ServiceEvidence(IPAddress.Parse("192.0.2.2"), 443, "tcp");
        Assert.Throws<System.ArgumentException>(() =>
            DeviceSummaries.Build(System.Linq.Enumerable.Repeat(row, 4097).ToArray()));
    }

    [Fact]
    public void AcceptsMaximumFixtureSizeAndDeduplicates()
    {
        var row = new ServiceEvidence(IPAddress.Parse("192.0.2.2"), 443, "tcp");
        var devices = DeviceSummaries.Build(System.Linq.Enumerable.Repeat(row, 4096).ToArray());
        Assert.Equal(row, Assert.Single(Assert.Single(devices).Services));
    }

    [Fact]
    public void DistinguishesTcpAndUdpOnSameAddressAndPort()
    {
        var address = IPAddress.Parse("192.0.2.2");
        var tcp = new ServiceEvidence(address, 53, "tcp");
        var udp = new ServiceEvidence(address, 53, "udp");
        var device = Assert.Single(DeviceSummaries.Build(new[] { udp, tcp, udp }));
        Assert.Equal(new[] { tcp, udp }, device.Services.ToArray());
    }
    [Fact]
    public void GroupsAreIndependentOfInputOrder()
    {
        var a = new ServiceEvidence(IPAddress.Parse("192.0.2.2"), 443, "tcp");
        var b = new ServiceEvidence(IPAddress.Parse("192.0.2.3"), 53, "udp");
        var forward = DeviceSummaries.Build(new[] { a, b });
        var reverse = DeviceSummaries.Build(new[] { b, a });
        Assert.Equal(forward.Select(d => d.Address).ToArray(), reverse.Select(d => d.Address).ToArray());
        Assert.Equal(forward.SelectMany(d => d.Services).ToArray(), reverse.SelectMany(d => d.Services).ToArray());
    }
    [Fact]
    public void SortsAddressesNumericallyRatherThanLexically()
    {
        var a = IPAddress.Parse("192.0.2.2");
        var b = IPAddress.Parse("192.0.2.10");
        var rows = DeviceSummaries.Build(new[] { new ServiceEvidence(b, 80, "tcp"), new ServiceEvidence(a, 80, "tcp") });
        Assert.Equal(new[] { a, b }, rows.Select(d => d.Address).ToArray());
    }
    [Fact]
    public void PreservesDistinctIpv6Scopes()
    {
        var a = IPAddress.Parse("fe80::1%2");
        var b = IPAddress.Parse("fe80::1%10");
        var rows = DeviceSummaries.Build(new[] {
            new ServiceEvidence(b, 443, "tcp"),
            new ServiceEvidence(a, 443, "tcp")
        });
        Assert.Equal(2, rows.Count);
        Assert.Equal(a, rows[0].Address);
        Assert.Equal(b, rows[1].Address);
    }

    [Fact]
    public void KeepsIpv4AndMappedIpv6EvidenceSeparate()
    {
        var a = IPAddress.Parse("192.0.2.2");
        var b = a.MapToIPv6();
        var rows = DeviceSummaries.Build(new[] { new ServiceEvidence(b, 443, "tcp"), new ServiceEvidence(a, 443, "tcp") });
        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, d => d.Address.Equals(a));
        Assert.Contains(rows, d => d.Address.Equals(b));
    }
}
