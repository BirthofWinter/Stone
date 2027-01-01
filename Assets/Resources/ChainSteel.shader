Shader "Fate/ChainSteel" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct Vertex { float4 pos:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Output { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; };
   Output vert(Vertex v){
    UNITY_SETUP_INSTANCE_ID(v);
    Output o;o.pos=UnityObjectToClipPos(v.pos);o.normal=UnityObjectToWorldNormal(v.normal);return o;
   }
   fixed4 frag(Output i):SV_Target{
    float3 n=normalize(i.normal),eye=float3(0,.6,-.8);
    float3 light=normalize(float3(-.48,.82,-.51));
    float shine=pow(saturate(dot(n,normalize(eye+light))),21);
    float rim=pow(1-saturate(dot(n,eye)),3);
    float3 c=float3(.13,.10,.23)+float3(.35,.31,.49)*saturate(dot(n,light));
    c+=float3(.37,.2,.85)*rim+float3(1,.94,1)*shine;
    return fixed4(c,1);
   }
   ENDCG
  }
 }
}
