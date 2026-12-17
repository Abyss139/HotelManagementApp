# First run only: supply a temporary password for admin. Existing accounts are never reset.
param([switch]$FirstRun)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../src/HotelManagementApp.Api'
$prior = $env:Bootstrap__Password
try {
    if ($FirstRun) {
        $secret = Read-Host 'Temporary password for admin (min 10 characters)' -AsSecureString
        $env:Bootstrap__Password = [System.Net.NetworkCredential]::new('', $secret).Password
        if ($env:Bootstrap__Password.Length -lt 10 -or [Text.Encoding]::UTF8.GetByteCount($env:Bootstrap__Password) -gt 72) {
            throw 'Use at least 10 characters and at most 72 UTF-8 bytes.'
        }
    }
    dotnet run --project $project --launch-profile HotelSql
    if ($LASTEXITCODE -ne 0) { throw 'API failed to start.' }
}
finally {
    $env:Bootstrap__Password = $prior
}
