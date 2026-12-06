$ErrorActionPreference = 'Stop'
$monitorCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $monitorCompiler)) {
    $monitorCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $monitorCompiler)) { throw 'Compilador .NET Framework do Windows nao encontrado.' }
Push-Location -LiteralPath $PSScriptRoot
try {
    $monitorSource = Join-Path $PSScriptRoot 'desktop\MonitorTokens.cs'
    $monitorManifest = Join-Path $PSScriptRoot 'desktop\app.manifest'
    $monitorOutput = Join-Path $PSScriptRoot 'MonitorTokens.exe'
    & $monitorCompiler /nologo /target:winexe /platform:anycpu /optimize+ /utf8output "/out:$monitorOutput" "/win32manifest:$monitorManifest" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Net.Http.dll /reference:System.Web.Extensions.dll $monitorSource
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o aplicativo.' }
    Write-Output 'MonitorTokens.exe gerado na pasta do projeto.'
} finally { Pop-Location }
