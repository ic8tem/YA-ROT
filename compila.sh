#!/bin/sh
# YA-ROT - compila per Linux (x64, arm64 per Raspberry) e Mac (Intel e Apple Silicon). Serve il .NET 8 SDK.
set -e
cd "$(dirname "$0")"
for rid in linux-x64 linux-arm64 osx-x64 osx-arm64; do
  dotnet publish YA-ROT.csproj -c Release -r $rid --self-contained true -o pubblica/$rid
done
echo "Fatto: cartella pubblica/"
