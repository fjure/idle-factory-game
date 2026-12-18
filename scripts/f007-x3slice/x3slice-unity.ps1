<#
.SYNOPSIS
F007-X3.1 vertical slice (SPIKE ONLY): runs one batch entry point of the slice builder in this checkout's Unity project.

.DESCRIPTION
-Method BuildX3Slice builds the DevTools scene Assets/IdleFactory/DevTools/SpikeX3/F007X3Slice.unity (and its generated materials and meshes);
-Method BuildX3SliceAndroid builds Builds/apk/F007-x3slice-dev-gles3.apk (GLES3, IL2CPP ARM64, development, profiler not auto-connected).
Writes the temporary Assets/csc.rsp (-define:IDLEFACTORY_DEV) that the define-constrained DevTools assemblies need and removes it (and its .meta)
afterwards, also on failure. Never commit csc.rsp. Run under the resource lease (unity,emulator; the Android build also kills the ADB server):
  powershell -NoProfile -File scripts/resource-lease.ps1 -Acquire -Resource unity,emulator -Owner x3-slice -Purpose "X3 slice build" -TtlMinutes 60
#>
[CmdletBinding()]
param(
    [ValidateSet('BuildX3Slice', 'BuildX3SliceAndroid')] [string] $Method = 'BuildX3Slice',
    [string] $UnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe',
    [string] $LogFile = '',
    [int] $TimeoutMinutes = 90
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$rsp = Join-Path $project 'Assets\csc.rsp'
if (Test-Path $rsp) { throw "Assets/csc.rsp already exists; remove it first (never commit it): $rsp" }
if (-not $LogFile) { $LogFile = Join-Path $project ("Logs\x3slice-" + $Method + ".log") }
New-Item -ItemType Directory -Force -Path (Split-Path $LogFile) | Out-Null
$target = if ($Method -eq 'BuildX3SliceAndroid') { 'android' } else { 'win64' }
[IO.File]::WriteAllText($rsp, "-define:IDLEFACTORY_DEV`n")
$code = 1
try {
    $unityArgs = @('-batchmode', '-projectPath', $project, '-buildTarget', $target, '-executeMethod', "IdleFactory.DevTools.SpikeD2.Editor.D2SpikeBuilder.$Method", '-logFile', $LogFile)
    $p = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -PassThru -WindowStyle Hidden
    $null = $p.Handle   # keeps the exit code readable after WaitForExit
    if (-not $p.WaitForExit($TimeoutMinutes * 60 * 1000)) {
        Stop-Process -Id $p.Id -Force
        throw "Unity did not finish within $TimeoutMinutes minutes (log: $LogFile)"
    }
    $code = $p.ExitCode
}
finally {
    Remove-Item -LiteralPath $rsp -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath ($rsp + '.meta') -Force -ErrorAction SilentlyContinue
}
$hits = Select-String -Path $LogFile -Pattern '\[X3Slice\]|\[D2Spike\] Android build|error CS|Exception' | Select-Object -First 40
$hits | ForEach-Object { $_.Line }
Write-Host "x3slice-unity: $Method exit=$code log=$LogFile"
exit $code
