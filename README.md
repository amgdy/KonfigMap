# KonfigMap

KonfigMap is a .NET global tool that generates Kubernetes ConfigMap-compatible properties files from ASP.NET Core JSON configuration files. It's designed to bridge the gap between ASP.NET Core's hierarchical JSON configuration and Kubernetes [ConfigMaps](https://kubernetes.io/docs/concepts/configuration/configmap/) / [Kustomize](https://kustomize.io/) `configMapGenerator`.

## Installation

```bash
dotnet tool install --global KonfigMap
```

## Usage

```
KonfigMap generate [options]
```

### Options

| Option | Alias | Description | Default |
|--------|-------|-------------|---------|
| `--input-file` | `-f` | One or more ASP.NET Core JSON configuration file paths to process | |
| `--input-dir` | `-d` | One or more directories to scan for JSON configuration files (recursive) | |
| `--output-dir` | `-o` | Directory where the generated properties file will be written | `.` |
| `--output-file` | `-O` | Name of the generated properties file | `env.properties` |
| `--prefix` | `-p` | Prefix prepended to each generated key (e.g., `DOTNET_`, `ASPNETCORE_`) | _(empty)_ |
| `--separator` | `-s` | Separator used to replace `:` in hierarchical keys | `__` |
| `--exclude` | `-e` | Regex pattern to exclude keys from output | _(empty)_ |
| `--include` | `-i` | Regex pattern to include only matching keys in output | _(empty)_ |
| `--tokenize` | `-t` | Replace values with tokenized placeholders for CI/CD variable substitution | `false` |
| `--token-prefix` | | Prefix for tokenized placeholders | `$(` |
| `--token-suffix` | | Suffix for tokenized placeholders | `)` |
| `--leaf-only` | | Output only leaf (terminal) configuration values | `true` |
| `--sort-keys` | | Sort output keys alphabetically | `false` |
| `--dry-run` | | Preview generated output without writing to a file | `false` |

> **Note:** At least one of `--input-dir` or `--input-file` must be provided.

## Examples

### Basic usage with a directory

```bash
konfigmap generate --input-dir ./config --output-dir ./k8s/overlays/dev
```

### Multiple input files

```bash
konfigmap generate -f appsettings.json -f appsettings.Production.json -o ./k8s/overlays/prod
```

### With prefix and custom separator

```bash
konfigmap generate -d ./config --prefix "DOTNET_" --separator "." -o ./output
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
konfigmap generate -f appsettings.json --tokenize --token-prefix "#{" --token-suffix "}#"
```

**Output**:
```properties
ConnectionStrings__DefaultConnection=#{ConnectionStrings__DefaultConnection}#
Logging__LogLevel__Default=#{Logging__LogLevel__Default}#
```

### Filtering keys

```bash
# Exclude logging-related keys
konfigmap generate -f appsettings.json --exclude "Logging.*"

# Include only connection strings
konfigmap generate -f appsettings.json --include "ConnectionStrings.*"
```

### Sorted output with dry-run preview

```bash
konfigmap generate -d ./config --sort-keys --dry-run
```

### Include parent keys (non-leaf mode)

```bash
konfigmap generate -f appsettings.json --leaf-only false
```

## Using with Kubernetes Kustomize

KonfigMap output integrates directly with Kustomize's [`configMapGenerator`](https://kubernetes.io/docs/tasks/manage-kubernetes-objects/kustomization/#configmapgenerator):

**Step 1:** Generate the properties file:
```bash
konfigmap generate -f appsettings.Production.json -o ./k8s/overlays/prod
```

**Step 2:** Reference it in `kustomization.yaml`:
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

**Step 3:** Use the ConfigMap in your deployment:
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

KonfigMap is also available as a GitHub Action:

```yaml
- name: Generate ConfigMap properties
  uses: amgdy/KonfigMap@v1
  with:
    input-dir: './src/MyApp'
    output-dir: './k8s/overlays/production'
    output-file: 'env.properties'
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