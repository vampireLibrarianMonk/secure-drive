using System.Diagnostics;
using Xunit;

namespace VaultCli.Tests;

public class PasswordStdinTests
{
    [Fact]
    public void Create_WithOnlyOnePasswordLine_FailsCleanlyWithoutCrash()
    {
        string dir = NewScratchDirectory();
        try
        {
            (int exitCode, string stderr) = RunCreate(Path.Combine(dir, "vault"), "only-one-line\n");

            Assert.NotEqual(0, exitCode);
            Assert.Contains("two lines: password and confirmation", stderr);
            Assert.DoesNotContain("Unhandled exception", stderr);
            Assert.DoesNotContain("InvalidOperationException", stderr);
            Assert.False(Directory.Exists(Path.Combine(dir, "vault")));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Create_WithPasswordAndMatchingConfirmation_Succeeds()
    {
        string dir = NewScratchDirectory();
        try
        {
            (int exitCode, string stderr) = RunCreate(Path.Combine(dir, "vault"), "test-password-1\ntest-password-1\n");

            Assert.True(exitCode == 0, stderr);
            Assert.True(Directory.Exists(Path.Combine(dir, "vault")));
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
    private static (int ExitCode, string Stderr) RunCreate(string vaultDir, string stdin)
    {
        string dll = Path.Combine(AppContext.BaseDirectory, "VaultCli.dll");
        var psi = new ProcessStartInfo(Environment.ProcessPath ?? "dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(dll);
        psi.ArgumentList.Add("create");
        psi.ArgumentList.Add(vaultDir);
        psi.ArgumentList.Add("--password-stdin");

        using Process process = Process.Start(psi)!;
        process.StandardInput.Write(stdin);
        process.StandardInput.Close();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        process.StandardOutput.ReadToEnd();
        if (!process.WaitForExit(60_000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("VaultCli did not exit within 60 seconds.");
        }

        return (process.ExitCode, stderr.Result);
    }
}
