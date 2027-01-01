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
   float _Strength;
   fixed4 frag(v2f_img i):SV_Target {
    float2 radial=(i.uv-.5)*.043;
    half4 col=0;
    for(int j=0;j<24;j++){
     float a=j*2.39996;
     float2 offset=float2(cos(a)*.013,sin(a)*.023)*sqrt((j+.5)/24.);
     col+=tex2D(_MainTex,i.uv+_Strength*(offset+radial*sin(3.7*j)));
    }
    return col/24;
   }
   ENDCG
  }
 }
}
