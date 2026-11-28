param(
    [string]$CertificateThumbprint,
    [string]$CertificateSubject,
    [string]$Notes,
    [switch]$SkipPush
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$iss = Join-Path $root 'installer\MonitorVentoinhas.iss'
$dist = Join-Path $root 'installer\dist'

function Get-Version {
    $text = Get-Content -LiteralPath $iss -Raw
    $m = [regex]::Match($text, '#define\s+MyAppVersion\s+"([0-9.]+)"')
    if (!$m.Success) { throw 'Nao foi possivel ler MyAppVersion em MonitorVentoinhas.iss.' }
    return $m.Groups[1].Value
}

function Find-Iscc {
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
        'C:\Program Files\Inno Setup 6\ISCC.exe'
    )
    foreach ($c in $candidates) { if (Test-Path -LiteralPath $c) { return $c } }
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    throw 'ISCC.exe nao encontrado. Instale o Inno Setup 6.'
}

$version = Get-Version
Write-Host "Versao: $version"

# Atualiza manual HTML (sempre na release)
$manualPath = Join-Path $root 'docs\manual.html'
if (Test-Path -LiteralPath $manualPath) {
    $manual = Get-Content -LiteralPath $manualPath -Raw -Encoding UTF8
    $today = Get-Date -Format 'dd/MM/yyyy'
    $manual = [regex]::Replace($manual, '(<strong id="manual-version">)[^<]+(</strong>)', "`${1}$version`${2}")
    $manual = [regex]::Replace($manual, '(<strong id="manual-date">)[^<]+(</strong>)', "`${1}$today`${2}")
    $manual = [regex]::Replace($manual, '(<span id="manual-version-footer">)[^<]+(</span>)', "`${1}$version`${2}")
    Set-Content -LiteralPath $manualPath -Value $manual -Encoding UTF8
    Write-Host "Manual atualizado: $manualPath"
}

& (Join-Path $root 'build.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o aplicativo.' }

$signArgs = @{}
if (![string]::IsNullOrWhiteSpace($CertificateThumbprint)) { $signArgs['Thumbprint'] = $CertificateThumbprint }
if (![string]::IsNullOrWhiteSpace($CertificateSubject)) { $signArgs['Subject'] = $CertificateSubject }

$appExe = Join-Path $root 'app\MonitorVentoinhas.exe'
if ($signArgs.Count -gt 0 -and (Test-Path -LiteralPath $appExe)) {
    $appSign = $signArgs.Clone()
    $appSign['SetupPath'] = $appExe
    & (Join-Path $root 'installer\sign.ps1') @appSign
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao assinar o executavel.' }
}

$iscc = Find-Iscc
& $iscc $iss
if ($LASTEXITCODE -ne 0) { throw 'Falha ao gerar o instalador.' }

$setup = Join-Path $dist ("MonitorVentoinhas-Setup-" + $version + ".exe")
if (!(Test-Path -LiteralPath $setup)) { throw "Instalador nao encontrado: $setup" }

if ($signArgs.Count -gt 0) {
    $signArgs['SetupPath'] = $setup
    & (Join-Path $root 'installer\sign.ps1') @signArgs
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao assinar o instalador.' }
} else {
    Write-Host 'Assinatura ignorada: informe -CertificateThumbprint ou -CertificateSubject.'
}

$hash = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash
Write-Host "SHA-256: $hash"

if ([string]::IsNullOrWhiteSpace($Notes)) {
    $Notes = "Monitor de Ventoinhas $version"
}
$Notes = $Notes + "`n`nSHA-256: $hash"

if (!$SkipPush) {
    Push-Location $root
    try {
        git add -A
        git commit -m "Release v$version" -m "Co-authored-by: OpenBot <335604065+openbotgit[bot]@users.noreply.github.com>"
        git tag -f "v$version"
        git push origin master
        git push origin "v$version" --force

        $releaseExists = $false
        try { gh release view "v$version" --json tagName | Out-Null; $releaseExists = $true } catch { }
        if ($releaseExists) {
            gh release upload "v$version" $setup --clobber
        } else {
            $notesFile = Join-Path $env:TEMP ("MonitorVentoinhas-release-" + $version + ".md")
            Set-Content -LiteralPath $notesFile -Value $Notes -Encoding UTF8
            gh release create "v$version" $setup --title "v$version" --notes-file $notesFile --latest
            if ($LASTEXITCODE -ne 0) { throw "Falha ao criar release v$version no GitHub." }
            Remove-Item -LiteralPath $notesFile -ErrorAction SilentlyContinue
        }
    }
    finally {
        Pop-Location
    }
}

Write-Host "Release pronta: v$version"
Write-Host "Instalador: $setup"
Write-Host "SHA-256: $hash"
