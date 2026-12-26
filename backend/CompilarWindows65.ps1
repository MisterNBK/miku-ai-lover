<#
Compila os arquivos salvos em disco em uma cópia independente. O Editor
do projeto principal pode permanecer aberto. Requer licença local válida.
#>
param([string]$Editor = (Join-Path $env:ProgramFiles 'Unity\Hub\Editor\6000.5.11f1\Editor\Unity.exe'))
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$editorExe = (Resolve-Path -LiteralPath $Editor).Path
if ((Get-Item -LiteralPath $editorExe).VersionInfo.ProductVersion -notlike '6000.5.11*') {
    throw 'Informe o Unity 6000.5.11f1 para gerar a build validada.'
}
$builds = Join-Path $root 'Builds'
$folder = Join-Path $builds 'Conversa65R3'
$player = Join-Path $folder 'ai waifu.exe'
$copy = Join-Path $builds ('Projeto65-' + [guid]::NewGuid().ToString('N'))
$log = Join-Path $copy 'compilacao.log'
if (Get-Process -Name 'ai waifu' -ErrorAction SilentlyContinue) {
    throw 'Feche o player antes de compilar.'
}
New-Item -ItemType Directory -Path $copy | Out-Null
foreach ($dir in 'Assets','Packages','ProjectSettings') {
    Copy-Item -LiteralPath (Join-Path $root $dir) -Destination $copy -Recurse
}
Write-Output "Projeto isolado em $copy"
$argsUnity = "-batchmode -nographics -quit -accept-apiupdate -projectPath ""$copy"" -logFile ""$log"" -buildWindows64Player ""$player"""
$process = Start-Process -FilePath $editorExe -ArgumentList $argsUnity -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $player) -or
    !(Select-String -LiteralPath $log -Pattern 'Build completed with a result of .Succeeded.|Build Finished, Result: Success|Build succeeded' -Quiet)) {
    throw "Compilação não confirmada. Confira $log"
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'IniciarMiku.bat') -Destination $folder -Force
Write-Output "Player compilado em $player"
