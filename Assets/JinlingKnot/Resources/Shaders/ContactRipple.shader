Shader "Jinling/ContactRipple"
{
    Properties
    {
        [MainColor] _Color("船边水纹", Color) = (.84,.94,.83,.65)
        [HideInInspector] _Darkness("收束", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+4" }
        Pass
        {
            Name "ContactRippleInk"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Darkness;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv * 2 - 1;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                float wave = abs(frac(r * 4 - _Time.y * .35) - .5);
                float aa = max(fwidth(r) * 4, .025);
                float ring = 1 - smoothstep(.035, .035 + aa, wave);
                float gaps = smoothstep(-.5, .15, sin(i.uv.x * 8 + r * 9 + _Time.y * .2));
                float fade = smoothstep(.35, .55, r) * (1 - smoothstep(.78, 1, r));
                return half4(_Color.rgb, ring * gaps * fade * _Color.a * (1 - _Darkness));
            }
            ENDHLSL
        }
    }
}
