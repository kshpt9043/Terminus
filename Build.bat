@echo off
REM Terminus - Windows 빌드만 (결과: Builds\Windows\Terminus.exe, 로그: Logs\build.log)
REM 유니티 에디터가 이 프로젝트를 열고 있으면 빌드할 수 없음 -> 에디터 메뉴 Terminus/Build/Windows
call "%~dp0Run-Standalone.bat" buildonly
if errorlevel 1 exit /b 1
echo.
pause
