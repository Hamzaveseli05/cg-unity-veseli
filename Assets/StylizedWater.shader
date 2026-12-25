// =====================================================================================
// Crystal Island - Stylized water
//   - Vertex displacement on the GPU (two sine waves move the vertices up/down)
//   - Animated UVs: two normal maps scrolling in different directions
//   - Fresnel: water is more see-through when looking straight down, more reflective at the horizon
//   - Reflection of the reflection probe / skybox + Blinn-Phong sun highlight
//   - Transparent (alpha blending)
// Topics: Shading (custom shader, transparency, Fresnel, normal map),
//         Texture Mapping (animated UVs), Transformations (vertex displacement - bonus).
// Use a SUBDIVIDED plane (WaterPlane.fbx from the Blender script) so the waves are smooth.
// =====================================================================================
Shader "CrystalIsland/StylizedWater"
{
    Properties
    {
        _DeepColor ("Deep Colour", Color) = (0.02, 0.25, 0.40, 0.75)
        _RimColor ("Horizon Colour", Color) = (0.45, 0.80, 0.90, 1)
        [Normal] _NormalMap ("Wave Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 1)) = 0.35
        _ScrollA ("Scroll Speed A (xy)", Vector) = (0.03, 0.02, 0, 0)
        _ScrollB ("Scroll Speed B (xy)", Vector) = (-0.02, 0.035, 0, 0)
        _WaveHeight ("Wave Height", Range(0, 1)) = 0.25
        _WaveLength ("Wave Length", Range(1, 50)) = 12
        _WaveSpeed ("Wave Speed", Range(0, 5)) = 1.2
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
        _Shininess ("Sun Highlight Shininess", Range(8, 512)) = 128
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha  // classic transparency
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _NormalMap_ST;
                half4  _DeepColor;
                half4  _RimColor;
                float4 _ScrollA;
                float4 _ScrollB;
                half   _NormalStrength;
                float  _WaveHeight;
                float  _WaveLength;
                float  _WaveSpeed;
                half   _FresnelPower;
                half   _Shininess;
                half   _ReflectionStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);

                // ----- Vertex displacement: sum of two sine waves -----
                float k = TWO_PI / _WaveLength;                 // wave number
                float phaseX = k * positionWS.x + _Time.y * _WaveSpeed;
                float phaseZ = k * 0.7 * positionWS.z + _Time.y * _WaveSpeed * 1.3;
                positionWS.y += (sin(phaseX) + sin(phaseZ)) * 0.5 * _WaveHeight;

                // Normal of the wave surface from its slopes (derivatives of the sines)
                float slopeX = cos(phaseX) * 0.5 * _WaveHeight * k;
                float slopeZ = cos(phaseZ) * 0.5 * _WaveHeight * k * 0.7;
                output.normalWS = normalize(float3(-slopeX, 1.0, -slopeZ));

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS); // View + Projection
                output.uv = TRANSFORM_TEX(input.uv, _NormalMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // ----- Animated UVs: two scrolling normal maps -----
                float2 uvA = input.uv + _Time.y * _ScrollA.xy;
                float2 uvB = input.uv * 0.8 + _Time.y * _ScrollB.xy;
                half3 nA = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvA));
                half3 nB = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvB));
                half2 ripple = (nA.xy + nB.xy) * _NormalStrength;

                // The water is (mostly) flat, so tangent x/y map to world x/z.
                half3 N = normalize(input.normalWS + half3(ripple.x, 0, ripple.y));
                half3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // ----- Fresnel: 0 when looking straight down, 1 at grazing angles -----
                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);

                // ----- Lighting -----
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 L = normalize(sun.direction);
                half halfLambert = dot(N, L) * 0.5 + 0.5;                // softer diffuse for water
                half3 H = normalize(L + V);
                half spec = pow(saturate(dot(N, H)), _Shininess) * sun.shadowAttenuation;

                half3 waterColor = lerp(_DeepColor.rgb, _RimColor.rgb, fresnel) * halfLambert * sun.color;

                // Reflection of the sky / reflection probe
                half3 reflection = GlossyEnvironmentReflection(reflect(-V, N), 0.05h, 1.0h);
                half3 color = lerp(waterColor, reflection, fresnel * _ReflectionStrength);
                color += spec * sun.color;

                half alpha = lerp(_DeepColor.a, 1.0, fresnel);           // see-through from above
                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
