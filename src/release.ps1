# Istifade: release.ps1 -Notes "Nə dəyişdi"   (versiya App.cs-de artirilmis olmalidir)
param([Parameter(Mandatory = $true)][string]$Notes)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
& "$PSScriptRoot\build.ps1"
$version = [Reflection.AssemblyName]::GetAssemblyName("$root\DiskTemizle.exe").Version.ToString(3)
$hash = (Get-FileHash "$root\DiskTemizle.exe" -Algorithm SHA256).Hash
[IO.File]::WriteAllText("$root\version.txt", "$version`n$hash`n$Notes`n", (New-Object Text.UTF8Encoding($false)))
git -C $root add -A
git -C $root commit -m "v$version`: $Notes"
git -C $root push -u origin main