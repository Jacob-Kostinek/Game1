// InfinityForge/Outline (Task V1.1)
// Inverted-hull outline. Add as an EXTRA material slot (one more material than the mesh has
// sub-meshes) on the Renderer; Unity then draws the last sub-mesh again with this material.
// Width is in object-space units * the Visual Profile's global _IF_OutlineWidth;
// global _IF_OutlineStrength = 0 hides the outline entirely (collapses the geometry).
// Used only for player / enemies / key interactables / rare loot / selection (director rule).
Shader "InfinityForge/Outline"
{
    Properties
    {
        _OutlineColor("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth("Outline Width (object units)", Range(0, 0.1)) = 0.02
        [Toggle] _Special("Special role (selected / interactable / important)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _Special;
            CBUFFER_END

            float _IF_OutlineWidth;     // global: width multiplier from the profile
            float _IF_OutlineStrength;         // global: ordinary outlines (0 = hidden, 1 = full)
            float _IF_OutlineSpecialStrength;  // global: special-role outlines (selected, interactable, important loot)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float strength = lerp(_IF_OutlineStrength, _IF_OutlineSpecialStrength, saturate(_Special));
                float width = _OutlineWidth * _IF_OutlineWidth;
                float3 posOS = input.positionOS.xyz + normalize(input.normalOS) * width;
                output.positionCS = TransformObjectToHClip(posOS);
                if (strength <= 0.001)
                    output.positionCS = float4(0, 0, 0, 0); // degenerate -> nothing drawn
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float strength = lerp(_IF_OutlineStrength, _IF_OutlineSpecialStrength, saturate(_Special));
                return half4(_OutlineColor.rgb * (half)saturate(strength), 1);
            }
            ENDHLSL
        }
    }
}
