using System;
using System.Collections.Generic;
using System.Linq;
using XboxMetroLauncher.Models;

namespace XboxMetroLauncher.Services;

public sealed record LibraryHealthReport(
	int TotalEntries,
	IReadOnlyList<GameMetadata> BrokenEntries,
	IReadOnlyList<string> DuplicateSteamAppIds,
	IReadOnlyList<string> DuplicateExecutablePaths,
	int MissingArtworkCount)
{
	public bool IsHealthy =>
		BrokenEntries.Count == 0 &&
		DuplicateSteamAppIds.Count == 0 &&
		DuplicateExecutablePaths.Count == 0;
}

public static class LibraryHealthService
{
	public static LibraryHealthReport Analyze(IEnumerable<GameMetadata>? entries)
	{
		if (entries == null)
		{
			return new LibraryHealthReport(0, Array.Empty<GameMetadata>(), Array.Empty<string>(), Array.Empty<string>(), 0);
		}

		var list = entries.Where(e => e != null).ToList();
		var broken = new List<GameMetadata>();
		int missingArtwork = 0;

		var steamCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		var exeCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

		foreach (GameMetadata entry in list)
		{
			if (!entry.HasValidLaunchTarget())
			{
				broken.Add(entry);
			}

			if (string.IsNullOrWhiteSpace(entry.CoverArtPath) &&
				string.IsNullOrWhiteSpace(entry.HeaderImagePath))
			{
				missingArtwork++;
			}

			if (!string.IsNullOrWhiteSpace(entry.SteamAppId))
			{
				string appId = entry.SteamAppId.Trim();
				steamCounts[appId] = steamCounts.TryGetValue(appId, out int c) ? c + 1 : 1;
			}

			if (!string.IsNullOrWhiteSpace(entry.ExecutablePath))
			{
				string exe = entry.ExecutablePath.Trim();
				exeCounts[exe] = exeCounts.TryGetValue(exe, out int c) ? c + 1 : 1;
			}
		}

		var duplicateSteam = steamCounts
			.Where(kv => kv.Value > 1)
			.Select(kv => kv.Key)
			.OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
			.ToList();

		var duplicateExe = exeCounts
			.Where(kv => kv.Value > 1)
			.Select(kv => kv.Key)
			.OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
			.ToList();

		return new LibraryHealthReport(
			list.Count,
			broken,
			duplicateSteam,
			duplicateExe,
			missingArtwork);
	}
}
