param([switch]$SetupOnly, [switch]$SkipMigration)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
Push-Location $workspace
try {
    $local = Join-Path $workspace '.local'
    New-Item -ItemType Directory -Path $local -Force | Out-Null
    $localSdk = Join-Path $local 'dotnet/dotnet.exe'
    if (Test-Path $localSdk) {
        $env:DOTNET_ROOT = Join-Path $local 'dotnet'
        $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
    }
    $env:DOTNET_CLI_HOME = Join-Path $local 'cli'
    $settingsPath = Join-Path $local 'devsettings.json'
    if (!(Test-Path $settingsPath)) {
        $settings = [pscustomobject]@{
            ConnectionString = "Host=127.0.0.1;Port=55432;Database=sauymt;Username=sauymt;Password=$([Guid]::NewGuid().ToString('N'))"
            BootstrapEmail = 'admin@localhost.test'
            BootstrapPassword = "Ymt!$([Guid]::NewGuid().ToString('N'))"
        }
        $settings | ConvertTo-Json | Set-Content $settingsPath -Encoding utf8
    }
    $settings = Get-Content $settingsPath -Raw -Encoding utf8 | ConvertFrom-Json
    $pgBin = if ($env:SAUYMT_POSTGRES_BIN) { $env:SAUYMT_POSTGRES_BIN } else { 'C:\Program Files\PostgreSQL\18\bin' }
    if (!(Test-Path (Join-Path $pgBin 'pg_ctl.exe'))) { throw 'Install PostgreSQL 18 or set SAUYMT_POSTGRES_BIN to its bin directory.' }
    $data = Join-Path $local 'postgres'
    $dbPassword = ($settings.ConnectionString -split 'Password=', 2)[1]
    if (!(Test-Path (Join-Path $data 'PG_VERSION'))) {
        $passwordFile = Join-Path $local 'pg-init-password'
        [IO.File]::WriteAllText($passwordFile, $dbPassword)
        try {
            & (Join-Path $pgBin 'initdb.exe') -D $data -U sauymt --auth=scram-sha-256 --encoding=UTF8 --locale=C --pwfile=$passwordFile
            if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL initialization failed.' }
        } finally { Remove-Item -LiteralPath $passwordFile -ErrorAction SilentlyContinue }
    }
    & (Join-Path $pgBin 'pg_ctl.exe') -D $data status | Out-Null
    if ($LASTEXITCODE -ne 0) {
        & (Join-Path $pgBin 'pg_ctl.exe') -D $data -l (Join-Path $local 'postgres.log') -o '-p 55432 -h 127.0.0.1' -w start
        if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL startup failed. Check .local/postgres.log and port 55432.' }
    }
    $previousPgPassword = $env:PGPASSWORD
    try {
        $env:PGPASSWORD = $dbPassword
        $exists = & (Join-Path $pgBin 'psql.exe') -h 127.0.0.1 -p 55432 -U sauymt -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='sauymt'"
        if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL connection failed.' }
        if ($exists -ne '1') {
            & (Join-Path $pgBin 'createdb.exe') -h 127.0.0.1 -p 55432 -U sauymt sauymt
            if ($LASTEXITCODE -ne 0) { throw 'Database creation failed.' }
        }
    } finally { $env:PGPASSWORD = $previousPgPassword }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__Default = $settings.ConnectionString
    $env:Bootstrap__Email = $settings.BootstrapEmail
    $env:Bootstrap__Password = $settings.BootstrapPassword
    $env:Seed__Enabled = 'true'
    if (!$SkipMigration) {
        & dotnet run --project src/SAUYMT.Web --no-launch-profile -- --migrate
        if ($LASTEXITCODE -ne 0) { throw 'Migration/provisioning failed.' }
    }
    Write-Output 'Local database ready on 127.0.0.1:55432. Credentials are in ignored .local/devsettings.json.'
    if (!$SetupOnly) { & dotnet run --project src/SAUYMT.Web --no-launch-profile --urls http://localhost:5080 }
} finally { Pop-Location }
