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
    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("[{\"Address\":\"192.0.2.2\",\"Port\":443}]")]
    [InlineData("[{\"Address\":\"192.0.2.2\",\"Port\":443,\"Transport\":\"tcp\",\"Unexpected\":true}]")]
    [InlineData("[{\"Address\":\"192.0.2.2\",\"Port\":443,\"Port\":53,\"Transport\":\"tcp\"}]")]
    public void InvalidSnapshotRejected(string json)
    {
        Assert.Throws<ArgumentException>(() => FixtureInventorySnapshot.Import("192.0.2.0/29", "", true, System.Text.Encoding.UTF8.GetBytes(json)));
    }

    [Fact]
    public void ImportHonorsExplicitExclusions()
    {
        var a = new ServiceEvidence(IPAddress.Parse("192.0.2.2"), 443, "tcp");
        var b = new ServiceEvidence(IPAddress.Parse("192.0.2.3"), 53, "udp");
        var bytes = FixtureInventorySnapshot.Export("192.0.2.0/29", "", true, new[] { a, b });
        var rows = FixtureInventorySnapshot.Import("192.0.2.0/29", "192.0.2.2", true, bytes);
        Assert.Equal(b, Assert.Single(rows));
    }

    [Fact]
    public void ImportRequiresFreshScopeConfirmation()
    {
        var row = new ServiceEvidence(IPAddress.Parse("192.0.2.2"), 443, "tcp");
        var bytes = FixtureInventorySnapshot.Export("192.0.2.0/29", "", true, new[] { row });
        Assert.Throws<InvalidOperationException>(() =>
            FixtureInventorySnapshot.Import("192.0.2.0/29", "", false, bytes));
    }
    [Fact]
    public void CancelledExportRejected()
    {
        var row = new ServiceEvidence(IPAddress.Parse("192.0.2.2"), 443, "tcp");
        Assert.Throws<OperationCanceledException>(() =>
            FixtureInventorySnapshot.Export("192.0.2.0/29", "", true, new[] { row }, new CancellationToken(true)));
    }
}
