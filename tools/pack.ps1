# Builds the installer, the ZIP file and the update packages into artifacts/releases.
param(
    # Where the app looks for updates. Change it to try updates from a local folder.
    [string] $UpdateSource,
    # Overrides the version from Directory.Build.props.
    [string] $Version
)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

if (-not $Version) { $Version = ([xml](Get-Content Directory.Build.props)).Project.PropertyGroup.Version }
$app = 'artifacts/app'
if (Test-Path $app) { Remove-Item $app -Recurse -Force }

$properties = @('-p:PublishReadyToRun=true', "-p:Version=$Version")
if ($UpdateSource) { $properties += "-p:UpdateSource=$UpdateSource" }
dotnet publish src/Glossover.App -c Release --self-contained -o $app @properties
if ($LASTEXITCODE) { exit $LASTEXITCODE }

# ONNX Runtime needs the Visual C++ libraries, which a new Windows does not have
foreach ($library in 'msvcp140', 'msvcp140_1', 'vcruntime140', 'vcruntime140_1') {
    Copy-Item "$env:SystemRoot/System32/$library.dll" $app
}

# The description of the release: what to download, then the changelog of this version
$changelog = [IO.File]::ReadAllText((Join-Path (Get-Location) 'CHANGELOG.md'))
$section = [regex]::Match($changelog, "(?ms)^## $([regex]::Escape($Version))\r?\n(.*?)(?=^## |\z)")
$notes = 'artifacts/notes.md'
$files = "https://github.com/mortrop/glossover/releases/download/v$Version"
$download = @"
| Download | For whom |
|---|---|
| **[Installer]($files/Glossover.App-win-Setup.exe)** | Most people. Adds Glossover to the Start menu. |
| **[ZIP, without installing]($files/Glossover.App-win-Portable.zip)** | Unpack it anywhere and open ``Glossover.exe``. Settings stay in the same folder. |
| **[AppImage for Linux]($files/Glossover.App.AppImage)** | GNOME, KDE Plasma 6, COSMIC and desktops with X11. Allow the file to be started as a program and open it. |

All of them update themselves. They are not signed yet, so Windows may warn about an unknown publisher:
choose **More info** and then **Run anyway**. The other files below are for the updates.
"@
[IO.File]::WriteAllText((Join-Path (Get-Location) $notes), "$download`n`n$($section.Groups[1].Value.Trim())")

# The id is also the name of the install folder in %LocalAppData%. It must not be
# "Glossover", because settings and models are there and uninstalling would delete them.
dotnet tool restore
dotnet vpk pack `
    --packId Glossover.App `
    --packVersion $Version `
    --packTitle Glossover `
    --packAuthors 'Hubert Baranowski' `
    --runtime win-x64 `
    --packDir $app `
    --mainExe Glossover.exe `
    --exclude '.*\.(pdb|lib)$' `
    --icon src/Glossover.App/Glossover.ico `
    --shortcuts StartMenuRoot `
    --releaseNotes $notes `
    --outputDir artifacts/releases
exit $LASTEXITCODE
