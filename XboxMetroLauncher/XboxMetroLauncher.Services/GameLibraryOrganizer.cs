using System;
using System.Collections.Generic;
using System.Linq;
using XboxMetroLauncher.Models;

namespace XboxMetroLauncher.Services;

public enum LibraryEntryFilter
{
	All,
	GamesOnly,
	AppsOnly
}

public enum LibrarySortOrder
{
	TitleAsc,
	TitleDesc,
	RecentlyPlayed,
	MostPlayed,
	PlaytimeDesc,
	FavoritesFirst
}

public sealed class GameLibraryQuery
{
	public string SearchText { get; set; } = string.Empty;

	public LibraryEntryFilter EntryFilter { get; set; } = LibraryEntryFilter.All;

	public LibrarySortOrder SortOrder { get; set; } = LibrarySortOrder.TitleAsc;

	public bool FavoritesOnly { get; set; }

	public bool IncludeHidden { get; set; }

	public bool BrokenTargetsOnly { get; set; }

	public string Tag { get; set; } = string.Empty;

	public string Genre { get; set; } = string.Empty;

	public string Platform { get; set; } = string.Empty;

	public string Source { get; set; } = string.Empty;
}

public sealed record LibrarySummary(
	int TotalEntries,
	int GameCount,
	int AppCount,
	int FavoriteCount,
	int HiddenCount,
	int BrokenTargetCount,
	TimeSpan TotalPlaytime);

public static class GameLibraryOrganizer
{
	public static IReadOnlyList<GameMetadata> Query(
		IEnumerable<GameMetadata>? entries,
		GameLibraryQuery? query = null)
	{
		if (entries == null)
		{
			return Array.Empty<GameMetadata>();
		}

		query ??= new GameLibraryQuery();
		string search = (query.SearchText ?? string.Empty).Trim();
		string tag = (query.Tag ?? string.Empty).Trim();
		string genre = (query.Genre ?? string.Empty).Trim();
		string platform = (query.Platform ?? string.Empty).Trim();
		string source = (query.Source ?? string.Empty).Trim();

		IEnumerable<GameMetadata> filtered = entries.Where(entry =>
		{
			if (entry == null)
			{
				return false;
			}

			if (!query.IncludeHidden && entry.IsHidden)
			{
				return false;
			}

			if (query.EntryFilter == LibraryEntryFilter.GamesOnly && entry.IsApplicationEntry)
			{
				return false;
			}

			if (query.EntryFilter == LibraryEntryFilter.AppsOnly && !entry.IsApplicationEntry)
			{
				return false;
			}

			if (query.FavoritesOnly && !entry.IsFavorite)
			{
				return false;
			}

			if (query.BrokenTargetsOnly && entry.HasValidLaunchTarget())
			{
				return false;
			}

			if (!string.IsNullOrEmpty(tag) &&
				(entry.Tags == null || !entry.Tags.Any(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase))))
			{
				return false;
			}

			if (!string.IsNullOrEmpty(genre) &&
				!string.Equals(entry.Genre?.Trim(), genre, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			if (!string.IsNullOrEmpty(platform) &&
				!string.Equals(entry.Platform?.Trim(), platform, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			if (!string.IsNullOrEmpty(source) &&
				!string.Equals(entry.EffectiveSource, source, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}

			if (!string.IsNullOrEmpty(search) && !MatchesSearch(entry, search))
			{
				return false;
			}

			return true;
		});

		return ApplySort(filtered, query.SortOrder).ToList();
	}

	public static IReadOnlyList<string> GetDistinctTags(IEnumerable<GameMetadata>? entries)
	{
		if (entries == null)
		{
			return Array.Empty<string>();
		}

		return entries
			.Where(e => e != null && e.Tags != null)
			.SelectMany(e => e.Tags)
			.Where(t => !string.IsNullOrWhiteSpace(t))
			.Select(t => t.Trim())
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	public static IReadOnlyList<string> GetDistinctGenres(IEnumerable<GameMetadata>? entries)
	{
		if (entries == null)
		{
			return Array.Empty<string>();
		}

		return entries
			.Where(e => e != null && !string.IsNullOrWhiteSpace(e.Genre))
			.Select(e => e.Genre.Trim())
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.OrderBy(g => g, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	public static LibrarySummary Summarize(IEnumerable<GameMetadata>? entries)
	{
		if (entries == null)
		{
			return new LibrarySummary(0, 0, 0, 0, 0, 0, TimeSpan.Zero);
		}

		int total = 0;
		int games = 0;
		int apps = 0;
		int favorites = 0;
		int hidden = 0;
		int broken = 0;
		TimeSpan totalPlaytime = TimeSpan.Zero;

		foreach (GameMetadata entry in entries)
		{
			if (entry == null)
			{
				continue;
			}

			total++;
			if (entry.IsApplicationEntry)
			{
				apps++;
			}
			else
			{
				games++;
			}

			if (entry.IsFavorite)
			{
				favorites++;
			}

			if (entry.IsHidden)
			{
				hidden++;
			}

			if (!entry.HasValidLaunchTarget())
			{
				broken++;
			}

			if (entry.Playtime > TimeSpan.Zero)
			{
				totalPlaytime += entry.Playtime;
			}
		}

		return new LibrarySummary(total, games, apps, favorites, hidden, broken, totalPlaytime);
	}

	private static bool MatchesSearch(GameMetadata entry, string search)
	{
		if ((entry.Title ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if ((entry.Genre ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if ((entry.Platform ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (entry.EffectiveSource.Contains(search, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (entry.Tags != null && entry.Tags.Any(t => t.Contains(search, StringComparison.OrdinalIgnoreCase)))
		{
			return true;
		}
		return false;
	}

	private static IEnumerable<GameMetadata> ApplySort(IEnumerable<GameMetadata> source, LibrarySortOrder sortOrder)
	{
		return sortOrder switch
		{
			LibrarySortOrder.TitleDesc => source
				.OrderByDescending(e => e.Title ?? string.Empty, StringComparer.OrdinalIgnoreCase),
			LibrarySortOrder.RecentlyPlayed => source
				.OrderByDescending(e => e.LastPlayed ?? DateTimeOffset.MinValue)
				.ThenBy(e => e.Title ?? string.Empty, StringComparer.OrdinalIgnoreCase),
			LibrarySortOrder.MostPlayed => source
				.OrderByDescending(e => e.LaunchCount)
				.ThenByDescending(e => e.Playtime)
				.ThenBy(e => e.Title ?? string.Empty, StringComparer.OrdinalIgnoreCase),
			LibrarySortOrder.PlaytimeDesc => source
				.OrderByDescending(e => e.Playtime)
				.ThenBy(e => e.Title ?? string.Empty, StringComparer.OrdinalIgnoreCase),
			LibrarySortOrder.FavoritesFirst => source
				.OrderByDescending(e => e.IsFavorite)
				.ThenBy(e => e.Title ?? string.Empty, StringComparer.OrdinalIgnoreCase),
			_ => source
				.OrderBy(e => e.Title ?? string.Empty, StringComparer.OrdinalIgnoreCase)
		};
	}
}
