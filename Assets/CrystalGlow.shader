// =====================================================================================
// Crystal Island - Glowing crystal (hologram style)
//   - Emissive: colour values above 1 (HDR) make Bloom glow around the crystal
//   - Fresnel rim light: edges glow stronger than the centre
//   - Scan lines moving upwards (world-space Y) + soft pulse over time
//   - Additive transparent blending
// Topic: Shading (custom shader, Fresnel, emissive + transparent material).
// =====================================================================================
Shader "CrystalIsland/CrystalGlow"
{
    Properties
    {
        [HDR] _BaseColor ("Core Colour", Color) = (0.2, 0.6, 1.5, 1)
        [HDR] _RimColor ("Rim Colour", Color) = (0.6, 1.5, 3.0, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5
        _Alpha ("Base Opacity", Range(0, 1)) = 0.35
        _ScanDensity ("Scan Line Density", Range(1, 50)) = 12
        _ScanSpeed ("Scan Line Speed", Range(0, 5)) = 1.5
        _PulseSpeed ("Pulse Speed", Range(0, 10)) = 3
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One   // additive: adds light on top of what is behind
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half  _RimPower;
                half  _Alpha;
                half  _ScanDensity;
                half  _ScanSpeed;
                half  _PulseSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 N = normalize(input.normalWS);
                half3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Fresnel rim: 1 - N.V is large at the silhouette
                half rim = pow(1.0 - saturate(dot(N, V)), _RimPower);

                // Scan lines: stripes in world Y that move up over time
                half scan = step(0.5, frac(input.positionWS.y * _ScanDensity - _Time.y * _ScanSpeed));
                scan = lerp(0.7, 1.0, scan);

                // Pulse between 75% and 100% brightness
                half pulse = 0.875 + 0.125 * sin(_Time.y * _PulseSpeed);

                half3 color = (_BaseColor.rgb + _RimColor.rgb * rim) * scan * pulse;
                half alpha = saturate(_Alpha + rim);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
