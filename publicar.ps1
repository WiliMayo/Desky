# Genera el exe de Desky para un release:
#   dist\Desky-<versión>-win-x64.exe
# Autónomo (lleva .NET dentro) y de un solo archivo: no hace falta instalar ni descomprimir nada.
# Desky guarda sus ajustes y pieles propias en %AppData%\Desky, así que el exe no necesita nada a su lado.
#
# Uso:  .\publicar.ps1
# (la versión se lee de Desky\Desky.csproj)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = ([xml](Get-Content 'Desky\Desky.csproj')).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$name = "Desky-$version-win-x64"
$out = Join-Path $PSScriptRoot 'dist'
$build = Join-Path $out "$name-publish"
$exe = Join-Path $out "$name.exe"

if (Test-Path $build) { Remove-Item $build -Recurse -Force }
if (Test-Path $exe) { Remove-Item $exe -Force }

# nuget.org hace falta para descargar el runtime de .NET que va dentro del exe.
dotnet publish Desky\Desky.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -o $build -nologo -v q `
    --source https://api.nuget.org/v3/index.json
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish falló' }

$files = @(Get-ChildItem $build -File)
if ($files.Count -ne 1 -or $files[0].Name -ne 'Desky.exe') { throw "La publicación dejó más archivos que Desky.exe: $($files.Name -join ', ')" }
Move-Item $files[0].FullName $exe
Remove-Item $build -Recurse -Force
"Listo: $exe ({0:N1} MB)" -f ((Get-Item $exe).Length / 1MB)
