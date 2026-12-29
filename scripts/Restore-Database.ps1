param(
    [Parameter(Mandatory = $true)]
    [string]$BackupFile,
    [string]$Container = "hotelmanagementapp-db-1",
    [string]$Database = "HotelManagementApp_Demo",
    [string]$SaPassword = $env:MSSQL_SA_PASSWORD,
    [string]$EnvFile = (Join-Path $PSScriptRoot "..\.env")
)

$ErrorActionPreference = "Stop"

if (-not $SaPassword -and (Test-Path $EnvFile)) {
    $line = Get-Content $EnvFile | Where-Object { $_ -match '^\s*MSSQL_SA_PASSWORD=' } | Select-Object -First 1
    if ($line) {
        $SaPassword = ($line -split '=', 2)[1].Trim().Trim('"').Trim("'")
    }
}
if (-not $SaPassword) {
    throw "MSSQL_SA_PASSWORD is required (pass -SaPassword or set it in .env)."
}

Write-Host "Verifying backup [$BackupFile]..."
$verifySql = "RESTORE VERIFYONLY FROM DISK = N'$BackupFile' WITH CHECKSUM;"
docker exec -e "SQLCMDPASSWORD=$SaPassword" $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q $verifySql
if ($LASTEXITCODE -ne 0) { throw "Backup file verification failed." }

Write-Host "Restoring [$Database] from [$BackupFile]..."
$restoreSql = @"
USE [master];
ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE [$Database] FROM DISK = N'$BackupFile' WITH REPLACE, CHECKSUM, STATS = 25;
ALTER DATABASE [$Database] SET MULTI_USER;
"@
docker exec -e "SQLCMDPASSWORD=$SaPassword" $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q $restoreSql
if ($LASTEXITCODE -ne 0) { throw "Restore failed." }

Write-Host "Restore completed for [$Database]."
