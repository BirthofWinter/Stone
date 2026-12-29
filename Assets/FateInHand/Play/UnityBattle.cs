using System;
using System.Collections.Generic;
using UnityEngine;
namespace FateInHand.Play {
public sealed class UnityBattle:MonoBehaviour {
 Table table;
 Camera view;
 int version=-1;
 readonly List<Mesh> meshes=new List<Mesh>();
 GameObject stage;
 Material material,horizon;
 Transform backdrop;
 PaintGui ink;
 AudioSource source,resultMusic;int saved;
 string currentMusic=Table.ThemeKey;
 AudioClip victory,defeat;
 readonly System.Collections.Generic.Dictionary<string,AudioSource> players=new System.Collections.Generic.Dictionary<string,AudioSource>();
 bool debugRun,painted;
 PlayerCheck check;
 bool sawZoom;
 double checkStarted;
 void Fail(Exception e){Debug.LogError("FIH_SMOKE_FAILED "+e);enabled=false;Application.Quit(2);}
 void Awake(){
  Application.targetFrameRate=60;
  debugRun=Array.IndexOf(Environment.GetCommandLineArgs(),"-fateSmoke")>=0;
  table=debugRun?PlayerCheck.CreateTable():new Table();table.CopyAddress=text=>GUIUtility.systemCopyBuffer=text;if(!debugRun)table.EnableHistory();ink=new PaintGui();
  view=gameObject.AddComponent<Camera>();
  gameObject.AddComponent<AudioListener>();source=gameObject.AddComponent<AudioSource>();
  foreach(string id in Table.Sounds){
   var player=gameObject.AddComponent<AudioSource>();player.playOnAwake=false;
   player.clip=Resources.Load<AudioClip>(id);player.volume=id=="Reveal"?.21f:.44f;
   players[id]=player;
  }
  table.PlaySound+=id=>{if(players[id].clip)players[id].Play();};
  saved=PlayerPrefs.GetInt("fih.preferences",3);table.Preferences=saved;
  source.playOnAwake=false;source.volume=table.MusicLevel;source.mute=debugRun||!table.music;
  source.loop=table.LoopMusic;source.clip=Resources.Load<AudioClip>(table.MusicTrack);
  resultMusic=gameObject.AddComponent<AudioSource>();resultMusic.playOnAwake=false;resultMusic.loop=false;
  victory=Resources.Load<AudioClip>("Victory");defeat=Resources.Load<AudioClip>("Defeat");
  if(!debugRun&&source.clip)source.Play();
  view.orthographic=true;view.orthographicSize=360;view.farClipPlane=4000;
  view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=C(0x101D32);
  transform.position=new Vector3(0,900,-1200);transform.LookAt(Vector3.zero);
  material=new Material(Resources.Load<Shader>("FateStone"));
  horizon=new Material(Resources.Load<Shader>("Horizon"));
  horizon.mainTexture=Resources.Load<Texture2D>("Dusk");
  var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
  Destroy(quad.GetComponent<Collider>());
  backdrop=quad.transform;backdrop.SetParent(transform,false);backdrop.localPosition=Vector3.forward*3000;
  quad.GetComponent<MeshRenderer>().sharedMaterial=horizon;

  if(debugRun){
   Application.runInBackground=true;
   checkStarted=Time.realtimeSinceStartupAsDouble;
   check=new PlayerCheck(table,Debug.Log);
   try{
    if(!material.shader.isSupported||!horizon.shader.isSupported)throw new Exception("Unsupported shader");
    foreach(var name in new[]{"Dusk","Home","Champions","Hands","Abilities"})
     if(!Resources.Load<Texture2D>(name))throw new Exception("Missing texture "+name);
    foreach(var pair in players)if(!pair.Value.clip)throw new Exception("Missing effect "+pair.Key);
    if(!victory||!defeat)throw new Exception("Missing settlement music");
    if(!source.clip)throw new Exception("Missing score "+table.MusicTrack);
    Debug.Log("FIH_RESOURCES_OK");
   }catch(Exception e){Fail(e);}
  }
 }
 static Color C(int v)=>new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
 void Rebuild(){
  if(stage)Destroy(stage);
  foreach(var mesh in meshes)Destroy(mesh);
  meshes.Clear();
  stage=new GameObject("Skyborne");
  foreach(var part in table.sky.parts){
   var obj=new GameObject("Sculpture");obj.transform.parent=stage.transform;
   obj.transform.position=new Vector3(part.x,part.y,-part.z);
   var verts=new List<Vector3>();var colors=new List<Color>();var tris=new List<int>();
   foreach(var entry in part.faces)foreach(var v in entry.Value){
    tris.Add(verts.Count);verts.Add(new Vector3(v.x,v.y,-v.z));colors.Add(C(entry.Key));
   }
   var mesh=new Mesh();meshes.Add(mesh);
   tris.Reverse();mesh.SetVertices(verts);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
   obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material;
  }
  version=table.sky.revision;
 }
 void OnDestroy(){table?.CloseLan();foreach(var mesh in meshes)Destroy(mesh);if(material)Destroy(material);if(horizon)Destroy(horizon);}
 void Update(){
  if(!debugRun)table.Tick((long)(Time.realtimeSinceStartupAsDouble*1000));
  else try{
   if(Time.realtimeSinceStartupAsDouble-checkStarted>150)throw new Exception("Player timeout");
   if(painted){painted=false;check.Next();}
   if(check.Complete){
    if(!sawZoom)throw new Exception("Camera was not tested");
    Debug.Log("FIH_SMOKE_OK");enabled=false;Application.Quit(0);return;
   }
  }catch(Exception e){Fail(e);return;}
  if(version!=table.sky.revision)Rebuild();
  for(int i=0;i<table.sky.parts.Count;i++){
   var p=table.sky.parts[i];
   var node=stage.transform.GetChild(i);
   node.position=new Vector3(p.x,p.y,-p.z);
   node.localScale=new Vector3(p.sx,p.sy,p.sz);
  }
  var lens=table.cam;
  view.orthographicSize=360/lens.zoom;
  backdrop.localScale=new Vector3(1280/lens.zoom,720/lens.zoom,1);
  transform.position=new Vector3(lens.x,900,-1200-lens.z);
  float ratio=Screen.width*9f/(Screen.height*16);
  view.aspect=16f/9f;view.rect=ratio>1?new Rect((1-1/ratio)/2,0,1/ratio,1):new Rect(0,(1-ratio)/2,1,ratio);
  source.volume=Mathf.MoveTowards(source.volume,table.MusicLevel,Time.unscaledDeltaTime*1.2f);
  source.mute=debugRun||!table.music;
  resultMusic.mute=source.mute;resultMusic.volume=table.MusicLevel;
  if(!debugRun&&currentMusic!=table.MusicTrack){
   currentMusic=table.MusicTrack;
   resultMusic.Stop();
   if(currentMusic==Table.ThemeKey)source.UnPause();
   else{
    source.Pause();resultMusic.clip=currentMusic=="Victory"?victory:defeat;
    if(resultMusic.clip)resultMusic.Play();
   }
  }
  foreach(var entry in players)entry.Value.mute=!table.SoundEnabled(entry.Key);
  if(!debugRun&&saved!=table.Preferences){
   saved=table.Preferences;PlayerPrefs.SetInt("fih.preferences",saved);PlayerPrefs.Save();
  }
  if(debugRun&&table.cam.target==1&&view.orthographicSize<205&&stage.transform.childCount==table.sky.parts.Count)sawZoom=true;
 }
 void OnGUI(){
  float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
  var prior=GUI.matrix;
  GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
  if(Event.current.type==EventType.Repaint){
   var pointer=Event.current.mousePosition;
   table.PointAt((int)pointer.x,(int)pointer.y);table.Paint(ink);painted=true;
  }
  if(debugRun){GUI.matrix=prior;return;}
  if(Event.current.type==EventType.KeyDown&&table.screen!=Front.Lan&&!Event.current.alt&&!Event.current.control&&!Event.current.shift){
    int key=(int)Event.current.keyCode;
    if(key>0&&key<128)table.Shortcut(char.ToUpperInvariant((char)key));
   }
   if(Event.current.type==EventType.KeyDown&&table.screen==Front.Lan){
   table.TypeAddress(Event.current.keyCode==KeyCode.Backspace?'\b':Event.current.character);
  }
  if(Event.current.type==EventType.ScrollWheel&&table.records){
   table.ScrollHistory(Math.Sign(Event.current.delta.y));Event.current.Use();
  }
  if((Event.current.type==EventType.MouseDown&&Event.current.button==1)||(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape)){
   table.CancelAction();Event.current.Use();
  }
  if(Event.current.type==EventType.MouseDown&&Event.current.button==0){
   Vector2 p=Event.current.mousePosition;table.Click((int)p.x,(int)p.y);Event.current.Use();
  }
  GUI.matrix=prior;
 }
 class PaintGui:Ink {
  GUIStyle style;
  readonly Texture2D home=Resources.Load<Texture2D>("Home");
  public override void Home(){GUI.DrawTexture(new Rect(0,0,1280,720),home);}
  readonly Texture2D champions=Resources.Load<Texture2D>("Champions");
  public override void Art(int x,int y,int w,int h,int a,int b,int sw,int sh){
   GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),champions,new Rect(a/1672f,1-(b+sh)/941f,sw/1672f,sh/941f));
  }
  readonly Texture2D abilities=Resources.Load<Texture2D>("Abilities");
  public override void Icon(int id,int x,int y,int size,bool enabled=true){
   GUI.color=enabled?Color.white:new Color(.36f,.36f,.36f,1);
   GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),abilities,new Rect(id%4*.25f+.003f,.753f-id/4*.25f,.244f,.244f));
   GUI.color=Color.white;
  }
  static readonly Dictionary<int,Texture2D> discs=new Dictionary<int,Texture2D>();
  public override void Oval(int x,int y,int rx,int ry,int color,int line=0){
   int key=rx*1000+line;
   if(!discs.TryGetValue(key,out var tex)){
    int n=256;tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
    var pixels=new Color32[n*n];
    for(int j=0;j<n;j++)for(int i=0;i<n;i++){
     float r=Mathf.Sqrt((i-127.5f)*(i-127.5f)+(j-127.5f)*(j-127.5f));
     float alpha=line==0?Mathf.Clamp01(128-r):Mathf.Clamp01(1+line*63f/rx-Mathf.Abs(124-r));
     pixels[j*n+i]=new Color32(255,255,255,(byte)(255*alpha));
    }
    tex.SetPixels32(pixels);tex.Apply(false,true);discs.Add(key,tex);
   }
   GUI.color=C(color);GUI.DrawTexture(new Rect(x-rx,y-ry,rx*2,ry*2),tex);GUI.color=Color.white;
  }
  readonly Texture2D atlas=Resources.Load<Texture2D>("Hands");
  public override void Dim(){
   GUI.color=new Color(.02f,.04f,.11f,.64f);
   GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);GUI.color=Color.white;
  }
  public override void Sprite(int x,int y,int w,int h,int a,int b,int sw,int sh){
   GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),atlas,new Rect(a/1600f,1-(b+sh)/900f,sw/1600f,sh/900f));
  }
  public override void Box(int x,int y,int w,int h,int color){
   GUI.color=C(color);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
  }
  public override void Label(int x,int y,int w,int h,string value,int size,int color){
   if(style==null)style=new GUIStyle{alignment=TextAnchor.MiddleCenter,font=Font.CreateDynamicFontFromOSFont(new[]{"SimSun","Microsoft YaHei","Arial"},20),clipping=TextClipping.Clip};
   style.normal.textColor=C(color);style.fontSize=size;GUI.Label(new Rect(x,y,w,h),value,style);
  }
 }
}
}
