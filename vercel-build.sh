#!/usr/bin/env bash
set -e

curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 8.0 --install-dir "$HOME/.dotnet"
rm -f dotnet-install.sh

export PATH="$HOME/.dotnet:$PATH"
dotnet --version
dotnet publish BIRa.csproj -c Release -o dist
