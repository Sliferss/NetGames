<#
.SYNOPSIS
    Runs NetGames on 0.0.0.0 so other devices can connect to it.

.DESCRIPTION
    Starts NetGames.Web listening on every network interface (0.0.0.0) on the chosen port,
    prints the addresses other people can use, and can open the port in Windows Firewall.

    It uses plain HTTP, so anything typed in, passwords included, can be read by others on the
    network. Use it for testing with friends, not as a permanent public server.

.PARAMETER Port
    The port to listen on. Default 5000.

.PARAMETER OpenFirewall
    Adds an inbound Windows Firewall rule for the port. Needs an Administrator PowerShell.

.PARAMETER Environment
    The ASP.NET Core environment. Default Development, which also applies database migrations at startup.

.EXAMPLE
    .\run-public.ps1
.EXAMPLE
    .\run-public.ps1 -Port 5000 -OpenFirewall
#>
[CmdletBinding()]
param(
    [ValidateRange(1, 65535)]
    [int] $Port = 5000,

    [switch] $OpenFirewall,

    [string] $Environment = 'Development'
)

$ErrorActionPreference = 'Stop'

# ---------- find the repo and the web project ----------
$repoRoot   = $PSScriptRoot
$webProject = Join-Path $repoRoot 'src\NetGames.Web\NetGames.Web.csproj'

if (-not (Test-Path $webProject)) {
    Write-Error "Can't find $webProject. Put this script in the NetGames repo folder (next to NetGames.slnx)."
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error "The dotnet command wasn't found. Install the .NET 10 SDK, then open a new PowerShell window."
}

# ---------- firewall ----------
$ruleName = "NetGames (TCP $Port)"
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).
    IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if ($OpenFirewall) {
    if (-not $isAdmin) {
        Write-Warning "Opening the firewall needs Administrator rights. Right-click PowerShell, choose 'Run as administrator', and run this again with -OpenFirewall."
    }
    elseif (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue) {
        Write-Host "Firewall rule '$ruleName' already exists." -ForegroundColor DarkGray
    }
    else {
        New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow | Out-Null
        Write-Host "Added firewall rule '$ruleName'." -ForegroundColor Green
    }
}
elseif (-not (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue)) {
    Write-Host "Tip: if other devices can't connect, run this once as Administrator with -OpenFirewall." -ForegroundColor DarkYellow
}

# ---------- show the addresses to share ----------
$lanAddresses = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue |
    Where-Object {
        $_.IPAddress -notlike '127.*' -and          # loopback
        $_.IPAddress -notlike '169.254.*' -and      # no DHCP address
        $_.InterfaceAlias -notmatch 'vEthernet|WSL|Loopback|VirtualBox|VMware'
    } |
    Select-Object -ExpandProperty IPAddress

Write-Host ''
Write-Host "NetGames will listen on http://0.0.0.0:$Port" -ForegroundColor Cyan
Write-Host "  This computer:        http://localhost:$Port"
foreach ($ip in $lanAddresses) {
    Write-Host "  Same Wi-Fi / network: http://${ip}:$Port"
}

try {
    $publicIp = Invoke-RestMethod -Uri 'https://api.ipify.org' -TimeoutSec 3
    Write-Host "  Over the internet:    http://${publicIp}:$Port  (only if your router forwards port $Port to this computer)"
}
catch {
    Write-Host "  Over the internet:    couldn't look up your public IP (needs port $Port forwarded on your router)" -ForegroundColor DarkGray
}

Write-Host ''
Write-Host "Press Ctrl+C to stop the server." -ForegroundColor DarkGray
Write-Host ''

# ---------- run ----------
# --no-launch-profile ignores launchSettings.json, so its localhost-only URLs don't apply;
# --urls then binds to every network interface.
$env:ASPNETCORE_ENVIRONMENT = $Environment

Push-Location $repoRoot
try {
    dotnet run --project $webProject --no-launch-profile --urls "http://0.0.0.0:$Port"
}
finally {
    Pop-Location
}
