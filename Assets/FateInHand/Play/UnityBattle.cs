using System;
using System.Collections.Generic;
using UnityEngine;
namespace FateInHand.Play {
public sealed class UnityBattle:MonoBehaviour {
 Table table;
 Camera view;
 int version=-1;
 readonly List<Mesh> meshes=new List<Mesh>();
 readonly Dictionary<Sky.Terrain,Mesh> terrainMeshes=new Dictionary<Sky.Terrain,Mesh>();
 GameObject stage;
 Material material,horizon;
 Texture2D mist;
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
  gelProperties=new MaterialPropertyBlock();
  rippleId=Shader.PropertyToID("_Ripple");
  Application.targetFrameRate=Mathf.Clamp((int)Math.Round(Screen.currentResolution.refreshRateRatio.value),60,144);
  if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
   QualitySettings.antiAliasing=Math.Max(4,QualitySettings.antiAliasing);
  debugRun=Array.IndexOf(Environment.GetCommandLineArgs(),"-fateSmoke")>=0;
  Sky.LoadMort(Resources.Load<TextAsset>("Mort").bytes);
  Sky.LoadMimic(Resources.Load<TextAsset>("Mimic").bytes);
  Sky.LoadAurien(Resources.Load<TextAsset>("Aurien").bytes);
  Sky.LoadIgnis(Resources.Load<TextAsset>("Ignis").bytes);
  table=debugRun?PlayerCheck.CreateTable():new Table();table.CopyAddress=text=>GUIUtility.systemCopyBuffer=text;if(!debugRun)table.EnableHistory();ink=new PaintGui();
  table.WarmMagic();
  RenderMagic();
  view=gameObject.AddComponent<Camera>();
  gameObject.AddComponent<AudioListener>();source=gameObject.AddComponent<AudioSource>();
  foreach(string id in Table.Sounds){
   var player=gameObject.AddComponent<AudioSource>();player.playOnAwake=false;
   player.clip=Resources.Load<AudioClip>(id);if(player.clip)player.clip.LoadAudioData();player.volume=Table.SoundLevel(id);
   players[id]=player;
  }
  table.PlaySound+=id=>{if(players[id].clip)players[id].Play();};
  saved=PlayerPrefs.GetInt("fih.preferences",3);table.Preferences=saved;
  source.playOnAwake=false;source.volume=table.MusicLevel;source.mute=debugRun||!table.music;
  source.loop=table.LoopMusic;source.clip=Resources.Load<AudioClip>(table.MusicTrack);
  resultMusic=gameObject.AddComponent<AudioSource>();resultMusic.playOnAwake=false;resultMusic.loop=false;
  victory=Resources.Load<AudioClip>("Victory");defeat=Resources.Load<AudioClip>("Defeat");
  if(!debugRun&&source.clip)source.Play();
  view.allowMSAA=true;view.orthographic=true;view.orthographicSize=360;view.farClipPlane=4000;
  view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=C(0x101D32);
  transform.position=new Vector3(0,900,-1200);transform.LookAt(Vector3.zero);
  material=new Material(Resources.Load<Shader>("FateStone"));
  horizon=new Material(Resources.Load<Shader>("Horizon"));
  horizon.mainTexture=Resources.Load<Texture2D>("Dusk");
  mist=new Texture2D(CloudSea.W,CloudSea.H,TextureFormat.RGBA32,false);
  byte[] buf=CloudSea.Pixels();
  for(int i=0;i<buf.Length;i+=4){byte blue=buf[i];buf[i]=buf[i+2];buf[i+2]=blue;}
  mist.LoadRawTextureData(buf);mist.Apply(false,true);
  horizon.SetTexture("_Mist",mist);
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
    foreach(var name in new[]{"Dusk","Astrolabe","Basalt","Twilight","Home","Champions","Hands","Abilities"})
     if(!Resources.Load<Texture2D>(name))throw new Exception("Missing texture "+name);
    foreach(var pair in players)if(!pair.Value.clip)throw new Exception("Missing effect "+pair.Key);
    if(!victory||!defeat)throw new Exception("Missing settlement music");
    if(!source.clip)throw new Exception("Missing score "+table.MusicTrack);
    Debug.Log("FIH_RESOURCES_OK");
   }catch(Exception e){Fail(e);}
  }
 }
 static Color C(int v)=>new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
 readonly Material[] skins=new Material[11];
 Material Skin(int index){
  if(skins[index])return skins[index];
  var texture=new Texture2D(2,2,TextureFormat.RGB24,false);
  if(!texture.LoadImage(Resources.Load<TextAsset>(index==Sky.MortAtlas?"MortPaint":index==Sky.MimicAtlas?"MimicGel":index==Sky.AurienAtlas?"AurienAlbedo":"Ignis"+index).bytes,true))throw new InvalidOperationException("Ignis atlas");
  texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
  if(index==Sky.MimicAtlas||index==Sky.MortAtlas){
   var gel=new Material(material){mainTexture=texture};gel.SetFloat("_Gel",1);return skins[index]=gel;
  }
  var sheen=new Texture2D(2,2,TextureFormat.RGB24,false,true);
  if(!sheen.LoadImage(Resources.Load<TextAsset>("Sheen"+index).bytes,true))throw new InvalidOperationException("Ignis sheen");
  sheen.wrapMode=TextureWrapMode.Clamp;sheen.filterMode=FilterMode.Bilinear;
  var painted=new Material(material){mainTexture=texture};
  painted.SetTexture("_Sheen",sheen);
  var glow=new Texture2D(2,2,TextureFormat.RGB24,false);
  if(!glow.LoadImage(Resources.Load<TextAsset>("Glow"+index).bytes,true))throw new InvalidOperationException("Ignis glow");
  glow.wrapMode=TextureWrapMode.Clamp;glow.filterMode=FilterMode.Bilinear;
  painted.SetTexture("_Glow",glow);
  return skins[index]=painted;
 }
 readonly Dictionary<Sky.SmoothGroup,Mesh> dragonBatches=new Dictionary<Sky.SmoothGroup,Mesh>();
 readonly List<(Transform node,Sky.Bubble bubble,int seed)> floating=new List<(Transform,Sky.Bubble,int)>();
 readonly List<(Transform node,Sculpture owner,Sky.JointBatch joint)> joints=new List<(Transform,Sculpture,Sky.JointBatch)>();
 // Local ripple on the lower shell. Keep the surface at the eyes and sprout stable.
 readonly List<(Renderer renderer,Transform node,Sky.JointBatch joint)> shells=new List<(Renderer,Transform,Sky.JointBatch)>();
 MaterialPropertyBlock gelProperties;
 int rippleId;
 readonly Dictionary<Transform,Transform[]> dragonSkeletons=new Dictionary<Transform,Transform[]>();
 Mesh PrepareMesh(Sky.SmoothGroup batch){
  var skin=batch as Sky.DragonBatch;
  if(!dragonBatches.TryGetValue(batch,out var mesh)){
   int n=batch.Count;
   var positions=new Vector3[n];var normals=new Vector3[n];var coords=new Vector2[n];var indices=new int[n];
   for(int i=0;i<n;i++){
    var p=batch[i];var normal=batch.normals[i];var uv=batch.uv[i];
    positions[i]=new Vector3(p.x,p.y,-p.z);normals[i]=new Vector3(normal.x,normal.y,-normal.z);
    coords[i]=new Vector2(uv.x,1-uv.y);indices[i]=n-1-i;
   }
   mesh=new Mesh{vertices=positions,normals=normals,uv=coords,triangles=indices};
   if(skin!=null&&skin.Blended){
    var weights=new BoneWeight[n];
    for(int i=0;i<n;i++){
     float f=skin.binding[3*i+2]/255f;int a=skin.binding[3*i],b=skin.binding[3*i+1];
     weights[i]=new BoneWeight{boneIndex0=f>.5f?b:a,boneIndex1=f>.5f?a:b,weight0=Mathf.Max(f,1-f),weight1=Mathf.Min(f,1-f)};
    }
    var bind=new Matrix4x4[16];
    for(int i=0;i<16;i++)bind[i]=Matrix4x4.identity;
    mesh.bindposes=bind;mesh.boneWeights=weights;
   }
   mesh.UploadMeshData(true);dragonBatches.Add(batch,mesh);
  }
  return mesh;
 }
 void AttachDragon(Transform parent,Sky.SmoothGroup batch,Sculpture owner){
  var skin=batch as Sky.DragonBatch;
  var mesh=PrepareMesh(batch);
  var node=new GameObject(batch.atlas==Sky.MortAtlas?"Mort":batch.atlas==Sky.MimicAtlas?"Mimic":batch.atlas==Sky.AurienAtlas?"Aurien":"Ignis");node.transform.SetParent(parent,false);
  if(skin!=null&&skin.Blended){
   if(!dragonSkeletons.TryGetValue(parent,out var rig)){
    rig=new Transform[16];dragonSkeletons.Add(parent,rig);
    for(int i=0;i<rig.Length;i++){
     rig[i]=new GameObject("Ignis "+i).transform;rig[i].SetParent(parent,false);
     joints.Add((rig[i],owner,skin.bones[i]));
    }
   }
   var skinned=node.AddComponent<SkinnedMeshRenderer>();
   skinned.sharedMesh=mesh;skinned.rootBone=parent;skinned.bones=rig;skinned.quality=SkinQuality.Bone2;
   skinned.localBounds=new Bounds(Vector3.up*50,Vector3.one*320);
   skinned.sharedMaterial=Skin(batch.atlas);return;
  }
  if(batch is Sky.JointBatch joint&&(joint.atlas!=Sky.MimicAtlas||Sky.GelAnimated))joints.Add((node.transform,owner,joint));
  if(batch is Sky.Bubble bead&&!Sky.GelAnimated)floating.Add((node.transform,bead,parent.GetSiblingIndex()));
  node.AddComponent<MeshFilter>().sharedMesh=mesh;
  var renderer=node.AddComponent<MeshRenderer>();
  renderer.sharedMaterial=Skin(batch.atlas);
  if(batch is Sky.JointBatch gel&&batch.atlas==Sky.MimicAtlas&&(gel.bone==0||gel.bone==4))
   shells.Add((renderer,node.transform,gel));
 }
 readonly Material[] ground=new Material[7];
 void AddTerrain(Transform parent,Sky.Terrain part){
  if(!terrainMeshes.TryGetValue(part,out var mesh)){
   int n=part.Count;
   var verts=new Vector3[n];var uv=new Vector2[n];var indices=new int[n];
   for(int j=0;j<n;j++){
    var p=part[j];verts[j]=new Vector3(p.x,p.y,-p.z);
    uv[j]=new Vector2(part.uv[j].x,1-part.uv[j].y);indices[j]=n-1-j;
   }
   mesh=new Mesh{vertices=verts,uv=uv,triangles=indices};
   mesh.RecalculateNormals();terrainMeshes.Add(part,mesh);
  }
  var node=new GameObject("Stonework");node.transform.SetParent(parent,false);
  if(!ground[part.tile]&&part.tile>=2){
   var fx=new Material(Resources.Load<Shader>("Beacon"));
   fx.SetFloat("_Glow",part.tile-2);ground[part.tile]=fx;
  }
  if(!ground[part.tile])ground[part.tile]=new Material(material){mainTexture=Resources.Load<Texture2D>(part.tile==0?"Astrolabe":"Basalt")};
  if(part.tile==0)ground[0].SetFloat("_Marble",1);
  node.AddComponent<MeshFilter>().sharedMesh=mesh;
  node.AddComponent<MeshRenderer>().sharedMaterial=ground[part.tile];
 }
 void Rebuild(){
  table.sky.WarmForms(table.game,body=>{Skin(body.atlas);PrepareMesh(body);});
  joints.Clear();floating.Clear();shells.Clear();dragonSkeletons.Clear();
  horizon.SetFloat("_Battle",table.game==null?0:1);
  horizon.mainTexture=Resources.Load<Texture2D>(table.game==null?"Dusk":"Twilight");
  if(stage){stage.SetActive(false);Destroy(stage);}
  foreach(var mesh in meshes)Destroy(mesh);
  meshes.Clear();
  stage=new GameObject("Skyborne");
  foreach(var part in table.sky.parts){
   var obj=new GameObject("Sculpture");obj.transform.parent=stage.transform;
   obj.transform.position=new Vector3(part.x,part.y,-part.z);
   var verts=new List<Vector3>();var colors=new List<Color>();var tris=new List<int>();
   foreach(var entry in part.faces){
    if(entry.Value is Sky.Terrain tile){AddTerrain(obj.transform,tile);continue;}
    if(entry.Value is Sky.SmoothGroup batch){AttachDragon(obj.transform,batch,part);continue;}
    foreach(var v in entry.Value){
     tris.Add(verts.Count);verts.Add(new Vector3(v.x,v.y,-v.z));colors.Add(C(entry.Key));
    }
   }
   var mesh=new Mesh();meshes.Add(mesh);
   tris.Reverse();mesh.SetVertices(verts);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
   obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=material;
  }
  version=table.sky.revision;
 }
 Mesh[] worldMeshes;
 Material[] worldMats;
 Material roarBlur;
 readonly List<Vector2> surfaceUV=new List<Vector2>();
 Texture2D burnMask;
 readonly List<Texture2D> magicMaps=new List<Texture2D>();
 readonly List<Vector3> magicVertices=new List<Vector3>();
 Mesh steelLink;
 Material steel;
 readonly Matrix4x4[] linkPoses=new Matrix4x4[512];
 void RenderChains(){
  if(table.links.Count==0)return;
  if(!steelLink){
   var pos=ChainSteel.vertices.ConvertAll(p=>new Vector3(p.x,p.y,p.z));
   var norm=ChainSteel.normals.ConvertAll(p=>new Vector3(p.x,p.y,p.z));
   steelLink=new Mesh();steelLink.SetVertices(pos);steelLink.SetNormals(norm);
   steelLink.SetTriangles(ChainSteel.triangles,0);steelLink.UploadMeshData(true);
   steel=new Material(Resources.Load<Shader>("ChainSteel")){enableInstancing=SystemInfo.supportsInstancing};
  }
  Vector4 Axis(Pt p)=>new Vector4(p.x,p.y,-p.z,0);
  int count=0;
  foreach(var link in table.links){
   Pt p=link.center;
   var pose=new Matrix4x4(Axis(link.axis),Axis(link.side),-Axis(link.normal),new Vector4(p.x,p.y,-p.z,1));
   if(!steel.enableInstancing){Graphics.DrawMesh(steelLink,pose,steel,0,view);continue;}
   linkPoses[count++]=pose;
   if(count==linkPoses.Length){Draw(count);count=0;}
  }
  if(count>0)Draw(count);
  void Draw(int n)=>Graphics.DrawMeshInstanced(steelLink,0,steel,linkPoses,n,null,UnityEngine.Rendering.ShadowCastingMode.Off,false,0,view);
 }
 void RenderMagic(){
  RenderChains();
  if(worldMeshes==null){
   worldMeshes=new Mesh[table.magic.Length];
   worldMats=new Material[worldMeshes.Length];
   burnMask=new Texture2D(MagicMesh.Side,MagicMesh.Side,TextureFormat.Alpha8,false,true){wrapMode=TextureWrapMode.Clamp};
   burnMask.LoadRawTextureData(MagicMesh.BurnMask());burnMask.Apply(false,true);magicMaps.Add(burnMask);
  }
  for(int i=0;i<worldMeshes.Length;i++){
   var m=table.magic[i];if(!m.Visible&&m.surface==0)continue;
   if(!worldMeshes[i]){
    worldMeshes[i]=new Mesh();worldMeshes[i].MarkDynamic();
    var mat=worldMats[i]=new Material(Resources.Load<Shader>("WorldMagic"));
    Color tint=C(m.rgb);tint.a=m.opacity/255f;mat.SetColor("_Tint",tint);
    if(m.surface!=0){
     var map=new Texture2D(MagicMesh.Side,MagicMesh.Side,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
     map.LoadRawTextureData(m.Texture());map.Apply(true,true);
     if(m.Fire)mat.SetTexture("_BurnMask",burnMask);
     magicMaps.Add(map);mat.mainTexture=map;
    }
    mat.SetInt("_Write",m.opacity==255?1:0);
    mat.renderQueue=m.opacity==255?2450:3000+i;
   }
   if(!m.Visible)continue;
   if(m.Fire)worldMats[i].SetFloat("_Burn",m.burn);
   var mesh=worldMeshes[i];
   Matrix4x4 placement=Matrix4x4.identity;
   if(m.orbital){
    var center=m.orbitCenter;
    placement=Matrix4x4.TRS(new Vector3(center.x,center.y,-center.z),Quaternion.identity,Vector3.one*m.orbitScale);
    if(mesh.vertexCount!=0){Graphics.DrawMesh(mesh,placement,worldMats[i],0,view);continue;}
   }
   bool rebuild=!m.FixedTopology||mesh.vertexCount!=m.points.Count;
   if(rebuild)mesh.Clear();
   magicVertices.Clear();
   foreach(var p in m.points)magicVertices.Add(new Vector3(p.x,p.y,-p.z));
   mesh.SetVertices(magicVertices);
   if(m.surface!=0&&(rebuild||m.Fire)){
    surfaceUV.Clear();foreach(var q in m.uv)surfaceUV.Add(new Vector2(q.x,q.y));
    mesh.SetUVs(0,surfaceUV);
   }
   if(rebuild)mesh.SetTriangles(m.indices,0);
   else mesh.RecalculateBounds();
   Graphics.DrawMesh(mesh,placement,worldMats[i],0,view);
  }
 }
 void OnRenderImage(RenderTexture src,RenderTexture dst){
  if(table==null||(table.shock<=0&&table.Suction<=0)){Graphics.Blit(src,dst);return;}
  if(!roarBlur)roarBlur=new Material(Resources.Load<Shader>("RoarBlur"));
  roarBlur.SetFloat("_Strength",table.shock);
  roarBlur.SetFloat("_Suction",table.Suction);
  roarBlur.SetVector("_Rift",new Vector4(table.RiftSource.x,720-table.RiftSource.y,table.RiftSink.x,720-table.RiftSink.y));
  roarBlur.SetVector("_Focus",table.PullFocus?
   new Vector4(table.FocusX/1280f,1-table.FocusY/720f,table.magic[3].orbitScale*table.cam.zoom/720f,1):Vector4.zero);
  Graphics.Blit(src,dst,roarBlur);
 }
 void OnDestroy(){
  if(steel)Destroy(steel);if(steelLink)Destroy(steelLink);
  foreach(var map in magicMaps)Destroy(map);
  if(worldMeshes!=null)foreach(var mesh in worldMeshes)if(mesh)Destroy(mesh);
  foreach(var groundMesh in terrainMeshes.Values)Destroy(groundMesh);
  if(worldMats!=null)foreach(var mat in worldMats)if(mat)Destroy(mat);
  if(roarBlur)Destroy(roarBlur);
  ink?.ReleaseLights();if(mist)Destroy(mist);foreach(var layer in ground)if(layer)Destroy(layer);foreach(var batch in dragonBatches.Values)Destroy(batch);foreach(var skin in skins)if(skin){if(skin!=skins[Sky.MimicAtlas]&&skin!=skins[Sky.MortAtlas]){Destroy(skin.GetTexture("_Sheen"));Destroy(skin.GetTexture("_Glow"));}Destroy(skin.mainTexture);Destroy(skin);}table?.CloseLan();foreach(var mesh in meshes)Destroy(mesh);if(material)Destroy(material);if(horizon)Destroy(horizon);}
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
   var pivot=p.TurnPoint(new Pt());
   node.position=new Vector3(p.x+pivot.x,p.y+pivot.y,-p.z-pivot.z);
   if(p.fallPitch!=0||p.fallTurn!=0){
    Pt up=p.Rotate(new Pt(0,1,0)),front=p.Rotate(new Pt(0,0,1));
    node.localRotation=Quaternion.LookRotation(new Vector3(-front.x,-front.y,front.z),new Vector3(up.x,up.y,-up.z));
   }else node.localRotation=p.yaw==0?Quaternion.identity:Quaternion.AngleAxis(-p.yaw*Mathf.Rad2Deg,new Vector3(0,Mathf.Cos(p.tilt),Mathf.Sin(p.tilt)));
   node.localScale=new Vector3(p.sx,p.sy,p.sz);
  }
  double clock=Time.realtimeSinceStartupAsDouble;
  foreach(var item in joints){
   item.joint.Sample(item.owner,clock,out var p,out var right,out var up,out var forward);
   float cutoff=item.joint.atlas==Sky.MimicAtlas?.00001f:.01f;
   bool visible=forward.x*forward.x+forward.y*forward.y+forward.z*forward.z>cutoff
    &&up.x*up.x+up.y*up.y+up.z*up.z>.0000001f;
   if(item.node.gameObject.activeSelf!=visible)item.node.gameObject.SetActive(visible);
   if(!visible)continue;
   item.node.localScale=item.joint.atlas==Sky.MimicAtlas?
    new Vector3(new Vector3(right.x,right.y,right.z).magnitude,new Vector3(up.x,up.y,up.z).magnitude,new Vector3(forward.x,forward.y,forward.z).magnitude):Vector3.one*(float)Math.Sqrt(forward.x*forward.x+forward.y*forward.y+forward.z*forward.z);
   item.node.localPosition=new Vector3(p.x,p.y,-p.z);
   item.node.localRotation=Quaternion.LookRotation(new Vector3(-forward.x,-forward.y,forward.z),new Vector3(up.x,up.y,-up.z));
  }
  foreach(var shell in shells){
   if(!shell.node.gameObject.activeSelf)continue;
   var scale=shell.node.localScale;
   float lateral=Mathf.Sqrt(scale.x*scale.z);
   float pressure=Mathf.Clamp((lateral-scale.y)/Mathf.Max(.05f,lateral+scale.y),-.24f,.24f);
   gelProperties.SetVector(rippleId,new Vector4(1/((shell.joint.bone==0?53f:25.4f)*shell.joint.size),pressure,0,0));
   shell.renderer.SetPropertyBlock(gelProperties);
  }
  foreach(var item in floating){
   var delta=item.bubble.Offset(clock,item.seed);
   item.node.localPosition=new Vector3(delta.x,delta.y,-delta.z);
  }
  RenderMagic();
  var lens=table.cam;
  view.orthographicSize=360/lens.zoom;
  backdrop.localScale=new Vector3(1280/lens.zoom,720/lens.zoom,1);
  transform.position=new Vector3(lens.x+table.ShakeX,900,-1200-lens.z-table.ShakeZ);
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
 readonly System.Collections.Generic.HashSet<KeyCode> heldKeys=new System.Collections.Generic.HashSet<KeyCode>();
 void OnApplicationFocus(bool focused){if(!focused){heldKeys.Clear();table?.PointAt(-1,-1);}}
 void OnGUI(){
  float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
  var prior=GUI.matrix;
  GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
  if(Event.current.type==EventType.Repaint){
   var pointer=Event.current.mousePosition;
   if(Application.isFocused)table.PointAt((int)pointer.x,(int)pointer.y);else table.PointAt(-1,-1);table.Paint(ink);painted=true;
  }
  if(debugRun){GUI.matrix=prior;return;}
  if(Event.current.type==EventType.KeyUp)heldKeys.Remove(Event.current.keyCode);
  if(Event.current.type==EventType.KeyDown&&heldKeys.Add(Event.current.keyCode)&&table.screen!=Front.Lan&&!Event.current.alt&&!Event.current.control&&!Event.current.shift){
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
  readonly Dictionary<LightShape,Texture2D> lights=new Dictionary<LightShape,Texture2D>();
  public void ReleaseLights(){foreach(var image in lights.Values)UnityEngine.Object.Destroy(image);lights.Clear();}
  public override void Light(LightShape shape,int color,float x,float y,float w,float h,float opacity,float rotation){
   if(!lights.TryGetValue(shape,out var tex)){
    int n=LightArt.Resolution(shape);
    var alpha=LightArt.Mask(shape);var pixels=new Color32[n*n];
    for(int j=0;j<n*n;j++)pixels[j]=new Color32(255,255,255,alpha[(n-1-j/n)*n+j%n]);
    tex=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
    tex.SetPixels32(pixels);tex.Apply(true,true);lights.Add(shape,tex);
   }
   var prior=GUI.matrix;var old=GUI.color;
   if(rotation!=0)GUIUtility.RotateAroundPivot(rotation,new Vector2(x,y));
   var tint=C(LightArt.Colors[color]);tint.a=opacity;GUI.color=tint;
   GUI.DrawTexture(new Rect(x-w*.5f,y-h*.5f,w,h),tex);
   GUI.color=old;if(rotation!=0)GUI.matrix=prior;
  }
  GUIStyle style;
  readonly Texture2D home=Resources.Load<Texture2D>("Home");
  public override void Home(){GUI.DrawTexture(new Rect(0,0,1280,720),home);}
  readonly Texture2D champions=Resources.Load<Texture2D>("Champions");
  public override void Art(int x,int y,int w,int h,int a,int b,int sw,int sh){
   GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),champions,new Rect(a/1672f,1-(b+sh)/941f,sw/1672f,sh/941f));
  }
  readonly Texture2D abilities=Resources.Load<Texture2D>("Abilities");
  public override void Icon(int id,int x,int y,int size,bool enabled=true){
   GUI.color=Faded(enabled?Color.white:new Color(.36f,.36f,.36f,1));
   GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),abilities,new Rect(id%4*.25f+.003f,.753f-id/4*.25f,.244f,.244f));
   GUI.color=Faded(Color.white);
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
   GUI.color=Faded(C(color));GUI.DrawTexture(new Rect(x-rx,y-ry,rx*2,ry*2),tex);GUI.color=Faded(Color.white);
  }
  readonly Texture2D atlas=Resources.Load<Texture2D>("Hands");
  float fade=1;
  Color Faded(Color color){color.a*=fade;return color;}
  public override void BeginFade(float alpha){fade=alpha;GUI.color=Faded(Color.white);}
  public override void EndFade(){fade=1;GUI.color=Faded(Color.white);}
  public override void Wash(bool white,float opacity){
   if(opacity<=0)return;
   var old=GUI.color;var tint=white?Color.white:Color.black;
   tint.a=opacity;GUI.color=tint;
   GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);GUI.color=old;
  }
  public override void Dim(){
   GUI.color=new Color(.02f,.04f,.11f,.64f);
   GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);GUI.color=Faded(Color.white);
  }
  public override void Sprite(int x,int y,int w,int h,int a,int b,int sw,int sh){
   GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),atlas,new Rect(a/1600f,1-(b+sh)/900f,sw/1600f,sh/900f));
  }
  public override void Box(int x,int y,int w,int h,int color){
   GUI.color=Faded(C(color));GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Faded(Color.white);
  }
  public override void Label(int x,int y,int w,int h,string value,int size,int color){
   if(style==null)style=new GUIStyle{alignment=TextAnchor.MiddleCenter,font=Font.CreateDynamicFontFromOSFont(new[]{"SimSun","Microsoft YaHei","Arial"},20),clipping=TextClipping.Clip};
   style.normal.textColor=C(color);style.fontSize=size;GUI.Label(new Rect(x,y,w,h),value,style);
  }
 }
}
}
