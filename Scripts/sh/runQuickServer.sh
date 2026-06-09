#!/usr/bin/env sh

if [ "$(dirname "$0")" != "." ]; then
    cd "$(dirname "$0")"
fi

cd ../../

dotnet run --project Content.Goobstation.Server --no-build -- --config-file server_config.toml