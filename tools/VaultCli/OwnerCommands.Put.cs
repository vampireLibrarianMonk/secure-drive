using System.IO;
using EmergencyArchive.Core;
using EmergencyArchive.Crypto.Vault;
using EmergencyArchive.Integrity;
using EmergencyArchive.Search;
using EmergencyArchive.Sync;

namespace VaultCli;

/// <summary>Single-document store command, consistent with the app's "Add file(s)" flow.</summary>
internal static partial class OwnerCommands
{
    public static int Put(string[] args, Func<string, string> prompt)
    {
        if (args.Length != 4)
        {
            Console.Error.WriteLine("Usage: VaultCli put <vault-directory> <relative-path> <source-file>");
            return 1;
        }

        string relativePath = args[2];
        using VaultSession session = VaultStore.Unlock(args[1], prompt("Archive password: "));
        byte[] content = File.ReadAllBytes(args[3]);
        session.WriteFile(relativePath, content);

        if (VaultPaths.IsInfrastructurePath(relativePath))
        {
            Console.WriteLine($"Stored {relativePath}.");
            return 0;
        }

        // Same bookkeeping as the app's Add file(s): record the document as a
        // manually-added manifest entry (so VERIFY does not flag it as
        // unexpected and UPDATE keeps it) and index it for search.
        ArchiveManifest manifest = ManifestStore.Load(session)
            ?? ArchiveManifest.Empty(session.VaultId, "not committed");
        var entries = manifest.Entries
            .Where(e => !string.Equals(e.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase))
            .ToList();
        entries.Add(new ManifestEntry(
            relativePath,
            content.Length,
            File.GetLastWriteTimeUtc(args[3]),
            Sha256.ComputeHash(new MemoryStream(content)))
        {
            Source = ManifestSource.Manual,
        });
        ArchiveManifest updated = manifest with { Entries = entries };
        ManifestStore.Save(session, updated);

        using VaultSearchIndex index = VaultSearchIndex.LoadOrBuild(session);
        index.ApplyChanges(session, new SyncPlan([relativePath], [], []), updated);
        index.Save(session);

        Console.WriteLine($"Stored {relativePath} (recorded in the manifest and search index).");
        return 0;
    }
}
