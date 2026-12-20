Shader "Dungeon/Undertow"
{
 Properties { _MainTex ("Frame",2D)="black" {} _Phase ("Time",Float)=0 }
 SubShader
 {
  Cull Off ZWrite Off ZTest Always
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Phase;
   float4 frag(v2f_img i):SV_Target
   {
    float t=_Phase;
    float2 uv=i.uv;
    float2 p=uv-.5;
    float r=length(p);
    float amount=smoothstep(0,.45,t)*(1-.8*smoothstep(.6,1.9,t));
    uv+=amount*(float2(sin(uv.y*36-t*7),cos(uv.x*21+t*4))*.013
        +p/max(.025,r)*sin(42*r-t*9)*.022);
    float3 col=tex2D(_MainTex,saturate(uv)).rgb;
    float fade=smoothstep(0,1.55,t);
    return float4(lerp(col,col*float3(.065,.08,.13),fade),1);
   }
   ENDCG
  }
 }
}
