@echo off
rem Gera o AbyssusControle.exe com o compilador que ja vem no Windows.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /target:winexe /out:AbyssusControle.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll Protocolo.cs Hid.cs Configuracao.cs Janela.cs Programa.cs
if errorlevel 1 (echo Deu erro. Copie o texto acima e mande na conversa.) else (echo Pronto! Abra o AbyssusControle.exe)
pause
