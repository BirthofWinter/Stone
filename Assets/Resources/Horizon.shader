Shader "Fate/Horizon" {
 Properties { _MainTex("Sky",2D)="white"{} _Mist("Cloud banks",2D)="black"{} _Battle("Arena",Float)=0 }
 SubShader { Tags { "Queue"="Background" }
 Pass {
  ZWrite Off Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex, _Mist; float _Battle;
  struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
  Vary vert(appdata_base i){Vary o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord;return o;}
  fixed4 frag(Vary i):SV_Target {
   fixed4 sky=tex2D(_MainTex,i.uv);
   float2 p=float2(i.uv.x,1-i.uv.y)*float2(1280,720);
   float m=_Battle*saturate((1-length((i.uv-.5)/float2(.6,.65)))/.38);
   fixed4 high=tex2D(_Mist,(p-float2(_Time.y*5,78))/float2(1520,416));
   fixed4 low=tex2D(_Mist,(p-float2(_Time.y*12+381,362))/float2(1160,340));
   high.a*=step(78,p.y)*step(p.y,494);
   low.a*=step(362,p.y)*step(p.y,702);
   sky.rgb=lerp(sky.rgb,high.rgb,high.a*m*.62);
   sky.rgb=lerp(sky.rgb,low.rgb,low.a*m*.88);
   return sky;}
  ENDCG
 }
 }
}
