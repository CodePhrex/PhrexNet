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
}
