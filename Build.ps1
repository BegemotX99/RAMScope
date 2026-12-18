param([switch]$Test, [string]$Destination = "$PSScriptRoot\bin")
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$available = @(dotnet --list-sdks | Where-Object { $_ -match '^(\d+)\.\d+\.\d+ \[' -and [int]$Matches[1] -ge 8 })
if ($available.Count -eq 0) { throw 'Install .NET SDK 8 or newer (stable).' }
$sdk = $available[-1]
if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw 'Cannot determine SDK path.' }
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$null = New-Item -ItemType Directory -Path $Destination -Force
$sourceRoot = Join-Path $PSScriptRoot 'src'
$refs = @('mscorlib','System','System.Core','System.Xml','System.Xml.Linq','System.Drawing','System.Windows.Forms','System.Management','System.Net.Http','System.Web.Extensions')
$flags = @('/noconfig','/nologo','/nostdlib+','/langversion:7.3','/platform:x64','/optimize+','/deterministic+','/utf8output','/codepage:65001','/warn:4','/warnaserror+')
foreach ($r in $refs) { $flags += "/reference:$fx\$r.dll" }
$files = @('Language.cs','Strings.cs','Memory.cs','Diagnostics.cs','Import.cs','Boot.cs','Interface.cs','Review.cs','Program.cs','Modules.cs','Tracking.cs','LoadTest.cs','Updater.cs','Charts.cs','Tools.cs','Monitor.cs','Appearance.cs') | ForEach-Object { Join-Path $sourceRoot $_ }
& dotnet $csc @flags /target:winexe "/win32manifest:$sourceRoot\app.manifest" "/win32icon:$sourceRoot\RamScope.ico" "/out:$Destination\RamScope.exe" @files
if ($LASTEXITCODE) { throw 'Build failed' }
if ($Test) {
  & dotnet $csc @flags /target:exe /main:RamScope.Tests "/win32icon:$sourceRoot\RamScope.ico" "/out:$Destination\TestRamScope.exe" @files "$PSScriptRoot\tests\Tests.cs"
  if ($LASTEXITCODE) { throw 'Test build failed' }
  & "$Destination\TestRamScope.exe"
  if ($LASTEXITCODE) { throw 'Test failed' }
}
