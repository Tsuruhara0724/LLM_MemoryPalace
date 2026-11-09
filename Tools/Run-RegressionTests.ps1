[CmdletBinding()]
param(
    [string]$UnityPath,
    [string]$PythonPath,
    [switch]$PythonOnly,
    [ValidateRange(1, 120)][int]$TimeoutMinutes = 20
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$runDirectory = Join-Path $projectRoot ('.utmp\regression-runs\' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null
$failed = $false
$originalTemp = $env:TEMP
$originalTmp = $env:TMP

try {
    # Keep synthetic test output within the project, including in restricted environments.
    $env:TEMP = $runDirectory
    $env:TMP = $runDirectory
    if (-not $PythonPath) {
        $candidates = @(Get-Command python3.12,python3,python -All -CommandType Application -ErrorAction SilentlyContinue |
            Where-Object { $_.Source -notlike '*\Microsoft\WindowsApps\*' })
        if ($candidates.Count -eq 0) { throw 'Python 3.10+ was not found. Pass -PythonPath C:\path\to\python.exe.' }
        $PythonPath = $candidates[0].Source
    }
    Write-Host 'Running delayed-test regressions...'
    $pythonOut = Join-Path $runDirectory 'python.stdout.log'
    $pythonErr = Join-Path $runDirectory 'python.stderr.log'
    $testsDirectory = Join-Path $projectRoot 'Tools\DelayedTestWeb\tests'
    $pythonRun = Start-Process -FilePath $PythonPath -ArgumentList @('-m', 'unittest', 'discover', '-s', ('"' + $testsDirectory + '"'), '-p', 'test_*.py', '-v') `
        -WorkingDirectory $projectRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput $pythonOut -RedirectStandardError $pythonErr
    if (-not $pythonRun.WaitForExit($TimeoutMinutes * 60000)) {
        $pythonRun.Kill()
        throw "Python tests timed out. Logs: $runDirectory"
    }
    $pythonRun.WaitForExit()
    Get-Content -LiteralPath $pythonOut,$pythonErr | Write-Host
    if ($pythonRun.ExitCode -ne 0) { $failed = $true; Write-Host "Python tests FAILED (exit $($pythonRun.ExitCode))." }

    if (-not $PythonOnly) {
        $versionFile = Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt'
        $version = (Select-String -LiteralPath $versionFile -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
        if (-not $UnityPath) {
            $UnityPath = Join-Path ${env:ProgramFiles} "Unity\Hub\Editor\$version\Editor\Unity.exe"
        }
        if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
            throw "Unity $version was not found. Pass -UnityPath C:\path\to\Unity.exe."
        }
        $lockFile = Join-Path $projectRoot 'Temp\UnityLockfile'
        if (Test-Path -LiteralPath $lockFile) {
            try {
                $lockProbe = [System.IO.File]::Open($lockFile, 'Open', 'Read', 'None')
                $lockProbe.Dispose()
            } catch {
                throw 'This Unity project is open. Close its Editor before batch testing, or run Tools > Memory Palace > Run Project Checks inside the Editor. Python tests already ran.'
            }
        }
        $unityLog = Join-Path $runDirectory 'unity.log'
        Write-Host "Running Unity $version offline checks..."
        $unityRun = Start-Process -FilePath $UnityPath -ArgumentList @('-batchmode', '-nographics', '-projectPath', ('"' + $projectRoot + '"'),
            '-executeMethod', 'MemPalaceLLM.Editor.ProjectQualityChecks.RunBatch', '-logFile', ('"' + $unityLog + '"')) `
            -WorkingDirectory $projectRoot -WindowStyle Hidden -PassThru
        if (-not $unityRun.WaitForExit($TimeoutMinutes * 60000)) {
            $unityRun.Kill()
            throw "Unity checks timed out. Logs: $unityLog"
        }
        $unityRun.WaitForExit()
        # A startup failure must never look like a successful test run.
        $passed = (Test-Path -LiteralPath $unityLog) -and
            (Select-String -LiteralPath $unityLog -SimpleMatch 'EXPERIMENT REGRESSION CHECKS PASSED:') -and
            (Select-String -LiteralPath $unityLog -SimpleMatch 'PROJECT CHECKS PASSED:')
        if ($unityRun.ExitCode -ne 0 -or -not $passed) {
            $failed = $true
            if (Test-Path -LiteralPath $unityLog) { Get-Content -LiteralPath $unityLog -Tail 70 | Write-Host }
            Write-Host "Unity checks FAILED (exit $($unityRun.ExitCode)); see $unityLog"
        } else {
            Select-String -LiteralPath $unityLog -Pattern 'REGRESSION PASS:|CHECK.*PASSED:' | ForEach-Object { Write-Host $_.Line }
        }
    }
} catch {
    $failed = $true
    Write-Host $_.Exception.Message
} finally {
    $env:TEMP = $originalTemp
    $env:TMP = $originalTmp
}

Write-Host "Regression logs: $runDirectory"
if ($failed) { exit 1 }
if ($PythonOnly) { Write-Host 'Python regressions passed. Unity checks were explicitly skipped.' }
else { Write-Host 'All automated regressions passed.' }
exit 0
