# Builds a signed release APK of LikelyList and installs it if a phone is connected over USB.
# Usage: .\build-apk.ps1            (build + install if device present)
#        .\build-apk.ps1 -NoInstall (build only)
param([switch]$NoInstall)
$ErrorActionPreference = 'Stop'
if (-not $env:ANDROID_HOME) { $env:ANDROID_HOME = 'C:\android-sdk' }
if (-not $env:JAVA_HOME)    { $env:JAVA_HOME = (Get-ChildItem 'C:\Program Files\Microsoft\jdk-17*' | Select-Object -First 1).FullName }

$proj = Join-Path $PSScriptRoot 'ShoppingLists\ShoppingLists.csproj'
dotnet publish $proj -f net10.0-android -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "build failed" }

$apk = Get-ChildItem (Join-Path $PSScriptRoot 'ShoppingLists\bin\Release\net10.0-android\publish\*-Signed.apk') | Select-Object -First 1
Write-Host "APK: $($apk.FullName)"

if (-not $NoInstall) {
    $adb = Join-Path $env:ANDROID_HOME 'platform-tools\adb.exe'
    $devices = (& $adb devices) | Select-String "`tdevice$"
    if ($devices) {
        & $adb install -r $apk.FullName
    } else {
        Write-Host "No phone connected over USB (enable USB debugging and run again), or copy the APK to the phone and open it."
    }
}
