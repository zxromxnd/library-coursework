$ErrorActionPreference = 'Stop'
$projectPath = Split-Path -Parent $PSScriptRoot
$linuxPath = (wsl -d Ubuntu -- wslpath -a $projectPath).Trim()
wsl -d Ubuntu -u root -- sh -c 'cd "$1" && docker compose up --build' sh $linuxPath
if ($LASTEXITCODE -ne 0) { throw 'Docker Compose завершився з помилкою.' }
