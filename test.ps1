$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "Cannot find the .NET Framework 4.x C# compiler: $csc"
}

Write-Output '== Build release executable =='
& (Join-Path $root 'build.ps1')

$testDir = Join-Path $env:TEMP ('OpenSshToggle-smoke-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $testDir | Out-Null
$testExe = Join-Path $testDir 'SmokeTests.exe'
try {
    Write-Output '== Compile and run safe smoke tests =='
    $compilerArgs = @(
        '/nologo'
        '/codepage:65001'
        '/target:exe'
        '/platform:anycpu'
        '/optimize+'
        '/debug-'
        '/main:OpenSshToggle.SmokeTests'
        '/reference:System.dll'
        '/reference:System.Drawing.dll'
        '/reference:System.Windows.Forms.dll'
        '/reference:System.ServiceProcess.dll'
        ('/out:' + $testExe)
        (Join-Path $root 'src\Program.cs')
        (Join-Path $root 'tools\SmokeTests.cs')
    )
    & $csc @compilerArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Smoke test compilation failed with exit code $LASTEXITCODE"
    }
    & $testExe
    $testExit = $LASTEXITCODE
    if ($testExit -ne 0) {
        throw "Smoke tests failed with exit code $testExit"
    }
    Write-Output 'All smoke tests passed.'
}
finally {
    if (Test-Path -LiteralPath $testDir) {
        Remove-Item -LiteralPath $testDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
