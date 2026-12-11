<img src="icone-previa.png" width="72" align="right" alt="ícone">

# TrocaEntrada

Troca a entrada do monitor (DisplayPort / HDMI 1 / HDMI 2…) por **atalho de teclado** ou pelo **ícone na bandeja** do Windows — sem precisar apertar os botões do monitor.

- **Ctrl+Alt+→** próxima entrada · **Ctrl+Alt+←** entrada anterior
- Menu no ícone da bandeja: escolher a entrada, *Iniciar com o Windows*, editar configurações, sair
- Bizarramente leve: ~29 KB, ~3 MB de RAM, Win32 puro (sem WinForms, sem dependências)

Funciona com qualquer monitor que suporte **DDC/CI** (código VCP `0x60`). Testado num Acer VG240Y S.

## Instalar

1. Ative **DDC/CI** no menu (OSD) do monitor — em muitos modelos vem desligado.
2. Baixe o `.zip` em [Releases](../../releases), extraia e rode `instalar.ps1`:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\instalar.ps1
   ```
   Ele copia o programa para `%LOCALAPPDATA%\TrocaEntrada`, ativa o início com o Windows e abre o ícone na bandeja.

## Configurar

Edite `TrocaEntrada.ini` (pelo menu do ícone → *Editar configurações…*) e depois *Recarregar configurações*.

| Chave | Exemplo | O que faz |
|---|---|---|
| `monitor` | `ACR0750` | Parte do ID do monitor a controlar. Vazio = todos |
| `entradas` | `0F,11,12` | Entradas do ciclo, em hexadecimal |
| `nomes` | `DisplayPort (PC),HDMI 1,HDMI 2` | Nomes mostrados no menu |
| `proxima` / `anterior` | `Ctrl+Alt+Right` | Atalhos do ciclo |
| `direto.11` | `Ctrl+Alt+2` | Atalho que vai direto para uma entrada |

Valores comuns de entrada: `0F` DisplayPort · `10` DisplayPort 2 · `11` HDMI 1 · `12` HDMI 2 · `1B` USB-C.
Para ver o ID do monitor e as entradas que ele anuncia:

```powershell
TrocaEntrada.exe --listar
```

## Linha de comando

```
TrocaEntrada.exe                      fica na bandeja escutando os atalhos
TrocaEntrada.exe --listar             mostra monitores, entrada atual e entradas suportadas
TrocaEntrada.exe --set 11             troca para a entrada 0x11 e sai
TrocaEntrada.exe --parar              encerra a instância que está rodando
TrocaEntrada.exe --iniciar-com-windows
```

## Compilar

Não precisa instalar nada — usa o compilador C# que já vem no Windows (.NET Framework 4):

```powershell
.\gerar-icone.ps1   # opcional: regera icone.ico
.\build.ps1         # gera TrocaEntrada.exe
```

## Observações

- Alguns monitores (o Acer testado, por exemplo) continuam informando a entrada antiga depois da troca. Por isso o ciclo segue a última entrada que o próprio programa mandou; se você trocar pelos botões do monitor, o atalho pode pular uma entrada na próxima vez.
- Se o monitor "desconectar" do PC ao mudar para HDMI, o atalho consegue ir para o HDMI mas não voltar — aí use o botão do monitor ou um atalho `direto.`.
- TVs geralmente não suportam DDC/CI.

## Desinstalar

Ícone → desmarque *Iniciar com o Windows* → *Sair*, e apague `%LOCALAPPDATA%\TrocaEntrada`.
