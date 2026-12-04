param(
    [ValidateSet('mock', 'gemini')]
    [string]$Mode,
    [string]$ListenAddress = '127.0.0.1',
    [ValidateRange(1024,65535)][int]$Port = 8000
)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if ($PSBoundParameters.ContainsKey('Mode')) {
    $env:TUTOR_MODE = $Mode
}
$tutorPython = if (Test-Path -LiteralPath '.venv/Scripts/python.exe') {
    (Resolve-Path -LiteralPath '.venv/Scripts/python.exe').Path
} else {
    (Get-Command python -ErrorAction Stop).Source
}
& $tutorPython -B -X utf8 -m uvicorn server.main:app --host $ListenAddress --port $Port
exit $LASTEXITCODE
