using Ost.Core;
using Ost.Core.Models;

namespace Ost.Service;

/// <summary>
/// Provides message search functionality across PST/OST folders.
/// </summary>
public class SearchService
{
    private readonly PstService _pstService;

    public SearchService(PstService pstService)
    {
        _pstService = pstService;
    }

    /// <summary>
    /// Searches messages with the given criteria.
    /// </summary>
    public SearchResult Search(SearchCriteria criteria)
    {
        var reader = _pstService.GetReader();
        var messages = reader.SearchMessages(criteria);

        // Get total count (without limit) for pagination info
        var totalCriteria = criteria with { Limit = int.MaxValue, Offset = 0 };
        var totalCount = reader.SearchMessages(totalCriteria).Count;

        return new SearchResult
        {
            Messages = messages,
            TotalCount = totalCount,
            Offset = criteria.Offset,
            Limit = criteria.Limit,
        };
    }
}

/// <summary>
/// Container for search results with pagination info.
/// </summary>
public class SearchResult
{
    public List<MessageInfo> Messages { get; init; } = [];
    public int TotalCount { get; init; }
    public int Offset { get; init; }
    public int Limit { get; init; }
    public bool HasMore => Offset + Messages.Count < TotalCount;
}
