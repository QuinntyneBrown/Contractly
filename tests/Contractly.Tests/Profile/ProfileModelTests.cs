using Contractly.Models;
using Xunit;

namespace Contractly.Tests.Profile;

public class ProfileModelTests
{
    [Fact]
    public void Profile_DefaultValues_AreCorrect()
    {
        var profile = new Models.Profile();

        Assert.Null(profile.Name);
        Assert.Null(profile.Email);
        Assert.Null(profile.Phone);
        Assert.Null(profile.Location);
        Assert.Null(profile.Title);
        Assert.Null(profile.Summary);
        Assert.Empty(profile.Skills);
        Assert.Equal(0, profile.YearsOfExperience);
        Assert.Equal(0m, profile.DesiredRate);
        Assert.Null(profile.PreferredJobType);
        Assert.Null(profile.PreferredRemote);
        Assert.Empty(profile.PreferredLocations);
    }

    [Fact]
    public void Profile_CanSetAllProperties()
    {
        var profile = new Models.Profile
        {
            Name = "Jane Doe",
            Email = "jane@example.com",
            Phone = "555-123-4567",
            Location = "New York, NY",
            Title = "Senior Developer",
            Summary = "Experienced developer",
            Skills = new List<string> { "C#", "Python" },
            YearsOfExperience = 10,
            DesiredRate = 150.00m,
            PreferredJobType = "contract",
            PreferredRemote = "remote",
            PreferredLocations = new List<string> { "New York", "San Francisco" }
        };

        Assert.Equal("Jane Doe", profile.Name);
        Assert.Equal("jane@example.com", profile.Email);
        Assert.Equal("555-123-4567", profile.Phone);
        Assert.Equal("New York, NY", profile.Location);
        Assert.Equal("Senior Developer", profile.Title);
        Assert.Equal("Experienced developer", profile.Summary);
        Assert.Equal(2, profile.Skills.Count);
        Assert.Contains("C#", profile.Skills);
        Assert.Contains("Python", profile.Skills);
        Assert.Equal(10, profile.YearsOfExperience);
        Assert.Equal(150.00m, profile.DesiredRate);
        Assert.Equal("contract", profile.PreferredJobType);
        Assert.Equal("remote", profile.PreferredRemote);
        Assert.Equal(2, profile.PreferredLocations.Count);
    }

    [Fact]
    public void Profile_Skills_CanBeModified()
    {
        var profile = new Models.Profile();
        profile.Skills.Add("C#");
        profile.Skills.Add("JavaScript");

        Assert.Equal(2, profile.Skills.Count);

        profile.Skills.Remove("C#");
        Assert.Single(profile.Skills);
        Assert.Contains("JavaScript", profile.Skills);
    }
}
