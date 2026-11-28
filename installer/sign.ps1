[CmdletBinding()]
param(
    [string]$Thumbprint,
    [string]$Subject,
    [string]$SetupPath,
    [string]$TimestampUrl = 'http://timestamp.digicert.com',
    [switch]$ListCertificates
)

$ErrorActionPreference = 'Stop'

function Fail {
    param([string]$Message)
    [Console]::Error.WriteLine("ERROR: $Message")
    exit 1
}

function Write-Step {
    param([string]$Message)
    Write-Host $Message
}

if ($ListCertificates) {
    Write-Step 'Code-signing certificates in Cert:\CurrentUser\My:'
    $available = @(Get-ChildItem -LiteralPath 'Cert:\CurrentUser\My' -ErrorAction Stop |
        Where-Object { $_.EnhancedKeyUsageList.ObjectId -contains '1.3.6.1.5.5.7.3.3' })
    if ($available.Count -eq 0) {
        Write-Step 'None found. Install a Code Signing certificate first.'
        return
    }
    $available | Select-Object Thumbprint, Subject, NotAfter, HasPrivateKey | Format-Table -AutoSize
    return
}

if ([string]::IsNullOrWhiteSpace($Thumbprint) -and [string]::IsNullOrWhiteSpace($Subject)) {
    Fail 'Provide -Thumbprint or -Subject, or run with -ListCertificates to see available certificates.'
}
if (![string]::IsNullOrWhiteSpace($Thumbprint) -and ![string]::IsNullOrWhiteSpace($Subject)) {
    Fail 'Use -Thumbprint or -Subject, not both.'
}

$signTool = $null
$kitRoots = @(
    "${env:ProgramFiles(x86)}\Windows Kits\10\bin",
    "${env:ProgramFiles}\Windows Kits\10\bin",
    "${env:ProgramFiles(x86)}\Windows Kits\8.1\bin",
    "${env:ProgramFiles}\Windows Kits\8.1\bin"
)
foreach ($root in $kitRoots) {
    if ($signTool -or !(Test-Path -LiteralPath $root)) { continue }
    $candidate = Join-Path $root 'x64\signtool.exe'
    if (Test-Path -LiteralPath $candidate) { $signTool = $candidate; break }
    Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending | ForEach-Object {
            if (!$signTool) {
                $versioned = Join-Path $_.FullName 'x64\signtool.exe'
                if (Test-Path -LiteralPath $versioned) { $signTool = $versioned }
            }
        }
}
$usePowerShellSigning = $false
if (!$signTool) {
    $onPath = Get-Command -Name 'signtool.exe' -ErrorAction SilentlyContinue
    if ($onPath) { $signTool = $onPath.Source }
}
if (!$signTool) {
    $usePowerShellSigning = $true
    Write-Step 'signtool.exe nao encontrado; usando Set-AuthenticodeSignature.'
} else {
    Write-Step "Using signtool: $signTool"
}

$store = Get-ChildItem -LiteralPath 'Cert:\CurrentUser\My' -ErrorAction Stop
if ($store.Count -eq 0) {
    Fail 'No certificates found in Cert:\CurrentUser\My. Install the Code Signing certificate there and try again.'
}

if (![string]::IsNullOrWhiteSpace($Thumbprint)) {
    $wanted = ($Thumbprint -replace '[^0-9A-Fa-f]', '').ToUpperInvariant()
    if ($wanted.Length -ne 40) {
        Fail "The thumbprint must contain 40 hexadecimal characters. Received: $Thumbprint"
    }
    $certMatches = @($store | Where-Object { $_.Thumbprint -eq $wanted })
    if ($certMatches.Count -eq 0) {
        Fail "No certificate with thumbprint $wanted was found in Cert:\CurrentUser\My. Run with -ListCertificates."
    }
} else {
    $needle = $Subject.Trim()
    $certMatches = @($store | Where-Object { $_.Subject -like "*$needle*" })
    if ($certMatches.Count -eq 0) {
        Fail "No certificate with subject matching '$needle' was found in Cert:\CurrentUser\My. Run with -ListCertificates."
    }
    if ($certMatches.Count -gt 1) {
        Fail "More than one certificate matches '$needle'. Use -Thumbprint to select one: $($certMatches.Thumbprint -join ', ')"
    }
}

$cert = $certMatches[0]
if (!$cert.HasPrivateKey) {
    Fail "The selected certificate has no private key available: $($cert.Subject). Install the certificate with its private key."
}
if ($cert.NotAfter -lt (Get-Date)) {
    Fail "The selected certificate expired on $($cert.NotAfter). Use a valid Code Signing certificate."
}
$codeSigningOid = '1.3.6.1.5.5.7.3.3'
if ($cert.EnhancedKeyUsageList.ObjectId -notcontains $codeSigningOid) {
    Fail "The selected certificate is not valid for Code Signing: $($cert.Subject)."
}
Write-Step "Using certificate: $($cert.Subject) ($($cert.Thumbprint))"

if ([string]::IsNullOrWhiteSpace($SetupPath)) {
    $dist = Join-Path $PSScriptRoot 'dist'
    $candidates = @(Get-ChildItem -LiteralPath $dist -Filter 'MonitorVentoinhas-Setup-*.exe' -File -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending)
    if ($candidates.Count -eq 0) {
        Fail "No installer found in $dist. Build it with ISCC.exe or pass -SetupPath."
    }
    $SetupPath = $candidates[0].FullName
}
if (!(Test-Path -LiteralPath $SetupPath)) {
    Fail "Installer not found: $SetupPath"
}
$setup = (Resolve-Path -LiteralPath $SetupPath).Path
Write-Step "Signing installer: $setup"

if ($usePowerShellSigning) {
    $result = Set-AuthenticodeSignature -LiteralPath $setup -Certificate $cert -TimestampServer $TimestampUrl -HashAlgorithm SHA256
    if ($result.Status -eq 'HashMismatch' -or $result.Status -eq 'NotSigned') {
        Fail "Set-AuthenticodeSignature falhou: $($result.StatusMessage)"
    }
    Write-Step "Assinatura aplicada (status: $($result.Status))."
} else {
    $signArgs = @(
        'sign',
        '/sha1', $cert.Thumbprint,
        '/fd', 'SHA256',
        '/tr', $TimestampUrl,
        '/td', 'SHA256',
        '/v',
        $setup
    )
    & $signTool @signArgs
    if ($LASTEXITCODE -ne 0) {
        Fail "signtool.exe failed with exit code $LASTEXITCODE. Check the certificate, the timestamp server and your network connection."
    }
}
Write-Step 'Installer signed and timestamped successfully.'
