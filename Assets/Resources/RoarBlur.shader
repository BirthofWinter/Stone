Shader "Fate/RoarBlur" {
 Properties { _MainTex ("Scene",2D)="white" {} }
 SubShader {
  Pass {
   ZTest Always ZWrite Off Cull Off
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Strength,_Suction;
   float4 _Rift;
   float4 _Focus;
   fixed4 frag(v2f_img i):SV_Target {
    if(_Suction>0){
     float2 scale=float2(1280,720);
     float2 axis=_Rift.zw-_Rift.xy;
     float inv=rsqrt(max(100.,dot(axis,axis)));
     float2 dir=axis*inv;
     float2 d=i.uv*scale-_Rift.xy;
     float t=dot(d,dir)*inv;
     float2 normal=float2(dir.y,-dir.x);
     float h=dot(d,normal);
     float width=86-60*saturate(t);
     float mask=saturate(1-h*h/(width*width));
     mask*=mask*saturate(.68+t*3)*saturate((1-t)*3.5);
     float2 shift=-axis*(.215*saturate(t+.15))+normal*(h*.51+7*t);
     float4 sampleColor=tex2D(_MainTex,saturate(i.uv+shift*(mask*_Suction)/scale));
     sampleColor.rgb*=1-float3(.74,.56,.35)*mask*_Suction;
     return sampleColor;
    }
    float2 center=lerp(float2(.5,.5),_Focus.xy,_Focus.w);
    float2 delta=i.uv-center;
    float amount=_Strength;
    if(_Focus.w>.5){
     float d=length(delta*float2(1.77778,1));
     amount*=smoothstep(_Focus.z*1.18,_Focus.z*1.92+.015,d);
     if(amount<.002)return tex2D(_MainTex,i.uv);
    }
    float2 radial=delta*.043;
    half4 col=0;
    for(int j=0;j<24;j++){
     float a=j*2.39996;
     float2 offset=float2(cos(a)*.013,sin(a)*.023)*sqrt((j+.5)/24.);
     col+=tex2D(_MainTex,i.uv+amount*(offset+radial*sin(3.7*j)));
    }
    return col/24;
   }
   ENDCG
  }
 }
}
