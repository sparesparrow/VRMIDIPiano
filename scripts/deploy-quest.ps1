param(
    [Parameter(Mandatory = $true)]
    [string]$ApkPath,
    [string]$ApplicationId = 'com.DefaultCompany.VRMIDIPiano'
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path $ApkPath -PathType Leaf)) {
    throw "APK not found: $ApkPath"
}

adb devices
adb install -r $ApkPath
adb shell am start -S -n "$ApplicationId/com.unity3d.player.UnityPlayerActivity"