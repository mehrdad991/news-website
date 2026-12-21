# One-click first run for the News Website (Windows).
#
# What this script does, in order:
#   1. Checks that the .NET SDK is installed.
#   2. If no admin account is configured yet, it creates one with a strong
#      random password and stores it in user-secrets, outside the repository.
#      It prints that password once. Later runs reuse what's already there.
#   3. Starts the site in Development, where the app itself creates or
#      updates the LocalDB database from its migrations.
#
# Nothing here writes a password into the code or into any file in this repo.

$ErrorActionPreference = 'Stop'

$RepoRoot = $PSScriptRoot
$Project  = Join-Path $RepoRoot 'News\News.csproj'
$Url      = 'http://localhost:5274'

function Stop-WithMessage {
    param([string]$Message)
    Write-Host ''
    Write-Host $Message -ForegroundColor Red
    exit 1
}

# A random string from the operating system's cryptographic random generator.
# The alphabet has exactly 64 characters and 256 divides evenly by 64, so
# taking the remainder doesn't favour any character over the others.
function New-RandomString {
    param([int]$Length = 20)
    $alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_'
    $bytes = New-Object byte[] $Length
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    -join ($bytes | ForEach-Object { $alphabet[$_ % 64] })
}

# Reads the project's user-secrets into a hashtable. The values stay in memory;
# this script never prints a secret it didn't just generate.
function Get-UserSecrets {
    $secrets = @{}
    $output = & dotnet user-secrets list --project $Project 2>&1
    if ($LASTEXITCODE -ne 0) {
        Stop-WithMessage "Could not read user-secrets for the News project.`n$output"
    }
    foreach ($line in $output) {
        $parts = "$line" -split ' = ', 2
        if ($parts.Count -eq 2) { $secrets[$parts[0].Trim()] = $parts[1] }
    }
    $secrets
}

function Set-UserSecret {
    param([string]$Key, [string]$Value)
    # Out-Null matters here: `dotnet user-secrets set` echoes the value back,
    # and a password shouldn't end up in the console twice, or in a log.
    & dotnet user-secrets set $Key $Value --project $Project | Out-Null
    if ($LASTEXITCODE -ne 0) { Stop-WithMessage "Could not save $Key to user-secrets." }
}

# --- 1. Prerequisites -------------------------------------------------------

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Stop-WithMessage @'
The .NET SDK isn't installed, or it isn't on your PATH.
Install the .NET 8 SDK (or newer) from https://dotnet.microsoft.com/download
and run this again. Visual Studio 2022 or newer already includes it.
'@
}

$sdkMajors = & dotnet --list-sdks | ForEach-Object {
    if ("$_" -match '^(\d+)\.') { [int]$Matches[1] }
}
if (-not ($sdkMajors | Where-Object { $_ -ge 8 })) {
    Stop-WithMessage @'
This project targets .NET 8, and no .NET 8 or newer SDK was found.
Install it from https://dotnet.microsoft.com/download and run this again.
'@
}

# --- 2. First admin account -------------------------------------------------
# The app creates the admin from these settings on startup and hashes the
# password with BCrypt. Only missing values get filled in, so re-running this
# script never resets an account you already have.

$secrets = Get-UserSecrets
$defaults = @{
    'AdminUser:Username' = 'admin'
    'AdminUser:Email'    = 'admin@example.com'
}
$added = @()

foreach ($key in 'AdminUser:Username', 'AdminUser:Email', 'AdminUser:Password') {
    if ([string]::IsNullOrWhiteSpace($secrets[$key])) {
        if ($key -eq 'AdminUser:Password') { $value = New-RandomString -Length 20 }
        else { $value = $defaults[$key] }
        Set-UserSecret -Key $key -Value $value
        $secrets[$key] = $value
        $added += $key
    }
}

if ($added.Count -gt 0) {
    Write-Host ''
    Write-Host '================ Your admin account ================' -ForegroundColor Green
    Write-Host "  Username: $($secrets['AdminUser:Username'])"
    Write-Host "  Email:    $($secrets['AdminUser:Email'])"
    if ($added -contains 'AdminUser:Password') {
        Write-Host "  Password: $($secrets['AdminUser:Password'])"
        Write-Host ''
        Write-Host '  This password was generated on your machine and is shown only now.'
        Write-Host '  Save it somewhere safe before you continue.'
    } else {
        Write-Host '  Password: the one you already had in user-secrets'
    }
    Write-Host '====================================================' -ForegroundColor Green
    Write-Host ''
    Read-Host 'Press Enter to start the site'
} else {
    Write-Host 'Admin account already configured; leaving it as it is.'
}

# --- 3. Run -----------------------------------------------------------------
# Development is what turns on user-secrets and the automatic database
# migration. A background job waits for the site to answer and then opens the
# browser, so you don't have to guess when the first build has finished.

$env:ASPNETCORE_ENVIRONMENT = 'Development'

$browserJob = Start-Job -ScriptBlock {
    param($Url)
    for ($i = 0; $i -lt 300; $i++) {
        try {
            Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 2 | Out-Null
            Start-Process $Url
            return
        } catch {
            # Any HTTP response means the site is up, even an error page.
            if ($_.Exception.Response) { Start-Process $Url; return }
            Start-Sleep -Seconds 2
        }
    }
} -ArgumentList $Url

Write-Host ''
Write-Host "Starting the News Website at $Url"
Write-Host 'The first run restores packages and creates the database, so give it a minute.'
Write-Host 'Press Ctrl+C to stop it.'
Write-Host ''

try {
    & dotnet run --project $Project --no-launch-profile --urls $Url
    $exitCode = $LASTEXITCODE
} finally {
    Stop-Job $browserJob -ErrorAction SilentlyContinue
    Remove-Job $browserJob -Force -ErrorAction SilentlyContinue
}

exit $exitCode
