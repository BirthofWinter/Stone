namespace FateInHand.Play {
 public partial class Table {
  const int SettingsX=984,SettingsY=55,SettingsW=290,SettingsH=392;
  static readonly string[] settingNames={"背景音乐","战斗与阵容音效","猜拳揭晓音效","最后五秒提示","开局镜头","开局战斗记录"};
  static readonly int[] settingBits={1,16,2,32,4,8};
  void TrackSettings(){
   // Keep a small path open for diagonal travel from the icon into the menu.
   bool icon=Over(1215,3,54,54);
   bool bridge=pointerY>=30&&pointerY<SettingsY&&pointerX>=1215-4*(pointerY-30)&&pointerX<1274;
   gear=icon||(gear&&(bridge||Over(SettingsX,SettingsY,SettingsW,SettingsH)));
  }
  bool OnSetting(int i)=>Over(SettingsX+14,108+43*i,SettingsW-28,38);
  bool OnDefaults=>Over(1057,398,144,34);
  void ChangeSetting(){
   if(OnDefaults){Preferences=3;return;}
   for(int i=0;i<settingBits.Length;i++){
    if(!OnSetting(i))continue;
    Preferences^=settingBits[i];
    if(i==1&&battleAudio)Emit("Chime");
    if(i==3&&timerAudio)Emit("Tick");
    return;
   }
  }
  void PaintSettings(){
   g.Oval(1242,30,25,25,gear?gold:brass);
   g.Oval(1242,30,23,23,gear?0x403325:inkBlack);
   g.Icon(11,1224,12,36);
   if(!gear)return;
   Plate(SettingsX,SettingsY,SettingsW,SettingsH);
   g.Label(998,64,262,35,"游 戏 设 置",20,gold);
   g.Box(1001,100,256,1,bronze);
   for(int i=0;i<settingNames.Length;i++){
    bool hot=OnSetting(i);
    bool enabled=(Preferences&settingBits[i])!=0;
    if(i==1||i==3)enabled=!enabled;
    int y=108+43*i;
    Frame(998,y,262,38,hot?gold:0x3C4050,hot?0x273343:0x151E2C);
    g.Label(1001,y,160,38,settingNames[i],16,hot?gold:white);
    string value=i==4?(enabled?"跟随":"全景"):i==5?(enabled?"展开":"收起"):(enabled?"开启":"关闭");
    g.Label(1167,y,85,38,value,16,enabled?positive:sub);
   }
   g.Label(990,365,278,27,game!=null||Lineup?"计时继续  ·  开局选项下局生效":"声音即时生效  ·  开局选项下局生效",14,sub);
   Frame(1057,398,144,34,OnDefaults?gold:bronze,inkBlack);
   g.Label(1057,398,144,34,"恢复默认",15,OnDefaults?gold:pale);
  }
 }
}
