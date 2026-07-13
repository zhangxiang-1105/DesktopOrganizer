Unicode true

!include "MUI2.nsh"

!ifndef PROJECT_ROOT
  !error "PROJECT_ROOT must be supplied to makensis.exe"
!endif

!ifndef OUTFILE
  !error "OUTFILE must be supplied to makensis.exe"
!endif

!define PRODUCT_NAME "Desktop Organizer"
!define PRODUCT_VERSION "1.2.0"
!define PRODUCT_REG_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Desktop Organizer"

Name "${PRODUCT_NAME} ${PRODUCT_VERSION}"
OutFile "${OUTFILE}"
InstallDir "$LOCALAPPDATA\DesktopOrganizer"
InstallDirRegKey HKCU "${PRODUCT_REG_KEY}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma

!define MUI_ABORTWARNING
!define MUI_WELCOMEFINISHPAGE_BITMAP "${PROJECT_ROOT}\install\installer-assets\welcome.bmp"
!define MUI_FINISHPAGE_RUN "$INSTDIR\DesktopOrganizer.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Launch Desktop Organizer"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"

Section "Install Desktop Organizer" SecMain
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /F /IM DesktopOrganizer.exe'
  SetOutPath "$INSTDIR"
  File "${PROJECT_ROOT}\DesktopOrganizer\bin\Release\DesktopOrganizer.exe"
  File "${PROJECT_ROOT}\DesktopOrganizer\bin\Release\DesktopOrganizer.Core.dll"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  CreateDirectory "$SMPROGRAMS\Desktop Organizer"
  CreateShortcut "$SMPROGRAMS\Desktop Organizer\Desktop Organizer.lnk" "$INSTDIR\DesktopOrganizer.exe" "" "$INSTDIR\DesktopOrganizer.exe" 0
  CreateShortcut "$SMPROGRAMS\Desktop Organizer\Uninstall Desktop Organizer.lnk" "$INSTDIR\Uninstall.exe" "" "$INSTDIR\DesktopOrganizer.exe" 0

  WriteRegStr HKCU "${PRODUCT_REG_KEY}" "DisplayName" "${PRODUCT_NAME}"
  WriteRegStr HKCU "${PRODUCT_REG_KEY}" "DisplayVersion" "${PRODUCT_VERSION}"
  WriteRegStr HKCU "${PRODUCT_REG_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${PRODUCT_REG_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${PRODUCT_REG_KEY}" "DisplayIcon" "$INSTDIR\DesktopOrganizer.exe,0"
  WriteRegDWORD HKCU "${PRODUCT_REG_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${PRODUCT_REG_KEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  nsExec::ExecToLog '"$SYSDIR\taskkill.exe" /F /IM DesktopOrganizer.exe'
  Delete "$SMPROGRAMS\Desktop Organizer\Desktop Organizer.lnk"
  Delete "$SMPROGRAMS\Desktop Organizer\Uninstall Desktop Organizer.lnk"
  RMDir "$SMPROGRAMS\Desktop Organizer"

  Delete "$INSTDIR\DesktopOrganizer.exe"
  Delete "$INSTDIR\DesktopOrganizer.Core.dll"
  Delete "$INSTDIR\Uninstall.exe"
  ; organizer.db is user data and is deliberately preserved.
  DeleteRegKey HKCU "${PRODUCT_REG_KEY}"
  RMDir "$INSTDIR"
SectionEnd
