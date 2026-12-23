// PS2_Lit — Gouraud / vertex-lit shader for URP (Forward renderer).
// * Lighting is computed per VERTEX (main light + additional lights), then interpolated.
// * Ambient light is NOT computed here: it is baked into the mesh vertex colors
//   (see LowPolyMesh.BakeAmbient), exactly like many PS2-era engines did.
// * Optional vertex snapping to a low-res grid (global _PS2_SnapRes, driven by PS2RenderSetup).
// * Linear/exp fog via URP's standard fog keywords.
// * PS3 look (global _PS2_Quality = 1): per-pixel light, real sun shadows and a soft highlight instead.
// * People (_FadeByDistance 1) far from the camera thin out in a dither and are gone at the global _PS2_Fade.y
//   (x: where it starts; 0: never), so whoever is shown or hidden there is not seen to pop in or out.
Shader "Gladiator/PS2_Lit"
{
    Properties
    {
        _BaseMap ("Texture (max 256px)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _LightingAmount ("Vertex Lighting Amount (0 = unlit)", Range(0,1)) = 1
        _FogAmount ("Fog Amount", Range(0,1)) = 1
        _EmissionColor ("Emission", Color) = (0,0,0,0)
        _FlashColor ("Hit Flash (rgb, a = amount)", Color) = (1,1,1,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Sway ("Wind sway at the top (m, 0 = none)", Float) = 0
        _VertexAlbedo ("Vertex colours are the surface colour (0 = baked ambient)", Float) = 0
        _FadeByDistance ("Thins out far off (people)", Float) = 0
        _Specular ("Sun highlight (PS3 look; skin and cloth low, metal high)", Float) = 0.18
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _LightingAmount;
            half _FogAmount;
            half4 _EmissionColor;
            half4 _FlashColor;
            float _Cull;
            float _Sway;
            float _VertexAlbedo;
            float _FadeByDistance;
            half _Specular;
        CBUFFER_END

        // Global: x the distance the people start to thin out at, y where they are gone (0: they never are)
        float4 _PS2_Fade;

        // Global: a cloud round the camera (x where it begins, y where nothing is seen any more, z how thick; 0: none), its colour
        float4 _PS2_Cloud;
        half4 _PS2_CloudColor;

        // How much of the object is still there (1 all, 0 gone): by its origin's distance from the camera, flat.
        float PS2FadeAmount()
        {
            if (_FadeByDistance < 0.5 || _PS2_Fade.y <= 0.0) return 1.0;
            float3 o = TransformObjectToWorld(float3(0, 0, 0));
            float d = length(o.xz - _WorldSpaceCameraPos.xz);
            return saturate((_PS2_Fade.y - d) / max(0.01, _PS2_Fade.y - _PS2_Fade.x));
        }

        // A 4x4 ordered dither: the pixel is dropped when the object is fainter than its threshold.
        void PS2FadeClip(float fade, float2 pixel)
        {
            if (fade >= 0.999) return;
            static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            uint2 p = uint2(pixel) % 4u;
            clip(fade - (bayer[p.y * 4u + p.x] + 0.5) / 16.0);
        }

        // Global, set from C#: xy = snap grid resolution, z = enabled (0/1)
        float4 _PS2_SnapRes;
        // Global: 0 = PS2 (per-vertex light), 1 = PS3 (per-pixel light, shadows, highlight)
        float _PS2_Quality;
        // Global, set by DayNightCycle: how much of the baked ambient the time of day takes away (rgb, 0 = full day).
        // Unlit things (_LightingAmount 0: flames, the sky) are not touched.
        float4 _PS2_AmbientDim;

        // Grass and leaves in the wind (_Sway > 0): the top of the model (object space y 0..1, ModelProps' props are
        // a metre tall) leans with the wind and flutters, the foot stays put; each tuft has its own phase.
        float3 PS2Sway(float3 positionOS, float3 positionWS)
        {
            if (_Sway <= 0.0) return positionWS;
            float h = saturate(positionOS.y);
            float w = h * h * _Sway;
            float ph = dot(positionWS.xz, float2(0.37, 0.21));
            float t = _Time.y;
            float gust = 0.6 + sin(t * 1.6 + ph) + 0.35 * sin(t * 3.7 + ph * 1.7);
            float flutter = 0.3 * sin(t * 2.3 + ph * 0.8);
            positionWS.xz += float2(0.8, 0.6) * (gust * w) + float2(-0.6, 0.8) * (flutter * w);
            positionWS.y -= 0.15 * abs(gust) * w; // bending, the top comes down a little
            return positionWS;
        }

        float4 PS2Snap(float4 positionCS)
        {
            if (_PS2_SnapRes.z < 0.5 || positionCS.w <= 0.0001)
                return positionCS;
            float2 grid = _PS2_SnapRes.xy * 0.5;
            float2 ndc = positionCS.xy / positionCS.w;
            ndc = round(ndc * grid) / grid;
            positionCS.xy = ndc * positionCS.w;
            return positionCS;
        }
        ENDHLSL

        Pass
        {
            Name "PS2VertexLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            // Shadow sampling is always compiled in (no keyword variants to be stripped): with the PS2 look the
            // sun casts no shadows, the shadow map is empty and the per-pixel path is not taken anyway.
            #define _MAIN_LIGHT_SHADOWS_CASCADE 1
            #define _SHADOWS_SOFT 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4  light      : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                half3  normalWS   : TEXCOORD4;
                half3  albedo     : TEXCOORD5;
                float  fade       : TEXCOORD6;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 positionWS = PS2Sway(input.positionOS.xyz, TransformObjectToWorld(input.positionOS.xyz));
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                float4 positionCS = TransformWorldToHClip(positionWS);

                o.fogFactor = ComputeFogFactor(positionCS.z);
                o.positionCS = PS2Snap(positionCS);
                o.fade = PS2FadeAmount();
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.positionWS = positionWS;
                o.normalWS = normalWS;

                // Ambient: baked into vertex colors (or, with _VertexAlbedo, worked out here: they are the surface's colour).
                half3 hemi = lerp(half3(0.34, 0.30, 0.22), half3(0.52, 0.52, 0.58), normalWS.y * 0.5 + 0.5);
                o.albedo = lerp(half3(1, 1, 1), input.color.rgb, _VertexAlbedo);
                half3 baked = input.color.rgb * lerp(half3(1, 1, 1), hemi, _VertexAlbedo);
                half3 dimmed = baked * (1.0 - _PS2_AmbientDim.rgb * _LightingAmount);
                half3 ambient = dimmed;
                if (_PS2_Quality > 0.5)
                {
                    o.light = half4(dimmed, input.color.a); // PS3: direct light is done per pixel
                    return o;
                }

                // Direct light, evaluated per vertex (Gouraud).
                Light mainLight = GetMainLight();
                half3 direct = mainLight.color * (mainLight.distanceAttenuation * saturate(dot(normalWS, mainLight.direction)));

                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; ++li)
                {
                    Light l = GetAdditionalLight(li, positionWS);
                    direct += l.color * (l.distanceAttenuation * saturate(dot(normalWS, l.direction))) * 0.0; // point lights: per pixel below
                }
                #endif

                o.light = half4(lerp(ambient, ambient + direct * o.albedo, _LightingAmount), input.color.a);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                PS2FadeClip(i.fade, i.positionCS.xy);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                half3 lit = i.light.rgb;
                half3 spec = 0;
                if (_PS2_Quality > 0.5)
                {
                    half3 n = normalize(i.normalWS);
                    if (_Cull < 0.5 && !front) n = -n; // the inside of a cloth
                    half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                    Light ml = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                    half atten = ml.distanceAttenuation * lerp(1.0, ml.shadowAttenuation, step(0.01, _LightingAmount));
                    half ndl = saturate(dot(n, ml.direction));
                    half3 direct = ml.color * (atten * ndl);
                    half3 h = normalize(ml.direction + v);
                    spec = ml.color * (atten * pow(saturate(dot(n, h)), 32.0) * _Specular * ndl);
                    #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint li = 0u; li < lightCount; ++li)
                    {
                        Light l = GetAdditionalLight(li, i.positionWS);
                        direct += l.color * (l.distanceAttenuation * saturate(dot(n, l.direction)));
                    }
                    #endif
                    // Soft sky/ground fill so the shadowed side keeps some shape.
                    half3 fill = i.light.rgb * (0.9 + 0.15 * n.y);
                    lit = lerp(i.light.rgb, fill + direct * i.albedo, _LightingAmount);
                    spec *= _LightingAmount;
                }
                else
                {
                    // PS2 look: the sun stays per vertex, but torches and lamps are done per pixel (the ground's
                    // quads are far too big for a point light to show at their corners)
                    #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    half3 n2 = normalize(i.normalWS);
                    half3 pt = 0;
                    uint lightCount2 = GetAdditionalLightsCount();
                    for (uint lj = 0u; lj < lightCount2; ++lj)
                    {
                        Light l2 = GetAdditionalLight(lj, i.positionWS);
                        pt += l2.color * (l2.distanceAttenuation * saturate(dot(n2, l2.direction)));
                    }
                    lit += pt * i.albedo * _LightingAmount;
                    #endif
                }
                // people: their vertex alpha is how shut-in that spot is (under the belt, the chin, in the armpits)
                half occ = lerp(1.0, i.light.a, step(0.5, _FadeByDistance));
                half3 col = (tex.rgb * lit + spec) * occ + _EmissionColor.rgb;
                col = lerp(col, _FlashColor.rgb, _FlashColor.a);
                half3 fogged = MixFog(col, i.fogFactor);
                col = lerp(col, fogged, _FogAmount);
                if (_PS2_Cloud.z > 0.0)
                    col = lerp(col, _PS2_CloudColor.rgb, _FogAmount * _PS2_Cloud.z * smoothstep(_PS2_Cloud.x, _PS2_Cloud.y, distance(i.positionWS, _WorldSpaceCameraPos)));
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing

            struct AttributesD { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct VaryingsD { float4 positionCS : SV_POSITION; float fade : TEXCOORD0; };

            VaryingsD vertDepth(AttributesD input)
            {
                VaryingsD o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = PS2Snap(TransformWorldToHClip(PS2Sway(input.positionOS.xyz, TransformObjectToWorld(input.positionOS.xyz))));
                o.fade = PS2FadeAmount();
                return o;
            }

            half fragDepth(VaryingsD i) : SV_Target { PS2FadeClip(i.fade, i.positionCS.xy); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct AttributesS { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct VaryingsS { float4 positionCS : SV_POSITION; float fade : TEXCOORD0; };

            VaryingsS vertShadow(AttributesS input)
            {
                VaryingsS o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = PS2Sway(input.positionOS.xyz, TransformObjectToWorld(input.positionOS.xyz));
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                o.fade = PS2FadeAmount();
                return o;
            }

            // Unlit things (flames, sparks, blob discs) do not cast shadows.
            half4 fragShadow(VaryingsS i) : SV_Target { clip(_LightingAmount - 0.01); clip(i.fade - 0.5); return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
