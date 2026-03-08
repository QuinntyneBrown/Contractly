# Contractly

A CLI tool for contractors and job seekers to manage professional profiles, track job applications, and match opportunities.

## Features

- **Profile Management** — Import from markdown resumes, update individual fields, and display stored profile info
- **Application Tracking** — Add, list, update, and get statistics on job applications
- **Search** — Search for contract/job opportunities *(planned)*
- **Match** — Match job descriptions against your profile *(planned)*
- **Watch** — Monitor jobs matching saved criteria *(planned)*

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Getting Started

```bash
# Build
dotnet build

# Run
dotnet run --project src/Contractly -- <command> [options]
```

## Usage

### Profile

```bash
# Show your profile
dotnet run --project src/Contractly -- profile show

# Update profile fields
dotnet run --project src/Contractly -- profile update --name "Jane Doe" --email "jane@example.com" --title "Software Engineer"

# Import from a markdown resume
dotnet run --project src/Contractly -- profile import --file resume.md
```

Available update options: `--name`, `--email`, `--location`, `--title`, `--rate`, `--job-type`, `--remote`, `--add-skill`, `--remove-skill`, `--add-location`, `--remove-location`

### Applications

```bash
# Add an application
dotnet run --project src/Contractly -- apply add --company "Acme Corp" --role "Backend Developer"

# List applications (with optional filters)
dotnet run --project src/Contractly -- apply list --status Applied --company "Acme"

# Update application status
dotnet run --project src/Contractly -- apply update <id> --status Interviewing

# View statistics
dotnet run --project src/Contractly -- apply stats
```

Application statuses: `Applied`, `Interviewing`, `Offered`, `Rejected`, `Accepted`

## Data Storage

Profile and application data is stored as JSON files in `~/.contractly/`.

## Testing

```bash
dotnet test
```

## Project Structure

```
src/Contractly/          # Main CLI application
  Commands/              # Command definitions (Profile, Apply)
  Models/                # Data models
  Services/              # Storage and business logic
tests/Contractly.Tests/  # xUnit tests
docs/specs/              # Requirements and specifications
```

## License

All rights reserved.
