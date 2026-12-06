$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
try {
    $monitorNode = Get-Command node -ErrorAction SilentlyContinue
    if ($monitorNode) { $monitorNodePath = $monitorNode.Source }
    else {
        # Consulta o runtime registrado sem precisar listar WindowsApps.
        $monitorRegisteredNode = $null
        if (Get-Command Get-AppxPackage -ErrorAction SilentlyContinue) {
            foreach ($monitorPackage in (Get-AppxPackage -Name 'OpenAI.CodexPrimaryRuntime*' -ErrorAction SilentlyContinue | Sort-Object Version -Descending)) {
                $monitorCandidate = Join-Path $monitorPackage.InstallLocation 'dependencies\node\bin\node.exe'
                if (Test-Path -LiteralPath $monitorCandidate) { $monitorRegisteredNode = $monitorCandidate; break }
            }
        }
        if ($monitorRegisteredNode) { $monitorNodePath = $monitorRegisteredNode }
        else {
        $monitorRuntime = Get-ChildItem -LiteralPath 'C:\Program Files\WindowsApps' -Directory -Filter 'OpenAI.CodexPrimaryRuntime*' -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending |
            Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'dependencies\node\bin\node.exe') } |
            Select-Object -First 1
        if (-not $monitorRuntime) { throw 'Node.js nao encontrado. Instale Node.js 22 ou superior.' }
        $monitorNodePath = Join-Path $monitorRuntime.FullName 'dependencies\node\bin\node.exe'
        }
    }
    $monitorCodex = Get-Command codex.exe -ErrorAction SilentlyContinue
    if (-not $monitorCodex) {
        $monitorCodexPath = Join-Path $env:LOCALAPPDATA 'Programs\OpenAI\Codex\bin\codex.exe'
        if (Test-Path -LiteralPath $monitorCodexPath) { $env:CODEX_BIN = $monitorCodexPath }
        else { throw 'Codex CLI nao encontrado. Instale o CLI e execute codex login.' }
    } else { $env:CODEX_BIN = $monitorCodex.Source }
    & $monitorNodePath (Join-Path $PSScriptRoot 'bridge\server.mjs')
    exit $LASTEXITCODE
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host 'Requisitos: Node.js 22 ou superior e Codex CLI conectado com ChatGPT.'
    exit 1
}
