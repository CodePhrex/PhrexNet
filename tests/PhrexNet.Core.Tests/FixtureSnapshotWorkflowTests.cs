using System.Net;
using System.Text.Json;
using PhrexNet.Core;
using Xunit;

public sealed class FixtureSnapshotWorkflowTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("phrexnet-audit-").FullName;
    private string Snapshot => Path.Combine(directory, "snapshot.json");
    private string AuditPath => Path.Combine(directory, "audit.jsonl");
    private LocalAudit Audit => new(AuditPath);
    private static readonly ServiceEvidence A = new(IPAddress.Parse("192.0.2.2"), 443, "tcp");
    private static readonly ServiceEvidence B = new(IPAddress.Parse("192.0.2.3"), 53, "udp");
    private AuditEntry[] Entries() => File.ReadAllLines(AuditPath)
        .Select(line => JsonSerializer.Deserialize<AuditEntry>(line)!).ToArray();

    [Fact]
    public void SaveAndLoadRecordOnlyOperationAndOutcomeAndRevalidateScope()
    {
        FixtureSnapshotWorkflow.Save(Audit, Snapshot, "192.0.2.0/29", "", true, new[] { A, B });
        Assert.Equal(B, Assert.Single(FixtureSnapshotWorkflow.Load(Audit, Snapshot, "192.0.2.0/29", "192.0.2.2", true)));
        Assert.Equal(new[] { AuditOperation.SnapshotSave, AuditOperation.SnapshotSave,
            AuditOperation.SnapshotLoad, AuditOperation.SnapshotLoad }, Entries().Select(x => x.Operation));
        Assert.Equal(new[] { AuditOutcome.Started, AuditOutcome.Completed,
            AuditOutcome.Started, AuditOutcome.Completed }, Entries().Select(x => x.Outcome));
        foreach (var line in File.ReadAllLines(AuditPath))
        {
            using var json = JsonDocument.Parse(line);
            Assert.Equal(3, json.RootElement.EnumerateObject().Count());
            Assert.DoesNotContain("192.0.2", line);
            Assert.DoesNotContain(Snapshot, line);
        }
    }

    [Fact]
    public void RejectionAndCancellationRecordOutcomeWithoutChangingSnapshot()
    {
        FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", true, new[] { A });
        var original = File.ReadAllBytes(Snapshot);
        Assert.Throws<InvalidOperationException>(() =>
            FixtureSnapshotWorkflow.Save(Audit, Snapshot, "192.0.2.0/29", "", false, new[] { B }));
        Assert.Throws<OperationCanceledException>(() =>
            FixtureSnapshotWorkflow.Load(Audit, Snapshot, "192.0.2.0/29", "", true, new CancellationToken(true)));
        Assert.Equal(original, File.ReadAllBytes(Snapshot));
        Assert.Equal(new[] { AuditOutcome.Started, AuditOutcome.Rejected, AuditOutcome.Started,
            AuditOutcome.Cancelled }, Entries().Select(x => x.Outcome));
    }

    [Fact]
    public void MissingFileRecordsFailure()
    {
        Assert.Throws<FileNotFoundException>(() =>
            FixtureSnapshotWorkflow.Load(Audit, Snapshot, "192.0.2.0/29", "", true));
        Assert.Equal(new[] { AuditOutcome.Started, AuditOutcome.Failed }, Entries().Select(x => x.Outcome));
    }

    [Fact]
    public void InvalidInitialAuditPreventsSnapshotCreation()
    {
        Directory.CreateDirectory(AuditPath);
        var error = Record.Exception(() => FixtureSnapshotWorkflow.Save(Audit, Snapshot,
            "192.0.2.0/29", "", true, new[] { A }));
        Assert.True(error is IOException or UnauthorizedAccessException);
        Assert.False(File.Exists(Snapshot));
    }

    [Fact]
    public void FailedCompletionAuditDoesNotMisrepresentCommittedFileAsUnwritten()
    {
        IEnumerable<ServiceEvidence> Evidence()
        {
            File.Delete(AuditPath);
            Directory.CreateDirectory(AuditPath);
            yield return A;
        }
        Assert.Throws<SnapshotAuditCompletionException>(() =>
            FixtureSnapshotWorkflow.Save(Audit, Snapshot, "192.0.2.0/29", "", true, Evidence()));
        Assert.Equal(A, Assert.Single(FixtureInventoryFileStore.Load(Snapshot, "192.0.2.0/29", "", true)));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
