Unicode true
RequestExecutionLevel user
!include "MUI2.nsh"
!include "FileFunc.nsh"
Name "ReachDesk"
OutFile "../../setup-output/ReachDesk.exe"
InstallDir "$PROGRAMFILES64\ReachRemote"
BrandingText "ReachDesk"
ManifestDPIAware true
Icon "../branding/ReachLink.ico"
!define MUI_ICON "../branding/ReachLink.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "..\branding\SetupSidebar.bmp"
VIProductVersion "${REACH_VERSION}.0"
VIAddVersionKey "ProductName" "ReachDesk"
VIAddVersionKey "FileDescription" "ReachDesk Installer"
VIAddVersionKey "FileVersion" "${REACH_VERSION}"
VIAddVersionKey "LegalCopyright" "ReachDesk contributors"
SetCompressor /FINAL zlib
!insertmacro MUI_PAGE_WELCOME
!define MUI_PAGE_CUSTOMFUNCTION_PRE MaybeChooseFolder
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE CheckFolder
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "Japanese"
LangString BadFolder ${LANG_ENGLISH} "Choose a new or empty folder on a local NTFS drive, such as D:\ReachRemote. Use a location where only administrators can change program files."
LangString BadFolder ${LANG_SIMPCHINESE} "请选择本机 NTFS 硬盘上的新文件夹或空文件夹，例如 D:\ReachRemote。请使用仅管理员能更改程序文件的位置。"
LangString BadFolder ${LANG_JAPANESE} "ローカルの NTFS ドライブ上の、新しいフォルダーまたは空のフォルダーを選んでください（例 D:\ReachRemote）。プログラムファイルを管理者だけが変更できる場所を使用してください。"
Var existing
Var sameVersion
Var params
Var interactive
Function .onInit
  SetRegView 64
  ReadRegStr $1 HKLM "Software\ReachRemote\InstallState\ReachRemote" "SetupLanguage"
  System::Call 'kernel32::GetUserDefaultUILanguage() i.r0'
  IntOp $0 $0 & 0x3ff
  StrCpy $LANGUAGE ${LANG_ENGLISH}
  StrCmp $0 4 0 +2
  StrCpy $LANGUAGE ${LANG_SIMPCHINESE}
  StrCmp $0 17 0 +2
  StrCpy $LANGUAGE ${LANG_JAPANESE}
  StrCmp $1 "en" 0 +2
  StrCpy $LANGUAGE ${LANG_ENGLISH}
  StrCmp $1 "zh-cn" 0 +2
  StrCpy $LANGUAGE ${LANG_SIMPCHINESE}
  StrCmp $1 "ja" 0 +2
  StrCpy $LANGUAGE ${LANG_JAPANESE}
  ${GetParameters} $params
  StrCpy $interactive 0
  ; Existing updaters, repair, uninstall and enterprise installs use the Burn CLI.
  StrCmp $params "" choose
  SetSilent silent
  Return
  choose:
  StrCpy $interactive 1
  SetRegView 64
  ReadRegStr $existing HKLM "Software\ReachRemote\InstallState\ReachRemote" "InstallLocation"
  StrCmp $existing "" locale
  IfFileExists "$existing\ReachRemote.exe" 0 locale
  GetFullPathName $INSTDIR "$existing"
  ${GetFileVersion} "$INSTDIR\ReachRemote.exe" $0
  StrLen $1 "${REACH_VERSION}."
  StrCpy $0 $0 $1
  StrCmp $0 "${REACH_VERSION}." 0 locale
  StrCpy $sameVersion 1
  locale:
  !insertmacro MUI_LANGDLL_DISPLAY
FunctionEnd
Function MaybeChooseFolder
  ; Burn maintenance for the same version cannot relocate files.
  StrCmp $sameVersion 1 0 +2
  Abort
FunctionEnd
Function CheckFolder
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  File "ReachFolder.exe"
  ClearErrors
  ExecWait '"$PLUGINSDIR\ReachFolder.exe" check "$INSTDIR\."' $0
  IfErrors invalid
  StrCmp $0 0 valid
  invalid:
  MessageBox MB_ICONEXCLAMATION|MB_OK "$(BadFolder)"
  Abort
  valid:
FunctionEnd
Section
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  File "ReachRemote-x64.msi"
  StrCmp $LANGUAGE ${LANG_SIMPCHINESE} chinese_engine
  StrCmp $LANGUAGE ${LANG_JAPANESE} japanese_engine
  File /oname=ReachEngine.exe "ReachEngine-en.exe"
  Goto engine_ready
  chinese_engine:
  File /oname=ReachEngine.exe "ReachEngine-zh-cn.exe"
  Goto engine_ready
  japanese_engine:
  File /oname=ReachEngine.exe "ReachEngine-ja.exe"
  engine_ready:
  StrCmp $interactive 1 0 run
  StrCpy $params "/quiet /norestart"
  StrCmp $sameVersion 1 run
  StrCpy $1 $INSTDIR 1 -1
  StrCmp $1 "\" 0 +2
  StrCpy $INSTDIR $INSTDIR -1
  StrCpy $params '$params "ReachInstallFolder=$INSTDIR"'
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
