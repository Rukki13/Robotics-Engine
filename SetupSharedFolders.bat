@echo off
cd /d "%~dp0"

if exist "trubase_ui\Assets\Shared" rmdir "trubase_ui\Assets\Shared"
mklink /J "trubase_ui\Assets\Shared" Shared

if exist "trubase_robot\Assets\Shared" rmdir "trubase_robot\Assets\Shared"
mklink /J "trubase_robot\Assets\Shared" Shared

pause
