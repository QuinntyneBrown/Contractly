using Contractly.Models;

namespace Contractly.Services;

/// <summary>
/// Default placeholder implementation of IJobSearchService.
/// Returns empty results; real API integration would replace this.
/// </summary>
public class DefaultJobSearchService : IJobSearchService
{
    public Task<IReadOnlyList<JobPosting>> SearchAsync(SearchCriteria criteria)
    {
        IReadOnlyList<JobPosting> empty = Array.Empty<JobPosting>();
        return Task.FromResult(empty);
    }
}
