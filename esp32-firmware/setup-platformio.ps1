param(
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$WrongPath = Join-Path $ProjectDir 'platformio.ini'
$ExamplePath = Join-Path $ProjectDir 'platformio.example.ini'

if (-not (Test-Path $ExamplePath -PathType Leaf)) {
    throw "Missing $ExamplePath"
}

if (Test-Path $WrongPath -PathType Container) {
    if (-not $Force) {
        throw "platformio.ini is currently a directory. Re-run with -Force to remove it and create the file."
    }

    Remove-Item $WrongPath -Recurse -Force
}

if (Test-Path $WrongPath -PathType Leaf) {
    Write-Host "platformio.ini already exists."
    exit 0
}

Copy-Item $ExamplePath $WrongPath
Write-Host "Created $WrongPath from platformio.example.ini"