$ErrorActionPreference='Stop'
$folder=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\DitadoGlobal'
$app=Join-Path $folder 'DitadoGlobal.exe'
$shortcut=Join-Path ([Environment]::GetFolderPath('Startup')) 'Recuperar ditado global.lnk'
if(Test-Path -LiteralPath $shortcut){
    $shell=New-Object -ComObject WScript.Shell
    if (($shell.CreateShortcut($shortcut)).TargetPath -ne $app){throw 'Atalho diferente. Nada foi alterado.'}
    Remove-Item -LiteralPath $shortcut
}
Get-Process -Name DitadoGlobal -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $app} | ForEach-Object {
    Stop-Process -InputObject $_ -ErrorAction Stop
    [void]$_.WaitForExit(4000)
}
'Recuperação automática desativada. Os arquivos locais e os registros foram preservados.'
