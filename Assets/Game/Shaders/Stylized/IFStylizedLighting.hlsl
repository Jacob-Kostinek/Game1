// ============================================================================================
// InfinityForge/Stylized - lighting helpers (Task V1.1)
// Reads GLOBAL shader properties that the Visual Profile applier sets (see ProfileApplier.cs).
// If no applier is running the globals are 0, which means: smooth light, no faceting, no rim,
// emission scale 0 -> so IFStylizedFragment treats 0 emission scale as "1" (see below).
//
//   _IF_Faceting      0/1   flat-shaded facets from screen-space derivatives of world position
//   _IF_ToonBands     0     smooth lighting;  >=2 -> that many hard light bands (Toon Bold)
//   _IF_RimStrength   0..2  global multiplier of every material's rim amount (_SpecColor.a)
//   _IF_EmissionScale 0..4  global multiplier of emission (0 is treated as 1 = not configured)
//
// Additional (point/spot) lights are intentionally NOT used in V1.1 (main light + ambient only).
// ============================================================================================
#ifndef INFINITYFORGE_STYLIZED_LIGHTING_INCLUDED
#define INFINITYFORGE_STYLIZED_LIGHTING_INCLUDED

float _IF_Faceting;
float _IF_ToonBands;
float _IF_RimStrength;
float _IF_EmissionScale;

half3 IFFacetNormal(float3 positionWS)
{
    float3 dx = ddx(positionWS);
    float3 dy = ddy(positionWS);
    return (half3)normalize(cross(dy, dx));
}

half IFBandedDiffuse(half ndl)
{
    ndl = saturate(ndl);
    if (_IF_ToonBands >= 2.0)
    {
        half bands = (half)_IF_ToonBands;
        ndl = saturate(floor(ndl * bands) / (bands - 1.0));
    }
    return ndl;
}

URP_LIGHT_ACCUM4 IFStylizedFragment(InputData inputData, SurfaceData surfaceData,
    bool receiveShadows, bool isSurfaceTypeTransparent, half rimAmount)
{
    uint meshRenderingLayers = GetMeshRenderingLayer();
    half4 shadowMask = CalculateShadowMask(inputData);
    AmbientOcclusionFactor aoFactor = CreateAmbientOcclusionFactor(inputData, surfaceData, isSurfaceTypeTransparent);
    Light mainLight = GetMainLight(inputData, shadowMask, aoFactor, receiveShadows, isSurfaceTypeTransparent);

    MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI, aoFactor);

    half3 color = inputData.bakedGI * surfaceData.albedo;

    if (IsMatchingLightLayer(mainLight, meshRenderingLayers))
    {
        half3 lightColor = mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation);
        half ndl = IFBandedDiffuse(dot(inputData.normalWS, mainLight.direction));
        color += lightColor * ndl * surfaceData.albedo;
    }

    // Rim light: bright edge, scaled by the material's own amount and the profile's global strength.
    half rim = pow(saturate(1.0 - saturate(dot(inputData.normalWS, inputData.viewDirectionWS))), 3.0);
    color += rim * rimAmount * (half)_IF_RimStrength;

    half emissionScale = _IF_EmissionScale > 0.0 ? (half)_IF_EmissionScale : 1.0;
    color += surfaceData.emission * emissionScale;

    return URP_LIGHT_ACCUM4(color, surfaceData.alpha);
}

#endif
