# Shared helpers for the Infinity Forge asset pipeline PowerShell scripts (Windows PowerShell 5.1 / PowerShell 7).

function Get-IFProjectRoot {
    return (Split-Path -Parent $PSScriptRoot)
}

function Resolve-IFBlender {
    param([string]$Explicit = '')
    $root = Get-IFProjectRoot
    # 1 explicit parameter, 2 environment variable, 3 local override file (git-ignored), 4 newest standard install
    if ($Explicit -and (Test-Path -LiteralPath $Explicit)) { return @{ Path = (Resolve-Path -LiteralPath $Explicit).Path; Source = 'parameter -BlenderPath' } }
    if ($env:IF_BLENDER -and (Test-Path -LiteralPath $env:IF_BLENDER)) { return @{ Path = $env:IF_BLENDER; Source = 'environment variable IF_BLENDER' } }
    $local = Join-Path $PSScriptRoot 'blender_path.local.txt'
    if (Test-Path -LiteralPath $local) {
        $p = (Get-Content -LiteralPath $local -TotalCount 1).Trim().Trim('"')
        if ($p -and (Test-Path -LiteralPath $p)) { return @{ Path = $p; Source = 'SourceAssets\blender_path.local.txt' } }
    }
    $dirs = @()
    foreach ($base in @($env:ProgramFiles, ${env:ProgramFiles(x86)})) {
        if ($base) {
            $bf = Join-Path $base 'Blender Foundation'
            if (Test-Path -LiteralPath $bf) { $dirs += Get-ChildItem -LiteralPath $bf -Directory -Filter 'Blender*' -ErrorAction SilentlyContinue }
        }
    }
    $best = $dirs | Where-Object { Test-Path (Join-Path $_.FullName 'blender.exe') } |
        Sort-Object { [version]($_.Name -replace '[^0-9.]', '' -replace '^\.+|\.+$', '' | ForEach-Object { if ($_ -match '^\d+(\.\d+)*$') { $_ } else { '0.0' } }) } -Descending | Select-Object -First 1
    if ($best) { return @{ Path = (Join-Path $best.FullName 'blender.exe'); Source = 'standard install folder' } }
    return $null
}

function Invoke-IFBlender {
    param(
        [string]$ScriptName,
        [string[]]$ScriptArgs = @(),
        [string]$BlenderPath = ''
    )
    $root = Get-IFProjectRoot
    $found = Resolve-IFBlender -Explicit $BlenderPath
    if (-not $found) {
        Write-Host "ERROR: Blender was not found. Set it with one of:" -ForegroundColor Red
        Write-Host "  -BlenderPath 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'"
        Write-Host "  `$env:IF_BLENDER = '<path to blender.exe>'"
        Write-Host "  a one-line file SourceAssets\blender_path.local.txt containing the path"
        return 3
    }
    $script = Join-Path $PSScriptRoot ("Blender\scripts\" + $ScriptName + ".py")
    if (-not (Test-Path -LiteralPath $script)) { Write-Host "ERROR: script not found: $script" -ForegroundColor Red; return 3 }
    $logDir = Join-Path $root 'Logs\blender'
    New-Item -ItemType Directory -Force -Path $logDir | Out-Null
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $log = Join-Path $logDir ("blender_console_" + $ScriptName + "_" + $stamp + ".log")
    Write-Host "Blender : $($found.Path)  (from $($found.Source))"
    Write-Host "Script  : $script"
    Write-Host "Console : $log"
    $argList = @('-b', '--factory-startup', '--python-exit-code', '2', '--python', $script, '--', '--project-root', $root) + $ScriptArgs
    & $found.Path @argList 2>&1 | Tee-Object -FilePath $log
    $code = $LASTEXITCODE
    if ($code -ne 0) { Write-Host "Blender/script finished with exit code $code. See the log above and Logs\blender\${ScriptName}_latest.json" -ForegroundColor Red }
    else { Write-Host "Finished OK. Report: Logs\blender\${ScriptName}_latest.json" -ForegroundColor Green }
    return $code
}
