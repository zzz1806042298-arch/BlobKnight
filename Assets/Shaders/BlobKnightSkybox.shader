Shader "BlobKnight/Skybox"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.114, 0.137, 0.220, 1)
        _HorizonColor ("Horizon Color", Color) = (0.208, 0.251, 0.361, 1)
        _BottomColor ("Bottom Color", Color) = (0.086, 0.102, 0.161, 1)
        _Exponent ("Horizon Sharpness", Range(0.5, 8.0)) = 2.2
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _HorizonColor;
                float4 _BottomColor;
                float _Exponent;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dirOS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float y = normalize(input.dirOS).y;
                half3 upper = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(y), _Exponent));
                half3 lower = lerp(_HorizonColor.rgb, _BottomColor.rgb, pow(saturate(-y), _Exponent));
                half3 col = y >= 0.0 ? upper : lower;
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
