Shader "Archive/Lobby Torch Glow"
{
    Properties
    {
        _Tint ("Tint and intensity", Color) = (1, 0.36, 0.09, 0.5)
        _Billboard ("Face the camera", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend One One
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Billboard;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float phase : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                if (_Billboard > 0.5)
                {
                    float2 size = float2(length(TransformObjectToWorldDir(float3(1, 0, 0), false)),
                                         length(TransformObjectToWorldDir(float3(0, 1, 0), false)));
                    float3 viewPosition = TransformWorldToView(center);
                    viewPosition.xy += input.positionOS.xy * size;
                    output.positionCS = TransformWViewToHClip(viewPosition);
                }
                else
                {
                    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                }
                output.phase = dot(center.xz, float2(2.31, 1.73));
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half falloff = saturate(1.0 - dot(input.uv, input.uv));
                falloff *= falloff;
                half flicker = 0.92 + 0.05 * sin(_Time.y * 5.2 + input.phase)
                                    + 0.03 * sin(_Time.y * 8.7 - input.phase);
                return half4(_Tint.rgb * _Tint.a * falloff * flicker, 0);
            }
            ENDHLSL
        }
    }
}
