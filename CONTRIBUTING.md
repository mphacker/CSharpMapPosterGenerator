# Contributing to Map Poster Generator

Thank you for your interest in contributing to Map Poster Generator! This document provides guidelines and instructions for contributing.

## Table of Contents

- [Getting Started](#getting-started)
- [Development Environment](#development-environment)
- [Building the Project](#building-the-project)
- [Running Tests](#running-tests)
- [Code Style](#code-style)
- [Pull Request Process](#pull-request-process)
- [Reporting Issues](#reporting-issues)

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or later
- Git
- A code editor (Visual Studio 2022, VS Code with C# Dev Kit, or JetBrains Rider recommended)

### Fork and Clone

1. Fork the repository on GitHub
2. Clone your fork locally:

```bash
git clone https://github.com/yourusername/MapPosterGenerator.git
cd MapPosterGenerator
```

3. Add the upstream remote:

```bash
git remote add upstream https://github.com/originalowner/MapPosterGenerator.git
```

## Development Environment

### Project Structure

```
MapPosterGenerator/
├── src/
│   ├── MapPosterGenerator.Cli/        # Console application
│   └── MapPosterGenerator.Core/       # Core library
├── tests/
│   └── MapPosterGenerator.Tests/      # Unit and integration tests
├── themes/                            # Theme JSON files
├── fonts/                             # Font files (Roboto family)
├── posters/                           # Generated output (gitignored)
└── cache/                             # Cached API responses (gitignored)
```

### Required Fonts

Download the [Roboto font family](https://fonts.google.com/specimen/Roboto) and place these files in the `fonts/` directory:

- `Roboto-Bold.ttf`
- `Roboto-Regular.ttf`
- `Roboto-Light.ttf`

## Building the Project

### Restore Dependencies

```bash
dotnet restore
```

### Build Debug

```bash
dotnet build
```

### Build Release

```bash
dotnet build -c Release
```

### Build with Warnings as Errors

The project is configured with `TreatWarningsAsErrors` enabled. All warnings must be resolved before merging.

```bash
dotnet build --warnaserrors
```

## Running Tests

### Run All Tests

```bash
dotnet test
```

### Run with Verbose Output

```bash
dotnet test --logger "console;verbosity=detailed"
```

### Run with Code Coverage

```bash
dotnet test --collect:"XPlat Code Coverage"
```

### Run Specific Test Categories

```bash
# Run only unit tests
dotnet test --filter "Category=Unit"

# Run only integration tests
dotnet test --filter "Category=Integration"
```

### Skip Network-Dependent Tests

Integration tests that require network access can be skipped:

```bash
dotnet test --filter "Category!=Integration"
```

## Code Style

### General Guidelines

- **Target Framework:** .NET 10
- **Language Version:** C# 13 (latest)
- **Nullable Reference Types:** Enabled - all code must be null-safe
- **File-Scoped Namespaces:** Required for all new files

### Naming Conventions

| Element | Convention | Example |
|---------|-----------|---------|
| Interfaces | `I` prefix + PascalCase | `IGeocodeService` |
| Classes | PascalCase | `ThemeService` |
| Methods | PascalCase | `GetCoordinatesAsync` |
| Properties | PascalCase | `DistanceMeters` |
| Private fields | `_` prefix + camelCase | `_cacheService` |
| Parameters | camelCase | `cityName` |
| Constants | PascalCase | `MaxDimension` |
| Async methods | `Async` suffix | `FetchAsync` |

### XML Documentation

All public APIs must have XML documentation comments:

```csharp
/// <summary>
/// Brief description of what the method does.
/// </summary>
/// <param name="paramName">Description of the parameter.</param>
/// <returns>Description of the return value.</returns>
/// <exception cref="ExceptionType">When this exception is thrown.</exception>
public ReturnType MethodName(ParamType paramName)
{
    // Implementation
}
```

### Code Analysis

The project uses these analyzers:

- **EnforceCodeStyleInBuild:** Enabled
- **AnalysisLevel:** latest-recommended
- **WarningLevel:** 7

Run code analysis:

```bash
dotnet build /p:EnforceCodeStyleInBuild=true
```

### EditorConfig

The repository includes an `.editorconfig` file that defines coding style rules. Your IDE should automatically pick up these settings.

## Pull Request Process

### Before Submitting

1. **Create a feature branch:**

```bash
git checkout -b feature/your-feature-name
```

2. **Keep your branch up to date:**

```bash
git fetch upstream
git rebase upstream/main
```

3. **Ensure all tests pass:**

```bash
dotnet test
```

4. **Ensure the build succeeds:**

```bash
dotnet build
```

5. **Check for code style issues:**

```bash
dotnet format --verify-no-changes
```

### Commit Messages

Follow conventional commit format:

```
type(scope): brief description

Longer description if necessary.

Fixes #123
```

Types:
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation changes
- `style`: Code style changes (formatting, etc.)
- `refactor`: Code refactoring
- `test`: Adding or updating tests
- `chore`: Build process or auxiliary tool changes

### PR Checklist

- [ ] Code builds without warnings
- [ ] All tests pass
- [ ] New code has XML documentation
- [ ] Complex algorithms have inline comments
- [ ] README updated if adding new features
- [ ] No breaking changes (or documented if necessary)

## Reporting Issues

### Bug Reports

When reporting bugs, please include:

1. **Environment:**
   - Operating system
   - .NET SDK version (`dotnet --version`)
   - Application version

2. **Steps to Reproduce:**
   - Command line used
   - Input parameters

3. **Expected Behavior:**
   - What you expected to happen

4. **Actual Behavior:**
   - What actually happened
   - Error messages (use `--verbose` flag)

5. **Screenshots:**
   - If applicable, include the generated poster or error output

### Feature Requests

When requesting features:

1. Describe the feature and its use case
2. Explain why it would benefit users
3. If possible, suggest an implementation approach

## Adding New Themes

To add a new theme:

1. Create a JSON file in `themes/` directory
2. Follow the schema from existing themes (e.g., `terracotta.json`)
3. Ensure all required color properties are defined
4. Add a descriptive `name` and `description`
5. Test with various cities to ensure good contrast

Required theme properties:

```json
{
  "name": "theme-name",
  "description": "Theme description",
  "background": "#HEXCODE",
  "text": "#HEXCODE",
  "gradient_color": "#HEXCODE",
  "water": "#HEXCODE",
  "parks": "#HEXCODE",
  "road_motorway": "#HEXCODE",
  "road_primary": "#HEXCODE",
  "road_secondary": "#HEXCODE",
  "road_tertiary": "#HEXCODE",
  "road_residential": "#HEXCODE",
  "road_default": "#HEXCODE"
}
```

## Development Tips

### Testing Locally

```bash
# Build and run with sample city
dotnet run --project src/MapPosterGenerator.Cli -- -c "London" -C "UK"
```

### Debugging

Use `--verbose` flag to see detailed error information:

```bash
dotnet run --project src/MapPosterGenerator.Cli -- -c "London" -C "UK" --verbose
```

### Clearing Cache

During development, you may want to clear cached data:

```bash
# Windows
Remove-Item -Recurse -Force cache\*

# Linux/macOS
rm -rf cache/*
```

### Working with the Rendering Pipeline

The rendering pipeline follows this order:

1. Background fill
2. Water polygons (zorder=1)
3. Park polygons (zorder=2)
4. Road network (zorder=3-8)
5. Gradient overlays (zorder=10)
6. Typography (zorder=11)

## Questions?

If you have questions about contributing, feel free to:

1. Open a GitHub Discussion
2. Ask in an existing issue
3. Reach out to maintainers

Thank you for contributing! 🎉
