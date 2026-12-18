param(
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "Cannot find the .NET Framework 4.x C# compiler: $csc"
}

$source = Join-Path $root 'src\Program.cs'
$manifest = Join-Path $root 'src\app.manifest'
$icon = Join-Path $root 'assets\app.ico'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$output = Join-Path $dist 'OpenSshToggle.exe'

$compilerArgs = @(
    '/nologo'
    '/codepage:65001'
    '/target:winexe'
    '/platform:anycpu'
    '/optimize+'
    '/debug-'
    '/nowarn:1591'
    ('/win32icon:' + $icon)
    ('/win32manifest:' + $manifest)
    '/reference:System.Windows.Forms.dll'
    '/reference:System.Drawing.dll'
    '/reference:System.ServiceProcess.dll'
    ('/out:' + $output)
    $source
)

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

$release = $output
if ($Destination) {
    $target = [System.IO.Path]::GetFullPath($Destination)
    if (-not [string]::Equals($target, [System.IO.Path]::GetFullPath($output), [System.StringComparison]::OrdinalIgnoreCase)) {
        $parent = Split-Path -Parent $target
        if ($parent) {
            New-Item -ItemType Directory -Force -Path $parent | Out-Null
        }
        Copy-Item -LiteralPath $output -Destination $target -Force
        $release = $target
    }
}

$item = Get-Item -LiteralPath $release
[pscustomobject]@{
    Output = $item.FullName
    Bytes = $item.Length
    SHA256 = (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
} | Format-List
