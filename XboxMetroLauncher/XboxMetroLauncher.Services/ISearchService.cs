using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using XboxMetroLauncher.Models;

namespace XboxMetroLauncher.Services;

public sealed record LibrarySearchResult(
	GameMetadata Entry,
	int Score,
	string MatchReason);

public sealed record DashboardQuickAction(
	string Id,
	string Title,
	string Subtitle,
	string Keywords);

public interface ISearchService
{
	Task SearchWebAsync(string query, string baseSearchUrl, CancellationToken cancellationToken = default(CancellationToken));

	IReadOnlyList<LibrarySearchResult> SearchLibrary(string query, IEnumerable<GameMetadata>? entries, int maxResults = 12);

	IReadOnlyList<DashboardQuickAction> SearchQuickActions(string query);
}
