# KonfigMap

KonfigMap is a .NET global tool that generates Kubernetes ConfigMap-compatible `.properties` files from ASP.NET Core JSON configuration files. It bridges ASP.NET Core's hierarchical JSON configuration and Kubernetes [ConfigMaps](https://kubernetes.io/docs/concepts/configuration/configmap/) / [Kustomize](https://kustomize.io/) `configMapGenerator`.

## Installation

```bash
dotnet tool install --global KonfigMap
```

## Quick Start

```bash
# Simplest usage — point at your config file(s)
konfigmap -f appsettings.json

# Scan a directory
konfigmap -d ./config -o ./k8s/overlays/dev

# Multiple files with prefix
konfigmap -f appsettings.json -f appsettings.Production.json -p "DOTNET_"
```

## Usage

```
konfigmap [options]
```

### Options

#### Input / Output (required: at least one of `-f` or `-d`)

| Option | Alias | Description | Default |
|--------|-------|-------------|---------|
| `--input-file` | `-f` | One or more JSON config file paths to process | |
| `--input-dir` | `-d` | One or more directories to scan recursively for JSON files | |
| `--output-dir` | `-o` | Output directory for the generated file | `.` |
| `--output-file` | `-O` | Output filename | `env.properties` |

#### Key Transformation

| Option | Alias | Description | Default |
|--------|-------|-------------|---------|
| `--separator` | `-s` | Replaces `:` in hierarchical keys (ASP.NET Core uses `__` for env vars) | `__` |
| `--prefix` | `-p` | Prefix prepended to every key (e.g. `DOTNET_`, `ASPNETCORE_`) | _(empty)_ |

#### Filtering

| Option | Alias | Description | Default |
|--------|-------|-------------|---------|
| `--exclude` | `-e` | Regex — keys matching this are excluded | _(empty)_ |
| `--include` | `-i` | Regex — only keys matching this are included | _(empty)_ |

#### Tokenization (for CI/CD)

| Option | Alias | Description | Default |
|--------|-------|-------------|---------|
| `--tokenize` | `-t` | Replace values with tokenized placeholders | `false` |
| `--token-prefix` | | Opening delimiter for tokens | `$(` |
| `--token-suffix` | | Closing delimiter for tokens | `)` |

#### Output Control

| Option | Description | Default |
|--------|-------------|---------|
| `--leaf-only` | Emit only leaf (terminal) values, skip section keys | `true` |
| `--sort-keys` | Sort output keys alphabetically | `false` |
| `--dry-run` | Print to stdout without writing a file | `false` |

## Examples

### Basic: directory scan

```bash
konfigmap -d ./config -o ./k8s/overlays/dev
```

### Multiple input files

```bash
konfigmap -f appsettings.json -f appsettings.Production.json -o ./k8s/overlays/prod
```

### Prefix + custom separator

```bash
konfigmap -d ./config --prefix "DOTNET_" --separator "." -o ./output
```

**Input** (`appsettings.json`):
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=db;Database=myapp"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Warning"
    }
  }
}
```

**Output** (`env.properties`):
```properties
DOTNET_ConnectionStrings.DefaultConnection=Server=db;Database=myapp
DOTNET_Logging.LogLevel.Default=Warning
```

### Tokenized output for CI/CD pipelines

```bash
konfigmap -f appsettings.json --tokenize --token-prefix "#{" --token-suffix "}#"
```

**Output**:
```properties
ConnectionStrings__DefaultConnection=#{ConnectionStrings__DefaultConnection}#
Logging__LogLevel__Default=#{Logging__LogLevel__Default}#
```

### Filtering keys

```bash
# Exclude logging-related keys
konfigmap -f appsettings.json --exclude "Logging.*"

# Include only connection strings
konfigmap -f appsettings.json --include "ConnectionStrings.*"
```

### Sorted + dry-run preview

```bash
konfigmap -d ./config --sort-keys --dry-run
```

### Include parent keys

```bash
konfigmap -f appsettings.json --leaf-only false
```

## Using with Kubernetes Kustomize

KonfigMap output integrates directly with Kustomize's [`configMapGenerator`](https://kubernetes.io/docs/tasks/manage-kubernetes-objects/kustomization/#configmapgenerator):

**Step 1:** Generate the properties file:
```bash
konfigmap -f appsettings.Production.json -o ./k8s/overlays/prod
```

**Step 2:** Reference in `kustomization.yaml`:
```yaml
apiVersion: kustomize.config.k8s.io/v1beta1
kind: Kustomization

resources:
  - deployment.yaml

configMapGenerator:
  - name: myapp-config
    envs:
      - env.properties
```

**Step 3:** Use in your deployment:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: myapp
spec:
  selector:
    matchLabels:
      app: myapp
  template:
    metadata:
      labels:
        app: myapp
    spec:
      containers:
        - name: myapp
          image: myapp:latest
          envFrom:
            - configMapRef:
                name: myapp-config
```

## GitHub Action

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
| `output-file` | Output filename | No | `env.properties` |
| `prefix` | Key prefix | No | _(empty)_ |
| `separator` | Key separator | No | `__` |
| `exclude` | Exclusion regex pattern | No | _(empty)_ |
| `include` | Inclusion regex pattern | No | _(empty)_ |
| `tokenize` | Enable tokenization | No | `false` |
| `token-prefix` | Token prefix | No | `$(` |
| `token-suffix` | Token suffix | No | `)` |
| `leaf-only` | Output leaf values only | No | `true` |
| `sort-keys` | Sort keys alphabetically | No | `false` |

### Action Output

| Output | Description |
|--------|-------------|
| `output-file` | Path to the generated properties file |

## License

[MIT](LICENSE)