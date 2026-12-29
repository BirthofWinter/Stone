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
   var p=new MediaPlayer{Volume=id=="Reveal"?.21:.44};
   p.Open(Clip(id));players[id]=p;
  }
  t.PlaySound+=id=>{var p=players[id];p.IsMuted=false;p.Position=TimeSpan.Zero;p.Play();};
 }
 void CloseAudio(){
  resultMusic.Close();score.Close();foreach(var p in players.Values)p.Close();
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
 void Assemble(){
  transforms.Clear();var group=new Model3DGroup();
  group.Children.Add(new AmbientLight(Brush(0x929BBD).Color));
  group.Children.Add(new DirectionalLight(Brush(0xFDF2D2).Color,new Vector3D(.48,-.86,-.42)));
  foreach(var p in t.sky.parts)foreach(var data in p.faces){
   var mesh=new MeshGeometry3D();
   foreach(var v in data.Value){
    mesh.TriangleIndices.Add(mesh.Positions.Count);
    mesh.Positions.Add(new Point3D(v.x,v.y,v.z));
   }
   var mat=new DiffuseMaterial(Brush(data.Key));
   if(!transforms.TryGetValue(p,out var pos))transforms[p]=pos=new MatrixTransform3D();
   mesh.Freeze();mat.Freeze();
   group.Children.Add(new GeometryModel3D(mesh,mat){BackMaterial=mat,Transform=pos});
  }

  scene.Children.Clear();scene.Children.Add(new ModelVisual3D{Content=group});
  revision=t.sky.revision;
 }
 void Refresh(){
  if(t.sky.revision!=revision)Assemble();
  var lens=(OrthographicCamera)scene.Camera;
  lens.Width=1280/t.cam.zoom;
  lens.Position=new Point3D(t.cam.x,900,1200+t.cam.z);
  foreach(var kv in transforms){
   var p=kv.Key;var v=kv.Value;
   var mat=new Matrix3D(p.sx,0,0,0, 0,p.sy,0,0, 0,0,p.sz,0, p.x,p.y,p.z,1);
   if(v.Matrix!=mat)v.Matrix=mat;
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
  score.Volume+=Math.Max(-.045,Math.Min(.045,t.MusicLevel-score.Volume));
  foreach(var item in players)item.Value.IsMuted=!t.SoundEnabled(item.Key);
 }
 Desktop(string optionsPath=null){
  prefs=optionsPath??defaultPrefs;
  var image=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Dusk.png")));
  page.Background=new ImageBrush(image);
  scene.Camera=new OrthographicCamera(new Point3D(0,900,1200),new Vector3D(0,-.6,-.8),new Vector3D(0,.8,-.6),1280){FarPlaneDistance=4500};
  hud.draw=dc=>{pen=dc;t.Paint(this);};
  page.Children.Add(scene);page.Children.Add(hud);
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
  var img=new RenderTargetBitmap(1280,720,96,96,PixelFormats.Pbgra32);img.Render(page);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(img));
  using(var f=File.Create(filename))png.Save(f);
 }
 [STAThread]static int Main(string[] args){
  try{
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
    rt.Begin();rt.Tick(Table.RoundMs);rt.Tick(Table.RoundMs+401);
    red.Refresh();red.Save(Path.Combine(args[1],"RedDraw.png"));
    var selection=new Desktop();
    EffectTests.Selection(selection.t,new Silent(),name=>{selection.Refresh();selection.Save(Path.Combine(args[1],name+".png"));});
    game.t.Click(300,400);game.t.Begin();game.Refresh();
    if(game.t.game==null || game.t.roster.Length!=4)throw new Exception("Setup failed");
    var t=game.t;
    t.Tick(100);game.Refresh();game.Save(Path.Combine(args[1],"Slide.png"));
    t.Tick(750);game.Refresh();game.Save(Path.Combine(args[1],"Round.png"));
    t.Tick(Table.RoundMs);
    t.Tick(Table.RoundMs+450);game.Refresh();game.page.UpdateLayout();
    t.Click(1242,30);game.Refresh();game.Save(Path.Combine(args[1],"DrawSettings.png"));
    t.Click(1242,30);game.Refresh();
    var d=t.TestDuel;
    d.Submit(d.Window,2,FateInHand.Core.Hand.Rock,50);
    d.Submit(d.Window,3,FateInHand.Core.Hand.Scissors,50);
    d.Submit(d.Window,4,FateInHand.Core.Hand.Scissors,50);
    game.Save(Path.Combine(args[1],"DrawHud.png"));t.Click(1240,419);game.Refresh();game.page.UpdateLayout();
    t.Click(635,405);t.Tick(Table.RoundMs+1400);game.Refresh();game.Save(Path.Combine(args[1],"Choice.png"));
    t.Click(645,535);t.Tick(Table.RoundMs+1910);game.Refresh();game.Save(Path.Combine(args[1],"Flip.png"));
    t.Tick(Table.RoundMs+3100);game.Refresh();game.Save(Path.Combine(args[1],"Result.png"));
    if(!t.CanConfirm)throw new Exception("result not displayed");
    t.Click(640,535);
    if(t.Showing)throw new Exception("result not closed");
    t.Tick(Table.RoundMs+3550);game.Refresh();game.Save(Path.Combine(args[1],"Order.png"));
    void chooseRock(){
     t.Click(640,400);game.Refresh();game.page.UpdateLayout();
     t.Click(640,535);game.Refresh();game.page.UpdateLayout();
    }
    d.Submit(d.Window,2,FateInHand.Core.Hand.Scissors,1050);
    chooseRock();
    t.Tick(Table.RoundMs+5200);game.Refresh();game.page.UpdateLayout();t.Click(640,535);
    game.Refresh();game.page.UpdateLayout();
    if(!t.game.Mine)throw new Exception("order");
    var ops=new System.Collections.Generic.List<Option>(t.game.Options());
    t.CheckAction(ops.Find(a=>a.move==FateInHand.Core.Move.Transform));
    t.Tick(Table.RoundMs+5650);game.Refresh();game.page.UpdateLayout();
    if(t.draw.Source!=1)throw new Exception("skill");
    d.Submit(d.Window,d.Skill.Target,FateInHand.Core.Hand.Scissors,1100);
    chooseRock();t.Tick(Table.RoundMs+7300);game.Refresh();game.Save(Path.Combine(args[1],"Skill.png"));
    if(!t.CanConfirm||d.Skill.Wins!=1||d.Skill.Index!=1)throw new Exception("skill progress");
    // Force an actual P1 knockout and wait for the next three-way reveal.
    t.Begin();d=t.TestDuel;
    d.One.HP=new FateInHand.Core.Health(1,1);d.One.Place=d.Fighters[2].Place;
    long baseTime=7300+2*Table.RoundMs;advance(0);
    void advance(long time){t.Tick(baseTime+time);game.Refresh();game.page.UpdateLayout();}
    advance(400);
    d.Submit(d.Window,2,FateInHand.Core.Hand.Scissors,0);
    d.Submit(d.Window,3,FateInHand.Core.Hand.Rock,0);
    d.Submit(d.Window,4,FateInHand.Core.Hand.Rock,0);
    t.Click(444,399);advance(400);t.Click(640,535);advance(2000);
    t.Click(640,535);advance(2400);
    d.Submit(d.Window,3,FateInHand.Core.Hand.Rock,0);
    d.Submit(d.Window,4,FateInHand.Core.Hand.Scissors,0);
    advance(2400);advance(4000);
    if(!t.CanConfirm)throw new Exception("living observer should confirm");
    t.Click(640,535);
    if(!d.Act(d.Window,3,FateInHand.Core.Move.Attack,0,1)||!d.One.HP.Empty)throw new Exception("knockout");
    advance(4000);advance(4490);
    game.Save(Path.Combine(args[1],"Impact.png"));
    advance(4900);advance(5600);
    game.Save(Path.Combine(args[1],"Fall.png"));
    advance(6500);
    baseTime+=2500;
    d.Act(d.Window,4,FateInHand.Core.Move.End,0);
    advance(4000);baseTime+=Table.RoundMs;advance(4000);advance(4400);
    t.Click(1240,419);
    foreach(var seat in new[]{2,3,4})d.Submit(d.Window,seat,FateInHand.Core.Hand.Paper,0);
    advance(4400);advance(6000);
    if(t.CanConfirm||!t.Revealed||!t.records)throw new Exception("spectator state");
    game.Save(Path.Combine(args[1],"Spectator.png"));
    t.Click(640,535);advance(7799);
    if(!t.Showing)throw new Exception("ghost confirmation");
    advance(7800);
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
   var window=new Window{Title="命运在手    /    浮空遗迹    V0.8.5",Background=Brushes.Black,
    Width=Math.Min(SystemParameters.WorkArea.Width,1296),Height=Math.Min(SystemParameters.WorkArea.Height,760),
    MinWidth=780,MinHeight=460,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=new Viewbox{Child=game.page}};
   window.TextInput+=(s,e)=>{foreach(var ch in e.Text)if(ch!='\b')game.t.TypeAddress(ch);};
   window.KeyDown+=(s,e)=>{
    if(!e.IsRepeat&&System.Windows.Input.Keyboard.Modifiers==System.Windows.Input.ModifierKeys.None){
     var key=e.Key.ToString();
     if(key.Length==1)game.t.Shortcut(key[0]);
     else if(key.Length==2&&key[0]=='D')game.t.Shortcut(key[1]);
    }
    if(e.Key==System.Windows.Input.Key.Escape)game.t.CancelAction();if(e.Key==System.Windows.Input.Key.Back)game.t.TypeAddress('\b');};
   window.Closed+=(s,e)=>{game.t.CloseLan();game.SaveOptions();game.CloseAudio();};
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
   timer.Tick+=(s,e)=>game.Frame();timer.Start();
   return app.Run(window);
  }catch(Exception e){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LaunchError.txt"),e.ToString());return 1;}
 }
}

