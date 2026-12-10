// PS2_Smoke — a puff of smoke: a soft round blot (from the particle's own uv), its colour and fade from the particle's
// vertex colour, tinted by the hour (_BaseColor), with the scene's fog. Unlit, seen from both sides.
Shader "Gladiator/PS2_Smoke"
{
    Properties
    {
        _BaseColor ("Colour (the hour's light)", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Name "Smoke"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                half a = saturate(1.0 - dot(p, p));
                a = sqrt(a);
                half3 c = MixFog(i.color.rgb * _BaseColor.rgb, i.fog);
                return half4(c, a * i.color.a * _BaseColor.a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
