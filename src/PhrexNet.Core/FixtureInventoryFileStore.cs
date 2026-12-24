namespace PhrexNet.Core;

// Explicit caller-selected file, never a background import or a network probe.
// The caller must choose a trusted local directory; this is not a filesystem sandbox.
public static class FixtureInventoryFileStore
{
    public static void Save(string path, string cidr, string exclusions, bool confirmed,
        IEnumerable<ServiceEvidence> evidence, CancellationToken cancellationToken = default)
    {
        var bytes = FixtureInventorySnapshot.Export(cidr, exclusions, confirmed, evidence, cancellationToken);
        var target = LocalPath(path);
        cancellationToken.ThrowIfCancellationRequested();
        var temporary = Path.Combine(Path.GetDirectoryName(target)!, $".phrexnet-{Guid.NewGuid():N}.tmp");
        var ownsTemporary = false;
        try
        {
            // Do not truncate an existing snapshot before the complete replacement is ready.
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                ownsTemporary = true;
                output.Write(bytes);
                output.Flush(flushToDisk: true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            // Same-directory rename is the commit point; file-system crash guarantees vary.
            File.Move(temporary, target, overwrite: true);
            ownsTemporary = false;
        }
        finally
        {
            if (ownsTemporary)
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    public static IReadOnlyList<ServiceEvidence> Load(string path, string cidr, string exclusions,
        bool confirmed, CancellationToken cancellationToken = default)
    {
        // Reject an unconfirmed or invalid scope before opening the selected file.
        ScopePreview.Build(cidr, exclusions, confirmed, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        using var input = new FileStream(LocalPath(path), FileMode.Open, FileAccess.Read, FileShare.Read);
        if (input.Length > FixtureInventorySnapshot.MaxBytes)
            throw new ArgumentException("Snapshot limit exceeded.", nameof(path));
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int read = input.Read(chunk, 0, chunk.Length);
            if (read == 0) break;
            if (buffer.Length + read > FixtureInventorySnapshot.MaxBytes)
                throw new ArgumentException("Snapshot limit exceeded.", nameof(path));
            buffer.Write(chunk, 0, read);
        }
        cancellationToken.ThrowIfCancellationRequested();
        return FixtureInventorySnapshot.Import(cidr, exclusions, confirmed, buffer.ToArray(), cancellationToken);
    }

    private static string LocalPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal)
            || path.StartsWith("//", StringComparison.Ordinal))
            throw new ArgumentException("Choose an absolute local snapshot file path.", nameof(path));
        var fullPath = Path.GetFullPath(path);
        if (string.IsNullOrEmpty(Path.GetFileName(fullPath)))
            throw new ArgumentException("Choose a snapshot file, not a directory.", nameof(path));
        return fullPath;
    }
}
