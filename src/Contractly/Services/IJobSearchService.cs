using Contractly.Models;

namespace Contractly.Services;

/// <summary>
/// Provides job search functionality across one or more sources.
/// </summary>
public interface IJobSearchService
{
    /// <summary>
    /// Searches for job postings matching the given criteria.
    /// </summary>
    Task<IReadOnlyList<JobPosting>> SearchAsync(SearchCriteria criteria);
}
