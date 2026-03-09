using Contractly.Models;
using Contractly.Services;
using Xunit;

namespace Contractly.Tests.Search;

public class JobPostingTests
{
    [Fact]
    public void JobPosting_DefaultValues_AreCorrect()
    {
        var posting = new JobPosting();

        Assert.Equal(string.Empty, posting.Title);
        Assert.Equal(string.Empty, posting.Company);
        Assert.Equal(string.Empty, posting.Description);
        Assert.Equal(string.Empty, posting.Location);
        Assert.Equal(default(DateTime), posting.PostedDate);
        Assert.Equal(string.Empty, posting.Url);
        Assert.Equal(string.Empty, posting.Source);
        Assert.Equal(string.Empty, posting.JobType);
        Assert.Equal(string.Empty, posting.RemoteType);
        Assert.Null(posting.Rate);
    }

    [Fact]
    public void JobPosting_CanSetAllProperties()
    {
        var date = new DateTime(2026, 3, 1);
        var posting = new JobPosting
        {
            Title = "Senior C# Developer",
            Company = "Tech Corp",
            Description = "Build amazing software",
            Location = "Toronto, ON",
            PostedDate = date,
            Url = "https://example.com/job/1",
            Source = "LinkedIn",
            JobType = "contract",
            RemoteType = "remote",
            Rate = 125.50m
        };

        Assert.Equal("Senior C# Developer", posting.Title);
        Assert.Equal("Tech Corp", posting.Company);
        Assert.Equal("Build amazing software", posting.Description);
        Assert.Equal("Toronto, ON", posting.Location);
        Assert.Equal(date, posting.PostedDate);
        Assert.Equal("https://example.com/job/1", posting.Url);
        Assert.Equal("LinkedIn", posting.Source);
        Assert.Equal("contract", posting.JobType);
        Assert.Equal("remote", posting.RemoteType);
        Assert.Equal(125.50m, posting.Rate);
    }

    [Fact]
    public void SearchCriteria_DefaultValues_AreCorrect()
    {
        var criteria = new SearchCriteria();

        Assert.Empty(criteria.Keywords);
        Assert.Equal("Toronto", criteria.Location);
        Assert.Equal("both", criteria.Type);
        Assert.Equal("any", criteria.Remote);
        Assert.Null(criteria.MinRate);
        Assert.Empty(criteria.Sources);
    }

    [Fact]
    public void SearchCriteria_CanSetAllProperties()
    {
        var criteria = new SearchCriteria
        {
            Keywords = new[] { "C#", "Azure" },
            Location = "Vancouver",
            Type = "contract",
            Remote = "remote",
            MinRate = 100m,
            Sources = new[] { "LinkedIn", "Indeed" }
        };

        Assert.Equal(2, criteria.Keywords.Length);
        Assert.Contains("C#", criteria.Keywords);
        Assert.Contains("Azure", criteria.Keywords);
        Assert.Equal("Vancouver", criteria.Location);
        Assert.Equal("contract", criteria.Type);
        Assert.Equal("remote", criteria.Remote);
        Assert.Equal(100m, criteria.MinRate);
        Assert.Equal(2, criteria.Sources.Length);
    }

    [Fact]
    public async Task DefaultJobSearchService_ReturnsEmptyResults()
    {
        var service = new DefaultJobSearchService();
        var criteria = new SearchCriteria
        {
            Keywords = new[] { "C#" },
            Location = "Toronto"
        };

        var results = await service.SearchAsync(criteria);

        Assert.NotNull(results);
        Assert.Empty(results);
    }
}
