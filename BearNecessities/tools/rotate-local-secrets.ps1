# Replaces the local development secrets in dotnet user-secrets (BearNecessities.API):
#   1. a new random JWT signing key
#   2. a new SQL Server sa password (changed inside the bear-necessities-sql container, then in the connection string)
#   3. the new R2 API token you created in the Cloudflare dashboard (optional: press Enter to skip)
#   4. a new Gemini API key (optional: press Enter to skip)
# Nothing is printed or written anywhere except user-secrets. Run it from the repository root:
#   powershell -ExecutionPolicy Bypass -File BearNecessities\tools\rotate-local-secrets.ps1
# Stop the API first; it reads the secrets when it starts.

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\BearNecessities.API'

function New-RandomSecret([int]$byteCount) {
    $buffer = New-Object byte[] $byteCount
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($buffer)
    return [Convert]::ToBase64String($buffer)
}

function Read-SecretText([string]$prompt) {
    $secure = Read-Host $prompt -AsSecureString
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
}

function Set-UserSecret([string]$name, [string]$value) {
    dotnet user-secrets set $name $value --project $project | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not set $name." }
}

# 1. JWT signing key
Set-UserSecret 'JwtSettings:SecretKey' (New-RandomSecret 64)
Write-Host 'JWT key replaced. Anyone signed in locally has to log in again.' -ForegroundColor Green

# 2. SQL Server sa password
$connectionLine = dotnet user-secrets list --project $project | Select-String '^ConnectionStrings:DefaultConnection = '
if (-not $connectionLine) { throw 'ConnectionStrings:DefaultConnection is not set in user-secrets.' }
$connection = $connectionLine.ToString() -replace '^ConnectionStrings:DefaultConnection = ', ''
$oldPassword = [regex]::Match($connection, 'Password=([^;]+)').Groups[1].Value
# Letters and digits only, plus fixed symbols, so it is safe inside SQL and the connection string
$newPassword = 'Bn-' + ((New-RandomSecret 24) -replace '[^A-Za-z0-9]', '') + '7!'
docker exec bear-necessities-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $oldPassword -C -b -Q "ALTER LOGIN sa WITH PASSWORD = '$newPassword'" | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'SQL Server did not accept the new sa password; the connection string was left as it was.' }
Set-UserSecret 'ConnectionStrings:DefaultConnection' ($connection -replace 'Password=[^;]+', "Password=$newPassword")
Write-Host 'sa password replaced in SQL Server and in the connection string.' -ForegroundColor Green

# 3. R2 API token (create it first: Cloudflare dashboard > R2 > Manage API tokens)
$accessKey = Read-Host 'New R2 Access Key ID (Enter to skip)'
if ($accessKey) {
    $secretKey = Read-SecretText 'New R2 Secret Access Key'
    if (-not $secretKey) { throw 'No R2 secret key was entered; R2 keys were left as they were.' }
    Set-UserSecret 'Storage:AccessKey' $accessKey.Trim()
    Set-UserSecret 'Storage:SecretKey' $secretKey.Trim()
    Write-Host 'R2 keys replaced. Delete the old token in Cloudflare once uploads work.' -ForegroundColor Green
} else {
    Write-Host 'R2 keys left as they were.' -ForegroundColor Yellow
}

# 4. Gemini API key (create it first: Google AI Studio > API keys)
$geminiKey = Read-SecretText 'New Gemini API key (Enter to skip)'
if ($geminiKey) {
    Set-UserSecret 'Gemini:ApiKey' $geminiKey.Trim()
    Write-Host 'Gemini key replaced. Delete the old key in Google AI Studio.' -ForegroundColor Green
} else {
    Write-Host 'Gemini key left as it was.' -ForegroundColor Yellow
}

Write-Host 'Done. Start the API again.'
