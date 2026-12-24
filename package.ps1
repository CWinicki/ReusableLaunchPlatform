# Builds the mod and zips it for release: dist/ReusableLaunchPlatform-<version>.zip
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$mod = Join-Path $root 'GameData\ReusableLaunchPlatform'

dotnet test (Join-Path $root 'tests\ReusableLaunchPlatform.Tests') --nologo
if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
dotnet build (Join-Path $root 'src\ReusableLaunchPlatform') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$version = (Get-Content (Join-Path $mod 'ReusableLaunchPlatform.version') -Raw | ConvertFrom-Json).VERSION
$name = "ReusableLaunchPlatform-$($version.MAJOR).$($version.MINOR).$($version.PATCH)"
$stage = Join-Path $root "dist\stage"
$target = Join-Path $stage 'GameData\ReusableLaunchPlatform'

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force (Join-Path $target 'Plugins') | Out-Null
Copy-Item (Join-Path $mod 'Parts') $target -Recurse
Copy-Item (Join-Path $mod 'Textures') $target -Recurse
Copy-Item (Join-Path $mod 'Plugins\ReusableLaunchPlatform.dll') (Join-Path $target 'Plugins')
Copy-Item (Join-Path $mod 'Settings.cfg'), (Join-Path $mod 'ReusableLaunchPlatform.version') $target
Copy-Item (Join-Path $root 'LICENSE'), (Join-Path $root 'README.md'), (Join-Path $root 'CHANGELOG.md') $target

$zip = Join-Path $root "dist\$name.zip"
if (Test-Path $zip) { Remove-Item $zip }
# tar writes forward slashes in entry names; Compress-Archive in Windows PowerShell does not.
& "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $stage GameData
if ($LASTEXITCODE -ne 0) { throw 'Zipping failed.' }
Remove-Item $stage -Recurse -Force
Write-Host "Created $zip"
