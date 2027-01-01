@echo off
rem Monta o programa com o compilador que ja vem no Windows, abre e confere se abriu.
setlocal
title Abyssus 1800
cd /d "%~dp0"
set "DEST=%LOCALAPPDATA%\AbyssusControle"
set "EXE=%DEST%\AbyssusControle.exe"
set "LOG=%DEST%\registro.txt"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "Janela.cs" goto naoextraiu
if not exist "%DEST%" mkdir "%DEST%"
tasklist /fi "imagename eq AbyssusControle.exe" | find /i "AbyssusControle" >nul
if not errorlevel 1 goto jaaberto

echo Montando o programa, aguarde...
del "%DEST%\erro.txt" 2>nul
ver > "%LOG%"
"%CSC%" /nologo /codepage:65001 /target:winexe "/out:%EXE%" /r:System.Windows.Forms.dll /r:System.Drawing.dll Protocolo.cs Hid.cs Configuracao.cs Janela.cs Programa.cs >> "%LOG%" 2>&1
if errorlevel 1 goto falhou

echo Abrindo...
start "" "%EXE%"
ping -n 6 127.0.0.1 >nul
tasklist /fi "imagename eq AbyssusControle.exe" | find /i "AbyssusControle" >nul
if errorlevel 1 goto falhou
echo.
echo PRONTO! O programa esta aberto. Procure a janela preta e verde.
pause
exit /b 0

:naoextraiu
echo.
echo Este arquivo foi aberto de dentro do ZIP.
echo Feche, clique no ZIP com o botao direito, escolha "Extrair tudo"
echo e abra o ABRIR.bat da pasta extraida.
pause
exit /b 1

:jaaberto
echo.
echo O programa ja esta aberto. Procure a janela na barra de tarefas.
pause
exit /b 0

:falhou
echo O programa nao ficou aberto. >> "%LOG%"
if exist "%DEST%\erro.txt" type "%DEST%\erro.txt" >> "%LOG%"
echo.
echo NAO ABRIU. Copie o texto abaixo e cole na conversa:
echo ------------------------------------------------
type "%LOG%"
echo ------------------------------------------------
pause
exit /b 1
