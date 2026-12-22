using System.Net;
namespace PhrexNet.Core;

public sealed record DeviceSummary(IPAddress Address, IReadOnlyList<ServiceEvidence> Services);

public static class DeviceSummaries
{
    // Input is already scoped by FixtureServiceInventory; no network activity.
    public static IReadOnlyList<DeviceSummary> Build(IReadOnlyList<ServiceEvidence> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count > 4096) throw new ArgumentException("Fixture limit exceeded.");
        return rows.Distinct().GroupBy(x => x.Address)
            .OrderBy(g => g.Key.AddressFamily)
            .ThenBy(g => Convert.ToHexString(g.Key.GetAddressBytes()), StringComparer.Ordinal)
            .ThenBy(g => g.Key.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? g.Key.ScopeId : 0)
            .Select(g => new DeviceSummary(g.Key, g.OrderBy(x => x.Port)
                .ThenBy(x => x.Transport, StringComparer.Ordinal).ToArray())).ToArray();
    }
}
