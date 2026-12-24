using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using XboxMetroLauncher.Models;

namespace XboxMetroLauncher.Services;

public sealed class SearchService : ISearchService
{
	private static readonly DashboardQuickAction[] BuiltInActions =
	{
		new("open.mygames", "My Games", "Browse your full game library", "games library collection"),
		new("open.myapps", "My Apps", "Browse installed applications", "apps applications tools"),
		new("open.settings", "Settings", "Configure DashX360 preferences, audio, and theme", "settings preferences config theme audio"),
		new("action.scansteam", "Scan Steam Library", "Import installed Steam games and artwork", "steam scan import sync"),
		new("open.guide", "Open Xbox Guide", "Open the quick guide overlay", "guide overlay menu"),
		new("open.social", "Social & Friends", "View friends and party status", "friends social party"),
		new("open.music", "Music Player", "Browse and play local music", "music audio player"),
		new("action.health", "Library Health Check", "Inspect missing executables and duplicates", "health diagnostics broken missing repair")
	};

	public Task SearchWebAsync(string query, string baseSearchUrl, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return Task.CompletedTask;
		}
		string text = Uri.EscapeDataString(query.Trim());
		string fileName = baseSearchUrl + text;
		Process.Start(new ProcessStartInfo
		{
			FileName = fileName,
			UseShellExecute = true
		});
		return Task.CompletedTask;
	}

	public IReadOnlyList<LibrarySearchResult> SearchLibrary(string query, IEnumerable<GameMetadata>? entries, int maxResults = 12)
	{
		if (string.IsNullOrWhiteSpace(query) || entries == null || maxResults <= 0)
		{
			return Array.Empty<LibrarySearchResult>();
		}

		string normalized = query.Trim();
		var results = new List<LibrarySearchResult>();

		foreach (GameMetadata entry in entries)
		{
			if (entry == null || entry.IsHidden)
			{
				continue;
			}

			(int score, string reason) = ScoreEntry(entry, normalized);
			if (score > 0)
			{
				results.Add(new LibrarySearchResult(entry, score, reason));
			}
		}

		return results
			.OrderByDescending(r => r.Score)
			.ThenByDescending(r => r.Entry.IsFavorite)
			.ThenBy(r => r.Entry.Title ?? string.Empty, StringComparer.OrdinalIgnoreCase)
			.Take(maxResults)
			.ToList();
	}

	public IReadOnlyList<DashboardQuickAction> SearchQuickActions(string query)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return Array.Empty<DashboardQuickAction>();
		}

		string normalized = query.Trim();
		return BuiltInActions
			.Where(a =>
				a.Title.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
				a.Subtitle.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
				a.Keywords.Contains(normalized, StringComparison.OrdinalIgnoreCase))
			.ToList();
	}

	private static (int Score, string Reason) ScoreEntry(GameMetadata entry, string query)
	{
		string title = entry.Title ?? string.Empty;
		if (string.Equals(title, query, StringComparison.OrdinalIgnoreCase))
		{
			return (100, "Exact title");
		}
		if (title.StartsWith(query, StringComparison.OrdinalIgnoreCase))
		{
			return (85, "Title prefix");
		}
		if (title.Contains(query, StringComparison.OrdinalIgnoreCase))
		{
			return (70, "Title match");
		}
		if (entry.Tags != null && entry.Tags.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase)))
		{
			return (55, "Tag");
		}
		if ((entry.Genre ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase))
		{
			return (45, "Genre");
		}
		if ((entry.Platform ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase))
		{
			return (35, "Platform");
		}
		if (entry.EffectiveSource.Contains(query, StringComparison.OrdinalIgnoreCase))
		{
			return (25, "Source");
		}

		return (0, string.Empty);
	}
}
