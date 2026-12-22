# Builds Builds\egg.apk. Android build tools break on non-ASCII paths, so build in an ASCII-path copy.
$ErrorActionPreference = 'Stop'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
$work = 'C:\EggRescueBuild'
foreach ($d in 'Assets', 'Packages', 'ProjectSettings') { robocopy "$PSScriptRoot\$d" "$work\$d" /E /NJH /NJS /NFL /NDL | Out-Null }
# This PC checks HTTPS with its own certificate: let Gradle use the certificates Windows trusts.
$env:JAVA_TOOL_OPTIONS = '-Djavax.net.ssl.trustStoreType=Windows-ROOT -Djavax.net.ssl.trustStore=NONE'
$p = Start-Process $unity -Wait -PassThru -ArgumentList "-batchmode -quit -projectPath $work -buildTarget Android -executeMethod Builder.Apk -logFile $work\build.log"
if ($p.ExitCode -ne 0) { Get-Content "$work\build.log" -Tail 40; throw "Unity failed: $($p.ExitCode)" }
New-Item -ItemType Directory -Force "$PSScriptRoot\Builds" | Out-Null
Copy-Item "$work\Builds\egg.apk" "$PSScriptRoot\Builds\egg.apk"
Write-Host "OK: $PSScriptRoot\Builds\egg.apk"
