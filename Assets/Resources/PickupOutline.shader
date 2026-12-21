Shader "EcoVillage/PickupOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _SpriteUV ("Sprite bounds", Vector) = (0,0,1,1)
        _Padding ("Padding", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _SpriteUV, _Padding;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = lerp(-_Padding.xy, 1.0 + _Padding.xy, v.texcoord.xy);
                o.color = v.color;
                return o;
            }
            float coverage(float2 uv)
            {
                float alpha = tex2D(_MainTex, lerp(_SpriteUV.xy, _SpriteUV.zw, uv)).a;
                return all(uv >= 0) && all(uv <= 1) ? alpha : 0;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float outer = 0;
                float inner = 0;
                [unroll] for (int k = 0; k < 12; k++)
                {
                    float angle = k * 0.52359878;
                    float2 offset = float2(cos(angle), sin(angle)) * _Padding.xy;
                    outer = max(outer, coverage(i.uv + offset));
                    inner = max(inner, coverage(i.uv + offset * 0.65));
                }
                fixed3 color = lerp(fixed3(0.09, 0.045, 0.01), i.color.rgb, inner);
                return fixed4(color, i.color.a * saturate(max(inner, outer) - coverage(i.uv)));
            }
            ENDCG
        }
    }
}
