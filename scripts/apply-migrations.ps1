# Applies database/migrations/*.sql to SQL Server (Docker or remote).
param(
    [string]$Server = "127.0.0.1,14335",
    [string]$Database = "MedTax",
    [string]$SaPassword = "YourStrong!Passw0rd",
    [string]$ContainerName = "MedTax-sql",
    [switch]$UseDockerExec,
    [bool]$IncludeOptionalSeeds = $true
)

$OptionalMigrationNames = @("014_dashboard_sample_data.sql")

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$migrations = Join-Path $root "database\migrations"

function Invoke-Sql([string]$Query, [string]$Db = "master") {
    if ($UseDockerExec) {
        docker exec $ContainerName /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $SaPassword -C -d $Db -Q $Query
        if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $Query" }
    } else {
        sqlcmd -S $Server -U sa -P $SaPassword -C -d $Db -Q $Query
        if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $Query" }
    }
}

function Record-MigrationHistory([string]$ScriptName, [string]$Db) {
    $escaped = $ScriptName.Replace("'", "''")
    $q = @"
IF OBJECT_ID(N'dbo.__MedTaxMigrations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.__MedTaxMigrations (
        ScriptName NVARCHAR(260) NOT NULL CONSTRAINT PK___MedTaxMigrations PRIMARY KEY,
        AppliedAtUtc DATETIME2 NOT NULL CONSTRAINT DF___MedTaxMigrations_AppliedAtUtc DEFAULT SYSUTCDATETIME()
    );
END
IF NOT EXISTS (SELECT 1 FROM dbo.__MedTaxMigrations WHERE ScriptName = N'$escaped')
    INSERT INTO dbo.__MedTaxMigrations (ScriptName) VALUES (N'$escaped');
"@
    Invoke-Sql $q $Db
}

function Invoke-SqlFile([string]$Path, [string]$Db) {
    $fileName = Split-Path $Path -Leaf
    if ($UseDockerExec) {
        docker cp $Path "${ContainerName}:/tmp/$fileName"
        docker exec $ContainerName /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $SaPassword -C -d $Db -i "/tmp/$fileName"
        if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed on $fileName" }
    } else {
        sqlcmd -S $Server -U sa -P $SaPassword -C -d $Db -i $Path
        if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed on $fileName" }
    }
}

Write-Host "Creating database $Database if missing..."
Invoke-Sql "IF DB_ID(N'$Database') IS NULL CREATE DATABASE [$Database];"

foreach ($file in Get-ChildItem $migrations -Filter "*.sql" | Sort-Object Name) {
    if (-not $IncludeOptionalSeeds -and ($OptionalMigrationNames -contains $file.Name)) {
        Write-Host "Skipping optional seed $($file.Name) (IncludeOptionalSeeds=false)."
        continue
    }
    Write-Host "Applying $($file.Name)..."
    Invoke-SqlFile $file.FullName $Database
    Record-MigrationHistory $file.Name $Database
}

Write-Host "Migrations applied to $Database on $Server."