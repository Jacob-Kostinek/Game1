<#
.SYNOPSIS  Runs an Infinity Forge Blender generation script in background mode.
.EXAMPLE   powershell -File SourceAssets\generate.ps1                      (generates the whole environmental kit)
.EXAMPLE   powershell -File SourceAssets\generate.ps1 -Assets Env_Crate_1p2m,Env_Pillar
.EXAMPLE   powershell -File SourceAssets\generate.ps1 -List
.EXAMPLE   powershell -File SourceAssets\generate.ps1 -Assets Env_Rock_A -ExportFromBlend     (export your hand-edited .blend)
.EXAMPLE   powershell -File SourceAssets\generate.ps1 -Assets Env_Rock_A -Force               (regenerate; edited .blend is backed up)
Next step after a successful run: switch to Unity (it imports automatically), then use
Tools > Infinity Forge > Assets > Pipeline > 4 Build missing prefabs and validate.
#>
param(
    [string]$Script = 'env_kit',
    [string[]]$Assets = @(),
    [switch]$Force,
    [switch]$ExportFromBlend,
    [switch]$DryRun,
    [switch]$List,
    [switch]$SkipSmokeCheck,
    [string]$BlenderPath = ''
)
. (Join-Path $PSScriptRoot 'blender_common.ps1')
$a = @()
if ($Assets.Count -gt 0) { $a += @('--assets', ($Assets -join ',')) }
if ($Force) { $a += '--force' }
if ($ExportFromBlend) { $a += '--export-from-blend' }
if ($DryRun) { $a += '--dry-run' }
if ($List) { $a += '--list' }
if ($SkipSmokeCheck) { $a += '--skip-smoke-check' }
$code = Invoke-IFBlender -ScriptName $Script -ScriptArgs $a -BlenderPath $BlenderPath
exit $code
