using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FateInHand.Play;

class Desktop:Ink {
 readonly Table t=new Table();
 readonly Grid page=new Grid{Width=1280,Height=720,ClipToBounds=true};
 readonly Viewport3D portal=new Viewport3D{IsHitTestVisible=false,Visibility=Visibility.Collapsed};
 readonly Model3DGroup portalLayer=new Model3DGroup();
 readonly Viewport3D scene=new Viewport3D{IsHitTestVisible=false};
 readonly Surface hud=new Surface();
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Dictionary<int,SolidColorBrush> paints=new Dictionary<int,SolidColorBrush>();
 readonly Typeface face=new Typeface("SimSun");
 readonly BitmapImage home=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Home.png")));
 public override void Home(){pen.DrawImage(home,new Rect(0,0,1280,720));}
 readonly BitmapImage artwork=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Champions.png")));
 readonly Dictionary<Int32Rect,CroppedBitmap> cards=new Dictionary<Int32Rect,CroppedBitmap>();
 public override void Art(int x,int y,int w,int h,int a,int b,int sw,int sh){
  var area=new Int32Rect(a,b,sw,sh);
  if(!cards.TryGetValue(area,out var img)){
   img=new CroppedBitmap(artwork,area);img.Freeze();cards.Add(area,img);
  }
  pen.DrawImage(img,new Rect(x,y,w,h));
 }
 readonly BitmapImage abilities=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Abilities.png")));
 readonly Dictionary<int,CroppedBitmap> icons=new Dictionary<int,CroppedBitmap>();
 public override void Icon(int id,int x,int y,int size,bool enabled=true){
  if(!icons.TryGetValue(id,out var icon)){
   int n=abilities.PixelWidth/4;
   icon=new CroppedBitmap(abilities,new Int32Rect(id%4*n+4,id/4*n+4,n-8,n-8));icon.Freeze();icons[id]=icon;
  }
  if(!enabled)pen.PushOpacity(.29);
  pen.DrawImage(icon,new Rect(x,y,size,size));
  if(!enabled)pen.Pop();
 }
 public override void Oval(int x,int y,int rx,int ry,int color,int line=0){
  pen.DrawEllipse(line==0?Brush(color):null,line==0?null:new Pen(Brush(color),line),new Point(x,y),rx,ry);
 }
 readonly BitmapImage atlas=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Hands.png")));
 readonly Dictionary<Int32Rect,CroppedBitmap> pictures=new Dictionary<Int32Rect,CroppedBitmap>();
 readonly Dictionary<string,MediaPlayer> players=new Dictionary<string,MediaPlayer>();
 readonly MediaPlayer score=new MediaPlayer(),resultMusic=new MediaPlayer();
 string currentMusic=Table.ThemeKey;

 static Uri Clip(string name)=>new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".wav"));
 void StartAudio(){
  score.Volume=t.MusicLevel;
  score.IsMuted=!t.music;
  score.MediaEnded+=(s,e)=>{score.Position=TimeSpan.Zero;if(currentMusic==Table.ThemeKey)score.Play();};
  score.Open(Clip(t.MusicTrack));score.Play();
  foreach(string id in Table.Sounds){
   var p=new MediaPlayer{Volume=Table.SoundLevel(id)};
   p.Open(Clip(id));players[id]=p;
  }
  t.PlaySound+=id=>{var p=players[id];p.IsMuted=false;p.Position=TimeSpan.Zero;p.Play();};
 }
 void CloseAudio(){
  resultMusic.Close();score.Close();foreach(var p in players.Values)p.Close();
 }
 public override void BeginFade(float alpha)=>pen.PushOpacity(alpha);
 public override void EndFade()=>pen.Pop();
 public override void Wash(bool white,float opacity){
  if(opacity<=0)return;
  pen.PushOpacity(opacity);
  pen.DrawRectangle(white?Brushes.White:Brushes.Black,null,new Rect(0,0,1280,720));
  pen.Pop();
 }
 public override void Dim(){
  pen.DrawRectangle(new SolidColorBrush(Color.FromArgb(161,4,10,26)),null,new Rect(0,0,1280,720));
 }
 public override void Sprite(int x,int y,int w,int h,int a,int b,int sw,int sh){
  var area=new Int32Rect(a,b,sw,sh);
  if(!pictures.TryGetValue(area,out var img)){
   img=new CroppedBitmap(atlas,area);img.Freeze();pictures.Add(area,img);
  }
  pen.DrawImage(img,new Rect(x,y,w,h));
 }

 readonly Dictionary<Sculpture,MatrixTransform3D> transforms=new Dictionary<Sculpture,MatrixTransform3D>();
 int revision=-1;
 readonly Dictionary<int,BitmapSource> lights=new Dictionary<int,BitmapSource>();
 BitmapSource LightTexture(LightShape shape,int color){
  int key=(int)shape*16+color;
  if(!lights.TryGetValue(key,out var bmp)){
   int size=LightArt.Resolution(shape),c=LightArt.Colors[color];
   var alpha=LightArt.Mask(shape);
   var pixels=new byte[alpha.Length*4];
   for(int j=0;j<alpha.Length;j++){
    int i=j*4,a=alpha[j];
    pixels[i]=(byte)((c&255)*a/255);
    pixels[i+1]=(byte)(((c>>8)&255)*a/255);
    pixels[i+2]=(byte)((c>>16)*a/255);
    pixels[i+3]=(byte)a;
   }
   bmp=BitmapSource.Create(size,size,96,96,PixelFormats.Pbgra32,null,pixels,size*4);
   bmp.Freeze();lights[key]=bmp;
  }
  return bmp;
 }
 public override void Light(LightShape shape,int color,float x,float y,float w,float h,float opacity,float rotation){
  var bmp=LightTexture(shape,color);
  pen.PushOpacity(opacity);
  if(rotation!=0)pen.PushTransform(new RotateTransform(rotation,x,y));
  pen.DrawImage(bmp,new Rect(x-w*.5,y-h*.5,w,h));
  if(rotation!=0)pen.Pop();
  pen.Pop();
 }
 DrawingContext pen;
 class Surface:FrameworkElement{
  public Action<DrawingContext> draw;
  protected override void OnRender(DrawingContext dc){draw(dc);}
 }
 SolidColorBrush Brush(int c){
  if(!paints.TryGetValue(c,out var b)){
   b=new SolidColorBrush(Color.FromRgb((byte)(c>>16),(byte)(c>>8),(byte)c));b.Freeze();paints.Add(c,b);
  }
  return b;
 }
 public override void Box(int x,int y,int w,int h,int c){pen.DrawRectangle(Brush(c),null,new Rect(x,y,w,h));}
 public override void Label(int x,int y,int w,int h,string s,int size,int c){
  if(string.IsNullOrEmpty(s))return;
  var ft=new FormattedText(s,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,face,size,Brush(c),1.0);
  ft.TextAlignment=TextAlignment.Center;ft.MaxTextWidth=w;ft.MaxTextHeight=h;
  pen.DrawText(ft,new Point(x,y+Math.Max(0,(h-ft.Height)/2)));
 }
 readonly System.Runtime.CompilerServices.ConditionalWeakTable<List<Pt>,MeshGeometry3D> geometryCache=new System.Runtime.CompilerServices.ConditionalWeakTable<List<Pt>,MeshGeometry3D>();
 static MeshGeometry3D BakeGeometry(List<Pt> data){
  return BuildLayer(data,false);
 }
 static readonly byte[][] radiance=ReadMask();
 static byte[][] ReadMask(){
  var masks=new byte[8][];
  using(var reader=new BinaryReader(File.OpenRead(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Radiance.bytes")))){
   for(int i=0;i<masks.Length;i++){
    int size=reader.ReadInt32();
    if(size<1||size>220000)throw new InvalidDataException("Mask size");
    masks[i]=reader.ReadBytes(size);
    if(masks[i].Length!=size)throw new EndOfStreamException();
   }
  }
  return masks;
 }
 readonly System.Runtime.CompilerServices.ConditionalWeakTable<List<Pt>,MeshGeometry3D> lightCache=new System.Runtime.CompilerServices.ConditionalWeakTable<List<Pt>,MeshGeometry3D>();
 static MeshGeometry3D BuildLayer(List<Pt> data,bool glow){
  var points=new Point3DCollection(glow?256:data.Count);
  if(!(data is Sky.SmoothGroup))foreach(var v in data)points.Add(new Point3D(v.x,v.y,v.z));
  var mesh=new MeshGeometry3D{Positions=points};
  if(data is Sky.Terrain terrain){
   var coords=new PointCollection(data.Count+3);
   foreach(var uv in terrain.uv)coords.Add(new Point(uv.x,uv.y));
   for(int k=0;k<3;k++){points.Add(points[0]);coords.Add(new Point(k==1?1:0,k==2?1:0));}
   mesh.TextureCoordinates=coords;
  }
  if(data is Sky.SmoothGroup smooth){
   var normals=new Vector3DCollection(glow?256:data.Count);
   var coords=new PointCollection(glow?256:data.Count);
   byte[] mask=(smooth.atlas==Sky.MortAtlas||smooth.atlas==Sky.MimicAtlas)?null:smooth.atlas==Sky.AurienAtlas?Sky.AurienMask:radiance[smooth.atlas];
   for(int j=0;j<data.Count;j+=3){
    if((mask!=null&&mask[smooth is Sky.DragonBatch ig?ig.source[j/3]:smooth.firstTriangle+j/3]!=0)!=glow)continue;
    for(int i=j;i<j+3;i++){
     var p=data[i];var v=smooth.normals[i];var uv=smooth.uv[i];
     points.Add(new Point3D(p.x,p.y,p.z));normals.Add(new Vector3D(v.x,v.y,v.z));coords.Add(new Point(uv.x,uv.y));
    }
   }
   if(points.Count==0){mesh.Freeze();return mesh;}
   mesh.Normals=normals;
   // Preserve the full brush bounds in every atlas slice using a zero-area triangle.
   for(int k=0;k<3;k++){points.Add(points[0]);normals.Add(normals[0]);coords.Add(new Point(k==1?1:0,k==2?1:0));}
   mesh.TextureCoordinates=coords;
  }
  mesh.Freeze();return mesh;
 }
 static readonly Material[] skins=new Material[11];
 static readonly Material[] emitters=new Material[11];
 static Material Skin(int index){
  if(skins[index]!=null)return skins[index];
  var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,index==Sky.MortAtlas?"Mort.png":index==Sky.MimicAtlas?"Mimic.png":index==Sky.AurienAtlas?"Aurien.png":"Ignis"+index+".png");
  var texture=new BitmapImage(new Uri(file));texture.Freeze();
  var result=new MaterialGroup();
  result.Children.Add(new DiffuseMaterial(new ImageBrush(texture){Stretch=Stretch.Fill}));
  if(index==Sky.MimicAtlas||index==Sky.MortAtlas){
   result.Children.Clear();
   result.Children.Add(new DiffuseMaterial(Brushes.Black));
   result.Children.Add(new EmissiveMaterial(new ImageBrush(texture){Stretch=Stretch.Fill}));
   result.Freeze();return skins[index]=result;
  }
  var sheen=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Sheen"+index+".png")));
  sheen.Freeze();
  result.Children.Add(new SpecularMaterial(new ImageBrush(sheen){Stretch=Stretch.Fill},28));
  var fire=new MaterialGroup();
  fire.Children.Add(new DiffuseMaterial(Brushes.Black));
  fire.Children.Add(new EmissiveMaterial(new ImageBrush(texture){Stretch=Stretch.Fill}));
  emitters[index]=fire;
  emitters[index].Freeze();
  result.Freeze();return skins[index]=result;
 }
 static readonly Material[] ground=new Material[7];
 static Material Ground(int tile){
  if(ground[tile]!=null)return ground[tile];
  if(tile==5||tile==6){
   var paint=new RadialGradientBrush();
   Color hue=tile==5?Color.FromRgb(11,150,255):Color.FromRgb(255,35,76);
   Color rim=tile==5?Color.FromRgb(153,249,255):Color.FromRgb(255,201,176);
   void Stop(double radius,Color c,byte alpha){
    c.A=alpha;paint.GradientStops.Add(new GradientStop(c,radius));
   }
   Stop(0,Color.FromRgb(18,10,37),102);
   Stop(.48,Color.FromRgb(18,10,37),42);
   Stop(.59,hue,49);Stop(.61,rim,185);Stop(.63,hue,60);
   Stop(.675,hue,247);Stop(.712,rim,255);Stop(.733,hue,255);
   Stop(.765,hue,225);Stop(.835,hue,62);Stop(1,hue,0);
   var ring=new DiffuseMaterial(paint);ring.Freeze();return ground[tile]=ring;
  }
  if(tile>=2){
   bool glow=tile>=3;
   var paint=new RadialGradientBrush();
   paint.GradientStops.Add(new GradientStop(tile==4?Color.FromArgb(180,255,182,58):glow?Color.FromArgb(94,64,185,255):Color.FromArgb(184,5,9,22),0));
   paint.GradientStops.Add(new GradientStop(tile==4?Color.FromArgb(59,255,118,12):glow?Color.FromArgb(42,35,133,255):Color.FromArgb(114,5,9,22),.41));
   paint.GradientStops.Add(new GradientStop(tile==4?Color.FromArgb(0,255,126,18):glow?Color.FromArgb(0,30,125,230):Color.FromArgb(0,5,9,22),1));
   Material m=glow?(Material)new EmissiveMaterial(paint):new DiffuseMaterial(paint);
   m.Freeze();return ground[tile]=m;
  }
  var img=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,tile==0?"Astrolabe.png":"Basalt.png")));
  img.Freeze();
  var layers=new MaterialGroup();
  var stone=new DiffuseMaterial(new ImageBrush(img){Stretch=Stretch.Fill});
  if(tile==0)stone.Color=Color.FromRgb(224,225,240);
  layers.Children.Add(stone);
  if(tile==0)layers.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromRgb(31,24,19)),25));
  layers.Freeze();return ground[tile]=layers;
 }
 readonly ImageBrush menuSky,arenaSky;
 readonly ImageBrush[] mist=new ImageBrush[2];
 readonly Grid air=new Grid{IsHitTestVisible=false};
 void CreateMist(){
  var pixels=CloudSea.Pixels();
  var tex=BitmapSource.Create(CloudSea.W,CloudSea.H,96,96,PixelFormats.Bgra32,null,pixels,CloudSea.W*4);
  tex.Freeze();
  var fade=new RadialGradientBrush(Colors.White,Colors.Transparent){RadiusX=.6,RadiusY=.65};
  fade.GradientStops.Insert(1,new GradientStop(Colors.White,.62));
  air.OpacityMask=fade;
  for(int k=0;k<2;k++){
   mist[k]=new ImageBrush(tex){Stretch=Stretch.Fill,TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Opacity=k==0?.62:.88};
   air.Children.Add(new System.Windows.Shapes.Rectangle{Fill=mist[k],Clip=new RectangleGeometry(k==0?new Rect(0,78,1280,416):new Rect(0,362,1280,340))});
  }
  page.Children.Add(air);
 }
 void Drift(double seconds){
  mist[0].Viewport=new Rect((seconds*5)%1520,78,1520,416);
  mist[1].Viewport=new Rect((seconds*12+381)%1160,362,1160,340);
 }
 // Only the static layer is supersampled. The same live meshes continue over the resolved image.
 readonly Viewport3D bubbles=new Viewport3D{IsHitTestVisible=false,Visibility=Visibility.Collapsed};
 readonly List<(Sky.Bubble bead,MatrixTransform3D transform,int seed)> floating=new List<(Sky.Bubble,MatrixTransform3D,int)>();
 void FloatBubbles(double seconds){
  foreach(var item in floating){
   var v=item.bead.Offset(seconds,item.seed);
   var m=Matrix3D.Identity;m.Translate(new Vector3D(v.x,v.y,v.z));
   item.transform.Matrix=m;
  }
 }
 readonly List<(Sculpture owner,Sky.JointBatch joint,MatrixTransform3D pose)> joints=new List<(Sculpture,Sky.JointBatch,MatrixTransform3D)>();
 // The WPF player updates only the blended bands, using the same weights as Unity.
 sealed class SkinStrip {
  readonly Sculpture actor;
  readonly Sky.DragonBatch batch;
  // UV seams duplicate positions. Evaluate each bound vertex once per frame.
  sealed class Layout {
   public readonly int[] first,slot;
   public Layout(Sky.DragonBatch data,bool glow,int count){
    var ids=new Dictionary<int,int>();
    var unique=new List<int>();
    slot=new int[count];
    int k=0;var mask=radiance[data.atlas];
    for(int i=0;i<data.source.Length;i++)if((mask[data.source[i]]!=0)==glow)
     for(int j=0;j<3;j++){
      int corner=3*i+j,id=data.vertexIds[corner];
      if(!ids.TryGetValue(id,out int index)){
       index=unique.Count;ids.Add(id,index);unique.Add(corner);
      }
      slot[k++]=index;
     }
    first=unique.ToArray();
   }
  }
  static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MeshGeometry3D,Layout> layouts=new System.Runtime.CompilerServices.ConditionalWeakTable<MeshGeometry3D,Layout>();
  public static void Warm(Sky.DragonBatch data,MeshGeometry3D mesh,bool glow){
   if(mesh.Positions.Count!=0)layouts.GetValue(mesh,key=>new Layout(data,glow,key.Positions.Count-3));
  }
  readonly Layout layout;
  readonly Point3D[] deformed;
  Point3DCollection spare;
  readonly Matrix3D[] pose=new Matrix3D[16];
  public readonly MeshGeometry3D mesh;
  public SkinStrip(Sculpture owner,Sky.DragonBatch data,MeshGeometry3D source,bool glow){
   actor=owner;batch=data;
   mesh=new MeshGeometry3D{Normals=source.Normals,TextureCoordinates=source.TextureCoordinates};
   Warm(data,source,glow);
   layouts.TryGetValue(source,out layout);
   deformed=new Point3D[layout.first.Length];
   mesh.Positions=new Point3DCollection(source.Positions);
   spare=new Point3DCollection(source.Positions);

  }
  public void Sample(double seconds){
   for(int b=0;b<16;b++){
    batch.bones[b].Sample(actor,seconds,out var p,out var x,out var y,out var z);
    pose[b]=new Matrix3D(x.x,x.y,x.z,0,y.x,y.y,y.z,0,z.x,z.y,z.z,0,p.x,p.y,p.z,1);
   }
   // Populate a detached buffer: no per-vertex notifications on the live model.
   var points=spare;
   var w=batch.binding;
   for(int j=0;j<layout.first.Length;j++){
    int i=layout.first[j];var p=batch[i];var v=new Point3D(p.x,p.y,p.z);
    var a=pose[w[i*3]].Transform(v);double t=w[i*3+2]/255.0;
    deformed[j]=t==0?a:a+(pose[w[i*3+1]].Transform(v)-a)*t;
   }
   var slots=layout.slot;
   for(int j=0;j<slots.Length;j++)points[j]=deformed[slots[j]];
   for(int j=slots.Length;j<slots.Length+3;j++)points[j]=deformed[0];
   spare=mesh.Positions;mesh.Positions=points;
  }
 }
 readonly List<SkinStrip> strips=new List<SkinStrip>();
 bool liveRig;
 void AnimateJoints(double seconds){
  foreach(var strip in strips)strip.Sample(seconds);
  foreach(var item in joints){
   item.joint.Sample(item.owner,seconds,out var p,out var x,out var y,out var z);
   item.pose.Matrix=new Matrix3D(x.x,x.y,x.z,0,y.x,y.y,y.z,0,z.x,z.y,z.z,0,p.x,p.y,p.z,1);
  }
 }
 // Fill detached buffers, then swap them into the retained 3D surface.
 sealed class FlowSurface {
  public readonly MeshGeometry3D mesh=new MeshGeometry3D();
  public readonly GeometryModel3D model;
  Point3DCollection spare=new Point3DCollection();
  PointCollection tex=new PointCollection();
  public FlowSurface(){model=new GeometryModel3D{Geometry=mesh};}
  public void Update(MagicMesh m,Int32Collection indices,Material mat){
   spare.Clear();
   foreach(var p in m.points)spare.Add(new Point3D(p.x,p.y,p.z));
   var old=mesh.Positions;mesh.Positions=spare;
   spare=old==null||old.IsFrozen?new Point3DCollection(m.points.Count):old;
   if(m.Fire||mesh.TextureCoordinates.Count==0){
    tex.Clear();
    foreach(var q in m.uv)tex.Add(new Point(q.x,q.y));
    var prev=mesh.TextureCoordinates;mesh.TextureCoordinates=tex;
    tex=prev==null||prev.IsFrozen?new PointCollection(m.uv.Count):prev;
   }
   if(mesh.TriangleIndices!=indices)mesh.TriangleIndices=indices;
   if(model.Material!=mat){model.Material=mat;model.BackMaterial=mat;}
  }
 }
 readonly Dictionary<MagicMesh,FlowSurface> surfaces=new Dictionary<MagicMesh,FlowSurface>();
 readonly Dictionary<int,int> burnStages=new Dictionary<int,int>();
 readonly Dictionary<MagicMesh,Int32Collection> topology=new Dictionary<MagicMesh,Int32Collection>();
 readonly Model3DGroup magicLayer=new Model3DGroup();
 readonly Dictionary<int,Material> magicMaterials=new Dictionary<int,Material>();
 // Desktop/Absorption.hlsl, compiled for WPF's ps_2_0 software fallback.
 sealed class RiftEffect:System.Windows.Media.Effects.ShaderEffect {
  static readonly DependencyProperty Input=RegisterPixelShaderSamplerProperty("Input",typeof(RiftEffect),0);
  static readonly DependencyProperty From=DependencyProperty.Register("From",typeof(Point),typeof(RiftEffect),new UIPropertyMetadata(new Point(),PixelShaderConstantCallback(0)));
  static readonly DependencyProperty To=DependencyProperty.Register("To",typeof(Point),typeof(RiftEffect),new UIPropertyMetadata(new Point(),PixelShaderConstantCallback(1)));
  static readonly DependencyProperty Strength=DependencyProperty.Register("Strength",typeof(double),typeof(RiftEffect),new UIPropertyMetadata(0.0,PixelShaderConstantCallback(2)));
  public RiftEffect(){
   var shader=new System.Windows.Media.Effects.PixelShader();
   using(var stream=new MemoryStream(Convert.FromBase64String("AAL///7/PABDVEFCHAAAAMIAAAAAAv//BAAAABwAAAAAAQAAuwAAAGwAAAADAAAAAQACAHQAAAAAAAAAhAAAAAIAAgABAAoAjAAAAAAAAACcAAAAAgABAAEABgCkAAAAAAAAALQAAAACAAAAAQACAKQAAAAAAAAAYm9hcmQAq6sEAAwAAQABAAEAAAAAAAAAcG93ZXIAq6sAAAMAAQABAAEAAAAAAAAAc2luawCrq6sBAAMAAQACAAEAAAAAAAAAc291cmNlAHBzXzJfMABNaWNyb3NvZnQgKFIpIEhMU0wgU2hhZGVyIENvbXBpbGVyIDEwLjEAq6tRAAAFAwAPoAAAAAAAAMhCzczMPQAAgD9RAAAFBAAPoAAAoEQAADREAACAPwAAgL9RAAAFBQAPoAAAcEIAAKxCAABAQHsULj9RAAAFBgAPoAAAYECamRk+9ihcPgAA4EBRAAAFBwAPoFyPAj/NzEw6YQu2OgAAAABRAAAFCAAPoKRwPT8pXA8/MzOzPgAAgD8fAAACAAAAgAAAA7AfAAACAAAAkAAID6ABAAACAAADgAAA5KACAAADAQADgAAA5IEBAOSgWgAABAAABIABAOSAAQDkgAMAAKAHAAACAAAEgAAAqoBaAAAEAAAIgAEA5IABAOSBAwBVoFgAAAQAAASAAAD/gAMAqqAAAKqABQAAAwIAAYAAAKqAAQBVgAUAAAMCAAKAAACqgAEAAIAEAAAEAAADgAAA5LAEAOSgAADkgQUAAAMAAAiAAgBVgAAAAIAEAAAEAAAIgAAAVYACAACAAAD/gAUAAAMCAAOAAgDkgAQAG6BaAAAEAAABgAAA5IACAOSAAwAAoAUAAAMAAAKAAACqgAAA/4ABAAACAQAUgAAAVYAEAAAEAQAEgAEAqoAFAAChBQBVoAUAAAMBAASAAQCqgAEAqoAGAAACAQAEgAEAqoAFAAADAQAIgAAAAIAAAACABAAABAEABIABAP+AAQCqgQMA/6ALAAADAgAEgAEAqoADAACgBAAABAIAGIAAAFWABQCqoAUA/6AFAAADAAACgAAAVYAGAP+gBAAABAAAAYAAAACABwAAoAAAVYAFAAADAAADgAAAAIACAOSABQAAAwEABIACAP+AAgCqgAQAAAQBAAiAAAD/gAAAqoEDAP+gBAAABAAAFIAAAP+AAACqgAYAVaAFAAADAAAEgAAAqoAGAKqgBAAABAAAA4ABAOSBAACqgAAA5IAFAAADAAAUgAEA/4AGAACgBQAAAwAABIAAAKqAAQCqgAUAAAMAAASAAACqgAIAqoAFAAADAAAEgAAAqoACAACgBQAAAwAAA4AAAKqAAADkgAQAAAQBAAeAAACqgAgA5KEIAP+gBAAABAAAE4AAAOSABwDJoAAA5LBCAAADAAAPgAAA5IAACOSgBQAAAwAAB4ABAOSAAADkgAEAAAIACA+AAADkgP//AAA=")))shader.SetStreamSource(stream);
   PixelShader=shader;
   UpdateShaderValue(Input);UpdateShaderValue(From);UpdateShaderValue(To);UpdateShaderValue(Strength);
  }
  public void Set(Table state){
   SetValue(From,new Point(state.RiftSource.x,state.RiftSource.y));
   SetValue(To,new Point(state.RiftSink.x,state.RiftSink.y));
   SetValue(Strength,(double)state.Suction);
  }
 }
 RiftEffect rift;
 readonly System.Windows.Media.Effects.BlurEffect tremor=new System.Windows.Media.Effects.BlurEffect();
 readonly Model3DGroup chainLayer=new Model3DGroup();
 readonly List<GeometryModel3D> chainPool=new List<GeometryModel3D>();
 MeshGeometry3D steelMesh;
 Material steelMaterial;
 void RenderChains(){
  int n=t.links.Count;
  while(chainLayer.Children.Count>n)chainLayer.Children.RemoveAt(chainLayer.Children.Count-1);
  if(n==0)return;
  if(steelMesh==null){
   var points=new Point3DCollection();var normals=new Vector3DCollection();
   foreach(var v in ChainSteel.vertices)points.Add(new Point3D(v.x,v.y,v.z));
   foreach(var v in ChainSteel.normals)normals.Add(new Vector3D(v.x,v.y,v.z));
   steelMesh=new MeshGeometry3D{Positions=points,Normals=normals,TriangleIndices=new Int32Collection(ChainSteel.triangles)};
   steelMesh.Freeze();
   var steel=new MaterialGroup();
   steel.Children.Add(new DiffuseMaterial(Brush(0x594E85)));
   steel.Children.Add(new SpecularMaterial(Brush(0xE7DEFF),19));
   steel.Children.Add(new SpecularMaterial(Brush(0x9073FF),5));
   steel.Freeze();steelMaterial=steel;
  }
  for(int i=0;i<n;i++){
   if(i==chainPool.Count)chainPool.Add(new GeometryModel3D(steelMesh,steelMaterial){Transform=new MatrixTransform3D()});
   var piece=chainPool[i];
   if(i==chainLayer.Children.Count)chainLayer.Children.Add(piece);
   var link=t.links[i];Pt p=link.center,x=link.axis,y=link.side,z=link.normal;
   var pose=new Matrix3D(x.x,x.y,x.z,0,y.x,y.y,y.z,0,z.x,z.y,z.z,0,p.x,p.y,p.z,1);
   var tr=(MatrixTransform3D)piece.Transform;
   if(tr.Matrix!=pose)tr.Matrix=pose;
  }
  magicLayer.Children.Add(chainLayer);
 }
 readonly Dictionary<MagicMesh,GeometryModel3D> orbitalModels=new Dictionary<MagicMesh,GeometryModel3D>();
 void RenderMagic(){
  void Orbit(MagicMesh m,GeometryModel3D model){
   float k=m.orbitScale;var c=m.orbitCenter;
   var tr=(MatrixTransform3D)model.Transform;
   var mat=new Matrix3D(k,0,0,0,0,k,0,0,0,0,k,0,c.x,c.y,c.z,1);
   if(tr.Matrix!=mat)tr.Matrix=mat;
   portalLayer.Children.Add(model);
  }
  portalLayer.Children.Clear();
  portal.Visibility=t.PullFocus?Visibility.Visible:Visibility.Collapsed;
  magicLayer.Children.Clear();RenderChains();
  foreach(var m in t.magic){
   if(!m.Visible)continue;
   if(m.orbital&&orbitalModels.TryGetValue(m,out var cached)){Orbit(m,cached);continue;}
   if(!magicMaterials.TryGetValue(m.rgb,out var mat)||(m.Fire&&burnStages[m.rgb]!=m.burn)){
    var brush=new SolidColorBrush(Color.FromArgb(m.opacity,(byte)(m.rgb>>16),(byte)(m.rgb>>8),(byte)m.rgb));
    // Pure emissive layers add to white at intersections. Keep a shaded body.
    mat=new DiffuseMaterial(brush);
    if(m.opacity<255){
     var lit=new MaterialGroup();lit.Children.Add(mat);
     lit.Children.Add(new EmissiveMaterial(new SolidColorBrush(Color.FromArgb(255,
      (byte)(brush.Color.R/7),(byte)(brush.Color.G/7),(byte)(brush.Color.B/7)))));
     mat=lit;
    }
    if(m.surface!=0){
     byte[] rgba=m.Texture(true);int n=MagicMesh.Side;
     if(m.Fire)burnStages[m.rgb]=m.burn;
     var image=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,rgba,n*4);
     var layered=new MaterialGroup();
     layered.Children.Add(new DiffuseMaterial(new ImageBrush(image){Opacity=.68}));
     layered.Children.Add(new EmissiveMaterial(new ImageBrush(image){Opacity=.54}));
     mat=layered;
    }
    mat.Freeze();magicMaterials[m.rgb]=mat;
   }
   if(!topology.TryGetValue(m,out var indices)||!m.FixedTopology||indices.Count!=m.indices.Count){
    indices=new Int32Collection(m.indices);indices.Freeze();
    if(m.FixedTopology)topology[m]=indices;
   }
   if(m.surface!=0){
    if(!surfaces.TryGetValue(m,out var flow))surfaces.Add(m,flow=new FlowSurface());
    flow.Update(m,indices,mat);(m.surface==3?portalLayer:magicLayer).Children.Add(flow.model);continue;
   }
   var vertices=new Point3DCollection(m.points.Count);
   foreach(var p in m.points)vertices.Add(new Point3D(p.x,p.y,p.z));
   var mesh=new MeshGeometry3D{Positions=vertices,TriangleIndices=indices};
   mesh.Freeze();
   var shape=new GeometryModel3D(mesh,mat){BackMaterial=mat};
   if(m.orbital){
    shape.Transform=new MatrixTransform3D();orbitalModels.Add(m,shape);Orbit(m,shape);
   }else magicLayer.Children.Add(shape);
  }
  if(!scene.IsLoaded&&magicLayer.Children.Count>0)InvalidateBoard();
  if(t.shock>0)tremor.Radius=26*t.shock;
  System.Windows.Media.Effects.Effect blur=t.shock>0?tremor:null;
  if(t.Suction>0){
   if(rift==null)rift=new RiftEffect();
   rift.Set(t);blur=rift;
  }
  if(scene.Effect!=blur)scene.Effect=bubbles.Effect=resolved.Effect=blur;
 }
 void Assemble(){
  t.sky.WarmForms(t.game,body=>{
   Skin(body.atlas);
   var dark=geometryCache.GetValue(body,BakeGeometry);
   var bright=lightCache.GetValue(body,src=>BuildLayer(src,true));
   if(body is Sky.DragonBatch dragon&&dragon.Blended){
    SkinStrip.Warm(dragon,dark,false);SkinStrip.Warm(dragon,bright,true);
   }
  });
  joints.Clear();strips.Clear();
  liveRig=false;
  if(scene.IsLoaded)foreach(var actor in t.sky.pawns)if(actor!=null)foreach(var data in actor.faces.Values)if(data is Sky.JointBatch)liveRig=true;
  floating.Clear();var fluid=new Model3DGroup();
  air.Visibility=t.game==null?Visibility.Collapsed:Visibility.Visible;
  page.Background=t.game==null?menuSky:arenaSky;
  transforms.Clear();var group=new Model3DGroup();var translucent=new Model3DGroup();
  group.Children.Add(new AmbientLight(Brush(0x747DA3).Color));
  group.Children.Add(new DirectionalLight(Brush(0xFFF0D9).Color,new Vector3D(.48,-.82,-.51)));
  group.Children.Add(new DirectionalLight(Brush(0x91A2E4).Color,new Vector3D(-.74,-.2,.81)));
  foreach(var p in t.sky.parts)foreach(var data in p.faces){
   var mesh=geometryCache.GetValue(data.Value,BakeGeometry);
   var mat=data.Value is Sky.SmoothGroup surface?Skin(surface.atlas):data.Value is Sky.Terrain tile?Ground(tile.tile):new DiffuseMaterial(Brush(data.Key));
   if(!transforms.TryGetValue(p,out var pos))transforms[p]=pos=new MatrixTransform3D();
   if(!mat.IsFrozen)mat.Freeze();
   if(data.Value is Sky.Bubble bead&&!Sky.GelAnimated){
    var shift=new MatrixTransform3D();floating.Add((bead,shift,t.sky.pawns.IndexOf(p)));
    var local=new Transform3DGroup();local.Children.Add(shift);local.Children.Add(pos);
    fluid.Children.Add(new GeometryModel3D(mesh,mat){BackMaterial=mat,Transform=local});
    continue;
   }
   bool live=liveRig&&(t.sky.pawns.Contains(p));
   var layer=live?fluid:data.Value is Sky.Terrain fx&&fx.tile>=2?translucent:group;
   Transform3D placement=pos;
   if(data.Value is Sky.DragonBatch dragon&&dragon.Blended){
    void Attach(MeshGeometry3D source,Material paint,bool glow){
     if(source.Positions.Count==0)return;
     var strip=new SkinStrip(p,dragon,source,glow);strips.Add(strip);
     layer.Children.Add(new GeometryModel3D(strip.mesh,paint){BackMaterial=paint,Transform=pos});
    }
    Attach(mesh,mat,false);
    Attach(lightCache.GetValue(dragon,src=>BuildLayer(src,true)),emitters[dragon.atlas],true);
    continue;
   }
   if(data.Value is Sky.JointBatch joint){
    var pose=new MatrixTransform3D();joints.Add((p,joint,pose));
    var local=new Transform3DGroup();local.Children.Add(pose);local.Children.Add(pos);
    placement=local;
   }
   if(mesh.Positions.Count!=0)layer.Children.Add(new GeometryModel3D(mesh,mat){BackMaterial=mat,Transform=placement});
   if(data.Value is Sky.SmoothGroup lit){
    var bright=lightCache.GetValue(lit,src=>BuildLayer(src,true));
    var fire=emitters[lit.atlas];
    if(bright.Positions.Count!=0)layer.Children.Add(new GeometryModel3D(bright,fire){BackMaterial=fire,Transform=placement});
   }
  }

  group.Children.Add(translucent);
  scene.Children.Clear();scene.Children.Add(new ModelVisual3D{Content=group});
  bubbles.Children.Clear();
  if(liveRig||floating.Count!=0){
   if(liveRig){
    var lights=new Model3DGroup();
    lights.Children.Add(group.Children[0].Clone());
    lights.Children.Add(group.Children[1].Clone());
    bubbles.Children.Add(new ModelVisual3D{Content=lights});
   }
   scene.Children.Add(new ModelVisual3D{Content=fluid});
   bubbles.Children.Add(new ModelVisual3D{Content=fluid});
  }
  if(scene.IsLoaded){
   scene.Children.Add(new ModelVisual3D{Content=magicLayer});
   bubbles.Children.Add(new ModelVisual3D{Content=magicLayer});
  }else group.Children.Add(magicLayer);
  revision=t.sky.revision;
 }
 // Cache only a stationary board. Keep controls, text and pointer feedback live.
 readonly Image resolved=new Image{IsHitTestVisible=false,Stretch=Stretch.Fill,Width=1280,Height=720};
 bool enhance=true;
 long lastMotion;
 int cachedWidth,boardGeneration;
 bool rendering;
 void InvalidateBoard(){
  boardGeneration++;lastMotion=clock.ElapsedMilliseconds;
  if(resolved.Source!=null){resolved.Source=null;scene.Opacity=1;bubbles.Visibility=Visibility.Collapsed;}
 }
 // Resolve each 2x2 block once, then restore limited local contrast on opaque surfaces.
 static BitmapSource ResolvePixels(BitmapSource source){
  int w=source.PixelWidth/2,h=source.PixelHeight/2,stride=w*4;
  var raw=new byte[stride*h*4];
  source.CopyPixels(raw,stride*2,0);
  var avg=new byte[stride*h];
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   int p=y*stride+x*4,q=y*stride*4+x*8;
   for(int c=0;c<4;c++,q++)avg[p+c]=(byte)((raw[q]+raw[q+4]+raw[q+stride*2]+raw[q+stride*2+4]+2)>>2);
  }
  var pixels=(byte[])avg.Clone();
  for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){
   int i=y*stride+x*4;
   if(avg[i+3]!=255||avg[i-1]!=255||avg[i+7]!=255||avg[i+3-stride]!=255||avg[i+3+stride]!=255)continue;
   for(int c=0;c<3;c++,i++){
    int edge=4*avg[i]-avg[i-4]-avg[i+4]-avg[i-stride]-avg[i+stride];
    int value=avg[i]+Math.Max(-12,Math.Min(12,edge/8));
    pixels[i]=(byte)Math.Max(0,Math.Min(255,value));
   }
  }
  var frame=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,pixels,stride);
  frame.Freeze();return frame;
 }
 void ResolveBoard(double scale){
  if(!enhance||(t.sky.pawns.Count==0&&!t.Inspecting)||scale<=0||scale>=2)return;
  int w=32*(int)Math.Ceiling(Math.Min(120,80*scale));
  if(rendering||(resolved.Source!=null&&cachedWidth==w))return;
  InvalidateBoard();
  // Share frozen geometry and materials with a separate STA, snapshot only transforms.
  var state=(Model3D)((ModelVisual3D)scene.Children[0]).Content.GetCurrentValueAsFrozen();
  var camera=(Camera)scene.Camera.GetCurrentValueAsFrozen();
  int ticket=boardGeneration;
  bool offline=!scene.IsLoaded;
  BitmapSource result=null;
  void Finish(){
   rendering=false;
   if(ticket!=boardGeneration)return;
   if(result==null){enhance=false;return;}
   resolved.Source=result;cachedWidth=w;scene.Opacity=0;
   if(scene.IsLoaded||liveRig||floating.Count!=0)bubbles.Visibility=Visibility.Visible;
  }
  var worker=new System.Threading.Thread(()=>{
   try{
    var layer=new Viewport3D{Camera=camera};
    layer.Children.Add(new ModelVisual3D{Content=state});
    layer.Measure(new Size(w,w*9/16));layer.Arrange(new Rect(0,0,w,w*9/16));layer.UpdateLayout();
    var target=new RenderTargetBitmap(w,w*9/16,96,96,PixelFormats.Pbgra32);
    target.Render(layer);
    if(scale<=1.5)result=ResolvePixels(target);
    else{target.Freeze();result=target;}
   }catch(Exception ex){Trace.WriteLine(ex);}
   finally{
    Dispatcher.CurrentDispatcher.InvokeShutdown();
    if(!offline)page.Dispatcher.BeginInvoke(new Action(Finish));
   }
  }){IsBackground=true};
  worker.SetApartmentState(System.Threading.ApartmentState.STA);
  rendering=true;worker.Start();
  if(offline){worker.Join();Finish();if(result==null)throw new Exception("Board resolve failed");}
 }
 void Refresh(){
  if(t.game!=null)Drift(scene.IsLoaded?clock.Elapsed.TotalSeconds:0);
  if(t.sky.revision!=revision){InvalidateBoard();Assemble();}
  var lens=(OrthographicCamera)scene.Camera;
  if(lens.Width!=1280/t.cam.zoom||lens.Position!=new Point3D(t.cam.x+t.ShakeX,900,1200+t.cam.z+t.ShakeZ))InvalidateBoard();
  lens.Width=1280/t.cam.zoom;
  lens.Position=new Point3D(t.cam.x+t.ShakeX,900,1200+t.cam.z+t.ShakeZ);
  foreach(var kv in transforms){
   var p=kv.Key;var v=kv.Value;
   var x=p.Rotate(new Pt(p.sx,0,0));var y=p.Rotate(new Pt(0,p.sy,0));var z=p.Rotate(new Pt(0,0,p.sz));
   var offset=p.TurnPoint(new Pt());
   var mat=new Matrix3D(x.x,x.y,x.z,0,y.x,y.y,y.z,0,z.x,z.y,z.z,0,p.x+offset.x,p.y+offset.y,p.z+offset.z,1);
   if(v.Matrix!=mat){InvalidateBoard();v.Matrix=mat;}
  }
  AnimateJoints(clock.Elapsed.TotalSeconds);
  FloatBubbles(clock.Elapsed.TotalSeconds);
  RenderMagic();
  if(enhance&&scene.IsLoaded&&!t.Playing&&clock.ElapsedMilliseconds-lastMotion>=160&&(t.sky.pawns.Count>0||t.Inspecting)){
   var source=PresentationSource.FromVisual(page);
   if(source!=null){
    var m=page.TransformToAncestor(source.RootVisual);
    double scale=(m.Transform(new Point(1280,0)).X-m.Transform(new Point()).X)*source.CompositionTarget.TransformToDevice.M11/1280;
    if(scale>=2)InvalidateBoard();else ResolveBoard(scale);
   }
  }
  hud.InvalidateVisual();
 }
 int saved=3;
 readonly string prefs;
 static readonly string defaultPrefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FateInHand","settings.txt");
 void LoadOptions(){
  try{if(File.Exists(prefs)&&int.TryParse(File.ReadAllText(prefs),out var v))t.Preferences=v;}
  catch(IOException){}catch(UnauthorizedAccessException){}
  saved=t.Preferences;
 }
 void SaveOptions(){
  if(saved==t.Preferences)return;
  saved=t.Preferences;
  try{Directory.CreateDirectory(Path.GetDirectoryName(prefs));File.WriteAllText(prefs,saved.ToString());}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 double lastVolumeTime;
 void Frame(){
  SaveOptions();
  t.Tick(clock.ElapsedMilliseconds);Refresh();
  score.IsMuted=!t.music;
  resultMusic.IsMuted=!t.music;resultMusic.Volume=t.MusicLevel;
  if(currentMusic!=t.MusicTrack){
   currentMusic=t.MusicTrack;
   resultMusic.Stop();
   if(currentMusic==Table.ThemeKey)score.Play();
   else{score.Pause();resultMusic.Open(Clip(currentMusic));resultMusic.Play();}
  }
  double fade=Math.Min(.2,Math.Max(0,clock.Elapsed.TotalSeconds-lastVolumeTime)*1.125);
  lastVolumeTime=clock.Elapsed.TotalSeconds;
  score.Volume+=Math.Max(-fade,Math.Min(fade,t.MusicLevel-score.Volume));
  foreach(var item in players)item.Value.IsMuted=!t.SoundEnabled(item.Key);
 }
 Desktop(string optionsPath=null){
  t.WarmMagic();
  // Convert large masks before the opening frame without lowering portrait or text quality.
  foreach(int tint in new[]{1,5})LightTexture(LightShape.Lens,tint);
  foreach(int tint in new[]{3,9,12,13})LightTexture(LightShape.Stream,tint);
  LightTexture(LightShape.Core,15);LightTexture(LightShape.Rune,3);
  prefs=optionsPath??defaultPrefs;
  var image=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Dusk.png")));
  menuSky=new ImageBrush(image);
  arenaSky=new ImageBrush(new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Twilight.png")))){Stretch=Stretch.UniformToFill};
  page.Background=menuSky;
  scene.Camera=new OrthographicCamera(new Point3D(0,900,1200),new Vector3D(0,-.6,-.8),new Vector3D(0,.8,-.6),1280){FarPlaneDistance=4500};
  hud.draw=dc=>{pen=dc;t.Paint(this);};
  RenderOptions.SetBitmapScalingMode(resolved,BitmapScalingMode.HighQuality);
  RenderOptions.SetBitmapScalingMode(hud,BitmapScalingMode.HighQuality);
  CreateMist();page.Children.Add(scene);page.Children.Add(resolved);bubbles.Camera=scene.Camera;page.Children.Add(bubbles);
  portal.Camera=scene.Camera;
  portal.Children.Add(new ModelVisual3D{Content=new AmbientLight(Brush(0x747DA3).Color)});
  portal.Children.Add(new ModelVisual3D{Content=new DirectionalLight(Brush(0xFFF0D9).Color,new Vector3D(.48,-.82,-.51))});
  portal.Children.Add(new ModelVisual3D{Content=portalLayer});
  page.Children.Add(portal);page.Children.Add(hud);
  page.MouseMove+=(s,e)=>{var point=e.GetPosition(page);t.PointAt((int)point.X,(int)point.Y);};
  page.MouseLeave+=(s,e)=>t.PointAt(-1,-1);
  page.MouseWheel+=(s,e)=>{t.ScrollHistory(-Math.Sign(e.Delta));Refresh();};
  page.MouseRightButtonDown+=(s,e)=>{t.CancelAction();Refresh();};
  page.MouseLeftButtonDown+=(s,e)=>{
   var p=e.GetPosition(page);
   t.Click((int)p.X,(int)p.Y);Refresh();
  };
  Refresh();
 }
 void Save(string filename){
  page.Measure(new Size(1280,720));page.Arrange(new Rect(0,0,1280,720));page.UpdateLayout();
  ResolveBoard(1);page.UpdateLayout();
  var img=new RenderTargetBitmap(1280,720,96,96,PixelFormats.Pbgra32);img.Render(page);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(img));
  using(var f=File.Create(filename))png.Save(f);
 }
 [STAThread]static int Main(string[] args){
  try{
   Sky.LoadMort(File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Mort.bytes")));
   Sky.LoadMimic(File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Mimic.bytes")));
   Sky.LoadAurien(File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Aurien.bytes")));
   Sky.LoadIgnis(File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Ignis.bytes")));
   var app=new Application();var game=new Desktop();
   if(args.Length==2&&args[0]=="--preview"){
    var samples=Environment.GetEnvironmentVariable("FIH_TEST_DIRECTORY");
    if(!string.IsNullOrEmpty(samples)){
     var book=new Desktop();book.t.EnableHistory(samples);
     void Page(string id){book.Refresh();book.Save(Path.Combine(args[1],id+".png"));}
     void Tap(int x,int y){book.t.Paint(new Silent());book.t.Click(x,y);}
     Page("StatisticsMenu");
     Tap(774,677);Page("Archive");
     Tap(1036,94);Tap(1018,167);Page("HeroStats");Tap(1045,215);Page("Comparison");Tap(441,169);Page("DuelComparison");Tap(1018,167);
     Tap(1041,96);Tap(1032,339);Page("MatchDetails");Tap(355,90);Page("RoundNotes");
    }
    game.Save(Path.Combine(args[1],"Menu.png"));
    string checkPath=Path.Combine(args[1],Guid.NewGuid().ToString("N")+".txt");
    try{
     var writer=new Desktop(checkPath);
     writer.t.Preferences=62;writer.SaveOptions();
     var reader=new Desktop(checkPath);reader.LoadOptions();
     if(reader.t.Preferences!=62)throw new Exception("Settings reload failed");
     reader.t.Preferences=3;reader.SaveOptions();writer.LoadOptions();
     if(writer.t.Preferences!=3)throw new Exception("Settings reset failed");
    }finally{if(File.Exists(checkPath))File.Delete(checkPath);}
    var front=new Desktop();
    EffectTests.Home(front.t,new Silent(),name=>{front.Refresh();front.Save(Path.Combine(args[1],name+".png"));});
    var lan=new Desktop();lan.t.Paint(new Silent());lan.t.Click(210,560);lan.Refresh();lan.Save(Path.Combine(args[1],"LAN.png"));
    lan.t.Paint(new Silent());lan.t.Click(850,90);lan.t.Paint(new Silent());lan.t.Click(940,350);lan.Refresh();lan.Save(Path.Combine(args[1],"LAN-Team.png"));
    lan.t.PreviewLoopback();lan.t.Paint(new Silent());lan.t.Click(220,535);
    System.Threading.Thread.Sleep(80);lan.t.Tick(100);lan.t.Paint(new Silent());lan.t.Click(670,590);lan.Refresh();
    lan.Save(Path.Combine(args[1],"Room.png"));lan.t.CloseLan();
    var red=new Desktop();
    var rt=red.t;
    void PressSeat(int x,int y){rt.Paint(new Silent());rt.Click(x,y);}
    PressSeat(300,400);PressSeat(210,480);PressSeat(720,635);
    red.Refresh();red.Save(Path.Combine(args[1],"ChooseP4.png"));
    PressSeat(710,575);red.Refresh();red.Save(Path.Combine(args[1],"SelectedP4.png"));
    if(rt.localSeat!=4)throw new Exception("P4 preview");
    rt.Begin();rt.Tick(Table.FirstRoundMs);rt.Tick(Table.FirstRoundMs+751);
    red.Refresh();red.Save(Path.Combine(args[1],"RedDraw.png"));
    var selection=new Desktop();
    EffectTests.Selection(selection.t,new Silent(),name=>{selection.Refresh();selection.Save(Path.Combine(args[1],name+".png"));});
    game.t.Click(300,400);game.t.Begin();game.Refresh();
    if(game.t.game==null || game.t.roster.Length!=4)throw new Exception("Setup failed");
    var t=game.t;
    t.Tick(Table.ArrivalMs+200);game.Refresh();game.Save(Path.Combine(args[1],"Slide.png"));
    t.Tick(Table.ArrivalMs+950);game.Refresh();game.Save(Path.Combine(args[1],"Round.png"));
    t.Tick(Table.FirstRoundMs);
    t.Tick(Table.FirstRoundMs+800);game.Refresh();game.page.UpdateLayout();
    t.PointAt(1242,30);game.Refresh();game.Save(Path.Combine(args[1],"DrawSettings.png"));
    t.PointAt(-1,-1);game.Refresh();
    var d=t.TestDuel;
    d.Submit(d.Window,2,FateInHand.Core.Hand.Rock,50);
    d.Submit(d.Window,3,FateInHand.Core.Hand.Scissors,50);
    d.Submit(d.Window,4,FateInHand.Core.Hand.Scissors,50);
    game.Save(Path.Combine(args[1],"DrawHud.png"));t.Click(1240,419);game.Refresh();game.page.UpdateLayout();
    t.Click(635,405);t.Tick(Table.FirstRoundMs+1400);game.Refresh();game.Save(Path.Combine(args[1],"Choice.png"));
    t.Click(645,535);t.Tick(Table.FirstRoundMs+1910);game.Refresh();game.Save(Path.Combine(args[1],"Flip.png"));
    t.Tick(Table.FirstRoundMs+3500);game.Refresh();game.Save(Path.Combine(args[1],"Result.png"));
    if(!t.CanConfirm)throw new Exception("result not displayed");
    t.Shortcut('\r');
    if(t.Showing)throw new Exception("result not closed");
    t.Tick(Table.FirstRoundMs+4300);game.Refresh();game.Save(Path.Combine(args[1],"Order.png"));
    void chooseRock(){
     t.Click(640,400);game.Refresh();game.page.UpdateLayout();
     t.Click(640,535);game.Refresh();game.page.UpdateLayout();
    }
    d.Submit(d.Window,2,FateInHand.Core.Hand.Scissors,1050);
    chooseRock();
    t.Tick(Table.FirstRoundMs+6400);game.Refresh();game.page.UpdateLayout();t.Click(640,535);
    game.Refresh();game.page.UpdateLayout();
    if(!t.game.Mine)throw new Exception("order");
    var ops=new System.Collections.Generic.List<Option>(t.game.Options());
    t.CheckAction(ops.Find(a=>a.move==FateInHand.Core.Move.Transform));
    t.Tick(Table.FirstRoundMs+7200);game.Refresh();game.page.UpdateLayout();
    if(t.draw.Source!=1)throw new Exception("skill");
    d.Submit(d.Window,d.Skill.Target,FateInHand.Core.Hand.Scissors,1100);
    chooseRock();t.Tick(Table.FirstRoundMs+9300);game.Refresh();game.Save(Path.Combine(args[1],"Skill.png"));
    if(!t.CanConfirm||d.Skill.Wins!=1||d.Skill.Index!=1)throw new Exception("skill progress");
    // Force an actual P1 knockout and wait for the next three-way reveal.
    t.Begin();d=t.TestDuel;
    d.One.HP=new FateInHand.Core.Health(1,1);d.One.Place=d.Fighters[2].Place;
    long baseTime=9300+2*Table.FirstRoundMs;advance(0);
    void advance(long time){t.Tick(baseTime+time);game.Refresh();game.page.UpdateLayout();}
    advance(750);
    d.Submit(d.Window,2,FateInHand.Core.Hand.Scissors,0);
    d.Submit(d.Window,3,FateInHand.Core.Hand.Rock,0);
    d.Submit(d.Window,4,FateInHand.Core.Hand.Rock,0);
    t.Click(444,399);advance(750);t.Click(640,535);advance(2800);
    t.Click(640,535);advance(3550);
    d.Submit(d.Window,3,FateInHand.Core.Hand.Rock,0);
    d.Submit(d.Window,4,FateInHand.Core.Hand.Scissors,0);
    advance(3550);advance(5600);
    if(!t.CanConfirm)throw new Exception("living observer should confirm");
    t.Click(640,535);
    if(!d.Act(d.Window,3,FateInHand.Core.Move.Attack,0,1)||!d.One.HP.Empty)throw new Exception("knockout");
    advance(5600);advance(6150);
    game.Save(Path.Combine(args[1],"Impact.png"));
    advance(6850);advance(7460);
    game.Save(Path.Combine(args[1],"Fall.png"));
    advance(8600);
    baseTime+=3000;
    d.Act(d.Window,4,FateInHand.Core.Move.End,0);
    advance(5600);baseTime+=Table.RoundMs;advance(5600);advance(6350);
    t.Click(1240,419);
    foreach(var seat in new[]{2,3,4})d.Submit(d.Window,seat,FateInHand.Core.Hand.Paper,0);
    advance(6350);advance(8400);
    t.Shortcut('\r');
    if(t.CanConfirm||!t.Revealed||!t.records)throw new Exception("spectator state");
    game.Save(Path.Combine(args[1],"Spectator.png"));
    t.Click(640,535);advance(10199);
    if(!t.Showing)throw new Exception("ghost confirmation");
    advance(10200);
    if(t.Showing||!t.records)throw new Exception("spectator auto advance");
    var box=new Viewbox{Child=game.page};
    foreach(var size in new[]{new Size(1024,768),new Size(1366,768),new Size(1680,720)}){
     box.Measure(size);box.Arrange(new Rect(size));box.UpdateLayout();
     var tr=game.page.TransformToAncestor(box);
     var bounds=tr.TransformBounds(new Rect(0,0,1280,720));
     if(bounds.Left<-.1 || bounds.Top<-.1 || bounds.Right>size.Width+.1 || bounds.Bottom>size.Height+.1 ||
        Math.Abs(bounds.Width/bounds.Height-1280.0/720)>.001)throw new Exception("Viewbox clipped");
    }
    box.Child=null;
    var endGame=new Desktop();
    EffectTests.Finale(endGame.t,new Silent(),name=>{endGame.Refresh();endGame.Save(Path.Combine(args[1],name+".png"));});
    var fx=new Desktop();EffectTests.Run(fx.t,new Silent(),name=>{fx.Refresh();fx.Save(Path.Combine(args[1],name+".png"));});
    return 0;
   }
   game.t.CopyAddress=System.Windows.Clipboard.SetText;game.t.EnableHistory();game.LoadOptions();game.StartAudio();
   var window=new Window{Title="命运在手    /    浮空遗迹    V0.9.16.14",Background=Brushes.Black,
    Width=Math.Min(SystemParameters.WorkArea.Width,1296),Height=Math.Min(SystemParameters.WorkArea.Height,760),
    MinWidth=780,MinHeight=460,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=new Viewbox{Child=game.page}};
   window.TextInput+=(s,e)=>{foreach(var ch in e.Text)if(ch!='\b')game.t.TypeAddress(ch);};
   window.KeyDown+=(s,e)=>{
    if(!e.IsRepeat&&System.Windows.Input.Keyboard.Modifiers==System.Windows.Input.ModifierKeys.None){
     if(e.Key==System.Windows.Input.Key.F11){window.WindowState=window.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;return;}
     if(e.Key==System.Windows.Input.Key.F8){game.enhance=!game.enhance;game.InvalidateBoard();window.Title="命运在手    /    V0.9.16.14    静态超采样 "+(game.enhance?"开":"关");return;}
     var key=e.Key.ToString();
     if(e.Key==System.Windows.Input.Key.Return)game.t.Shortcut('\r');
     else if(key.Length==1)game.t.Shortcut(key[0]);
     else if(key.Length==2&&key[0]=='D')game.t.Shortcut(key[1]);
    }
    if(e.Key==System.Windows.Input.Key.Escape)game.t.CancelAction();if(e.Key==System.Windows.Input.Key.Back)game.t.TypeAddress('\b');};
   window.Closed+=(s,e)=>{game.t.CloseLan();game.SaveOptions();game.CloseAudio();};
   // Follow presented frames. Avoid scheduling another expensive update for the same frame.
   TimeSpan presented=TimeSpan.MinValue;
   void Present(object sender,EventArgs e){
    var time=((RenderingEventArgs)e).RenderingTime;
    if(time==presented||window.WindowState==WindowState.Minimized)return;
    presented=time;game.Frame();
   }
   var background=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
   background.Tick+=(s,e)=>{if(window.WindowState==WindowState.Minimized)game.Frame();};
   window.StateChanged+=(s,e)=>background.IsEnabled=window.WindowState==WindowState.Minimized;
   window.Closed+=(s,e)=>{background.Stop();CompositionTarget.Rendering-=Present;};
   CompositionTarget.Rendering+=Present;
   return app.Run(window);
  }catch(Exception e){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LaunchError.txt"),e.ToString());return 1;}
 }
}


