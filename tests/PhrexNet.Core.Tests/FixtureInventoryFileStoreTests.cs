using System.Net;
using PhrexNet.Core;
using Xunit;

public class FixtureInventoryFileStoreTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("phrexnet-fixture-").FullName;
    private string Snapshot => Path.Combine(directory, "snapshot.json");
    private static readonly ServiceEvidence A = new(IPAddress.Parse("192.0.2.2"), 443, "tcp");
    private static readonly ServiceEvidence B = new(IPAddress.Parse("192.0.2.3"), 53, "udp");

    [Fact]
    public void SaveAndLoadRevalidateCurrentScope()
    {
        FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", true, new[] { A, B, A });
        Assert.Equal(A, Assert.Single(FixtureInventoryFileStore.Load(Snapshot, "192.0.2.2/32", "", true)));
        Assert.Equal(B, Assert.Single(FixtureInventoryFileStore.Load(Snapshot, "192.0.2.0/29", "192.0.2.2", true)));
        Assert.Single(Directory.GetFiles(directory));
    }

    [Fact]
    public void SaveReplacesPriorSnapshotOnlyAfterValidation()
    {
        FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", true, new[] { A });
        var original = File.ReadAllBytes(Snapshot);
        Assert.Throws<InvalidOperationException>(() =>
            FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", false, new[] { B }));
        Assert.Throws<OperationCanceledException>(() =>
            FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", true, new[] { B }, new CancellationToken(true)));
        Assert.Throws<ArgumentException>(() =>
            FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", true, new[] { B with { Port = 0 } }));
        Assert.Equal(original, File.ReadAllBytes(Snapshot));
        FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", true, new[] { B });
        Assert.Equal(B, Assert.Single(FixtureInventoryFileStore.Load(Snapshot, "192.0.2.0/29", "", true)));
        Assert.Single(Directory.GetFiles(directory));
    }

    [Fact]
    public void LoadRejectsOversizedAndMalformedFilesWithoutChangingThem()
    {
        File.WriteAllBytes(Snapshot, new byte[1048577]);
        Assert.Throws<ArgumentException>(() => FixtureInventoryFileStore.Load(Snapshot, "192.0.2.0/29", "", true));
        Assert.Equal(1048577L, new FileInfo(Snapshot).Length);
        File.WriteAllText(Snapshot, "{");
        Assert.Throws<ArgumentException>(() => FixtureInventoryFileStore.Load(Snapshot, "192.0.2.0/29", "", true));
        Assert.Equal("{", File.ReadAllText(Snapshot));
    }

    [Fact]
    public void LoadRejectsUnconfirmedAndCancelledScopeBeforeFileAccess()
    {
        Assert.Throws<InvalidOperationException>(() => FixtureInventoryFileStore.Load(Snapshot, "192.0.2.0/29", "", false));
        Assert.Throws<OperationCanceledException>(() => FixtureInventoryFileStore.Load(Snapshot, "192.0.2.0/29", "", true, new CancellationToken(true)));
        Assert.False(File.Exists(Snapshot));
    }

    [Theory]
    [InlineData("snapshot.json")]
    [InlineData("//server/share/snapshot.json")]
    [InlineData(@"\\server\share\snapshot.json")]
    public void RefusesRelativeAndExplicitNetworkPaths(string path)
    {
        Assert.Throws<ArgumentException>(() => FixtureInventoryFileStore.Save(path, "192.0.2.0/29", "", true, new[] { A }));
        Assert.Throws<ArgumentException>(() => FixtureInventoryFileStore.Load(path, "192.0.2.0/29", "", true));
    }

    [Fact]
    public void FailedReplacementCleansUpTemporaryFile()
    {
        Directory.CreateDirectory(Snapshot);
        Assert.ThrowsAny<IOException>(() =>
        {
            try { FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "", true, new[] { A }); }
            catch (UnauthorizedAccessException ex) { throw new IOException("Replacement refused.", ex); }
        });
        Assert.Empty(Directory.GetFiles(directory));
        Assert.True(Directory.Exists(Snapshot));
    }

    [Fact]
    public void ExcludedEvidenceCannotBeRestoredByWideningScope()
    {
        FixtureInventoryFileStore.Save(Snapshot, "192.0.2.0/29", "192.0.2.2", true, new[] { A, B });
        Assert.Equal(B, Assert.Single(FixtureInventoryFileStore.Load(Snapshot, "192.0.2.0/29", "", true)));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
