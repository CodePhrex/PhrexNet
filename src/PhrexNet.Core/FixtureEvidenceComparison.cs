namespace PhrexNet.Core;

public sealed record FixtureComparison(IReadOnlyList<ServiceEvidence> OnlyInBaseline,
    IReadOnlyList<ServiceEvidence> OnlyInSnapshot, IReadOnlyList<ServiceEvidence> Shared);

// Compares rows only; does not infer devices, service state, topology or actual network changes.
public static class FixtureEvidenceComparison
{
    public static FixtureComparison Compare(string cidr, string exclusions, bool confirmed,
        IEnumerable<ServiceEvidence> baseline, IEnumerable<ServiceEvidence> snapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(snapshot);
        var before = FixtureServiceInventory.Read(cidr, exclusions, confirmed, baseline, cancellationToken);
        var after = FixtureServiceInventory.Read(cidr, exclusions, confirmed, snapshot, cancellationToken);
        var beforeSet = before.ToHashSet();
        var afterSet = after.ToHashSet();
        var result = new FixtureComparison(
            before.Where(row => !afterSet.Contains(row)).ToArray(),
            after.Where(row => !beforeSet.Contains(row)).ToArray(),
            before.Where(afterSet.Contains).ToArray());
        cancellationToken.ThrowIfCancellationRequested();
        return result;
    }
}
