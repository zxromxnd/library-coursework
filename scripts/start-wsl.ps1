$ErrorActionPreference = 'Stop'
$projectPath = Split-Path -Parent $PSScriptRoot
wsl -d Ubuntu -u root --cd $projectPath --exec docker compose up --build
if ($LASTEXITCODE -ne 0) { throw 'Docker Compose failed.' }
