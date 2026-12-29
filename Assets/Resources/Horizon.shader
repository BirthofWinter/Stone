Shader "Fate/Horizon" {
 Properties { _MainTex("Sky",2D)="white"{} }
 SubShader { Tags { "Queue"="Background" }
 Pass {
  ZWrite Off Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
  Vary vert(appdata_base i){Vary o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord;return o;}
  fixed4 frag(Vary i):SV_Target {return tex2D(_MainTex,i.uv);}
  ENDCG
 }
 }
}
