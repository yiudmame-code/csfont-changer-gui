# Compile and run the headless core self-test.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
$testDir = Join-Path $root 'tests'
$exe = Join-Path $testDir 'selftest.exe'
$result = Join-Path $testDir 'selftest-result.txt'

$refs = @(
    'System.dll',
    'System.Core.dll',
    'System.IO.Compression.dll',
    'System.IO.Compression.FileSystem.dll'
) | ForEach-Object { '/reference:' + (Join-Path $fw $_) }

& $csc /nologo /target:exe /platform:anycpu /out:$exe @refs `
    (Join-Path $root 'Core.cs') (Join-Path $testDir 'SelfTest.cs')
if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed (csc exit code $LASTEXITCODE)"
}

& $exe $result
$code = $LASTEXITCODE
Write-Host "Self-test result file: $result"
exit $code
