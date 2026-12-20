Shader "Dungeon/FallRush"
{
    Properties
    {
        _MainTex ("Canvas",2D)="white" {}
        _Fall ("Speed, danger, pulse, time",Vector)=(0,0,0,0)
        _Style ("Lines, warp, shade",Vector)=(1,1,1,0)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Fall, _Style;
            float hash(float x)
            {
                x=frac(x*.1031);
                x*=x+33.33;
                return frac(x*(x+x));
            }
            float trails(float angle,float r,float count,float seed,float rate,float danger)
            {
                float lane=angle*count;
                float id=floor(lane)+seed;
                float rand=hash(id);
                float phase=frac(_Fall.w*rate*(.72+.5*rand)+hash(id+71));
                float tip=.38+phase*2.15;
                float len=(.48+.46*hash(id+4))*(1+danger*.36);
                float t=(tip-r)/len;
                float taper=saturate(1-abs(t*2-1));
                float x=abs(frac(lane)-(.2+.6*hash(id+3)));
                float width=(.048+.105*rand)*(.08+taper)*(1+danger*.4);
                float aa=clamp(fwidth(angle)*count,.004,.11);
                float streak=1-smoothstep(width,width+aa,x);
                return streak*sqrt(taper)*step(rand,.82+danger*.18)*(.72+.28*hash(id+29));
            }
            half4 frag(v2f_img i):SV_Target
            {
                float2 p=i.uv*2-1;
                float r=length(p);
                float speed=_Fall.x, danger=_Fall.y, pulse=_Fall.z;
                float edge=smoothstep(.38,.72,r);
                float angle=atan2(p.y,p.x+.000001)*.15915494+.5;
                float warp=sin(r*11-_Fall.w*5+angle*18.84956)+.4*sin(r*23-_Fall.w*8);
                angle=frac(angle+warp*edge*(.00065+.003*danger+.0015*pulse)*_Style.y);
                float lines=trails(angle,r,54,11,1.38,danger);
                lines+=trails(angle,r,87,301,1.9,danger)*danger;
                float strength=speed*(.88+.32*danger+.24*pulse);
                float bright=saturate(lines*edge*strength*1.6*_Style.x);
                float fog=smoothstep(.5,1.33,r)*speed*(.23+.48*danger+.13*pulse)*_Style.z;
                fog=min(fog,.72);
                float3 dark=lerp(float3(.065,.035,.075),float3(.34,.028,.014),danger);
                float3 light=lerp(float3(1,.87,.66),float3(1,.54,.23),danger);
                float alpha=bright+fog*(1-bright);
                return half4((light*bright+dark*fog*(1-bright))/max(alpha,.0001),alpha);
            }
            ENDCG
        }
    }
}
