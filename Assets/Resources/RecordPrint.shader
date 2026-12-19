Shader "RhythmCut/Record Print"
{
    Properties { _MainTex ("Ink", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            sampler2D _MainTex;
            Pixel vert(Input v)
            {
                Pixel p;
                p.pos = UnityObjectToClipPos(v.pos);
                p.uv = v.uv;
                p.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                p.color.rgb = GammaToLinearSpace(p.color.rgb);
                #endif
                return p;
            }
            fixed4 frag(Pixel p):SV_Target { return tex2D(_MainTex, p.uv) * p.color; }
            ENDCG
        }
    }
}
