# Genera el zip portable de Desky para un release:
#   dist\Desky-<versión>-win-x64.zip
#     Desky\
#       Desky.exe        (autónomo: lleva .NET dentro, no hace falta instalar nada)
#       settings.json    (configuración por defecto)
#       Pieles\ReadMe.txt
#
# Uso:  .\publicar.ps1
# (la versión se lee de Desky\Desky.csproj)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

# UTF-8 sin BOM, igual en Windows PowerShell 5 y en PowerShell 7.
function Write-Text([Parameter(Position = 0)] [string]$Path, [Parameter(ValueFromPipeline)] [string]$Text) {
    process { [IO.File]::WriteAllText($Path, $Text.Replace("`r`n", "`n").Replace("`n", "`r`n") + "`r`n") }
}

$version = ([xml](Get-Content 'Desky\Desky.csproj')).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$name = "Desky-$version-win-x64"
$out = Join-Path $PSScriptRoot 'dist'
$folder = Join-Path $out "$name\Desky"
$zip = Join-Path $out "$name.zip"

if (Test-Path (Join-Path $out $name)) { Remove-Item (Join-Path $out $name) -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }

# nuget.org hace falta para descargar el runtime de .NET que va dentro del exe.
dotnet publish Desky\Desky.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -o $folder -nologo -v q `
    --source https://api.nuget.org/v3/index.json
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish falló' }

# Configuración por defecto (igual que la que crea Desky la primera vez).
@'
{
  "Language": "English",
  "Topmost": true,
  "Scale": 2,
  "Speed": 2.5,
  "Behavior": "Natural",
  "ShowBubbles": true,
  "HideInFullscreen": true,
  "Sleep": {
    "Enabled": false,
    "Start": "23:00:00",
    "End": "07:00:00",
    "Corner": "BottomRight"
  },
  "Pets": [
    {
      "Skin": "Naranja",
      "Name": "Desky",
      "Paused": false
    }
  ]
}
'@ | Write-Text (Join-Path $folder 'settings.json')

# Carpeta de pieles propias, con sus instrucciones (las mismas que escribe Desky en inglés).
New-Item -ItemType Directory (Join-Path $folder 'Pieles') -Force | Out-Null
@'
Desky custom skins
==================

Create one folder per skin here (its name is what you'll see in the menu)
and put 32x32 PNG files inside, named like the original sprites:
Eko_stand.png, MovDer1.png, Neko_dormido1.png, etc.

Any sprite you leave out is taken from the original orange cat.
To see a new skin, open Desky's menu again.
'@ | Write-Text (Join-Path $folder 'Pieles\ReadMe.txt')

Compress-Archive -Path $folder -DestinationPath $zip
"Listo: $zip ({0:N1} MB)" -f ((Get-Item $zip).Length / 1MB)
