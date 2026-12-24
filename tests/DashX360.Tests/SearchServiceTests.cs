using XboxMetroLauncher.Models;
using XboxMetroLauncher.Services;
using Xunit;

namespace DashX360.Tests;

public sealed class SearchServiceTests
{
    [Fact]
    public void SearchLibrary_RanksExactAndPrefixMatchesAboveSubstring()
    {
        var service = new SearchService();
        var entries = new[]
        {
            new GameMetadata { Title = "Super Halo Kart" },
            new GameMetadata { Title = "Halo Infinite" },
            new GameMetadata { Title = "Halo" },
            new GameMetadata { Title = "Hidden Halo", IsHidden = true }
        };

        var results = service.SearchLibrary("Halo", entries);

        Assert.Equal(3, results.Count);
        Assert.Equal("Halo", results[0].Entry.Title);
        Assert.Equal("Halo Infinite", results[1].Entry.Title);
        Assert.Equal("Super Halo Kart", results[2].Entry.Title);
    }

    [Fact]
    public void SearchQuickActions_FindsMatchingActions()
    {
        var service = new SearchService();
        var actions = service.SearchQuickActions("steam");

        var action = Assert.Single(actions);
        Assert.Equal("action.scansteam", action.Id);
    }
}
