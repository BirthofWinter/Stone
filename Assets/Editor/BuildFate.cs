using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using FateInHand.Play;
using System.IO;
public static class BuildFate {
 const string SceneFile="Assets/FateInHand/Skyborne.unity";
 [MenuItem("Fate In Hand/Open playable scene")]
 public static void Open(){
  if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  EditorSceneManager.OpenScene(SceneFile);
 }
 [MenuItem("Fate In Hand/Validate project")]
 public static void Validate(){
  if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
   throw new System.Exception("Windows x64 module unavailable");
  if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
   throw new System.OperationCanceledException("Scene change cancelled");
  var scene=EditorSceneManager.OpenScene(SceneFile);
  if(!scene.IsValid()||UnityEngine.Object.FindObjectsOfType<UnityBattle>().Length!=1)
   throw new System.Exception("Expected one active UnityBattle in "+SceneFile);
  foreach(var key in new[]{"Dusk","Champions","Hands","Home","Abilities"})Require<Texture2D>(key,"png");
  foreach(var key in new[]{"FateStone","Horizon"}){
   var shader=Require<Shader>(key,"shader");
   if(ShaderUtil.ShaderHasError(shader))throw new System.Exception("Shader error: "+key);
  }
  foreach(var key in Table.Sounds)Require<AudioClip>(key,"wav");
  foreach(var key in new[]{Table.ThemeKey,"Victory","Defeat"})Require<AudioClip>(key,"wav");
  Debug.Log("FIH_IMPORT_OK");
 }
 static T Require<T>(string key,string ext) where T:UnityEngine.Object{
  string path="Assets/Resources/"+key+"."+ext;
  var item=AssetDatabase.LoadAssetAtPath<T>(path);
  if(!item)throw new System.Exception("Resource not imported: "+path);
  return item;
 }
 [MenuItem("Fate In Hand/Build Windows")]
 public static void Build(){
  Validate();
  PlayerSettings.productName="Fate in Hand";PlayerSettings.companyName="FateInHand";
  PlayerSettings.bundleVersion="0.8.5";
  PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
  PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
  PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneFile,true)};
  var path=Path.GetFullPath("../outputs/V0.8.5/UnityBuild/FateInHand.exe");
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  var result=BuildPipeline.BuildPlayer(new[]{SceneFile},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
  if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Windows build failed");
  Debug.Log("FIH_BUILD_OK "+path);
 }
 public static void Play(){Open();if(SceneManager.GetActiveScene().path==SceneFile)EditorApplication.isPlaying=true;}
}
