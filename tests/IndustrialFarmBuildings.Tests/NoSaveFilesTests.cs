using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Xunit;

namespace IndustrialFarmBuildings.Tests;

public class NoSaveFilesTests
{
    [Fact]
    public void NoGameSaveIsTracked()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, ".git")) && !Directory.Exists(Path.Combine(root, ".git")))
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("repository root not found");

        using Process git = Process.Start(new ProcessStartInfo("git", "ls-files")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
        })!;
        string[] tracked = git.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        git.WaitForExit();

        Assert.DoesNotContain(tracked, p => p.StartsWith("tests/fixtures/save", StringComparison.Ordinal) || Path.GetFileName(p) == "SaveGameInfo");
    }
}
