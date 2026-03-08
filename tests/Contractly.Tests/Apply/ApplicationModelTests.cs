using Contractly.Models;

namespace Contractly.Tests.Apply;

public class ApplicationModelTests
{
    [Fact]
    public void Application_DefaultValues_AreCorrect()
    {
        var app = new Application();

        Assert.Equal(Guid.Empty, app.Id);
        Assert.Equal(string.Empty, app.Company);
        Assert.Equal(string.Empty, app.Role);
        Assert.Equal(default(DateTime), app.DateApplied);
        Assert.Equal(ApplicationStatus.Applied, app.Status);
        Assert.Null(app.Notes);
        Assert.Null(app.Url);
        Assert.Null(app.Rate);
        Assert.Null(app.ContactName);
        Assert.Null(app.ContactEmail);
    }

    [Fact]
    public void Application_CanSetAllProperties()
    {
        var id = Guid.NewGuid();
        var date = new DateTime(2026, 3, 1);

        var app = new Application
        {
            Id = id,
            Company = "Acme Corp",
            Role = "Senior Developer",
            DateApplied = date,
            Status = ApplicationStatus.Interviewing,
            Notes = "Phone screen scheduled",
            Url = "https://acme.com/jobs/123",
            Rate = 150.00m,
            ContactName = "Jane Smith",
            ContactEmail = "jane@acme.com"
        };

        Assert.Equal(id, app.Id);
        Assert.Equal("Acme Corp", app.Company);
        Assert.Equal("Senior Developer", app.Role);
        Assert.Equal(date, app.DateApplied);
        Assert.Equal(ApplicationStatus.Interviewing, app.Status);
        Assert.Equal("Phone screen scheduled", app.Notes);
        Assert.Equal("https://acme.com/jobs/123", app.Url);
        Assert.Equal(150.00m, app.Rate);
        Assert.Equal("Jane Smith", app.ContactName);
        Assert.Equal("jane@acme.com", app.ContactEmail);
    }

    [Theory]
    [InlineData(ApplicationStatus.Applied)]
    [InlineData(ApplicationStatus.Interviewing)]
    [InlineData(ApplicationStatus.Offered)]
    [InlineData(ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Accepted)]
    public void ApplicationStatus_HasExpectedValues(ApplicationStatus status)
    {
        Assert.True(Enum.IsDefined(status));
    }

    [Fact]
    public void ApplicationStatus_HasExactlyFiveValues()
    {
        var values = Enum.GetValues<ApplicationStatus>();
        Assert.Equal(5, values.Length);
    }

    [Fact]
    public void ApplicationStore_DefaultApplicationsList_IsEmpty()
    {
        var store = new ApplicationStore();
        Assert.NotNull(store.Applications);
        Assert.Empty(store.Applications);
    }

    [Fact]
    public void ApplicationStore_CanAddApplications()
    {
        var store = new ApplicationStore();
        var app = new Application
        {
            Id = Guid.NewGuid(),
            Company = "Test Corp",
            Role = "Developer"
        };

        store.Applications.Add(app);

        Assert.Single(store.Applications);
        Assert.Equal("Test Corp", store.Applications[0].Company);
    }

    [Fact]
    public void Application_Rate_IsNullableDecimal()
    {
        var app = new Application();
        Assert.Null(app.Rate);

        app.Rate = 125.50m;
        Assert.Equal(125.50m, app.Rate);

        app.Rate = null;
        Assert.Null(app.Rate);
    }
}
