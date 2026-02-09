param(
  [ValidateSet("Release","Debug")]
  [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $PSScriptRoot "FreezeDuplicate.WinForms/FreezeDuplicate.WinForms.csproj"

dotnet build $proj -c $Configuration -p:Platform=x64
dotnet publish $proj -c $Configuration -p:Platform=x64 -r win-x64 --self-contained true /p:PublishSingleFile=true

Write-Host "Publish output:"
Write-Host "windows\FreezeDuplicate.WinForms\bin\$Configuration\net8.0-windows10.0.19041.0\win-x64\publish\"
