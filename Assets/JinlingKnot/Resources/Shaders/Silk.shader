Shader "Jinling/Silk"
{
    Properties
    {
        _Indigo("起色 · 靛青", Color) = (.36,.29,.89,1)
        _Blue("过渡 · 湖蓝", Color) = (.31,.73,1,1)
        _Mint("亮色 · 薄荷", Color) = (.72,1,.82,1)
        _UnderInk("下穿叠色", Color) = (.14,.11,.55,1)
        _CrossingStrength("挑压深浅", Range(0,1)) = .90
        _Grain("纸面颗粒", Range(0,.2)) = .07
        _Width("横向增宽", Range(1,1.8)) = 1.4
        [HideInInspector] _Clock("织结时间", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "SilkInk"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZTest LEqual
            ZWrite On
            Blend Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PrintSurface.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Indigo, _Blue, _Mint, _UnderInk;
                float _CrossingStrength, _Grain, _Width, _Clock;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                // RopeMesh UV1: birth time, lower-strand coverage, second-strand arrival time.
                float3 weave : TEXCOORD1;
            };
            struct Varyings { float4 positionCS : SV_POSITION; half2 mask : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                // Widen only in the river plane. Leave the vertical gap at crossings intact.
                v.positionOS.xz += v.normalOS.xz * (.16 * (_Width - 1.0));
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.mask.x = v.weave.y * smoothstep(0, .055, _Clock - v.weave.z);
                o.mask.y = saturate(1 - max(0, _Clock - v.weave.x) * 4);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                half t = saturate(dot(uv, float2(.72, .56)) - .055);
                half3 ink = lerp(_Indigo.rgb, _Blue.rgb, smoothstep(0, .48, t));
                ink = lerp(ink, _Mint.rgb, smoothstep(.38, .92, t));
                ink = lerp(ink, _Mint.rgb, i.mask.y * .20h);
                ink = lerp(ink, _UnderInk.rgb, i.mask.x * _CrossingStrength);
                return half4(PrintInk(ink, i.positionCS.xy, _Grain), 1);
            }
            ENDHLSL
        }
    }
}
