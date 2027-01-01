# Abyssus 1800 - Controle

Programa para Windows que ajusta o Razer Abyssus 1800 (USB `1532:0020`) sem o
Razer Synapse: DPI (100 a 1800), taxa de resposta (125/500/1000 Hz) e luz do logo.
Não instala driver e não precisa de administrador.

## Como usar

1. Feche o Razer Synapse, se estiver aberto.
2. Extraia o zip (botão direito, **Extrair tudo**) e abra o `ABRIR.bat`.
3. Escolha os ajustes e clique em **APLICAR**.

O `ABRIR.bat` monta o programa em `%LOCALAPPDATA%\AbyssusControle` com o compilador
que já vem no Windows e o abre. Se algo falhar, ele mostra o motivo.

Se o mouse não for encontrado, clique em **Diagnóstico** e envie o texto copiado.

## Ainda não faz

Trocar a função dos botões e macros.

## Testes (Linux, com mono)

    mcs -langversion:5 -r:System.Windows.Forms.dll -r:System.Drawing.dll -out:testes.exe Protocolo.cs Hid.cs Configuracao.cs Janela.cs testes/Testes.cs
    mono testes.exe

Os testes usam um mouse simulado. Os comandos seguem a documentação do projeto
[OpenRazer](https://github.com/openrazer/openrazer).
