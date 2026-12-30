@echo off
if defined SENSE_SERVE_LOBBY_CHECK (
    start "" /wait /D "%~dp0Game\Builds\Practice" "%~dp0Game\Builds\Practice\OnePan.exe" -crewLobby -checkLobby -batchmode -screen-fullscreen 0 -screen-width 1080 -screen-height 640 -logFile "%~dp0Game\Logs\Lobby-Check.log"
    exit /b
)
start "" /D "%~dp0Game\Builds\Practice" "%~dp0Game\Builds\Practice\OnePan.exe" -crewLobby -screen-fullscreen 0 -screen-width 1080 -screen-height 640
