Shader "BlobKnight/Toon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 0.85, 0.28, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        _ShadowTint ("Shadow Tint", Color) = (0.106, 0.122, 0.18, 1)
        _ShadowStrength ("Shadow Strength", Range(0, 1)) = 0.55
        _BandThreshold ("Band Threshold", Range(-0.5, 0.8)) = 0.08
        _BandSmoothness ("Band Smoothness", Range(0.005, 0.2)) = 0.04
        _MidBandThreshold ("Highlight Band", Range(0.2, 0.95)) = 0.62
        _HighlightBoost ("Highlight Boost", Range(0, 0.35)) = 0.10
        _RimColor ("Rim Color", Color) = (1, 0.95, 0.83, 1)
        _RimPower ("Rim Power", Range(1, 8)) = 3.8
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.22
        _SpecColor ("Specular Color", Color) = (1, 0.97, 0.89, 1)
        _SpecSize ("Specular Size", Range(0.01, 0.45)) = 0.12
        _SpecStrength ("Specular Strength", Range(0, 1)) = 0.22
        _GroundAOStrength ("Ground AO Strength", Range(0, 0.75)) = 0.0
        _GroundAOHeight ("Ground AO Height", Range(0.1, 2.5)) = 0.65
        _GrainStrength ("Painterly Grain", Range(0, 0.2)) = 0.035
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _PulseSpeed ("Emission Pulse Speed", Range(0, 10)) = 0.0
        _PulseAmp ("Emission Pulse Amp", Range(0, 0.8)) = 0.0
        _OutlineColor ("Outline Color", Color) = (0.106, 0.122, 0.18, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.06)) = 0.014
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _BaseMap_ST;
            float4 _ShadowTint;
            float _ShadowStrength;
            float _BandThreshold;
            float _BandSmoothness;
            float _MidBandThreshold;
            float _HighlightBoost;
            float4 _RimColor;
            float _RimPower;
            float _RimStrength;
            float4 _SpecColor;
            float _SpecSize;
            float _SpecStrength;
            float _GroundAOStrength;
            float _GroundAOHeight;
            float _GrainStrength;
            float4 _EmissionColor;
            float _PulseSpeed;
            float _PulseAmp;
            float4 _OutlineColor;
            float _OutlineWidth;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                // Subtle world-space painterly grain (locked in world space -> zero shimmer)
                float2 grainCell = floor(input.positionWS.xz * 14.0 + input.positionWS.y * 10.0);
                float grain = frac(sin(dot(grainCell, float2(12.9898, 78.233))) * 43758.5453);
                albedo *= (1.0h + (half)((grain - 0.5) * _GrainStrength));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                float3 lightDirWS = normalize(mainLight.direction);
                float ndotl = dot(normalWS, lightDirWS);
                float litInput = ndotl * mainLight.shadowAttenuation;

                float primaryBand = smoothstep(_BandThreshold - _BandSmoothness, _BandThreshold + _BandSmoothness, litInput);
                float highlightBand = smoothstep(_MidBandThreshold - _BandSmoothness, _MidBandThreshold + _BandSmoothness, litInput);

                half3 shadowCol = lerp(albedo, albedo * _ShadowTint.rgb * 1.45h + _ShadowTint.rgb * 0.25h, _ShadowStrength);
                half3 litCol = albedo * (mainLight.color * 0.85h + 0.25h) * (1.0h + highlightBand * _HighlightBoost);
                half3 color = lerp(shadowCol, litCol, primaryBand);

                // Crisp Blinn-Phong cel specular gloss dot
                float3 halfDir = normalize(lightDirWS + viewDirWS);
                float ndoth = saturate(dot(normalWS, halfDir));
                float specBand = smoothstep(1.0 - _SpecSize, 1.0 - _SpecSize + 0.025, ndoth) * primaryBand;
                color += _SpecColor.rgb * (half)(specBand * _SpecStrength);

                // Ambient gradient bounce keeps shaded sides vibrant
                half3 ambient = SampleSH(normalWS) * albedo * 0.30h;
                color += ambient;

                // Additional point lights (torches, braziers, muzzle flashes, portals) with soft bounce pools
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addLight = GetAdditionalLight(i, input.positionWS);
                    float addNdotL = saturate(dot(normalWS, addLight.direction));
                    float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    float addBand = smoothstep(0.12, 0.34, addNdotL * atten);
                    half bounce = (half)(saturate(atten) * 0.26);
                    color += albedo * addLight.color * ((half)addBand * 0.45h + bounce);
                }
                #endif

                // Subtle cel rim highlight
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _RimPower);
                float rimMask = smoothstep(0.35, 0.55, fresnel) * primaryBand;
                color += _RimColor.rgb * rimMask * _RimStrength;

                // Ground contact AO near floor plane (walls, pillars, props)
                if (_GroundAOStrength > 0.001)
                {
                    float aoT = saturate(input.positionWS.y / max(0.08, _GroundAOHeight));
                    float ao = lerp(1.0 - _GroundAOStrength, 1.0, aoT * aoT);
                    color = lerp(_ShadowTint.rgb * 0.65h, color, (half)ao);
                }

                // Animated HDR emission for energy accents, runes, braziers, and bullets
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmp;
                color += _EmissionColor.rgb * (half)pulse;

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogFactor : TEXCOORD0;
            };

            Varyings vertOutline(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);

                // Keep outline visually consistent across camera distance without exploding up close
                float camDist = distance(_WorldSpaceCameraPos, posWS);
                float worldWidth = _OutlineWidth * clamp(camDist * 0.085, 0.45, 2.2);
                posWS += normalize(normWS) * worldWidth;

                output.positionCS = TransformWorldToHClip(posWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 fragOutline(Varyings input) : SV_Target
            {
                if (_OutlineWidth <= 0.0001)
                    discard;

                half3 col = MixFog(_OutlineColor.rgb, input.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirWS = normalize(_LightPosition - posWS);
                #else
                float3 lightDirWS = _LightDirection;
                #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDirWS));
                #if UNITY_REVERSED_Z
                posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = posCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
