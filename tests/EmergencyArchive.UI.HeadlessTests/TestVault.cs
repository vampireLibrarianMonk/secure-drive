using System.Text;
using EmergencyArchive.Core;
using EmergencyArchive.Crypto.Vault;
using Xunit;

namespace EmergencyArchive.UI.HeadlessTests;

/// <summary>
/// The app locates the vault through a process-wide environment variable, so GUI
/// tests must not run concurrently with each other.
/// </summary>
[CollectionDefinition("gui", DisableParallelization = true)]
public sealed class GuiCollection;

/// <summary>Synthetic data only: throwaway passwords, a faux credential, generated documents.</summary>
public static class TestData
{
    public const string Password = "correct horse battery staple";
    public const string WrongPassword = "definitely the wrong passphrase";
    public const string FauxSite = "https://bank.example.com";
    public const string FauxUser = "jane.doe@example.org";
    public const string FauxSecret = "SAMPLE-not-real";
    public const string SearchTerm = "ZEBRA-7781";

    /// <summary>Writes a tiny hand-made PDF that says "Harborview fake policy ZEBRA-7781".</summary>
    public static string WriteFakePdf(string directory, string fileName = "fake-policy.pdf")
    {
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 144] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            "<< /Length 64 >>\nstream\nBT /F1 12 Tf 20 100 Td (Harborview fake policy ZEBRA-7781) Tj ET\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        ];
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (int i = 0; i < objects.Length; i++)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        int xref = pdf.Length;
        pdf.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (int offset in offsets)
        {
            pdf.Append($"{offset:D10} 00000 n \n");
        }

        pdf.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, fileName);
        File.WriteAllBytes(path, Encoding.ASCII.GetBytes(pdf.ToString()));
        return path;
    }
}

/// <summary>
/// Base for journeys: a private temp directory, a vault path override that is
/// cleared on dispose, and cleanup of everything created.
/// </summary>
public abstract class GuiJourneyBase : IDisposable
{
    protected GuiJourneyBase()
    {
        WorkDir = Path.Combine(Path.GetTempPath(), $"emergencyarchive-gui-{Guid.NewGuid():N}");
        Directory.CreateDirectory(WorkDir);
        VaultDir = Path.Combine(WorkDir, "vault");
        Environment.SetEnvironmentVariable(VaultLocator.VaultPathEnvironmentVariable, VaultDir);
    }

    protected string WorkDir { get; }

    protected string VaultDir { get; }

    /// <summary>Creates a vault with test-speed scrypt parameters (the first-run test uses the real cost).</summary>
    protected void CreateCheapVault() =>
        VaultStore.Create(VaultDir, TestData.Password, scryptCostParam: 1 << 10, scryptBlockSize: 1);

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(VaultLocator.VaultPathEnvironmentVariable, null);
        try
        {
            Directory.Delete(WorkDir, recursive: true);
        }
        catch (IOException)
        {
            // Best-effort cleanup of temp files.
        }
        catch (UnauthorizedAccessException)
        {
        }

        GC.SuppressFinalize(this);
    }
}
