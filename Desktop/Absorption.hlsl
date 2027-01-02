sampler2D board : register(s0);
float2 source : register(c0);
float2 sink : register(c1);
float power : register(c2);
float4 main(float2 uv:TEXCOORD0):COLOR {
 float2 scale=float2(1280,720);
 float2 axis=sink-source;
 float inv=rsqrt(max(100,dot(axis,axis)));
 float2 dir=axis*inv;
 float2 d=uv*scale-source;
 float t=dot(d,dir)*inv;
 float2 normal=float2(-dir.y,dir.x);
 float h=dot(d,normal);
 float width=86-60*saturate(t);
 float mask=saturate(1-h*h/(width*width));
 mask*=mask*saturate(0.68+t*3)*saturate((1-t)*3.5);
 float2 offset=-axis*(.215*saturate(t+.15))+normal*(h*.51+7*t);
 float4 col=tex2D(board,saturate(uv+offset*(mask*power)/scale));
 col.rgb*=1-float3(.74,.56,.35)*mask*power;
 return col;
}
