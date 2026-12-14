Shader "HeatDome/Frost"
{
    Properties
    {
        _TextTex ("Calligraphy", 2D) = "white" {}
        _TextTiling ("Text Repeats (minus = mirror fix)", Float) = -4
        _TempTex ("Temperature (set by script)", 2D) = "black" {}
        _StoneColor ("Stone Color", Color) = (0.85, 0.80, 0.70, 1)
        _InkColor ("Ink Color", Color) = (0.05, 0.10, 0.30, 1)
        _FrostColor ("Frost Color", Color) = (0.90, 0.95, 1.00, 1)
        _MeltPoint ("Melt Point", Range(0, 1)) = 0.1
        _Softness ("Melt Edge Softness", Range(0.001, 0.5)) = 0.05
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_TextTex); SAMPLER(sampler_TextTex);
            TEXTURE2D(_TempTex); SAMPLER(sampler_TempTex);

            CBUFFER_START(UnityPerMaterial)
                float _TextTiling;
                half4 _StoneColor, _InkColor, _FrostColor;
                float _MeltPoint, _Softness;
            CBUFFER_END

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                // 1. The wall with calligraphy
                float2 textUV = float2(IN.uv.x * _TextTiling, IN.uv.y);
                half ink = SAMPLE_TEXTURE2D(_TextTex, sampler_TextTex, textUV).a;
                half3 wall = lerp(_StoneColor.rgb, _InkColor.rgb, ink);

                // 2. Is it warm here?
                float T = SAMPLE_TEXTURE2D(_TempTex, sampler_TempTex, IN.uv).r;
                half frost = 1.0 - smoothstep(_MeltPoint - _Softness,
                                              _MeltPoint + _Softness, T);

                // 3. Cold = frost, warm = wall
                return half4(lerp(wall, _FrostColor.rgb, frost), 1);
            }
            ENDHLSL
        }
    }
}