Shader "DungeonDeep/SelectiveOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _Crop ("UV bounds", Vector) = (0,0,1,1)
        _Grid ("Pixel grid", Vector) = (26,26,0,0)
        _Blend ("Edge color", Range(0,1)) = .66
        _Grade ("Palette weight", Range(0,1)) = 0
        [PerRendererData] _HitWhite ("Hit white", Range(0,1)) = 0
        _Shade ("Shade", Color) = (0,0,0,1)
        _Mid ("Midtone", Color) = (0,0,0,1)
        _Lit ("Light", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Selout
            #include "UnitySprites.cginc"
            float4 _Crop, _Grid;
            float _Blend;
            float _Grade;
            float _HitWhite;
            half4 _Shade, _Mid, _Lit;
            half4 Pixel(float2 p)
            {
                float2 uv=lerp(_Crop.xy,_Crop.zw,(p+.5)/_Grid.xy);
                half4 c=tex2D(_MainTex,uv);
                c.a*=all(p>=0) && all(p<_Grid.xy);
                return c;
            }
            half4 Selout(v2f i) : SV_Target
            {
                float2 p=floor((i.texcoord-_Crop.xy)/(_Crop.zw-_Crop.xy)*_Grid.xy);
                half4 c=Pixel(p);
                clip(c.a-.42);
                // Borrow the nearest interior hue on lit edges. Retain dark contact edges.
                float2 light=float2(Pixel(p+float2(-1,0)).a<.42,Pixel(p+float2(0,1)).a<.42);
                float2 inward=float2(light.x,-light.y);
                half4 a=Pixel(p+inward), b=Pixel(p+2*inward);
                half3 fill=lerp(a.rgb,b.rgb,.42*step(.42,b.a));
                half w=max(.72*light.x,light.y)*step(.42,a.a);
                c.rgb=lerp(c.rgb,fill,_Blend*w);
                // Quantize only interior colour. Keep the original alpha test and hit tint.
                if(_Grade>0)
                {
                    half value=dot(c.rgb,half3(.32,.55,.13));
                    half3 tone=lerp(half3(.025,.005,.02),_Shade.rgb,step(.045,value));
                    tone=lerp(tone,_Mid.rgb,step(.146,value));
                    tone=lerp(tone,_Lit.rgb,step(.40,value));
                    c.rgb=lerp(c.rgb,tone,_Grade);
                }
                c.a=1;
                c*=i.color;
                c.rgb=lerp(c.rgb,half3(1,1,1),_HitWhite);
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
}
