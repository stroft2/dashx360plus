using System;
using System.Collections.Generic;
using XboxMetroLauncher.Models;
using XboxMetroLauncher.Services;
using Xunit;

namespace DashX360.Tests;

public sealed class GameLibraryOrganizerTests
{
    private static List<GameMetadata> CreateSampleLibrary() =>
    [
        new GameMetadata
        {
            Id = "1",
            Title = "Halo 3",
            EntryType = "Game",
            Genre = "Shooter",
            Platform = "Xbox 360",
            Source = "Manual",
            LaunchType = "Steam",
            SteamAppId = "1001",
            IsFavorite = true,
            LaunchCount = 15,
            Playtime = TimeSpan.FromHours(12),
            LastPlayed = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero),
            Tags = ["Co-op", "FPS"]
        },
        new GameMetadata
        {
            Id = "2",
            Title = "Forza Horizon",
            EntryType = "Game",
            Genre = "Racing",
            Platform = "PC",
            Source = "Steam",
            LaunchType = "Steam",
            SteamAppId = "1002",
            IsFavorite = false,
            LaunchCount = 5,
            Playtime = TimeSpan.FromHours(4),
            LastPlayed = new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero),
            Tags = ["Racing"]
        },
        new GameMetadata
        {
            Id = "3",
            Title = "RetroArch",
            EntryType = "App",
            Genre = "Emulator",
            Platform = "PC",
            Source = "Manual",
            LaunchType = "Exe",
            ExecutablePath = string.Empty,
            IsHidden = true,
            LaunchCount = 2,
            Playtime = TimeSpan.FromHours(1),
            Tags = ["Retro"]
        }
    ];

    [Fact]
    public void Query_ExcludesHiddenByDefault_AndIncludesWhenRequested()
    {
        var library = CreateSampleLibrary();

        var visible = GameLibraryOrganizer.Query(library);
        var withHidden = GameLibraryOrganizer.Query(library, new GameLibraryQuery { IncludeHidden = true });

        Assert.Equal(2, visible.Count);
        Assert.Equal(3, withHidden.Count);
    }

    [Fact]
    public void Query_FiltersByTagAndFavorites()
    {
        var library = CreateSampleLibrary();

        var results = GameLibraryOrganizer.Query(library, new GameLibraryQuery
        {
            Tag = "co-op",
            FavoritesOnly = true
        });

        var item = Assert.Single(results);
        Assert.Equal("Halo 3", item.Title);
    }

    [Fact]
    public void Query_SortsByMostPlayedAndRecentlyPlayed()
    {
        var library = CreateSampleLibrary();

        var mostPlayed = GameLibraryOrganizer.Query(library, new GameLibraryQuery
        {
            SortOrder = LibrarySortOrder.MostPlayed
        });
        Assert.Equal("Halo 3", mostPlayed[0].Title);

        var recentlyPlayed = GameLibraryOrganizer.Query(library, new GameLibraryQuery
        {
            SortOrder = LibrarySortOrder.RecentlyPlayed
        });
        Assert.Equal("Forza Horizon", recentlyPlayed[0].Title);
    }

    [Fact]
    public void Summarize_ComputesAccurateCountsAndPlaytime()
    {
        var library = CreateSampleLibrary();
        var summary = GameLibraryOrganizer.Summarize(library);

        Assert.Equal(3, summary.TotalEntries);
        Assert.Equal(2, summary.GameCount);
        Assert.Equal(1, summary.AppCount);
        Assert.Equal(1, summary.FavoriteCount);
        Assert.Equal(1, summary.HiddenCount);
        Assert.Equal(1, summary.BrokenTargetCount);
        Assert.Equal(TimeSpan.FromHours(17), summary.TotalPlaytime);
    }

    [Fact]
    public void GetDistinctTags_ReturnsSortedUniqueTags()
    {
        var library = CreateSampleLibrary();
        var tags = GameLibraryOrganizer.GetDistinctTags(library);

        Assert.Equal(["Co-op", "FPS", "Racing", "Retro"], tags);
    }
}
