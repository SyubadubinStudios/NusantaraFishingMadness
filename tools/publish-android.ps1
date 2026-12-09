<#
.SYNOPSIS
    Builds the Android release packages: a Play Store bundle (AAB, arm64 + x64) and a side-load APK (arm64).

.DESCRIPTION
    Needs the .NET `android` workload (dotnet workload install android) and an Android SDK with
    platform android-36. Release signing reads the upload key from the environment, so no secret is
    ever written to the repository:

        NFM_ANDROID_KEYSTORE    absolute path of the upload keystore (.jks / .keystore)
        NFM_ANDROID_KEY_ALIAS   key alias inside the keystore
        NFM_ANDROID_STORE_PASS  keystore password
        NFM_ANDROID_KEY_PASS    key password

    Without them the script refuses to build, unless -AllowDebugSigning is given (local testing only:
    Google Play rejects debug-signed bundles). See docs/en/android.md.

    Ariana Mischa Fadhila, Syubadubin Studios
#>
param(
    [Parameter(Mandatory)][ValidateRange(1, 2100000000)][int]$VersionCode,
    [ValidateSet('both', 'aab', 'apk')][string]$Format = 'both',
    [string]$SdkDirectory = $env:ANDROID_HOME,
    [switch]$AllowDebugSigning
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$project = Join-Path $repo 'src/NusantaraFishing.Android'
$applicationId = 'com.syubadubin.nusantarafishing'

if (-not $SdkDirectory) { $SdkDirectory = Join-Path $env:LOCALAPPDATA 'Android/Sdk' }
if (-not (Test-Path -LiteralPath (Join-Path $SdkDirectory 'platforms/android-36'))) {
    throw "Android SDK platform android-36 not found under '$SdkDirectory'. Pass -SdkDirectory or set ANDROID_HOME."
}
if (-not ((& dotnet workload list) -match '^\s*android\s')) { throw 'Install the Android workload first: dotnet workload install android' }

$signed = [bool]$env:NFM_ANDROID_KEYSTORE
if ($signed) {
    foreach ($name in 'NFM_ANDROID_KEY_ALIAS', 'NFM_ANDROID_STORE_PASS', 'NFM_ANDROID_KEY_PASS') {
        if (-not [Environment]::GetEnvironmentVariable($name)) { throw "$name is not set." }
    }
    if (-not (Test-Path -LiteralPath $env:NFM_ANDROID_KEYSTORE)) { throw "Keystore not found: $env:NFM_ANDROID_KEYSTORE" }
    $inside = [IO.Path]::GetFullPath($env:NFM_ANDROID_KEYSTORE).StartsWith([IO.Path]::GetFullPath($repo), [StringComparison]::OrdinalIgnoreCase)
    if ($inside) { throw 'Keep the upload keystore outside the repository.' }
} elseif (-not $AllowDebugSigning) {
    throw 'Release signing variables are not set (NFM_ANDROID_KEYSTORE, ...). Use -AllowDebugSigning for a local test build.'
} else {
    Write-Warning 'Building with the debug key: the packages install on devices but Google Play will reject them.'
}

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$destination = Join-Path $repo "artifacts/packages/android-$VersionCode-$stamp"
New-Item -ItemType Directory -Path $destination -Force | Out-Null

function Publish-Android([string]$PackageFormat, [string[]]$Extra) {
    $out = Join-Path $destination "build-$PackageFormat"
    # Android runtime identifiers would otherwise be written into the committed lock files of Core and
    # Client, breaking the desktop CI restore (--locked-mode); like tools/publish.ps1, keep them in obj/.
    & dotnet publish $project -c Release -f net10.0-android "-p:AndroidPackageFormat=$PackageFormat" "-p:AndroidVersionCode=$VersionCode" `
        "-p:AndroidSdkDirectory=$SdkDirectory" '-p:NuGetLockFilePath=obj/packaging-android.packages.lock.json' @Extra -o $out
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($PackageFormat)." }
    $file = Get-ChildItem -LiteralPath $out -Filter "$applicationId-Signed.$PackageFormat" | Select-Object -First 1
    if (-not $file) { throw "No signed .$PackageFormat produced in $out." }
    return $file
}

$packages = @()
if ($Format -in 'both', 'aab') {
    # The bundle carries both 64-bit ABIs; Play serves each device only its own split.
    $aab = Publish-Android 'aab' @()
    $packages += Copy-Item -LiteralPath $aab.FullName -Destination (Join-Path $destination "NusantaraFishing-$VersionCode.aab") -PassThru
}
if ($Format -in 'both', 'apk') {
    # Side-load APK for real devices (arm64). Emulators need -r android-x64 instead.
    $apk = Publish-Android 'apk' @('-r', 'android-arm64')
    $packages += Copy-Item -LiteralPath $apk.FullName -Destination (Join-Path $destination "NusantaraFishing-$VersionCode-arm64.apk") -PassThru
}
Get-ChildItem -LiteralPath $destination -Directory -Filter 'build-*' | Remove-Item -Recurse -Force

Copy-Item -LiteralPath (Join-Path $repo 'assets/store/play') -Destination (Join-Path $destination 'store') -Recurse
$files = @($packages | ForEach-Object {
    @{ Path = $_.Name; Sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash; Bytes = $_.Length }
})
@{ Product = 'NusantaraFishingMadness'; Platform = 'android'; ApplicationId = $applicationId; VersionCode = $VersionCode
   ReleaseSigned = $signed; Files = $files } | ConvertTo-Json -Depth 4 |
    Set-Content -LiteralPath (Join-Path $destination 'package-manifest.json') -Encoding UTF8

foreach ($package in $packages) {
    $megabytes = [math]::Round($package.Length / 1MB, 1)
    Write-Host ("{0}  {1} MB" -f $package.Name, $megabytes)
    # Play caps the compressed download of the base module at 200 MB.
    if ($package.Extension -eq '.aab' -and $package.Length -gt 200MB) { Write-Warning 'The bundle exceeds 200 MB: move content into a Play Asset Delivery pack before uploading.' }
}
Write-Host "ANDROID_PACKAGES_OK: $destination"
