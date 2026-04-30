# KonfigMap

KonfigMap is a .NET global tool and GitHub Action that generates Kubernetes ConfigMap-compatible `.properties` files from ASP.NET Core JSON configuration files. It bridges ASP.NET Core's hierarchical JSON configuration and Kubernetes [ConfigMaps](https://kubernetes.io/docs/concepts/configuration/configmap/) / [Kustomize](https://kustomize.io/) `configMapGenerator`.

## 📦 Install as a .NET Tool

For usage instructions as a dotnet global tool, see the [NuGet package documentation (PACKAGE.md)](PACKAGE.md).

```bash
dotnet tool install --global KonfigMap
```

## Repository Structure

```
KonfigMap/
├── src/
│   └── KonfigMap/
│       ├── KonfigMap/              # Main CLI tool project
│       │   ├── Commands/           # System.CommandLine command definitions
│       │   ├── Extensions/         # Extension methods
│       │   ├── Options/            # CLI option models and defaults
│       │   ├── Program.cs          # Entry point
│       │   └── KonfigMap.csproj    # Project file (packaged as dotnet tool)
│       ├── KonfigMap.Tests/        # xUnit test project
│       │   └── TestData/           # Sample JSON config files for tests
│       └── KonfigMap.sln           # Solution file
├── action.yml                      # GitHub Action composite definition
├── PACKAGE.md                      # NuGet package documentation
├── README.md                       # This file (developer/repo documentation)
└── LICENSE                         # MIT license
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or later

### Installing the .NET SDK

#### macOS

```bash
# Using Homebrew
brew install dotnet-sdk

# Or download from https://dotnet.microsoft.com/download/dotnet/10.0
```

#### Windows

```powershell
# Using winget
winget install Microsoft.DotNet.SDK.10

# Or download the installer from https://dotnet.microsoft.com/download/dotnet/10.0
```

#### Linux (Ubuntu/Debian)

```bash
# Using apt
sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0

# Or follow https://learn.microsoft.com/dotnet/core/install/linux
```

## Building

```bash
# Clone the repository
git clone https://github.com/amgdy/KonfigMap.git
cd KonfigMap

# Restore dependencies
dotnet restore src/KonfigMap/KonfigMap.sln

# Build
dotnet build src/KonfigMap/KonfigMap.sln
```

### Build Configurations

```bash
# Debug build (default)
dotnet build src/KonfigMap/KonfigMap.sln

# Release build
dotnet build src/KonfigMap/KonfigMap.sln -c Release
```

## Running Tests

```bash
# Run all tests
dotnet test src/KonfigMap/KonfigMap.sln

# Run tests with detailed output
dotnet test src/KonfigMap/KonfigMap.sln --logger "console;verbosity=detailed"

# Run tests with code coverage
dotnet test src/KonfigMap/KonfigMap.sln --collect:"XPlat Code Coverage"
```

## Running Locally

### Using `dotnet run`

```bash
# Run from the project directory
cd src/KonfigMap/KonfigMap
dotnet run -- -f /path/to/appsettings.json

# Or from the repo root
dotnet run --project src/KonfigMap/KonfigMap -- -f appsettings.json -o ./output
```

### Using a local tool install

```bash
# Pack the tool locally
dotnet pack src/KonfigMap/KonfigMap/KonfigMap.csproj -c Release

# Install from local package (uninstall first if previously installed)
dotnet tool uninstall --global KonfigMap 2>/dev/null; \
dotnet tool install --global KonfigMap \
  --add-source src/KonfigMap/KonfigMap/bin/Release

# Now use it
konfigmap -f appsettings.json --dry-run
```

### Platform-Specific Notes

#### macOS / Linux

After installing as a global tool, the `konfigmap` command is available immediately if `~/.dotnet/tools` is in your `PATH`:

```bash
# Verify tools path is in PATH
echo $PATH | tr ':' '\n' | grep dotnet

# If not, add to your shell profile (~/.zshrc on macOS, ~/.bashrc on Linux):
export PATH="$PATH:$HOME/.dotnet/tools"
```

#### Windows

The tools path is typically added to `PATH` automatically. If not:

```powershell
# PowerShell — add to current session
$env:PATH += ";$env:USERPROFILE\.dotnet\tools"

# Or add permanently via System Properties > Environment Variables
```

## Publishing

### Framework-Dependent Publish

```bash
dotnet publish src/KonfigMap/KonfigMap/KonfigMap.csproj -c Release
```

Output is in `src/KonfigMap/KonfigMap/bin/Release/net10.0/publish/`.

### Self-Contained Publish (per platform)

```bash
# macOS (Apple Silicon)
dotnet publish src/KonfigMap/KonfigMap/KonfigMap.csproj -c Release -r osx-arm64 --self-contained

# macOS (Intel)
dotnet publish src/KonfigMap/KonfigMap/KonfigMap.csproj -c Release -r osx-x64 --self-contained

# Linux (x64)
dotnet publish src/KonfigMap/KonfigMap/KonfigMap.csproj -c Release -r linux-x64 --self-contained

# Linux (ARM64)
dotnet publish src/KonfigMap/KonfigMap/KonfigMap.csproj -c Release -r linux-arm64 --self-contained

# Windows (x64)
dotnet publish src/KonfigMap/KonfigMap/KonfigMap.csproj -c Release -r win-x64 --self-contained
```

### Creating the NuGet Package

```bash
dotnet pack src/KonfigMap/KonfigMap/KonfigMap.csproj -c Release
```

The `.nupkg` is generated in `src/KonfigMap/KonfigMap/bin/Release/`.

## GitHub Action

KonfigMap is also available as a GitHub Action for use in CI/CD workflows:

```yaml
- name: Generate ConfigMap properties
  uses: amgdy/KonfigMap@v2
  with:
    input-dir: './src/MyApp'
    output-dir: './k8s/overlays/production'
    prefix: 'DOTNET_'
    exclude: 'Logging.*'
    sort-keys: 'true'
```

### Action Inputs

| Input | Description | Required | Default |
|-------|-------------|----------|---------|
| `input-dir` | Directories to scan (comma-separated) | No | |
| `input-file` | JSON config file paths (comma-separated) | No | |
| `output-dir` | Output directory | No | `.` |
| `output-file` | Output filename | No | `.env` |
| `prefix` | Key prefix | No | _(empty)_ |
| `separator` | Key separator | No | `__` |
| `exclude` | Exclusion regex pattern | No | _(empty)_ |
| `include` | Inclusion regex pattern | No | _(empty)_ |
| `tokenize` | Enable tokenization | No | `false` |
| `token-prefix` | Token prefix | No | `$(` |
| `token-suffix` | Token suffix | No | `)` |
| `leaf-only` | Output leaf values only | No | `true` |
| `sort-keys` | Sort keys alphabetically | No | `false` |
| `dotnet-version` | .NET SDK version to use | No | `10.0.x` |

### Action Output

| Output | Description |
|--------|-------------|
| `output-file` | Path to the generated properties file |

## Supported ASP.NET Core Configuration Patterns

KonfigMap handles all standard ASP.NET Core JSON configuration patterns, converting hierarchical JSON into flat key=value pairs compatible with environment variables and Kubernetes ConfigMaps.

### Key Conversion Rules

| JSON Pattern | Output Key Format | Example |
|---|---|---|
| Nested objects | Joined with separator (default `__`) | `Logging__LogLevel__Default` |
| Arrays | Index-based: `Array__0`, `Array__1` | `AllowedOrigins__0` |
| Arrays of objects | `Array__Index__Property` | `Endpoints__0__Url` |
| Dotted keys (`Microsoft.AspNetCore`) | Dots → separator | `Microsoft__AspNetCore` |
| Colons in keys | Colons → separator | `KeyWith__Colon` |
| Booleans / Integers / Floats | String representation | `True`, `42`, `3.14` |
| Null values | Empty string | `""` (empty) |

### Example: Complete Configuration

**Input** (`appsettings.json`):
```json
{
  "ConnectionStrings": {
    "Default": "Server=db;Database=app"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedOrigins": ["https://app.example.com", "https://admin.example.com"],
  "Endpoints": [
    { "Name": "Primary", "Url": "https://api.example.com" }
  ],
  "Features": {
    "EnableSwagger": true,
    "MaxRetries": 3
  }
}
```

**Output** (default `__` separator; values are double-quoted with special characters escaped):
```properties
ConnectionStrings__Default="Server=db;Database=app"
Logging__LogLevel__Default="Information"
Logging__LogLevel__Microsoft__AspNetCore="Warning"
AllowedOrigins__0="https://app.example.com"
AllowedOrigins__1="https://admin.example.com"
Endpoints__0__Name="Primary"
Endpoints__0__Url="https://api.example.com"
Features__EnableSwagger="True"
Features__MaxRetries="3"
```

## Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/my-feature`)
3. Make your changes and add tests
4. Run the tests (`dotnet test src/KonfigMap/KonfigMap.sln`)
5. Commit your changes (`git commit -m 'feat: add my feature'`)
6. Push to your branch (`git push origin feature/my-feature`)
7. Open a Pull Request

## License

[MIT](LICENSE)