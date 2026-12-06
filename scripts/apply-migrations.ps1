# Applies database/migrations/*.sql to SQL Server (Docker or remote).
param(
    [string]$Server = "127.0.0.1,14334",
    [string]$Database = "MedTax",
    [string]$SaPassword = "YourStrong!Passw0rd",
    [string]$ContainerName = "MedTax-sql",
    [switch]$UseDockerExec
)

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
    Write-Host "Applying $($file.Name)..."
    Invoke-SqlFile $file.FullName $Database
}

Write-Host "Migrations applied to $Database on $Server."