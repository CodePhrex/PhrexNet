using System.Net;
using System.Text.Json;
using PhrexNet.Core;
using Xunit;

public sealed class FixtureEvidenceComparisonTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("phrexnet-compare-").FullName;
    private string Snapshot => Path.Combine(directory, "snapshot.json");
    private string AuditPath => Path.Combine(directory, "audit.jsonl");
    private LocalAudit Audit => new(AuditPath);
    private static ServiceEvidence Row(string ip, int port, string transport = "tcp") => new(IPAddress.Parse(ip), port, transport);
    private static readonly ServiceEvidence A = Row("192.0.2.2", 443);
    private static readonly ServiceEvidence B = Row("192.0.2.3", 53, "udp");
    private static readonly ServiceEvidence C = Row("192.0.2.4", 80);

    [Fact]
    public void ComparisonPartitionsDeduplicatedFixtureRows()
    {
        var result = FixtureEvidenceComparison.Compare("192.0.2.0/29", "", true,
            new[] { B, A, A }, new[] { C, B, C });
        Assert.Equal(A, Assert.Single(result.OnlyInBaseline));
        Assert.Equal(C, Assert.Single(result.OnlyInSnapshot));
        Assert.Equal(B, Assert.Single(result.Shared));
    }

    [Fact]
    public void BothSidesAreRevalidatedForScopeAndExclusions()
    {
        var outside = Row("198.51.100.2", 80);
        var excluded = Row("192.0.2.3", 443);
        var result = FixtureEvidenceComparison.Compare("192.0.2.0/29", "192.0.2.3", true,
            new[] { A, excluded, outside }, new[] { A, B, C, outside });
        Assert.Empty(result.OnlyInBaseline);
        Assert.Equal(C, Assert.Single(result.OnlyInSnapshot));
        Assert.Equal(A, Assert.Single(result.Shared));
    }

    [Fact]
    public void TransportIsPartOfServiceRowIdentity()
    {
        var differentTransport = A with { Transport = "udp" };
        var result = FixtureEvidenceComparison.Compare("192.0.2.0/29", "", true,
            new[] { A }, new[] { differentTransport });
        Assert.Empty(result.Shared);
        Assert.Equal(A, Assert.Single(result.OnlyInBaseline));
        Assert.Equal(differentTransport, Assert.Single(result.OnlyInSnapshot));
    }

    [Fact]
    public void AuditedComparisonDoesNotModifySnapshotAndOmitsInputDataFromAudit()
    {
        FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", true, new[] { B, C });
        var bytes = File.ReadAllBytes(Snapshot);
        var result = FixtureSnapshotWorkflow.Compare(Audit, Snapshot, "192.0.2.0/29", "", true, new[] { A, B });
        Assert.Equal(C, Assert.Single(result.OnlyInSnapshot));
        Assert.Equal(bytes, File.ReadAllBytes(Snapshot));
        var lines = File.ReadAllLines(AuditPath);
        var entries = lines.Select(line => JsonSerializer.Deserialize<AuditEntry>(line)!).ToArray();
        Assert.Equal(new[] { AuditOutcome.Started, AuditOutcome.Completed }, entries.Select(e => e.Outcome));
        Assert.All(entries, e => Assert.Equal(AuditOperation.SnapshotCompare, e.Operation));
        foreach (var line in lines)
        {
            Assert.DoesNotContain("192.0.2", line);
            using var json = JsonDocument.Parse(line);
            Assert.Equal(3, json.RootElement.EnumerateObject().Count());
        }
    }

    [Fact]
    public void UnconfirmedAndCancelledComparisonsRejectBeforeFileAccess()
    {
        Assert.Throws<InvalidOperationException>(() =>
            FixtureSnapshotWorkflow.Compare(Audit, Snapshot, "192.0.2.0/29", "", false, new[] { A }));
        Assert.Throws<OperationCanceledException>(() =>
            FixtureSnapshotWorkflow.Compare(Audit, Snapshot, "192.0.2.0/29", "", true, new[] { A }, new CancellationToken(true)));
        Assert.False(File.Exists(Snapshot));
        Assert.Equal(new[] { AuditOutcome.Started, AuditOutcome.Rejected, AuditOutcome.Started, AuditOutcome.Cancelled },
            File.ReadAllLines(AuditPath).Select(line => JsonSerializer.Deserialize<AuditEntry>(line)!.Outcome));
    }

    [Fact]
    public void MalformedSnapshotIsRejectedWithoutModification()
    {
        File.WriteAllText(Snapshot, "{");
        Assert.Throws<ArgumentException>(() =>
            FixtureSnapshotWorkflow.Compare(Audit, Snapshot, "192.0.2.0/29", "", true, new[] { A }));
        Assert.Equal("{", File.ReadAllText(Snapshot));
        Assert.Equal(AuditOutcome.Rejected, JsonSerializer.Deserialize<AuditEntry>(File.ReadAllLines(AuditPath)[^1])!.Outcome);
    }

    [Fact]
    public void EmptyInputsAndIdenticalInputsHaveExpectedPartitions()
    {
        var empty = Array.Empty<ServiceEvidence>();
        var rows = new[] { A, B };
        var added = FixtureEvidenceComparison.Compare("192.0.2.0/29", "", true, empty, rows);
        Assert.Empty(added.OnlyInBaseline);
        Assert.Empty(added.Shared);
        Assert.Equal(2, added.OnlyInSnapshot.Count);
        var removed = FixtureEvidenceComparison.Compare("192.0.2.0/29", "", true, rows, empty);
        Assert.Empty(removed.OnlyInSnapshot);
        Assert.Empty(removed.Shared);
        Assert.Equal(2, removed.OnlyInBaseline.Count);
        var same = FixtureEvidenceComparison.Compare("192.0.2.0/29", "", true, rows, rows);
        Assert.Empty(same.OnlyInBaseline);
        Assert.Empty(same.OnlyInSnapshot);
        Assert.Equal(2, same.Shared.Count);
    }

    [Fact]
    public void ComparisonRejectsUnconfirmedScopeBeforeEnumeratingEitherInput()
    {
        static IEnumerable<ServiceEvidence> UnexpectedRows()
        {
            throw new InvalidOperationException("Fixture enumeration must not occur");
#pragma warning disable CS0162
            yield break;
#pragma warning restore CS0162
        }

        var error = Assert.Throws<InvalidOperationException>(() =>
            FixtureEvidenceComparison.Compare("192.0.2.0/29", "", false,
                UnexpectedRows(), UnexpectedRows()));
        Assert.NotEqual("Fixture enumeration must not occur", error.Message);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
