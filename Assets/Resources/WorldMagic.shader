Shader "Fate/WorldMagic" {
 Properties {
  _MainTex ("Surface",2D)="white" {}
  _Tint ("Tint",Color)=(1,1,1,1)
  _Write ("Depth",Float)=0
 }
 SubShader {
  Pass {
   Cull Off ZWrite [_Write] Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   fixed4 _Tint;
   struct outputVertex {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;};
   outputVertex vert(float4 v:POSITION,float2 uv:TEXCOORD0){
    outputVertex o;o.pos=UnityObjectToClipPos(v);o.world=v.xyz;o.uv=uv;return o;
   }
   fixed4 frag(outputVertex i):SV_Target{
    float3 n=normalize(cross(ddx(i.world),ddy(i.world)));
    return tex2D(_MainTex,i.uv)*fixed4(_Tint.rgb*(0.68+0.51*abs(dot(n,float3(-0.36,0.81,-0.46)))),_Tint.a);
   }
   ENDCG
  }
 }
}
