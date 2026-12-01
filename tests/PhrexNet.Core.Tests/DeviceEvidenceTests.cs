using System.Net;
using PhrexNet.Core;
using Xunit;

public class DeviceEvidenceTests
{
    [Theory]
    [InlineData(443, "tcp", "Possible HTTPS service")]
    [InlineData(53, "udp", "Possible DNS service")]
    [InlineData(53, "tcp", "Possible DNS service")]
    [InlineData(80, "tcp", "Possible HTTP service")]
    [InlineData(443, "udp", "Unclassified service")]
    [InlineData(12345, "tcp", "Unclassified service")]
    public void LabelsRemainTentative(int port, string transport, string expected)
    {
        Assert.Equal(expected, DeviceEvidence.Describe(new ServiceEvidence(IPAddress.Parse("192.0.2.2"), port, transport)));
    }
}
