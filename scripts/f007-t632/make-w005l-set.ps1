<#
.SYNOPSIS
Builds the W005-L checkpoint pair (the 12-machine producing factory used by T604 and T632) from the committed Save V3 fixture, exactly as
scripts/android-emulator-journey.ps1 Get-W005LSet does (same data SHA-256 check, manifest derived from the committed w003-s-shipped manifest).
.EXAMPLE
powershell -NoProfile -File scripts/f007-t632/make-w005l-set.ps1 -OutDir <dir>
#>
param([Parameter(Mandatory)] [string] $OutDir)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$expect = '7066eed15513d2bdeb2c349bfa98c2a3fdc500d6b179b997ed8fe92b954a70fd'
$data = [IO.File]::ReadAllBytes((Join-Path $root 'Assets/IdleFactory/Tests/EditMode/Fixtures/SaveV3/01-w005-l.json'))
$sha = [Security.Cryptography.SHA256]::Create()
$hash = ($sha.ComputeHash($data) | ForEach-Object { $_.ToString('x2') }) -join ''
if ($hash -ne $expect) { throw "01-w005-l.json is $hash, expected $expect" }
$manifest = [IO.File]::ReadAllBytes((Join-Path $root 'Assets/IdleFactory/Tests/EditMode/Fixtures/SaveV2/device/w003-s-shipped/run-checkpoint.manifest-a.bin'))
if ($manifest.Length -ne 163) { throw "manifest template has $($manifest.Length) bytes" }
$manifest[32] = 0x50
[Array]::Copy($sha.ComputeHash($data), 0, $manifest, 41, 32)
$payload = New-Object byte[] 131
[Array]::Copy($manifest, 0, $payload, 0, 131)
[Array]::Copy($sha.ComputeHash($payload), 0, $manifest, 131, 32)
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
[IO.File]::WriteAllBytes((Join-Path $OutDir 'run-checkpoint.data-a.json'), $data)
[IO.File]::WriteAllBytes((Join-Path $OutDir 'run-checkpoint.manifest-a.bin'), $manifest)
Write-Host "W005-L set written to $OutDir (data sha256 $hash)"
