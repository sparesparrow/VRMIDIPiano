param(
    [ValidateSet('esp32s3_udp_usb_midi', 'esp32_classic_spp_din_midi')]
    [string]$Environment = 'esp32s3_udp_usb_midi'
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$FirmwareDir = Join-Path $RepoRoot 'esp32-firmware'
$Config = Join-Path $FirmwareDir 'platformio.example.ini'

pio run -d $FirmwareDir -c $Config -e $Environment