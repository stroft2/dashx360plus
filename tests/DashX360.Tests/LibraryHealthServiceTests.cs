using XboxMetroLauncher.Models;
using XboxMetroLauncher.Services;
using Xunit;

namespace DashX360.Tests;

public sealed class LibraryHealthServiceTests
{
    [Fact]
    public void Analyze_DetectsBrokenTargetsDuplicatesAndMissingArtwork()
    {
        var entries = new[]
        {
            new GameMetadata
            {
                Title = "Game A",
                LaunchType = "Steam",
                SteamAppId = "12345",
                CoverArtPath = "cover.png"
            },
            new GameMetadata
            {
                Title = "Game A Duplicate",
                LaunchType = "Steam",
                SteamAppId = "12345"
            },
            new GameMetadata
            {
                Title = "Broken Exe",
                LaunchType = "Exe",
                ExecutablePath = "/nonexistent/path/game.exe"
            }
        };

        var report = LibraryHealthService.Analyze(entries);

        Assert.False(report.IsHealthy);
        Assert.Equal(3, report.TotalEntries);
        Assert.Single(report.BrokenEntries);
        Assert.Equal("Broken Exe", report.BrokenEntries[0].Title);
        Assert.Equal(["12345"], report.DuplicateSteamAppIds);
        Assert.Equal(2, report.MissingArtworkCount);
    }
}
