# KonfigMap

KonfigMap is dotnet tool, it generates properties files out of ASP.NET Core JSON config files to be used with [kubernetes](https://kubernetes.io/docs/home/) and [kustomize](https://kustomize.io/)

CLI details:

```powershell
Description:
  Generates properties files out of ASP.NET Core JSON config files.

Usage:
  KonfigMap propsgen [options]

Options:
  -cd, --config-dir <config-dir> (REQUIRED)          Collection of directories which contains ASP.NET Core JSON configuration Files.
  -cf, --config-file <config-file>                   Collection of ASP.NET Core JOSN configuration files (file paths).
  -od, --output-dir <output-dir>                     Output directory for the generated properties files. [default: .]
  -of, --output-filename <output-filename>           Generate properties file name. [default: env.properties]
  -ep, --env-prefix <env-prefix>                     The environment variable name prefix. ASP.NET Core parses configuration keys using either 'DOTNET_', 'ASPNETCORE_' or without any prefix. []
  -ed, --env-delimiter <env-delimiter>               The environment variable delimiter of ':', ASP.NET Core default is '__'. [default: __]
  -ker, --key-exclusion-regex <key-exclusion-regex>  Key Exclusion Regex Patten to exclude matched key from being generated in .properties file. []
  -t, --tokenize                                     Should generates the properties values as tokens? [default: False]
  -tp, --tokenize-prefix <tokenize-prefix>           Token prefix. [default: $(]
  -ts, --tokenize-suffix <tokenize-suffix>           Token suffix. [default: )]
  -?, -h, --help                                     Show help and usage information
```

## EXAMPLES

```powershell
konfigmap propsgen --config-dir "d:\configs" --config-dir "d:\another-configs" --output-dir "d:\iac\overlays\dev"
```

```powershell
konfigmap propsgen -cd "app/configs" -cf "app/single-file.json" -od "app/iac/overlays/prod" -ker "regex-here-to-skip" -of "genreated-file-name.properties"
```

It can be used with kustomize [`configMapGenerator`](https://kubernetes.io/docs/tasks/manage-kubernetes-objects/kustomization/#configmapgenerator), here is some examples:

File: `mywebapp-deployment.yaml`

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: mywebapp-deployment
spec:
  selector:
    matchLabels:
      app: mywebapp
  replicas: 2
  template:
    metadata:
      labels:
        app: mywebapp
    spec:
      containers:
        - name: mywebapp
          image: nginx:latest
          ports:
            - containerPort: 80
          envFrom:
            - configMapRef:
                name: mywebapp-config
```

File: `kustomization.yaml`

```yaml
apiVersion: kustomize.config.k8s.io/v1beta1
kind: Kustomization

resources:
  - mywebapp-deployment.yaml

commonLabels:
  app: mywebapp

configMapGenerator:
  - name: mywebapp-config
    env: env.properties

```

Note that `env.properties` is the generated file from konfigmap cli tool.