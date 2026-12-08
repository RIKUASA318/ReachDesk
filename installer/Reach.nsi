Unicode true
RequestExecutionLevel user
!include "MUI2.nsh"
!include "FileFunc.nsh"
Name "Reach Remote"
OutFile "../../setup-output/ReachRemote-Setup.exe"
Icon "../branding/ReachLink.ico"
!define MUI_ICON "../branding/ReachLink.ico"
VIProductVersion "${REACH_VERSION}.0"
VIAddVersionKey "ProductName" "Reach Remote"
VIAddVersionKey "FileDescription" "Reach Remote Installer"
VIAddVersionKey "FileVersion" "${REACH_VERSION}"
VIAddVersionKey "LegalCopyright" "Reach Remote contributors"
SetCompressor /FINAL zlib
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "Japanese"
Var params
Var interactive
Function .onInit
  ${GetParameters} $params
  StrCpy $interactive 0
  ; Existing updaters, repair, uninstall and enterprise installs use the Burn CLI.
  StrCmp $params "" choose
  SetSilent silent
  Return
  choose:
  StrCpy $interactive 1
  System::Call 'kernel32::GetUserDefaultUILanguage() i.r0'
  IntOp $0 $0 & 0x3ff
  StrCpy $LANGUAGE ${LANG_ENGLISH}
  StrCmp $0 4 0 +2
  StrCpy $LANGUAGE ${LANG_SIMPCHINESE}
  StrCmp $0 17 0 +2
  StrCpy $LANGUAGE ${LANG_JAPANESE}
  !insertmacro MUI_LANGDLL_DISPLAY
FunctionEnd
Section
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  File "ReachEngine.exe"
  StrCmp $interactive 1 0 run
  StrCpy $params "/quiet /norestart"
  run:
  ClearErrors
  ExecWait '"$PLUGINSDIR\ReachEngine.exe" $params' $0
  IfErrors failed
  StrCmp $0 0 success
  StrCmp $0 3010 success
  Goto failedCode
  success:
  StrCmp $interactive 1 0 done
  StrCpy $1 "en"
  StrCmp $LANGUAGE ${LANG_SIMPCHINESE} 0 +2
  StrCpy $1 "zh-cn"
  StrCmp $LANGUAGE ${LANG_JAPANESE} 0 +2
  StrCpy $1 "ja"
  WriteRegStr HKCU "Software\ReachRemote" "PendingLanguage" "$1"
  done:
  SetErrorLevel $0
  Goto end
  failed:
  StrCpy $0 1
  failedCode:
  SetErrorLevel $0
  Abort
  end:
SectionEnd
