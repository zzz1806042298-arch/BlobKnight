Shader "BlobKnight/Decal"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        [HDR] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _PulseSpeed ("Alpha Pulse Speed", Range(0, 8)) = 0.0
        _PulseAmp ("Alpha Pulse Amp", Range(0, 0.5)) = 0.0
        _SpinSpeed ("UV Spin Speed", Range(-3, 3)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "DecalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _PulseSpeed;
                float _PulseAmp;
                float _SpinSpeed;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;

                float2 uv = input.uv - 0.5;
                float angle = _Time.y * _SpinSpeed;
                float s = sin(angle);
                float c = cos(angle);
                uv = float2(uv.x * c - uv.y * s, uv.x * s + uv.y * c) + 0.5;

                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 col = texCol.rgb * _BaseColor.rgb;
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmp;
                half alpha = saturate(texCol.a * _BaseColor.a * (half)pulse);
                col = MixFog(col, input.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
