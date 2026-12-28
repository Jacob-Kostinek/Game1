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
// V1.2: additional (point/spot) lights are supported, scaled by _IF_AddLightStrength (0 skips the loop entirely).
//   _IF_AddLightStrength 0..2  set from the Visual Profile; 0 = main light + ambient only (V1.1 behaviour).
// ============================================================================================
#ifndef INFINITYFORGE_STYLIZED_LIGHTING_INCLUDED
#define INFINITYFORGE_STYLIZED_LIGHTING_INCLUDED

float _IF_Faceting;
float _IF_ToonBands;
float _IF_RimStrength;
float _IF_EmissionScale;
float _IF_SmoothCharacters;  // 1 = materials with _IF_SMOOTH skip faceting (natural characters)
float _IF_AddLightStrength;  // 0 = ignore point/spot lights (cheapest), 1 = full, >1 boosted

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

half3 IFAdditionalLightTerm(Light light, InputData inputData, SurfaceData surfaceData)
{
    half3 lightColor = light.color * (light.distanceAttenuation * light.shadowAttenuation);
    half ndl = IFBandedDiffuse(dot(inputData.normalWS, light.direction));
    return lightColor * ndl * surfaceData.albedo * (half)_IF_AddLightStrength;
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

    #if defined(_ADDITIONAL_LIGHTS)
    if (_IF_AddLightStrength > 0.001)
    {
        uint pixelLightCount = GetAdditionalLightsCount();

        #if USE_CLUSTER_LIGHT_LOOP
        [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
        {
            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK

            Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor, receiveShadows, isSurfaceTypeTransparent);
            if (IsMatchingLightLayer(light, meshRenderingLayers))
                color += IFAdditionalLightTerm(light, inputData, surfaceData);
        }
        #endif

        LIGHT_LOOP_BEGIN(pixelLightCount)
            Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor, receiveShadows, isSurfaceTypeTransparent);
            if (IsMatchingLightLayer(light, meshRenderingLayers))
                color += IFAdditionalLightTerm(light, inputData, surfaceData);
        LIGHT_LOOP_END
    }
    #endif

    #if defined(_ADDITIONAL_LIGHTS_VERTEX)
    color += inputData.vertexLighting * surfaceData.albedo * (half)_IF_AddLightStrength;
    #endif

    // Rim light: bright edge, scaled by the material's own amount and the profile's global strength.
    half rim = pow(saturate(1.0 - saturate(dot(inputData.normalWS, inputData.viewDirectionWS))), 3.0);
    color += rim * rimAmount * (half)_IF_RimStrength;

    half emissionScale = _IF_EmissionScale > 0.0 ? (half)_IF_EmissionScale : 1.0;
    color += surfaceData.emission * emissionScale;

    return URP_LIGHT_ACCUM4(color, surfaceData.alpha);
}

#endif
