using System.Net;
namespace PhrexNet.Core;

public sealed record ServiceEvidence(IPAddress Address, int Port, string Transport);

public static class FixtureServiceInventory
{
    public static IReadOnlyList<ServiceEvidence> ReadAudited(LocalAudit audit, string cidr, string exclusions,
        bool confirmed, IEnumerable<ServiceEvidence> fixtures, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audit);
        audit.Record(AuditOperation.FixtureInventory, AuditOutcome.Started);
        IReadOnlyList<ServiceEvidence> results;
        try { results = Read(cidr, exclusions, confirmed, fixtures, cancellationToken); }
        catch (OperationCanceledException) { audit.Record(AuditOperation.FixtureInventory, AuditOutcome.Cancelled); throw; }
        catch (ArgumentException) { audit.Record(AuditOperation.FixtureInventory, AuditOutcome.Rejected); throw; }
        catch (InvalidOperationException) { audit.Record(AuditOperation.FixtureInventory, AuditOutcome.Rejected); throw; }
        catch (Exception) { audit.Record(AuditOperation.FixtureInventory, AuditOutcome.Failed); throw; }
        audit.Record(AuditOperation.FixtureInventory, AuditOutcome.Completed);
        return results;
    }

    // Processes supplied lab evidence only; never opens a socket.
    public static IReadOnlyList<ServiceEvidence> Read(string cidr, string exclusions, bool confirmed,
        IEnumerable<ServiceEvidence> fixtures, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var scope = ScopePreview.Build(cidr, exclusions, confirmed, cancellationToken).ToHashSet();
        var results = new HashSet<ServiceEvidence>();
        int count = 0;
        foreach (var row in fixtures)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (++count > 4096) throw new ArgumentException("Fixture limit exceeded.");
            if (row.Port is < 1 or > 65535 || row.Transport is not ("tcp" or "udp"))
                throw new ArgumentException("Invalid service evidence.");
            if (scope.Contains(row.Address)) results.Add(row);
        }
        cancellationToken.ThrowIfCancellationRequested();
        return results.OrderBy(x => x.Address.ToString(), StringComparer.Ordinal)
            .ThenBy(x => x.Port).ThenBy(x => x.Transport, StringComparer.Ordinal).ToArray();
    }
}
