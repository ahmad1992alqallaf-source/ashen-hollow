// Ashen Hollow: an additive glow for strips and sheets (sword slashes, sun shafts, ground rings). Its colour comes from the
// vertices; uv.x runs along the strip (fading in and out at the ends), uv.y across it (soft at both edges). _Fade dims it all.
Shader "AshenHollow/Glow"
{
    Properties { _Boost ("Brightness", Float) = 1.4 _Fade ("Fade", Float) = 1 _Soft ("Edge softness", Float) = 1 _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+30" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Boost; float _Fade; float _Soft; half4 _Tint;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.color = v.color; o.uv = v.uv; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                float across = 1.0 - abs(i.uv.y * 2.0 - 1.0);
                float along = saturate(i.uv.x * 4.0) * saturate((1.0 - i.uv.x) * 1.5);
                float a = pow(saturate(across), _Soft) * along;
                half3 c = i.color.rgb * _Tint.rgb * _Boost + a * a * 0.35;
                return half4(c, saturate(a * i.color.a * _Tint.a * _Fade));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
