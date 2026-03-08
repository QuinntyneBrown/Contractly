using Contractly.Commands.Profile;
using Xunit;

namespace Contractly.Tests.Profile;

public class ProfileImportCommandTests
{
    [Fact]
    public void ParseMarkdown_BoldName_ExtractsName()
    {
        var markdown = "**Jane Doe**\njane@example.com | 555-123-4567 | New York, NY";

        var profile = ProfileImportCommand.ParseMarkdownResume(markdown);

        Assert.Equal("Jane Doe", profile.Name);
    }

    [Fact]
    public void ParseMarkdown_HeadingName_ExtractsName()
    {
        var markdown = "# John Smith\njohn@example.com | 555-987-6543 | Seattle, WA";

        var profile = ProfileImportCommand.ParseMarkdownResume(markdown);

        Assert.Equal("John Smith", profile.Name);
    }

    [Fact]
    public void ParseMarkdown_ContactLine_ExtractsEmailPhoneLocation()
    {
        var markdown = "**Jane Doe**\njane@example.com | 555-123-4567 | New York, NY";

        var profile = ProfileImportCommand.ParseMarkdownResume(markdown);

        Assert.Equal("jane@example.com", profile.Email);
        Assert.Equal("555-123-4567", profile.Phone);
        Assert.Equal("New York, NY", profile.Location);
    }

    [Fact]
    public void ParseMarkdown_TechnicalSkills_ExtractsSkills()
    {
        var markdown = @"**Jane Doe**
jane@example.com | 555-123-4567 | New York, NY

## TECHNICAL SKILLS
C#, Python, JavaScript, TypeScript
React, Angular, Node.js

## EXPERIENCE
Some experience here
";

        var profile = ProfileImportCommand.ParseMarkdownResume(markdown);

        Assert.Contains("C#", profile.Skills);
        Assert.Contains("Python", profile.Skills);
        Assert.Contains("JavaScript", profile.Skills);
        Assert.Contains("TypeScript", profile.Skills);
        Assert.Contains("React", profile.Skills);
        Assert.Contains("Angular", profile.Skills);
        Assert.Contains("Node.js", profile.Skills);
    }

    [Fact]
    public void ParseMarkdown_SkillsWithCategories_ExtractsSkills()
    {
        var markdown = @"# John Smith
john@example.com | Seattle, WA

## TECHNICAL SKILLS
**Languages:** C#, Java, Python
**Frameworks:** .NET, Spring Boot
**Tools:** Docker, Kubernetes

## WORK EXPERIENCE
";

        var profile = ProfileImportCommand.ParseMarkdownResume(markdown);

        Assert.Contains("C#", profile.Skills);
        Assert.Contains("Java", profile.Skills);
        Assert.Contains("Python", profile.Skills);
        Assert.Contains(".NET", profile.Skills);
        Assert.Contains("Spring Boot", profile.Skills);
        Assert.Contains("Docker", profile.Skills);
        Assert.Contains("Kubernetes", profile.Skills);
    }

    [Fact]
    public void ParseMarkdown_Summary_ExtractsSummary()
    {
        var markdown = @"**Jane Doe**
jane@example.com | New York, NY

## SUMMARY
Experienced software engineer with 10 years of experience.

## TECHNICAL SKILLS
C#, Python
";

        var profile = ProfileImportCommand.ParseMarkdownResume(markdown);

        Assert.NotNull(profile.Summary);
        Assert.Contains("Experienced software engineer", profile.Summary);
    }

    [Fact]
    public void ParseMarkdown_EmptyContent_ReturnsEmptyProfile()
    {
        var profile = ProfileImportCommand.ParseMarkdownResume("");

        Assert.Null(profile.Name);
        Assert.Null(profile.Email);
        Assert.Empty(profile.Skills);
    }

    [Fact]
    public void ParseMarkdown_FullResume_ExtractsMultipleFields()
    {
        var markdown = @"**Sarah Connor**
sarah.connor@example.com | (555) 867-5309 | Los Angeles, CA

Senior Software Engineer

## SUMMARY
Full-stack developer with extensive experience in cloud-native applications.

## TECHNICAL SKILLS
C#, .NET, Azure, Docker, Kubernetes, SQL Server, React, TypeScript

## EXPERIENCE
**Lead Engineer** at Cyberdyne Systems
- Led team of 5 engineers
- Architected microservices platform
";

        var profile = ProfileImportCommand.ParseMarkdownResume(markdown);

        Assert.Equal("Sarah Connor", profile.Name);
        Assert.Equal("sarah.connor@example.com", profile.Email);
        Assert.Equal("(555) 867-5309", profile.Phone);
        Assert.Equal("Los Angeles, CA", profile.Location);
        Assert.Contains("C#", profile.Skills);
        Assert.Contains("Azure", profile.Skills);
        Assert.Contains("Docker", profile.Skills);
        Assert.NotNull(profile.Summary);
        Assert.Contains("Full-stack developer", profile.Summary);
    }

    [Fact]
    public async Task ImportCommand_FileNotFound_ReturnsError()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var result = await ProfileImportCommand.ExecuteAsync(
            storage, console, "/nonexistent/path/resume.md");

        Assert.Equal(1, result);
        Assert.Contains("File not found", console.GetOutput());
    }

    [Fact]
    public async Task ImportCommand_ValidFile_ImportsProfile()
    {
        var storage = new MockStorageService();
        var console = new TestConsole();

        var tempFile = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(tempFile, @"**Test User**
test@example.com | 555-111-2222 | Chicago, IL

## TECHNICAL SKILLS
Go, Rust, Python
");

            var result = await ProfileImportCommand.ExecuteAsync(storage, console, tempFile);

            Assert.Equal(0, result);
            Assert.Contains("Profile imported successfully", console.GetOutput());

            var saved = storage.Get<Models.Profile>("profile.json");
            Assert.NotNull(saved);
            Assert.Equal("Test User", saved.Name);
            Assert.Equal("test@example.com", saved.Email);
            Assert.Contains("Go", saved.Skills);
            Assert.Contains("Rust", saved.Skills);
            Assert.Contains("Python", saved.Skills);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }
}
