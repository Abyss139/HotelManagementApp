param(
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

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backupDir = "/var/opt/mssql/backup"
$backupFile = "$backupDir/${Database}_${timestamp}.bak"

Write-Host "Backing up [$Database] inside container [$Container] to [$backupFile]..."
docker exec $Container mkdir -p $backupDir
if ($LASTEXITCODE -ne 0) { throw "Failed to create backup directory in container." }

$sql = "BACKUP DATABASE [$Database] TO DISK = N'$backupFile' WITH INIT, CHECKSUM, STATS = 25; RESTORE VERIFYONLY FROM DISK = N'$backupFile' WITH CHECKSUM;"
docker exec -e "SQLCMDPASSWORD=$SaPassword" $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q $sql
if ($LASTEXITCODE -ne 0) { throw "Backup or verification failed." }

Write-Host "Backup completed and verified: $backupFile"
