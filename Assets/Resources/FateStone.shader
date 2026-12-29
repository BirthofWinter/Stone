Shader "Fate/Stone" {
 SubShader {
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Vary {float4 pos:SV_POSITION;float4 color:COLOR;};
   Vary vert(appdata_full input) {
    Vary o;
    o.pos=UnityObjectToClipPos(input.vertex);
    float3 n=UnityObjectToWorldNormal(input.normal);
    float light=0.54+0.64*saturate(dot(n,normalize(float3(-0.5,0.85,-0.38))));
    o.color=float4(input.color.rgb*light,1);
    return o;
   }
   fixed4 frag(Vary i):SV_Target{return i.color;}
   ENDCG
  }
 }
}
