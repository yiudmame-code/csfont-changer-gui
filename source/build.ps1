# Build CS2FontChangerGUI.exe with the .NET Framework 4.x C# compiler.
# No Visual Studio / .NET SDK / network access required.

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "C# compiler not found: $csc (requires .NET Framework 4.x)"
}

$out = Join-Path $root 'CS2FontChangerGUI.exe'
$src = @(
    (Join-Path $root 'CS2FontChangerGui.cs'),
    (Join-Path $root 'Core.cs')
)
$refs = @(
    'System.dll',
    'System.Core.dll',
    'System.Drawing.dll',
    'System.Windows.Forms.dll',
    'System.IO.Compression.dll',
    'System.IO.Compression.FileSystem.dll'
) | ForEach-Object { '/reference:' + (Join-Path $fw $_) }

$manifest = Join-Path $root 'app.manifest'
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /out:$out `
    "/win32manifest:$manifest" @refs @src
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed (csc exit code $LASTEXITCODE)"
}
Write-Host "Built: $out"
