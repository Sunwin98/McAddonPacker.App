#define AppName "MCAddon Packer"
#define AppVersion "0.1.0"
#define AppPublisher "MCAddon Packer"
#define AppExeName "McAddonPacker.exe"

[Setup]
AppId={{F9E9EAE0-0F20-4A58-A0A9-684EAC9A0D86}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\McAddonPacker
DefaultGroupName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
Compression=lzma
SolidCompression=yes
WizardStyle=modern
OutputDir=.
OutputBaseFilename=McAddonPacker-Setup

[Files]
Source: "..\src\McAddonPacker.App\bin\Release\net9.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"

[Registry]
Root: HKCR; Subkey: "Directory\shell\McAddonPack"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Pack as .mcaddon"; Flags: uninsdeletekey
Root: HKCR; Subkey: "Directory\shell\McAddonPack"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#AppExeName},0"; Flags: uninsdeletevalue
Root: HKCR; Subkey: "Directory\shell\McAddonPack"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"; Flags: uninsdeletevalue
Root: HKCR; Subkey: "Directory\shell\McAddonPack\command"; ValueType: string; ValueData: """{app}\{#AppExeName}"" ""%1"""; Flags: uninsdeletekey
Root: HKCR; Subkey: "Folder\shell\McAddonPack"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Pack as .mcaddon"; Flags: uninsdeletekey
Root: HKCR; Subkey: "Folder\shell\McAddonPack"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#AppExeName},0"; Flags: uninsdeletevalue
Root: HKCR; Subkey: "Folder\shell\McAddonPack"; ValueType: string; ValueName: "MultiSelectModel"; ValueData: "Player"; Flags: uninsdeletevalue
Root: HKCR; Subkey: "Folder\shell\McAddonPack\command"; ValueType: string; ValueData: """{app}\{#AppExeName}"" ""%1"""; Flags: uninsdeletekey