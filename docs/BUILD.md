# Building from Source

You need [Git](https://git-scm.com/downloads) and the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download).

Clone the repository together with its submodule:

```sh
git clone --recurse-submodules https://github.com/diemonic1/sourcegit.git
cd sourcegit
```

If it is already cloned without the submodule, run `git submodule update --init`.

## Run

```sh
dotnet run --project src/SourceGit.csproj
```

If packages can not be restored, add the NuGet source and try again:

```sh
dotnet nuget add source https://api.nuget.org/v3/index.json -n nuget.org
```

## Release Build for Windows

Visual Studio with the "Desktop development with C++" workload is also required. In PowerShell:

```powershell
$env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
dotnet publish src/SourceGit.csproj -c Release -r win-x64 -o build/SourceGit
```

The app is `build/SourceGit/SourceGit.exe`.
