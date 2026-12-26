<#
Teste local e interativo do player, sem iniciar o backend nem o microfone.
Execute sem outra Miku aberta. Cada rodada conta como uma sessão normal.
WM_CLOSE cobre o fechamento da janela. Alt+F4 e Sair exigem teste na interface.
#>
param(
    [string]$Player = (Join-Path $PSScriptRoot '..\Builds\Conversa65R3\ai waifu.exe'),
    [ValidateRange(1, 10)][int]$Rodadas = 3
)
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Player).Path
if (Get-Process -Name 'ai waifu' -ErrorAction SilentlyContinue) {
    throw 'Feche a instância existente antes de testar.'
}

for ($n = 1; $n -le $Rodadas; $n++) {
    $info = [System.Diagnostics.ProcessStartInfo]::new()
    $info.FileName = $exe
    $info.WorkingDirectory = Split-Path -Parent $exe
    $info.Arguments = '-force-d3d11 -force-d3d11-bitblt-model'
    $info.UseShellExecute = $false
    $playerProcess = [System.Diagnostics.Process]::Start($info)
    try {
        $timer = [System.Diagnostics.Stopwatch]::StartNew()
        while (!$playerProcess.HasExited -and $playerProcess.MainWindowHandle -eq 0 -and
               $timer.Elapsed.TotalSeconds -lt 30) {
            Start-Sleep -Milliseconds 250
            $playerProcess.Refresh()
        }
        Start-Sleep -Seconds 6
        $playerProcess.Refresh()
        if ($playerProcess.HasExited -or !$playerProcess.CloseMainWindow()) {
            throw "Não foi possível solicitar o fechamento na rodada $n."
        }
        if (!$playerProcess.WaitForExit(20000)) {
            throw "Tempo esgotado. O processo $($playerProcess.Id) foi mantido para diagnóstico."
        }
        $code = $playerProcess.ExitCode
        Write-Output ('Rodada {0}, PID {1}, saída 0x{2:X8}' -f $n, $playerProcess.Id, $code)
        if ($code -ne 0) { throw 'Falha nativa ou saída anormal do player.' }
    }
    finally { $playerProcess.Dispose() }
}
