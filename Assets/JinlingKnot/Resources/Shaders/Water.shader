Shader "Jinling/Water"
{
    Properties
    {
        _DeepColor("近水", Color) = (.10,.31,.61,1)
        _ShallowColor("远水", Color) = (.31,.72,.78,1)
        _HorizonColor("水天雾色", Color) = (.67,.87,.88,1)
        _FoamColor("水纹", Color) = (.83,.95,.85,1)
        _FoamWidth("岸线宽度", Range(.02,.6)) = .11
        _ReflectionStrength("倒影浓度", Range(0,1)) = .34
        _Grain("纸面颗粒", Range(0,.2)) = .059
        [HideInInspector] _ReflectionTex("倒影", 2D) = "black" {}
        [HideInInspector] _ShoreDistance("岸距", 2D) = "white" {}
        [HideInInspector] _HasReflection("倒影可用", Float) = 0
        [HideInInspector] _Darkness("收束", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Name "WaterInk"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZTest LEqual
            ZWrite On
            Blend Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PrintSurface.hlsl"

            TEXTURE2D(_ReflectionTex); SAMPLER(sampler_ReflectionTex);
            TEXTURE2D(_ShoreDistance); SAMPLER(sampler_ShoreDistance);
            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor, _ShallowColor, _FoamColor, _HorizonColor;
                float _FoamWidth, _ReflectionStrength, _Grain, _HasReflection, _Darkness;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 river : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(world);
                o.river = world.xz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float2 p = i.river;
                float shore = SAMPLE_TEXTURE2D_LOD(_ShoreDistance, sampler_ShoreDistance, (p + 32) / 64, 0).r;
                shore += length(max(abs(p) - 32, 0));
                half3 ink = lerp(_DeepColor.rgb, _ShallowColor.rgb, smoothstep(-.12, 1.12, uv.y));
                ink = lerp(ink, _FoamColor.rgb, .18h * (1 - smoothstep(0, 2.4, shore)));

                float aa = max(.012, fwidth(shore));
                float edge = 1 - smoothstep(_FoamWidth - aa, _FoamWidth + aa, shore);
                float riverDistance = length(_WorldSpaceCameraPos.xz - p);
                // Keep vertical detail from the filtered mirror. Break up the silhouette
                // sideways, with the smallest displacement by the mooring posts.
                float row = floor(uv.y * 240);
                float seed = PrintHash(float2(row, 4));
                float t = _Time.y * .72;
                float drift = sin(uv.y * 121 + t) + .55 * sin(row * 1.4 - t);
                float2 mirrorUV = uv;
                mirrorUV.x += drift * lerp(.001, .0045, smoothstep(0, 4, shore));
                half3 reflected = SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, saturate(mirrorUV)).rgb;
                half mask = smoothstep(.10, .34, max(reflected.r, max(reflected.g, reflected.b)));
                half density = lerp(.56h, 1.0h, seed);
                ink = lerp(ink, reflected, _HasReflection * _ReflectionStrength * mask * density);

                float2 grid = p * float2(.42, 1.7);
                float phase = PrintHash(floor(grid));
                float2 d = abs(frac(grid) - .5);
                float dash = (1 - smoothstep(.07, .15, d.x)) * (1 - smoothstep(.018, .065, d.y));
                float life = saturate(sin(_Time.y * .7 + phase * 72));
                float ripple = dash * step(.86, phase) * life * (1 - smoothstep(18, 48, riverDistance));
                ink = lerp(ink, _FoamColor.rgb, max(edge * .67, ripple * .44));
                // The river ends at +/-80. Blend into the camera clear colour
                // before that edge, even when the follow camera hugs a bank.
                float mist = max(smoothstep(30, 64, riverDistance), smoothstep(56, 79, max(abs(p.x), abs(p.y))));
                ink = lerp(PrintInk(ink, i.positionCS.xy, _Grain), _HorizonColor.rgb, mist);
                return half4(ink * (1 - _Darkness), 1);
            }
            ENDHLSL
        }
    }
}
