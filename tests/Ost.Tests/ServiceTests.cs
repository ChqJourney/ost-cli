using Ost.Core;
using Ost.Service;
using Xunit;

namespace Ost.Tests;

public class SearchServiceTests
{
    [Fact]
    public void SearchCriteria_DefaultValues_ShouldBeSensible()
    {
        var criteria = new SearchCriteria();
        Assert.Equal(100, criteria.Limit);
        Assert.Equal(0, criteria.Offset);
        Assert.Null(criteria.Query);
        Assert.Null(criteria.From);
        Assert.Null(criteria.To);
    }
}

public class ExportServiceTests
{
    [Fact]
    public void SearchResult_ShouldCalculateHasMore()
    {
        var result = new SearchResult
        {
            Messages = new List<Core.Models.MessageInfo> { new() { Subject = "test" } },
            TotalCount = 10,
            Offset = 0,
            Limit = 1,
        };

        Assert.True(result.HasMore);

        var noMore = new SearchResult
        {
            Messages = new List<Core.Models.MessageInfo> { new() { Subject = "test" } },
            TotalCount = 1,
            Offset = 0,
            Limit = 100,
        };

        Assert.False(noMore.HasMore);
    }
}
