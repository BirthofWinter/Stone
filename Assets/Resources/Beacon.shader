Shader "Fate/Beacon" {
 Properties { _Glow("Glow",Float)=0 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Glow;
   struct Vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   Vary vert(appdata_base v){Vary o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
   fixed4 frag(Vary i):SV_Target{
    float r=length(i.uv-.5)*2;
    if(_Glow>2.5){
     float3 hue=_Glow<3.5?float3(.043,.59,1):float3(1,.137,.30);
     float3 rim=_Glow<3.5?float3(.60,.98,1):float3(1,.79,.69);
     float core=1-smoothstep(.003,.027,abs(r-.71));
     float inner=1-smoothstep(.003,.021,abs(r-.61));
     float glow=saturate(.95-abs(r-.72)*3.6);
     float a=saturate(.38*(1-smoothstep(0,.60,r))+glow*glow+.61*(1-smoothstep(.04,.072,abs(r-.72)))+.45*inner);
     return fixed4(lerp(lerp(float3(.07,.04,.15),hue,smoothstep(.45,.59,r)),rim,max(core,inner)),a);
    }
    float a=pow(saturate(1-r),lerp(1.1,2,saturate(_Glow)));
    return fixed4(_Glow>1.5?float3(1,.58,.11):lerp(float3(.02,.04,.08),float3(.19,.68,1),_Glow),a*.72);
   }
   ENDCG
  }
 }
}
