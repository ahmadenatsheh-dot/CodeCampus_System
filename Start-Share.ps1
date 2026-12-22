$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Write-Host 'CodeCampus - temporary public demo' -ForegroundColor Cyan
Write-Host 'This bundle creates a NEW MySQL 8.4 database in Docker. It does not connect to XAMPP.' -ForegroundColor Yellow
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { throw 'Docker CLI not found. Install Docker Desktop and start its engine.' }
docker info *> $null
if ($LASTEXITCODE -ne 0) { throw 'Docker Engine is not running. Open Docker Desktop and wait for Engine running.' }
$email = Read-Host 'Admin email (use an inbox you control)'
$name = Read-Host 'Admin display name'
$adminPassword = Read-Host 'New admin password' -AsSecureString
$ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($adminPassword)
try { $adminPlain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
if ($adminPlain.Length -lt 12) { throw 'Use an admin password of at least 12 characters.' }
$smtpUser = Read-Host 'SMTP Gmail address (for OTP delivery)'
$smtpPassSecure = Read-Host 'Google App Password (not your normal Gmail password)' -AsSecureString
$ptr2 = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($smtpPassSecure)
try { $smtpPass = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr2) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr2) }
$domain = Read-Host 'Student email domain [ppu.edu.ps]'
if ([string]::IsNullOrWhiteSpace($domain)) { $domain = 'ppu.edu.ps' }
function New-CryptoBase64([int]$Length) {
    $bytes = New-Object byte[] $Length
    $rng = New-Object System.Security.Cryptography.RNGCryptoServiceProvider
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    return [Convert]::ToBase64String($bytes)
}
$mysql = (New-CryptoBase64 36).TrimEnd('=').Replace('+','A').Replace('/','B')
$jwt = New-CryptoBase64 64
$envText = @"
MYSQL_PASSWORD=$mysql
JWT_KEY=$jwt
ADMIN_NAME=$name
ADMIN_EMAIL=$email
ADMIN_PASSWORD=$adminPlain
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_SSL=true
SMTP_USERNAME=$smtpUser
SMTP_PASSWORD=$smtpPass
SMTP_FROM_EMAIL=$smtpUser
STUDENT_EMAIL_DOMAIN=$domain
"@
[IO.File]::WriteAllText((Join-Path $PSScriptRoot '.env'), $envText, [Text.UTF8Encoding]::new($false))
$adminPlain = $null; $smtpPass = $null; $envText = $null
Write-Host 'Building and starting CodeCampus. First build may take several minutes...' -ForegroundColor Cyan
docker compose up -d --build
if ($LASTEXITCODE -ne 0) { throw 'Docker Compose failed. Run docker compose logs --tail=100 migrate web for diagnostics.' }
Write-Host ''
Write-Host 'Local check: http://localhost:8080/ready' -ForegroundColor Green
Write-Host 'The public Quick Tunnel URL appears below. Keep this window open.' -ForegroundColor Yellow
Write-Host 'Do not share the URL publicly; it exposes a live system with real registration.' -ForegroundColor Yellow
docker compose logs -f --no-color tunnel
