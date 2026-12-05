$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$monitorArduino = Get-Command arduino-cli -ErrorAction SilentlyContinue
if ($monitorArduino) { $monitorArduinoPath = $monitorArduino.Source }
else { $monitorArduinoPath = Join-Path $env:LOCALAPPDATA 'Programs\Arduino IDE\resources\app\lib\backend\resources\arduino-cli.exe' }
if (-not (Test-Path -LiteralPath $monitorArduinoPath)) { throw 'Arduino CLI nao encontrado. Compile pela Arduino IDE.' }
$monitorOldUserDirectory = $env:ARDUINO_DIRECTORIES_USER
try {
    $env:ARDUINO_DIRECTORIES_USER = Join-Path $PSScriptRoot '.arduino'
    & $monitorArduinoPath lib install 'ArduinoJson@7.4.2' 'Adafruit SSD1306@2.5.18' 'Adafruit GFX Library@2.0.0'
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao preparar bibliotecas locais.' }
    & $monitorArduinoPath compile --fqbn esp32:esp32:esp32 --build-path (Join-Path $PSScriptRoot '.build') (Join-Path $PSScriptRoot 'MonitorTokensESP32')
    if ($LASTEXITCODE -ne 0) { throw 'Falha na compilacao.' }
    Write-Host 'Firmware compilado em .build. Nenhuma gravacao foi feita na placa.'
} finally {
    $env:ARDUINO_DIRECTORIES_USER = $monitorOldUserDirectory
}
