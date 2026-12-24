namespace PhrexNet.Core;

// Distinguishes a completed file operation from a failed attempt to record its completion.
public sealed class SnapshotAuditCompletionException(Exception inner)
    : IOException("Snapshot file operation finished, but its completion audit could not be recorded.", inner) { }

public static class FixtureSnapshotWorkflow
{
    public static void Save(LocalAudit audit, string path, string cidr, string exclusions, bool confirmed,
        IEnumerable<ServiceEvidence> fixtures, CancellationToken cancellationToken = default)
        => Run(audit, AuditOperation.SnapshotSave, () =>
        {
            FixtureInventoryFileStore.Save(path, cidr, exclusions, confirmed, fixtures, cancellationToken);
            return true;
        });

    public static IReadOnlyList<ServiceEvidence> Load(LocalAudit audit, string path, string cidr,
        string exclusions, bool confirmed, CancellationToken cancellationToken = default)
        => Run(audit, AuditOperation.SnapshotLoad, () =>
            FixtureInventoryFileStore.Load(path, cidr, exclusions, confirmed, cancellationToken));

    public static FixtureComparison Compare(LocalAudit audit, string path, string cidr,
        string exclusions, bool confirmed, IEnumerable<ServiceEvidence> baseline,
        CancellationToken cancellationToken = default)
        => Run(audit, AuditOperation.SnapshotCompare, () =>
        {
            // Validate the baseline and current scope before reading the selected file.
            var scoped = FixtureServiceInventory.Read(cidr, exclusions, confirmed, baseline, cancellationToken);
            var snapshot = FixtureInventoryFileStore.Load(path, cidr, exclusions, confirmed, cancellationToken);
            return FixtureEvidenceComparison.Compare(cidr, exclusions, confirmed, scoped, snapshot, cancellationToken);
        });

    private static T Run<T>(LocalAudit audit, AuditOperation operation, Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(audit);
        // Fail closed if an operation cannot be recorded before file access.
        audit.Record(operation, AuditOutcome.Started);
        T result;
        try { result = action(); }
        catch (OperationCanceledException) { audit.Record(operation, AuditOutcome.Cancelled); throw; }
        catch (ArgumentException) { audit.Record(operation, AuditOutcome.Rejected); throw; }
        catch (InvalidOperationException) { audit.Record(operation, AuditOutcome.Rejected); throw; }
        catch (Exception) { audit.Record(operation, AuditOutcome.Failed); throw; }
        try { audit.Record(operation, AuditOutcome.Completed); }
        catch (Exception ex) { throw new SnapshotAuditCompletionException(ex); }
        return result;
    }
}
