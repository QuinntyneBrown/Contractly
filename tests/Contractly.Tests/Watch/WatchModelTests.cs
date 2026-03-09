using Contractly.Models;

namespace Contractly.Tests.Watch;

public class WatchModelTests
{
    [Fact]
    public void WatchCriteria_DefaultValues_AreCorrect()
    {
        var watch = new WatchCriteria();

        Assert.Equal(Guid.Empty, watch.Id);
        Assert.Equal(string.Empty, watch.Name);
        Assert.Empty(watch.Keywords);
        Assert.Equal(string.Empty, watch.Location);
        Assert.Equal(string.Empty, watch.JobType);
        Assert.Equal(string.Empty, watch.RemoteType);
        Assert.Null(watch.MinRate);
        Assert.Empty(watch.Sources);
        Assert.Equal(default(DateTime), watch.CreatedDate);
        Assert.Null(watch.LastCheckedDate);
    }

    [Fact]
    public void WatchCriteria_CanSetAllProperties()
    {
        var id = Guid.NewGuid();
        var created = DateTime.UtcNow;
        var lastChecked = DateTime.UtcNow.AddHours(-1);

        var watch = new WatchCriteria
        {
            Id = id,
            Name = "My Watch",
            Keywords = new List<string> { "C#", ".NET" },
            Location = "Toronto",
            JobType = "contract",
            RemoteType = "remote",
            MinRate = 100.00m,
            Sources = new List<string> { "LinkedIn", "Indeed" },
            CreatedDate = created,
            LastCheckedDate = lastChecked
        };

        Assert.Equal(id, watch.Id);
        Assert.Equal("My Watch", watch.Name);
        Assert.Equal(2, watch.Keywords.Count);
        Assert.Contains("C#", watch.Keywords);
        Assert.Contains(".NET", watch.Keywords);
        Assert.Equal("Toronto", watch.Location);
        Assert.Equal("contract", watch.JobType);
        Assert.Equal("remote", watch.RemoteType);
        Assert.Equal(100.00m, watch.MinRate);
        Assert.Equal(2, watch.Sources.Count);
        Assert.Contains("LinkedIn", watch.Sources);
        Assert.Contains("Indeed", watch.Sources);
        Assert.Equal(created, watch.CreatedDate);
        Assert.Equal(lastChecked, watch.LastCheckedDate);
    }

    [Fact]
    public void WatchCriteria_Keywords_CanBeModified()
    {
        var watch = new WatchCriteria();
        watch.Keywords.Add("C#");
        watch.Keywords.Add("Python");

        Assert.Equal(2, watch.Keywords.Count);

        watch.Keywords.Remove("C#");
        Assert.Single(watch.Keywords);
        Assert.Contains("Python", watch.Keywords);
    }

    [Fact]
    public void WatchCriteria_Sources_CanBeModified()
    {
        var watch = new WatchCriteria();
        watch.Sources.Add("LinkedIn");
        watch.Sources.Add("Indeed");

        Assert.Equal(2, watch.Sources.Count);

        watch.Sources.Remove("LinkedIn");
        Assert.Single(watch.Sources);
        Assert.Contains("Indeed", watch.Sources);
    }

    [Fact]
    public void WatchStore_DefaultValues_AreCorrect()
    {
        var store = new WatchStore();

        Assert.NotNull(store.Watches);
        Assert.Empty(store.Watches);
    }

    [Fact]
    public void WatchStore_CanAddAndRetrieveWatches()
    {
        var store = new WatchStore();
        var watch1 = new WatchCriteria { Id = Guid.NewGuid(), Name = "Watch 1" };
        var watch2 = new WatchCriteria { Id = Guid.NewGuid(), Name = "Watch 2" };

        store.Watches.Add(watch1);
        store.Watches.Add(watch2);

        Assert.Equal(2, store.Watches.Count);
        Assert.Equal("Watch 1", store.Watches[0].Name);
        Assert.Equal("Watch 2", store.Watches[1].Name);
    }
}
