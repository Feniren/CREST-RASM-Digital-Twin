Shader "Custom/LaserReveal"
{
    Properties
    {
        _EngraveTex ("Engraving Atlas", 2D) = "white" {}
        _RevealMask ("Reveal Mask", 2D) = "black" {}
        _Color      ("Tint", Color) = (0,0,0,1)
    }

    SubShader
    {
        Tags
        {
            "RenderType"  = "Transparent"
            "Queue"       = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        // Separate alpha blend adds engraving's alpha to render target's alpha
        // for XR compositors/passthrough like how URP transparents do it
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "LaserRevealPass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Stereo macros (UNITY_*_STEREO / INSTANCE_ID): required for PC Single Pass
            // Instanced, or the overlay renders to the left eye only.
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_EngraveTex);  SAMPLER(sampler_EngraveTex);
            TEXTURE2D(_RevealMask);  SAMPLER(sampler_RevealMask);

            CBUFFER_START(UnityPerMaterial)
                float4 _EngraveTex_ST;
                float4 _Color;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _EngraveTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                half engraveAlpha = SAMPLE_TEXTURE2D(_EngraveTex,  sampler_EngraveTex, IN.uv).a;
                half revealAmount = SAMPLE_TEXTURE2D(_RevealMask,  sampler_RevealMask, IN.uv).r;
                half alpha = engraveAlpha * revealAmount;
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
