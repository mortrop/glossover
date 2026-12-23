# Builds the installer and the update packages into artifacts/releases.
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
    --framework vcredist144-x64 `
    --shortcuts StartMenuRoot `
    --outputDir artifacts/releases
exit $LASTEXITCODE
