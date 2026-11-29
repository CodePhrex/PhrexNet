using System.IO;
using System.Net;
using PhrexNet.Core;
using Xunit;

public sealed class FixtureServiceInventoryTests
{
    private static ServiceEvidence Row(string ip, int port = 443) => new(IPAddress.Parse(ip), port, "tcp");

    [Fact]
    public void FiltersExcludedAndOutsideAddressesAndDeduplicates()
    {
        var allowed = Row("192.0.2.2");
        var rows = FixtureServiceInventory.Read("192.0.2.0/29", "192.0.2.3", true,
            new[] { allowed, allowed, Row("192.0.2.3"), Row("198.51.100.2") });
        Assert.Equal(allowed, Assert.Single(rows));
    }

    [Fact]
    public void RejectsInvalidPort()
    {
        Assert.Throws<ArgumentException>(() => FixtureServiceInventory.Read("192.0.2.0/29", "", true,
            new[] { Row("192.0.2.2", 0) }));
    }

    [Fact]
    public void HonorsCancellation()
    {
        Assert.Throws<OperationCanceledException>(() => FixtureServiceInventory.Read("192.0.2.0/29", "", true,
            Array.Empty<ServiceEvidence>(), new CancellationToken(true)));
    }
    [Fact]
    public void RejectsOversizedFixtureInput()
    {
        Assert.Throws<ArgumentException>(() => FixtureServiceInventory.Read("192.0.2.0/29", "", true,
            Enumerable.Repeat(Row("192.0.2.2"), 4097)));
    }

    [Fact]
    public void RejectsUnknownTransport()
    {
        Assert.Throws<ArgumentException>(() => FixtureServiceInventory.Read("192.0.2.0/29", "", true,
            new[] { new ServiceEvidence(IPAddress.Parse("192.0.2.2"), 443, "unknown") }));
    }
    [Fact]
    public void RejectsUnconfirmedScope()
    {
        Assert.ThrowsAny<Exception>(() => FixtureServiceInventory.Read("192.0.2.0/29", "", false,
            new[] { Row("192.0.2.2") }));
    }

    [Fact]
    public void AuditedReadRecordsStartAndCompletion()
    {
        var path = Path.GetTempFileName();
        try
        {
            var rows = FixtureServiceInventory.ReadAudited(new LocalAudit(path), "192.0.2.0/29", "", true,
                new[] { Row("192.0.2.2") });
            Assert.Single(rows);
            var entries = File.ReadAllLines(path).Select(x => System.Text.Json.JsonSerializer.Deserialize<AuditEntry>(x)!).ToArray();
            Assert.Equal(new[] { AuditOutcome.Started, AuditOutcome.Completed }, entries.Select(x => x.Outcome).ToArray());
            Assert.All(entries, x => Assert.Equal(AuditOperation.FixtureInventory, x.Operation));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void AuditFailurePreventsFixtureEnumeration()
    {
        var path = Path.GetTempFileName();
        try
        {
            bool enumerated = false;
            IEnumerable<ServiceEvidence> Rows() { enumerated = true; yield return Row("192.0.2.2"); }
            Assert.ThrowsAny<IOException>(() => FixtureServiceInventory.ReadAudited(
                new LocalAudit(Path.Combine(path, "audit.jsonl")), "192.0.2.0/29", "", true, Rows()));
            Assert.False(enumerated);
        }
        finally { File.Delete(path); }
    }
}
