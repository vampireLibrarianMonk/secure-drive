using System.Diagnostics;
using EmergencyArchive.Crypto.Vault;
using Xunit;

namespace VaultCli.Tests;

public class PutVerifyTests
{
    private const string Password = "test-password-1";

    // The vault is created in-process with a low scrypt cost: the CLI's create
    // uses the production cost (~1 GiB per unlock), and several such processes
    // alongside the rest of the suite exhaust memory. put/verify/update then
    // run through the real CLI against that vault.
    [Fact]
    public void Put_ThenVerify_IsHealthy_AndSourcesUpdateKeepsTheDocument()
    {
        string dir = NewScratchDirectory();
        try
        {
            string vault = Path.Combine(dir, "vault");
            string source = Path.Combine(dir, "note.txt");
            string sourceDir = Path.Combine(dir, "src");
            Directory.CreateDirectory(sourceDir);
            File.WriteAllText(source, "manual document");
            File.WriteAllText(Path.Combine(sourceDir, "scanned.txt"), "scanned document");

            VaultStore.Create(vault, Password, scryptCostParam: 1 << 10, scryptBlockSize: 1);
            (int putExit, string putOut) = Run(dir, Password + "\n", "put", vault, "docs/note.txt", source);
            Assert.True(putExit == 0, putOut);

            // Before the fix, a bare put left the document out of the
            // manifest and verify reported "Unexpected: 1".
            (int verifyExit, string verifyOut) = Run(dir, Password + "\n", "verify", vault);
            Assert.True(verifyExit == 0, verifyOut);
            Assert.Contains("Documents checked: 1", verifyOut);
            Assert.Contains("Unexpected:        0", verifyOut);
            Assert.Contains("OVERALL: HEALTHY", verifyOut);

            // A later source-folder update keeps the put document (Manual entry).
            Assert.Equal(0, Run(dir, Password + "\n", "sources-add", vault, sourceDir, "src").ExitCode);
            (int updateExit, string updateOut) = Run(dir, Password + "\n", "update", vault);
            Assert.True(updateExit == 0, updateOut);
            (verifyExit, verifyOut) = Run(dir, Password + "\n", "verify", vault);
            Assert.True(verifyExit == 0, verifyOut);
            Assert.Contains("Documents checked: 2", verifyOut);
            Assert.Contains("OVERALL: HEALTHY", verifyOut);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static string NewScratchDirectory()
    {
        string dir = Path.Combine(Path.GetTempPath(), "vaultcli-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    // Runs the built VaultCli.dll with the test host's own dotnet executable.
    private static (int ExitCode, string Output) Run(string workingDirectory, string stdin, params string[] cliArgs)
    {
        string dll = Path.Combine(AppContext.BaseDirectory, "VaultCli.dll");
        var psi = new ProcessStartInfo(Environment.ProcessPath ?? "dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(dll);
        foreach (string arg in cliArgs)
        {
            psi.ArgumentList.Add(arg);
        }

        psi.ArgumentList.Add("--password-stdin");
        using Process process = Process.Start(psi)!;
        process.StandardInput.Write(stdin);
        process.StandardInput.Close();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(60_000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("VaultCli did not exit within 60 seconds.");
        }

        return (process.ExitCode, stdout.Result + stderr.Result);
    }
}
