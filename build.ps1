param(
    [string]$OutDir = "dist",
    [switch]$SkipSelfTest
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Push-Location $root

try {
    $csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if (-not (Test-Path $csc)) {
        throw "Could not find .NET Framework 4.x compiler at $csc"
    }

    $distPath = Join-Path $root $OutDir
    New-Item -ItemType Directory -Force -Path $distPath | Out-Null
    $outExe = Join-Path $distPath "KeyFlow.exe"
    $manifest = Join-Path $root "app.manifest"
    $icon = Join-Path $root "assets\KeyFlow.ico"

    $sources = Get-ChildItem -Path (Join-Path $root "src") -Filter "*.cs" -Recurse |
        Sort-Object FullName |
        ForEach-Object { $_.FullName }

    if (-not $sources -or $sources.Count -eq 0) {
        throw "No C# source files found under src/"
    }

    Write-Host "[KeyFlow] Compiling $($sources.Count) source files with .NET Framework 4.x csc.exe..."
    $argsList = @(
        "/nologo",
        "/target:winexe",
        "/platform:x64",
        "/optimize+",
        "/warn:4",
        "/codepage:65001",
        "/win32manifest:$manifest",
        "/out:$outExe",
        "/r:System.dll",
        "/r:System.Core.dll",
        "/r:System.Drawing.dll",
        "/r:System.Windows.Forms.dll",
        "/r:System.Runtime.Serialization.dll"
    )
    if (Test-Path $icon) {
        $argsList += "/win32icon:$icon"
    }
    $argsList += $sources

    & $csc @argsList
    if ($LASTEXITCODE -ne 0) {
        throw "Compilation failed with exit code $LASTEXITCODE"
    }

    $fi = Get-Item $outExe
    Write-Host "[KeyFlow] Build succeeded: $($fi.FullName) ($([math]::Round($fi.Length / 1KB, 1)) KB)"

    if (-not $SkipSelfTest) {
        # Note: KeyFlow.exe has requireAdministrator in app.manifest; self-test can be run directly when elevated
        # or compiled without manifest for headless CI verification via build-selftest mode.
        Write-Host "[KeyFlow] Running headless unit self-test..."
        $testExe = Join-Path $env:TEMP "KeyFlow.SelfTest.exe"
        $testArgs = @(
            "/nologo",
            "/target:exe",
            "/platform:x64",
            "/optimize+",
            "/codepage:65001",
            "/nowin32manifest",
            "/out:$testExe",
            "/r:System.dll",
            "/r:System.Core.dll",
            "/r:System.Drawing.dll",
            "/r:System.Windows.Forms.dll",
            "/r:System.Runtime.Serialization.dll"
        ) + $sources

        & $csc @testArgs
        if ($LASTEXITCODE -ne 0) {
            throw "Self-test build failed with exit code $LASTEXITCODE"
        }

        & $testExe --selftest
        $testCode = $LASTEXITCODE
        Remove-Item $testExe -Force -ErrorAction SilentlyContinue
        if ($testCode -ne 0) {
            throw "Self-test failed with exit code $testCode"
        }
        Write-Host "[KeyFlow] Self-test PASSED!"
    }
}
finally {
    Pop-Location
}
