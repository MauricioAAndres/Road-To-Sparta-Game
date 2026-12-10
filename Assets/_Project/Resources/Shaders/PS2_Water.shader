// PS2_Water — the sea, the streams and the waterfall of chapter I.
// Vertex colour: r = foam / shallow (1 at the shore, the banks, the foot of the fall), g = 1 a stream (it flows along uv.x,
// in metres; uv.y 0..1 across), b = 1 the fall (uv.x metres down the fall, uv.y 0..1 across), a = opacity scale.
// The sea swells, catches the sun and the sky at a slant, and breaks white along the shore in slow bands.
Shader "Gladiator/PS2_Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.035, 0.16, 0.25, 1)
        _Shallow ("Shallow", Color) = (0.10, 0.40, 0.42, 1)
        _River ("River", Color) = (0.10, 0.30, 0.30, 1)
        _Sky ("Sky reflection", Color) = (0.62, 0.72, 0.80, 1)
        _Foam ("Foam", Color) = (0.92, 0.95, 0.95, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Name "Water"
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shallow, _River, _Sky, _Foam;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 wp : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 color : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            // the long swell (world xz, metres)
            float Swell(float2 p, float t)
            {
                return sin(dot(p, float2(0.031, 0.012)) + t * 0.9) * 0.55
                     + sin(dot(p, float2(-0.017, 0.043)) + t * 1.3) * 0.3
                     + sin(dot(p, float2(0.067, -0.051)) + t * 2.1) * 0.12;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                float sea = (1.0 - v.color.g) * (1.0 - v.color.b) * step(0.5, v.color.a); // (alpha under a half: still water - a pool, a basin - no swell)
                wp.y += Swell(wp.xz, _Time.y) * 0.32 * sea * (1.0 - v.color.r * 0.85);
                // the streams run: a ripple travelling down them and a little lap across
                wp.y += v.color.g * (sin(v.uv.x * 0.9 - _Time.y * 3.4) * 0.035 + sin(v.uv.y * 6.2832 + v.uv.x * 0.45 - _Time.y * 2.2) * 0.02);
                o.wp = wp;
                o.positionCS = TransformWorldToHClip(wp);
                o.uv = v.uv;
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // little ripples: a height field, its slope makes the normal
            float Ripples(float2 p, float t, float2 flow)
            {
                return Noise(p * 0.35 + flow * t * 0.35 + float2(t * 0.05, t * 0.03)) * 0.6
                     + Noise(p * 0.9 - flow * t * 0.9 + float2(-t * 0.11, t * 0.07)) * 0.3
                     + Noise(p * 2.3 + flow * t * 2.0 + float2(t * 0.2, -t * 0.17)) * 0.1;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float foamAmt = i.color.r;
                float river = i.color.g, fall = i.color.b;
                float3 V = normalize(GetCameraPositionWS() - i.wp);
                Light sun = GetMainLight();

                if (fall > 0.5)
                {
                    // the fall: white streaks pouring down, thinner at the sides
                    float across = i.uv.y, down = i.uv.x;
                    float streak = Noise(float2(across * 14.0, down * 0.35 - t * 2.8)) * 0.6 + Noise(float2(across * 31.0, down * 0.8 - t * 4.2)) * 0.4;
                    float edge = smoothstep(0.0, 0.09, across) * smoothstep(1.0, 0.91, across);
                    half3 c = lerp(_Shallow.rgb * 1.6, _Foam.rgb, saturate(streak * 1.3 - 0.15 + foamAmt * 0.5));
                    c *= 0.75 + 0.25 * saturate(dot(float3(0, 0, 0) + sun.direction, float3(0, 1, 0)) + 0.5);
                    half a = saturate((0.94 + streak * 0.06) * edge) * i.color.a;
                    return half4(MixFog(c, i.fog), a);
                }

                float2 p; float2 flow;
                if (river > 0.5) { p = float2(i.uv.x, i.uv.y * 12.0); flow = float2(-3.4, 0.0); }
                else { p = i.wp.xz; flow = float2(0.3, 0.2); }
                float e = 0.35;
                float h0 = Ripples(p, t, flow), hx = Ripples(p + float2(e, 0), t, flow), hz = Ripples(p + float2(0, e), t, flow);
                // far off the little ripples would only shimmer: they fade with the distance
                float far = saturate(distance(GetCameraPositionWS(), i.wp) / 220.0);
                float k = (river > 0.5 ? 0.9 : 0.8) * lerp(1.0, 0.18, far);
                float3 N = normalize(float3(-(hx - h0) / e * k, 1.0, -(hz - h0) / e * k));
                if (river > 0.5)
                {
                    // the ripples were made along the stream: turn them back into the world (good enough: the bed is level-ish)
                    N = normalize(float3(N.x * 0.8, 1.0, N.z * 0.8));
                }
                else
                {
                    // the swell's slope as well
                    float2 q = i.wp.xz; float s0 = Swell(q, t), s1 = Swell(q + float2(1, 0), t), s2 = Swell(q + float2(0, 1), t);
                    N = normalize(N + float3(-(s1 - s0), 0.0, -(s2 - s0)) * 0.32 * (1.0 - foamAmt * 0.85) * step(0.5, i.color.a));
                }

                // colour: deep to shallow, the sky at a slant, the sun's glint
                half3 body = river > 0.5 ? _River.rgb : lerp(_Deep.rgb, _Shallow.rgb, saturate(foamAmt * 1.4));
                float ndl = saturate(dot(N, sun.direction));
                body *= 0.72 + 0.38 * ndl;
                float fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                half3 c = lerp(body, _Sky.rgb, fres * 0.75 + 0.04);
                float3 R = reflect(-V, N);
                float spec = pow(saturate(dot(R, sun.direction)), 90.0);
                c += sun.color * spec * 1.6;
                if (river > 0.5)
                {
                    // glints carried down the stream: long bright streaks drifting with the water, and darker eddies
                    float s1 = Noise(float2(i.uv.x * 0.16 - t * 1.25, i.uv.y * 5.0));
                    float s2 = Noise(float2(i.uv.x * 0.42 - t * 2.1, i.uv.y * 11.0 + 3.0));
                    c += _Sky.rgb * (smoothstep(0.6, 0.95, s1) * 0.22 + smoothstep(0.7, 0.98, s2) * 0.16);
                    c *= 0.9 + 0.12 * Noise(float2(i.uv.x * 0.08 - t * 0.6, i.uv.y * 3.0));
                }

                // foam: the sea breaks along the shore in slow bands; the streams whiten at their banks and below the fall
                float foam = 0.0;
                if (river > 0.5)
                {
                    float bank = 1.0 - abs(i.uv.y * 2.0 - 1.0);
                    float n = Noise(float2(i.uv.x * 0.6 - t * 1.6, i.uv.y * 9.0));
                    foam = saturate((1.0 - smoothstep(0.05, 0.28, bank)) * (n * 1.4 - 0.25));
                    foam = max(foam, saturate(foamAmt * (Noise(float2(i.uv.x * 0.9 - t * 2.0, i.uv.y * 14.0 + t)) * 1.5 - 0.1)));
                }
                else
                {
                    float n = Noise(i.wp.xz * 0.18 + t * 0.1);
                    float bands = sin((foamAmt * 5.0 - t * 0.45) * 6.2832) * 0.5 + 0.5;
                    foam = smoothstep(0.55, 1.0, foamAmt) * smoothstep(0.35, 0.9, bands) * (0.4 + n * 0.9);
                    foam = max(foam, smoothstep(0.86, 1.0, foamAmt) * (0.55 + n * 0.5));
                    foam = saturate(foam);
                }
                c = lerp(c, _Foam.rgb * (0.8 + 0.2 * ndl), foam);

                half a = river > 0.5 ? 0.86 : lerp(0.93, 0.62, foamAmt);
                a = saturate(max(a, foam) + fres * 0.1) * i.color.a;
                return half4(MixFog(c, i.fog), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
