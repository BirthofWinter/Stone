Shader "Fate/Stone" {
 Properties { _Gel("Gel",Float)=0
 _Marble("Marble",Float)=0
 _MainTex ("Pigment", 2D) = "white" {}
 _Glow ("Ember and rim", 2D) = "black" {}
 _Sheen ("Copper highlights", 2D) = "black" {} }
 SubShader {
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Ripple;
   float _Gel;float _Marble; sampler2D _MainTex, _Sheen, _Glow;
   struct Vary {float4 pos:SV_POSITION;float4 color:COLOR;float3 normal:TEXCOORD0;float2 uv:TEXCOORD1;};
   Vary vert(appdata_full input) {
    Vary o;
    // Rounded contact bulge and a narrower waist under compression.
    float h=saturate(input.vertex.y*_Ripple.x);
    float lower=1-smoothstep(0.0,.24,abs(h-.17));
    float upper=1-smoothstep(0.0,.21,abs(h-.48));
    input.vertex.xz*=1+_Ripple.y*(.35*lower-.16*upper);
    o.pos=UnityObjectToClipPos(input.vertex);
    o.normal=UnityObjectToWorldNormal(input.normal);
    o.color=input.color;o.uv=input.texcoord.xy;
    return o;
   }
   fixed4 frag(Vary i):SV_Target{ 
    if(_Gel>.5)return tex2D(_MainTex,i.uv);
    float3 n=normalize(i.normal);
    float key=saturate(dot(n,normalize(float3(-.48,.82,-.51))));
    float edge=saturate(dot(n,normalize(float3(.74,.2,.81))));
    float3 pigment=i.uv.x<0?i.color.rgb:i.color.rgb*tex2D(_MainTex,i.uv).rgb;
    float3 eye=normalize(float3(0,.6,-.8));
    float3 h=normalize(eye+normalize(float3(-.48,.82,-.51)));
    float3 rim=normalize(eye+normalize(float3(.74,.2,.81)));
    float3 sheen=tex2D(_Sheen,i.uv).rgb*step(0,i.uv.x);
    float3 shine=sheen*(pow(saturate(dot(n,h)),28)+float3(.53,.61,.86)*pow(saturate(dot(n,rim)),28));
    float3 glow=tex2D(_Glow,i.uv).rgb*step(0,i.uv.x);
    pigment*=lerp(float3(1,1,1),float3(.88,.88,.94),_Marble);
    shine+=_Marble*float3(.12,.094,.075)*pow(abs(dot(n,h)),25);
    return fixed4(glow+shine+pigment*(float3(.45,.49,.64)+key*float3(.82,.76,.68)+edge*float3(.52,.57,.84)),1);
   }
   ENDCG
  }
 }
}
