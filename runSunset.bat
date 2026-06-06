@echo off
REM Запуск сервера Sunset с конфигом из корня проекта.
REM Конфиг указывается явно, поэтому не зависит от сборки и не перетирается.

cd /d "%~dp0"
call dotnet run --project Content.Server --no-build -- --config-file "%~dp0server_config.toml"

pause
