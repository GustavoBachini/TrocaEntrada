# Compila com o compilador C# que já vem no Windows (.NET Framework 4)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /optimize+ /win32icon:"$PSScriptRoot\icone.ico" /out:"$PSScriptRoot\TrocaEntrada.exe" "$PSScriptRoot\TrocaEntrada.cs"
