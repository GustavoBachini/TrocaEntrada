# Instala o TrocaEntrada em %LOCALAPPDATA%\TrocaEntrada e faz ele iniciar com o Windows
$dest = Join-Path $env:LOCALAPPDATA "TrocaEntrada"
New-Item -ItemType Directory -Force $dest | Out-Null

# encerra qualquer instância já rodando
& (Join-Path $PSScriptRoot "TrocaEntrada.exe") --parar | Out-Null
Start-Sleep -Milliseconds 800

Copy-Item (Join-Path $PSScriptRoot "TrocaEntrada.exe") $dest -Force
if (-not (Test-Path (Join-Path $dest "TrocaEntrada.ini"))) { Copy-Item (Join-Path $PSScriptRoot "TrocaEntrada.ini") $dest }

# versão antiga usava atalho na pasta Inicializar; agora é o registro (dá pra ligar/desligar pelo menu)
$lnk = Join-Path ([Environment]::GetFolderPath("Startup")) "TrocaEntrada.lnk"
if (Test-Path $lnk) { Remove-Item $lnk -Force }
& (Join-Path $dest "TrocaEntrada.exe") --iniciar-com-windows | Out-Null

Start-Process (Join-Path $dest "TrocaEntrada.exe") -WorkingDirectory $dest
"Instalado em $dest - ícone na bandeja e início automático ativados."
