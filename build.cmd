@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%NET%\csc.exe" set "NET=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%NET%\csc.exe" (echo Missing Microsoft .NET Framework 4.x compiler & exit /b 1)
set "SHARED=src\Clip.cs src\MathParser.cs src\Markdown.cs src\Source.cs src\Wire.cs"
set "OPT=/nologo /codepage:65001 /optimize+ /r:System.Web.Extensions.dll"
"%NET%\csc.exe" %OPT% /target:exe /out:Test.exe tests\Tests.cs %SHARED% || exit /b 1
Test.exe || exit /b 1
"%NET%\csc.exe" %OPT% /target:exe /out:Probe.exe src\Probe.cs %SHARED% || exit /b 1
set "WPF=/r:%NET%\WPF\UIAutomationClient.dll /r:%NET%\WPF\UIAutomationTypes.dll /r:%NET%\WPF\WindowsBase.dll"
"%NET%\csc.exe" %OPT% %WPF% /resource:icons\NotionMathPaste.ico,NotionMathPaste.ico /target:exe /out:ReceiverTest.exe src\Paste.cs src\Transport.cs %SHARED% || exit /b 1
"%NET%\csc.exe" %OPT% %WPF% /resource:icons\NotionMathPaste.ico,NotionMathPaste.ico /target:winexe /win32icon:icons\NotionMathPaste.ico /out:NotionMathPaste.exe src\Paste.cs src\Transport.cs %SHARED% || exit /b 1
echo Built NotionMathPaste.exe
popd
endlocal
