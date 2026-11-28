param([switch]$Test)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources = Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' | ForEach-Object FullName
$options = @('/nologo','/platform:anycpu','/optimize+','/debug-','/reference:System.dll','/reference:System.Core.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.Web.Extensions.dll','/reference:System.Net.Http.dll','/reference:System.Security.dll','/reference:System.IO.Compression.dll','/reference:System.IO.Compression.FileSystem.dll')
if($Test) {
    $out = Join-Path $root 'tests\WeatherTool.Tests.exe'
    & $compiler @options /target:exe /main:WeatherTool.Tests "/out:$out" @sources (Join-Path $root 'tests\Tests.cs')
} else {
    $out = Join-Path $root 'WeatherTool.updated.exe'
    & $compiler @options /target:winexe "/out:$out" "/win32manifest:$root\app.manifest" @sources
}
if($LASTEXITCODE -ne 0){ throw 'Compilation failed' }
Write-Output "Compiled: $out"
