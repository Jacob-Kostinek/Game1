<#
.SYNOPSIS  Runs the pipeline smoke test in Blender (V2.2A). Afterwards switch to Unity and run
           Tools > Infinity Forge > Assets > Pipeline > 2 Validate smoke test result.
           Real asset generation stays blocked until that validation has passed.
#>
param([string]$BlenderPath = '')
. (Join-Path $PSScriptRoot 'blender_common.ps1')
$code = Invoke-IFBlender -ScriptName 'smoke_test' -ScriptArgs @() -BlenderPath $BlenderPath
if ($code -eq 0) { Write-Host "Blender side OK. Now in Unity: Tools > Infinity Forge > Assets > Pipeline > 2 Validate smoke test result" -ForegroundColor Cyan }
exit $code
