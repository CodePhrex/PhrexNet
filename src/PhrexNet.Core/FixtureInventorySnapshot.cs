using System.Net;
using System.Text.Json;
namespace PhrexNet.Core;

// Offline snapshot codec. Scope is revalidated on every import; no network or implicit file access.
public static class FixtureInventorySnapshot
{
    private sealed record Row(
        [property: System.Text.Json.Serialization.JsonRequired] string Address,
        [property: System.Text.Json.Serialization.JsonRequired] int Port,
        [property: System.Text.Json.Serialization.JsonRequired] string Transport);
    internal const int MaxBytes = 1024 * 1024;

    public static byte[] Export(string cidr, string exclusions, bool confirmed,
        IEnumerable<ServiceEvidence> evidence, CancellationToken cancellationToken = default)
    {
        var rows = FixtureServiceInventory.Read(cidr, exclusions, confirmed, evidence, cancellationToken);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(rows.Select(r => new Row(r.Address.ToString(), r.Port, r.Transport)).ToArray());
        cancellationToken.ThrowIfCancellationRequested();
        if (bytes.Length > MaxBytes) throw new ArgumentException("Snapshot limit exceeded.");
        return bytes;
    }

    public static IReadOnlyList<ServiceEvidence> Import(string cidr, string exclusions, bool confirmed,
        byte[] snapshot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        cancellationToken.ThrowIfCancellationRequested();
        if (snapshot.Length > MaxBytes) throw new ArgumentException("Snapshot limit exceeded.");
        Row[] rows;
        try { rows = JsonSerializer.Deserialize<Row[]>(snapshot, new JsonSerializerOptions { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow, AllowDuplicateProperties = false }) ?? throw new ArgumentException("Invalid snapshot."); }
        catch (JsonException ex) { throw new ArgumentException("Invalid snapshot.", nameof(snapshot), ex); }
        cancellationToken.ThrowIfCancellationRequested();
        if (rows.Length > 4096) throw new ArgumentException("Fixture limit exceeded.");
        return FixtureServiceInventory.Read(cidr, exclusions, confirmed, rows.Select(r =>
        {
            if (r is null || !IPAddress.TryParse(r.Address, out var address))
                throw new ArgumentException("Invalid snapshot address.");
            return new ServiceEvidence(address, r.Port, r.Transport);
        }), cancellationToken);
    }
}
