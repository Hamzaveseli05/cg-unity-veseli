// =====================================================================================
// Crystal Island - Custom lighting model (written by us, not URP Lit)
//   Diffuse  : Lambert       -> max(0, N.L)
//   Specular : Blinn-Phong   -> max(0, N.H)^shininess,  H = normalize(L + V)
//   Ambient  : Light probes / skybox (spherical harmonics, SampleSH)
// Extras: normal mapping, real-time shadows, point/spot lights,
//         texture blending by vertex colour (used on the procedural island: grass <-> sand).
// Topic: Shading (own lighting model, normal mapping), Texture Mapping (vertex-colour blend).
//
// NOTE: set the URP Renderer's Rendering Path to "Forward" so additional (point/spot)
// lights work in this shader.
// =====================================================================================
Shader "CrystalIsland/BlinnPhongLit"
{
    Properties
    {
        _BaseMap ("Albedo (Grass)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 2)) = 1
        _SecondMap ("Blend Albedo (Sand)", 2D) = "white" {}
        _VertexBlend ("Vertex Colour Blend (0 = off)", Range(0, 1)) = 0
        _SpecularColor ("Specular Colour", Color) = (1,1,1,1)
        _Shininess ("Shininess", Range(2, 256)) = 32
        _AmbientStrength ("Ambient Strength", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Shadow + light keywords so URP can give us shadows and extra lights
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);   SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_SecondMap); SAMPLER(sampler_SecondMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _SecondMap_ST;
                half4  _BaseColor;
                half4  _SpecularColor;
                half   _NormalStrength;
                half   _VertexBlend;
                half   _Shininess;
                half   _AmbientStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                half3  normalWS    : TEXCOORD2;
                half3  tangentWS   : TEXCOORD3;
                half3  bitangentWS : TEXCOORD4;
                half4  color       : TEXCOORD5;
                half   fogFactor   : TEXCOORD6;
            };

            // ---------- VERTEX SHADER: Model -> World -> View -> Clip space ----------
            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz); // applies the M, V and P matrices
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS  = pos.positionCS;
                output.positionWS  = pos.positionWS;
                output.normalWS    = nrm.normalWS;
                output.tangentWS   = nrm.tangentWS;
                output.bitangentWS = nrm.bitangentWS;
                output.uv          = input.uv;
                output.color       = input.color;
                output.fogFactor   = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            // ---------- OUR LIGHTING MODEL: Lambert + Blinn-Phong ----------
            half3 BlinnPhong(Light light, half3 albedo, half3 N, half3 V)
            {
                half3 L = normalize(light.direction);
                half NdotL = saturate(dot(N, L));                        // Lambert: surface facing the light is bright

                half3 H = normalize(L + V);                              // half vector between light and view
                half specular = pow(saturate(dot(N, H)), _Shininess);    // highlight: bigger shininess = smaller, sharper spot
                specular *= step(0.0001, NdotL);                         // no highlight on the dark side

                half attenuation = light.distanceAttenuation * light.shadowAttenuation; // distance fade + shadows
                return (albedo * NdotL + _SpecularColor.rgb * specular) * light.color * attenuation;
            }

            // ---------- FRAGMENT SHADER ----------
            half4 frag(Varyings input) : SV_Target
            {
                // 1) Albedo, optionally blended with a second texture by vertex colour R
                float2 uvA = TRANSFORM_TEX(input.uv, _BaseMap);   // tiling & offset from the material
                float2 uvB = TRANSFORM_TEX(input.uv, _SecondMap);
                half3 grass = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvA).rgb;
                half3 sand  = SAMPLE_TEXTURE2D(_SecondMap, sampler_SecondMap, uvB).rgb;
                half3 albedo = lerp(grass, sand, input.color.r * _VertexBlend) * _BaseColor.rgb;

                // 2) Normal mapping: tangent-space normal -> world space with the TBN matrix
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvA), _NormalStrength);
                half3x3 tbn = half3x3(input.tangentWS, input.bitangentWS, input.normalWS);
                half3 N = normalize(TransformTangentToWorld(normalTS, tbn));
                half3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // 3) Ambient light from light probes / environment
                half3 color = SampleSH(N) * albedo * _AmbientStrength;

                // 4) Main (directional) light with shadows
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                color += BlinnPhong(GetMainLight(shadowCoord), albedo, N, V);

                // 5) Additional lights (point + spot)
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; i++)
                {
                    Light light = GetAdditionalLight(i, input.positionWS, half4(1, 1, 1, 1));
                    color += BlinnPhong(light, albedo, N, V);
                }
                #endif

                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Re-use URP's passes so the object casts shadows and writes depth.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
