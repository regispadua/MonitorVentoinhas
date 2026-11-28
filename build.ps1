$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root 'src'
$app  = Join-Path $root 'app'
$lib  = 'C:\Users\regis\AppData\Local\Microsoft\WinGet\Packages\LibreHardwareMonitor.LibreHardwareMonitor_Microsoft.Winget.Source_8wekyb3d8bbwe'
$csc  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (!(Test-Path $app)) { New-Item -ItemType Directory -Path $app | Out-Null }

# Bibliotecas que o LibreHardwareMonitorLib precisa em tempo de execucao.
$dlls = @(
    'LibreHardwareMonitorLib.dll',
    'HidSharp.dll',
    'RAMSPDToolkit-NDD.dll',
    'DiskInfoToolkit.dll',
    'BlackSharp.Core.dll',
    'System.Memory.dll',
    'System.Runtime.CompilerServices.Unsafe.dll',
    'System.Buffers.dll',
    'System.Threading.Tasks.Extensions.dll',
    'System.Numerics.Vectors.dll',
    'System.Text.Json.dll'
)

# biblioteca de graficos (Framework, nao do LibreHardwareMonitor)
$chartDll = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Windows.Forms.DataVisualization.dll'
if (Test-Path $chartDll) { Copy-Item $chartDll $app -Force }
Copy-Item (Join-Path $root 'installer\app.ico') $app -Force
foreach ($d in $dlls) {
    Copy-Item (Join-Path $lib $d) $app -Force
}

# Manual e docs para execucao local
$docsOut = Join-Path $app 'docs'
if (!(Test-Path $docsOut)) { New-Item -ItemType Directory -Path $docsOut | Out-Null }
Copy-Item (Join-Path $root 'docs\*') $docsOut -Force -Recurse

$files = Get-ChildItem (Join-Path $src '*.cs')

& $csc /nologo /target:winexe /platform:x64 /optimize+ `
    "/out:$app\MonitorVentoinhas.exe" `
    "/win32manifest:$src\app.manifest" `
    "/win32icon:$root\installer\app.ico" `
    "/r:$app\LibreHardwareMonitorLib.dll" `
    /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Runtime.Serialization.dll /r:System.Windows.Forms.DataVisualization.dll /r:System.Management.dll `
    $files.FullName

if ($LASTEXITCODE -ne 0) { throw "Falha na compilacao (codigo $LASTEXITCODE)" }
Write-Host "Compilado: $app\MonitorVentoinhas.exe"
