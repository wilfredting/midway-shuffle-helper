param([switch]$WindowTest)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'The .NET Framework 4.x x64 compiler is required.' }
$build = Join-Path $PSScriptRoot 'build'
$release = Join-Path $PSScriptRoot 'Release'
[IO.Directory]::CreateDirectory($build) | Out-Null
[IO.Directory]::CreateDirectory($release) | Out-Null
$source = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Source') -File -Filter '*.cs').FullName
$checks = Join-Path $build 'Checks.exe'
$icon = Join-Path $build 'app.ico'
$exe = Join-Path $build 'ShuffleMemory.exe'
$options = @('/nologo','/codepage:65001','/platform:x64','/unsafe','/optimize+','/warnaserror+',
             '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',
             '/r:System.Net.Http.dll','/r:System.IO.Compression.dll','/r:System.Runtime.Serialization.dll')
$tests = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Tests') -File -Filter '*.cs').FullName
& $compiler $options /target:exe "/out:$build\Previous.exe" (Join-Path $PSScriptRoot 'Tests\Fixtures\Previous.cs')
if ($LASTEXITCODE -ne 0) { throw 'Update fixture compilation failed.' }
& $compiler $options /target:exe /main:ShuffleMemory.Checks "/out:$checks" $source $tests
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
$testArgs = @()
if ($WindowTest) { $testArgs += '--windows' }
& $checks @testArgs
if ($LASTEXITCODE -ne 0) { throw 'Tests failed. No package was created.' }

& $compiler $options /target:winexe "/win32icon:$icon" "/out:$exe" $source
if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed.' }
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion
$zip = Join-Path $release "Shuffle-Memory-$version-win-x64.zip"
$files = @($exe,(Join-Path $PSScriptRoot 'README.md'),(Join-Path $PSScriptRoot 'LICENSE'))
Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $([IO.Path]::GetFileName($zip))" | Set-Content -LiteralPath "$zip.sha256" -Encoding ASCII
Write-Output "Built $zip"
Write-Output "SHA256  $hash"
