using System.CommandLine;
using System.CommandLine.Invocation;
using System.Text.RegularExpressions;
using Contractly.Services;

namespace Contractly.Commands.Profile;

/// <summary>
/// Handles the "contractly profile import --file path" command.
/// Parses a markdown resume and populates the profile.
/// </summary>
public class ProfileImportCommand
{
    public static readonly Option<string> FileOption = new("--file", "Path to a markdown resume file")
    {
        IsRequired = true
    };

    public static Command Create()
    {
        var command = new Command("import", "Import profile from a markdown resume")
        {
            FileOption
        };

        return command;
    }

    public static int Execute(
        IStorageService storage,
        IConsole console,
        string filePath)
    {
        if (!File.Exists(filePath))
        {
            console.WriteLine($"File not found: {filePath}");
            return 1;
        }

        var content = File.ReadAllText(filePath);
        var profile = ParseMarkdownResume(content);

        storage.Save("profile.json", profile);
        console.WriteLine("Profile imported successfully.");

        return 0;
    }

    /// <summary>
    /// Parses a markdown resume into a Profile object.
    /// Expected format:
    ///   Line 1: **Name** or # Name
    ///   Line 2: email | phone | location (pipe-separated contact info)
    ///   ...
    ///   ## TECHNICAL SKILLS (or similar heading)
    ///   Skill1, Skill2, Skill3
    /// </summary>
    public static Models.Profile ParseMarkdownResume(string content)
    {
        var profile = new Models.Profile();
        var lines = content.Split('\n', StringSplitOptions.None)
            .Select(l => l.TrimEnd('\r'))
            .ToArray();

        if (lines.Length == 0)
            return profile;

        // Parse name from first non-empty line: **Name**, # Name, or plain text
        var firstLine = lines.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l));
        if (firstLine is not null)
        {
            profile.Name = ExtractName(firstLine);
        }

        // Parse contact info from the second non-empty line
        var nonEmptyLines = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
        if (nonEmptyLines.Length > 1)
        {
            ParseContactLine(nonEmptyLines[1], profile);
        }

        // Parse skills from TECHNICAL SKILLS section
        profile.Skills = ExtractSkills(lines);

        // Parse summary from SUMMARY or PROFILE section
        profile.Summary = ExtractSection(lines, new[] { "SUMMARY", "PROFILE", "PROFESSIONAL SUMMARY", "ABOUT" });

        // Parse title from TITLE or the line after name if it looks like a title
        profile.Title = ExtractTitle(nonEmptyLines);

        return profile;
    }

    private static string ExtractName(string line)
    {
        // Try **Name** pattern (bold markdown)
        var boldMatch = Regex.Match(line, @"\*\*(.+?)\*\*");
        if (boldMatch.Success)
            return boldMatch.Groups[1].Value.Trim();

        // Try # Name pattern (heading)
        var headingMatch = Regex.Match(line, @"^#+\s*(.+)$");
        if (headingMatch.Success)
            return headingMatch.Groups[1].Value.Trim();

        // Fall back to the line itself
        return line.Trim();
    }

    private static void ParseContactLine(string line, Models.Profile profile)
    {
        // Contact info is typically pipe-separated or comma-separated:
        // email@example.com | 555-123-4567 | New York, NY
        // or: email@example.com | New York, NY

        // Remove markdown formatting
        line = Regex.Replace(line, @"[*_#]", "").Trim();

        // Split by pipe or vertical bar
        var parts = line.Split('|', StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            // Try splitting by multiple spaces or tabs as separator
            parts = Regex.Split(line, @"\s{2,}|\t")
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .ToArray();
        }

        foreach (var part in parts)
        {
            var trimmed = part.Trim();

            // Check for email
            if (Regex.IsMatch(trimmed, @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}"))
            {
                var emailMatch = Regex.Match(trimmed, @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}");
                profile.Email = emailMatch.Value;
            }
            // Check for phone number
            else if (Regex.IsMatch(trimmed, @"[\d\(\)\-\+\s\.]{7,}"))
            {
                profile.Phone = trimmed;
            }
            // Otherwise treat as location
            else if (!string.IsNullOrWhiteSpace(trimmed) && profile.Location is null)
            {
                profile.Location = trimmed;
            }
        }
    }

    private static List<string> ExtractSkills(string[] lines)
    {
        var skills = new List<string>();
        bool inSkillsSection = false;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();

            // Check for skills section heading
            if (IsHeading(line, new[] { "TECHNICAL SKILLS", "SKILLS", "TECHNOLOGIES", "TECH STACK", "CORE COMPETENCIES" }))
            {
                inSkillsSection = true;
                continue;
            }

            // Stop at the next section heading
            if (inSkillsSection && IsAnyHeading(line) && !IsHeading(line, new[] { "TECHNICAL SKILLS", "SKILLS", "TECHNOLOGIES", "TECH STACK", "CORE COMPETENCIES" }))
            {
                break;
            }

            if (inSkillsSection && !string.IsNullOrWhiteSpace(line))
            {
                // Handle various formats:
                // - Comma-separated: C#, Python, JavaScript
                // - Bullet points: - C# - Python
                // - Category: **Languages:** C#, Python
                // - Pipe-separated: C# | Python | JavaScript

                // Strip category prefix like "Languages:" or "**Frameworks:**"
                var contentLine = Regex.Replace(line, @"^[\-\*\+]\s*", ""); // Remove bullet
                contentLine = Regex.Replace(contentLine, @"^\*\*[^*]+\*\*:?\s*", ""); // Remove **Category:**
                contentLine = Regex.Replace(contentLine, @"^[^:]+:\s*", ""); // Remove Category:

                // Split by comma, pipe, or semicolon
                var items = Regex.Split(contentLine, @"[,|;]")
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrWhiteSpace(s) && s.Length > 1);

                foreach (var skill in items)
                {
                    var cleaned = skill.Trim(' ', '-', '*', '+');
                    if (!string.IsNullOrWhiteSpace(cleaned) && !skills.Contains(cleaned, StringComparer.OrdinalIgnoreCase))
                    {
                        skills.Add(cleaned);
                    }
                }
            }
        }

        return skills;
    }

    private static string? ExtractSection(string[] lines, string[] sectionNames)
    {
        bool inSection = false;
        var sectionLines = new List<string>();

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();

            if (IsHeading(line, sectionNames))
            {
                inSection = true;
                continue;
            }

            if (inSection && IsAnyHeading(line))
            {
                break;
            }

            if (inSection && !string.IsNullOrWhiteSpace(line))
            {
                sectionLines.Add(line);
            }
        }

        return sectionLines.Count > 0 ? string.Join(" ", sectionLines) : null;
    }

    private static string? ExtractTitle(string[] nonEmptyLines)
    {
        // The title is often the second or third non-empty line, typically not containing
        // contact info patterns (no @, no phone numbers)
        if (nonEmptyLines.Length < 2) return null;

        // Check line 2 (index 1) - if it looks like contact info, try line 3
        for (int i = 1; i < Math.Min(nonEmptyLines.Length, 4); i++)
        {
            var line = Regex.Replace(nonEmptyLines[i], @"[*_#]", "").Trim();

            // Skip if it looks like contact info
            if (Regex.IsMatch(line, @"@|[\d\(\)\-\+]{7,}|\|"))
                continue;

            // Skip if it looks like a section heading
            if (IsAnyHeading(nonEmptyLines[i]))
                continue;

            // A title is usually short and descriptive
            if (line.Length < 100 && !line.Contains("##"))
            {
                return line;
            }
        }

        return null;
    }

    private static bool IsHeading(string line, string[] names)
    {
        var cleaned = Regex.Replace(line, @"^#+\s*", "")
            .Trim(' ', '*', '#', '-', '=')
            .ToUpperInvariant();

        return names.Any(n => cleaned.Contains(n));
    }

    private static bool IsAnyHeading(string line)
    {
        return Regex.IsMatch(line.Trim(), @"^#{1,6}\s+") ||
               Regex.IsMatch(line.Trim(), @"^\*\*[A-Z][A-Z\s]+\*\*$");
    }
}
