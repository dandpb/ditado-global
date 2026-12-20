$ErrorActionPreference='Stop'
$folder=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\DitadoGlobal'
$app=Join-Path $folder 'DitadoGlobal.exe'
$shortcut=Join-Path ([Environment]::GetFolderPath('Startup')) 'Recuperar ditado global.lnk'
$source=Join-Path $PSScriptRoot 'DitadoGlobal.exe'
if (-not (Test-Path -LiteralPath $source)) {throw 'Execute Compilar.ps1 primeiro.'}
if (-not (Test-Path -LiteralPath $folder)) {New-Item -ItemType Directory -Path $folder | Out-Null}
if ((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Pasta redirecionada.'}
$shell=New-Object -ComObject WScript.Shell
$link=$shell.CreateShortcut($shortcut)
if ((Test-Path -LiteralPath $shortcut) -and ($link.TargetPath -ne $app -or $link.Arguments)) {throw 'Atalho existente diferente.'}
if (-not (Test-Path -LiteralPath $app)) {[IO.File]::Copy($source,$app,$false)}
if ((Get-FileHash -LiteralPath $app).Hash -ne (Get-FileHash -LiteralPath $source).Hash){throw 'Executável diferente. Confira a instalação existente.'}
$link.TargetPath=$app
$link.WorkingDirectory=$folder
$link.Description='Recupera registros antigos do ditado global do ChatGPT quando o processo termina.'
$link.Save()
if (($shell.CreateShortcut($shortcut)).TargetPath -ne $app) {throw 'Erro no atalho.'}
Start-Process -FilePath $app -WorkingDirectory $folder -WindowStyle Hidden
Start-Sleep -Milliseconds 1200
$live=@(Get-Process -Name DitadoGlobal -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $app})
if($live.Count -ne 1){throw 'Verifique o processo de recuperação.'}
$live | Select-Object Id,Path,StartTime
