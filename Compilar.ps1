$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler=Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $compiler /nologo /optimize+ /r:System.Runtime.Serialization.dll /target:winexe /out:DitadoGlobal.exe Guard.cs
if ($LASTEXITCODE -ne 0){throw "Erro de compilação."}
& $compiler /nologo /optimize+ /r:System.Runtime.Serialization.dll /target:exe /main:Tests /out:Testes.exe Guard.cs Tests.cs
if ($LASTEXITCODE -ne 0){throw "Erro de compilação dos testes."}
& .\Testes.exe
if ($LASTEXITCODE -ne 0){throw "Erro nos testes."}
