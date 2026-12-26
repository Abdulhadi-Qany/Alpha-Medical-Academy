# Alpha Medical Academy — database backup script.
# Usage (PowerShell on the DB host, or in a scheduled task / cron-equivalent):
#   ./backup-database.ps1 -ServerInstance "localhost" -Database "AlphaMedicalAcademy" -BackupDir "D:\Backups\Academy" -RetainDays 30
param(
    [Parameter(Mandatory = $true)] [string] $ServerInstance,
    [Parameter(Mandatory = $true)] [string] $Database,
    [string] $BackupDir = "C:\Backups\Academy",
    [int] $RetainDays = 30
)

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null

$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$file = Join-Path $BackupDir "$Database-$stamp.bak"

Write-Host "Backing up $Database to $file ..."
& sqlcmd -S $ServerInstance -E -Q "BACKUP DATABASE [$Database] TO DISK = N'$file' WITH INIT, COMPRESSION, CHECKSUM;"

$verifySql = "RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
& sqlcmd -S $ServerInstance -E -Q $verifySql
if ($LASTEXITCODE -ne 0) {
    throw "Backup verification failed for $file"
}

# Retention: delete backups older than $RetainDays.
$cutoff = (Get-Date).AddDays(-$RetainDays)
Get-ChildItem -Path $BackupDir -Filter "$Database-*.bak" |
    Where-Object { $_.LastWriteTime -lt $cutoff } |
    ForEach-Object { Write-Host "Removing old backup $($_.Name)"; Remove-Item $_.FullName -Force }

Write-Host "Backup complete: $file"