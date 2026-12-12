Shader "Jinling/City"
{
    Properties
    {
        [MainColor] _Color("底色", Color) = (1,1,1,1)
        _Glow("保留原色", Range(0,1)) = 0
        _ShadowTint("背光面", Color) = (.52,.54,.84,1)
        _MistColor("远景雾色", Color) = (.70,.89,.88,1)
        _Grain("纸面颗粒", Range(0,.2)) = .065
        [HideInInspector] _VertexInk("河房顶点设色", Float) = 0
        [HideInInspector] _Darkness("收束", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "CityInk"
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
                float4 _Color, _ShadowTint, _MistColor;
                float _Glow, _Grain, _Darkness, _VertexInk;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; half4 ink : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 ink : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                float3 n = TransformObjectToWorldNormal(v.normalOS, false);
                // Faceted inks, with distant silhouettes fading into the same horizon as the river.
                half facing = dot(n, float3(-.41, .83, -.37));
                half shade = facing > .50h ? 0 : (facing > -.16h ? .24h : .66h);
                half3 shaded = lerp(_Color.rgb, _ShadowTint.rgb * (.42h + .58h * _Color.rgb), shade);
                shaded = lerp(shaded, v.ink.rgb, _VertexInk);
                half mist = smoothstep(24.0, 73.0, o.positionCS.w) * .82h;
                o.ink = lerp(lerp(shaded, _MistColor.rgb, mist), _Color.rgb, _Glow);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                return half4(PrintInk(i.ink, i.positionCS.xy, _Grain) * (1 - _Darkness), 1);
            }
            ENDHLSL
        }
    }
}
