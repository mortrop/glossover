#!/usr/bin/env bash
# Builds the AppImage and the update packages into artifacts/releases.
# Needs squashfs-tools, and clang or gcc.
# Usage: tools/pack-linux.sh [version] [update source]
# Without arguments the version is the one from Directory.Build.props. Another update source, such
# as a local folder, is only for trying updates.
set -euo pipefail
cd "$(dirname "$0")/.."

version=${1:-$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' Directory.Build.props)}
app=artifacts/linux
rm -rf "$app" "$app-launcher"

properties=(-p:PublishReadyToRun=true "-p:Version=$version")
if [ -n "${2:-}" ]; then properties+=("-p:UpdateSource=$2"); fi
dotnet publish src/Glossover.Linux.App -c Release -r linux-x64 --self-contained -o "$app" "${properties[@]}"

# Starts first and only passes the command on when the app already runs
dotnet publish src/Glossover.Linux.Launcher -c Release -r linux-x64 -o "$app-launcher"
cp "$app-launcher/glossover-launcher" "$app"

dotnet tool restore
dotnet vpk pack \
    --packId Glossover.App \
    --packVersion "$version" \
    --packTitle Glossover \
    --packAuthors 'Hubert Baranowski' \
    --runtime linux-x64 \
    --packDir "$app" \
    --mainExe glossover-launcher \
    --icon src/Glossover.Linux.App/Glossover.png \
    --categories Utility \
    --outputDir artifacts/releases
