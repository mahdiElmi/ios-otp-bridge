param(
    [int]$Port = 47821
)

$ErrorActionPreference = "Stop"

$ruleName = "iOS OTP Bridge (Local/iPhone USB Hotspot TCP $Port)"
Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue | Remove-NetFirewallRule

New-NetFirewallRule `
    -DisplayName $ruleName `
    -Direction Inbound `
    -Action Allow `
    -Protocol TCP `
    -LocalPort $Port `
    -RemoteAddress @("LocalSubnet", "172.20.10.0/28") `
    -Profile Any | Out-Null

Write-Host "Firewall rule added: $ruleName" -ForegroundColor Green
Start-Sleep -Seconds 2
