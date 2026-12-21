using System.Net;
using PhrexNet.Core;
using Xunit;

public class FixtureInventorySnapshotTests
{
    [Fact]
    public void RoundTripRevalidatesScopeAndDeduplicates()
    {
        var a = new ServiceEvidence(IPAddress.Parse("192.0.2.2"), 443, "tcp");
        var b = new ServiceEvidence(IPAddress.Parse("192.0.2.3"), 53, "udp");
        var bytes = FixtureInventorySnapshot.Export("192.0.2.0/29", "", true, new[] { a, b, a });
        var rows = FixtureInventorySnapshot.Import("192.0.2.2/32", "", true, bytes);
        Assert.Equal(a, Assert.Single(rows));
    }

    [Fact]
    public void OversizedSnapshotRejected()
    {
        Assert.Throws<ArgumentException>(() => FixtureInventorySnapshot.Import("192.0.2.0/29", "", true, new byte[1048577]));
    }

    [Fact]
    public void CancelledImportRejected()
    {
        Assert.Throws<OperationCanceledException>(() => FixtureInventorySnapshot.Import("192.0.2.0/29", "", true, Array.Empty<byte>(), new CancellationToken(true)));
    }
}
