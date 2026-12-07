<#
.SYNOPSIS
    Builds the Windows executable for Dolly Manager, with optional
    Authenticode signing and checksum generation.

.DESCRIPTION
    Publishing options:
      -SelfContained      Bundle the .NET runtime (no installer needed). Default.
      -NoSingleFile       Emit a classic multi-file publish directory instead of
                          the default single-file executable.
      -ReadyToRun         AOT-compile for faster startup (lengthens build time).

    Secure packaging (-Sign):
      Requires a Windows code-signing certificate (OV/EV) and signtool
      (Windows SDK, auto-discovered). Provide the certificate by thumbprint:
        -Sign -CertificateThumbprint <thumbprint>
      or the store location used by signtool /sm (machine store).
      The binary is signed with SHA-256 and RFC3161-timestamped so signatures
      remain valid after certificate expiry. A SHA-512 checksum file is always
      written next to the output so users can verify integrity.

.EXAMPLE
    ./build-windows.ps1
    ./build-windows.ps1 -SelfContained:$false            # framework-dependent
    ./build-windows.ps1 -Sign -CertificateThumbprint 1AB2...
#>
[CmdletBinding()]
param(
    [switch]$SelfContained = $true,
    [switch]$NoSingleFile,
    [switch]$ReadyToRun,
    [switch]$Sign,
    [string]$CertificateThumbprint = $env:SIGN_CERT_THUMBPRINT,
    [string]$TimestampUrl = 'http://timestamp.digicert.com',
    [string]$Output = 'publish/win-x64'
)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '../..')

$proj = 'VRCDollyManager/VRCDollyManager.csproj'
$singleFile = -not $NoSingleFile

$publishArgs = @(
    'publish', $proj, '-c', 'Release', '-r', 'win-x64',
    '-o', $Output,
    "--self-contained:$SelfContained",
    "-p:PublishSingleFile=$singleFile",
    '-p:DebugType=none',
    '-p:IncludeNativeLibrariesForSelfExtract=true'
)
if ($ReadyToRun) { $publishArgs += '-p:PublishReadyToRun=true' }

Write-Host "dotnet $($publishArgs -join ' ')"
dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$exe = Join-Path (Resolve-Path $Output) 'VRCDollyManager.exe'
if (-not (Test-Path $exe)) { throw "Expected output not found: $exe" }

if ($Sign) {
    if (-not $CertificateThumbprint) {
        throw "Signing requested but no certificate thumbprint given (-CertificateThumbprint or SIGN_CERT_THUMBPRINT)."
    }
    $signtool = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if (-not $signtool) {
        $sdk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Filter 'signtool.exe' -Recurse -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -like '*x64*' } | Sort-Object FullName -Descending | Select-Object -First 1
        if (-not $sdk) { throw "signtool.exe not found; install the Windows 10/11 SDK." }
        $signtool = $sdk.FullName
    } else { $signtool = $signtool.Source }

    & $signtool sign /fd SHA256 /sha1 $CertificateThumbprint /tr $TimestampUrl /td SHA256 $exe
    if ($LASTEXITCODE -ne 0) { throw "signtool failed" }
    & $signtool verify /pa /v $exe
    if ($LASTEXITCODE -ne 0) { throw "Signature verification failed" }
    Write-Host "Signed and verified: $exe"
}

$hash = Get-FileHash -Algorithm SHA512 $exe
"$($hash.Hash)  VRCDollyManager.exe" | Set-Content "$exe.sha512" -Encoding ascii
Write-Host "SHA-512: $($hash.Hash)"
Write-Host "Checksum written: $exe.sha512"
