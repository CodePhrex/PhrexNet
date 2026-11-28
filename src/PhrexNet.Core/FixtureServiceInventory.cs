using System.Net;
namespace PhrexNet.Core;

public sealed record ServiceEvidence(IPAddress Address, int Port, string Transport);

public static class FixtureServiceInventory
{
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
