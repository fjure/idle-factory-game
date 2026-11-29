param([string]$Variant)
$wt = (Get-Location).Path
$out = Join-Path $wt "test-results\android\t614\apks\$Variant.apk"
$log = Join-Path $wt "test-results\android\t614\build-$Variant.log"
New-Item -ItemType Directory -Force (Split-Path $out), (Split-Path $log) | Out-Null
$p = Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe' -ArgumentList @('-batchmode','-nographics','-projectPath',$wt,'-buildTarget','Android','-executeMethod','T614Build.Build','-t614Variant',$Variant,'-buildOutput',$out,'-logFile',$log) -Wait -PassThru
"exit $($p.ExitCode)"
