#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
namespace LostKingdom.Editor
{
 public sealed class KingdomComicAudit:MonoBehaviour
 {
  [Serializable] public class CheckResult {public string name,details;public bool passed;}
  [Serializable] public class ChapterSample {public int chapter,renderers,outlineRenderers,drawCalls;public float meanFrameMs;}
  [Serializable] public class Report {public string status="running",startedUtc=DateTime.UtcNow.ToString("O");public int passed,failed;public List<CheckResult> checks=new List<CheckResult>();public List<ChapterSample> chapters=new List<ChapterSample>();}
  Report report=new Report();GameRoot game;string saved,savedHeroes;bool restored,diskExisted;byte[] savedDisk;
  void Check(string name,bool value,string detail=""){report.checks.Add(new CheckResult{name=name,passed=value,details=detail});if(value)report.passed++;else report.failed++;Write();}
  void Write(){File.WriteAllText("Temp/kingdom-comic-audit.json",JsonUtility.ToJson(report,true));}
  public static void Run(){if(!Application.isPlaying||!GameRoot.Instance)throw new InvalidOperationException("Comic audit requires Play mode");new GameObject("Temporary comic rendering audit").AddComponent<KingdomComicAudit>().StartCoroutine("Execute");}
  IEnumerator Execute()
  {
   game=GameRoot.Instance;saved=JsonUtility.ToJson(game.save);savedHeroes=game.Player.CaptureState();diskExisted=File.Exists(game.SavePath);if(diskExisted)savedDisk=File.ReadAllBytes(game.SavePath);Write();Directory.CreateDirectory("Temp/kingdom-comic-shots");
   foreach(var name in new[]{"KingdomComic","KingdomInk"})
   {
    var shader=Resources.Load<Shader>("KingdomShaders/"+name);
    Check(name+" available and supported",shader&&shader.isSupported);
    if(shader){Check(name+" compiles without shader errors",!ShaderUtil.ShaderHasError(shader));foreach(var msg in ShaderUtil.GetShaderMessages(shader))if(msg.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)Debug.LogError(msg.message);}
   }
   foreach(var name in new[]{"ForgeFurnace","PipeCluster","CanalButtress","ArchiveFacade","RootCanopy","PalaceFacade","ThroneBackdrop","ScatterCluster"})Check("Blender scenery "+name,Resources.Load<GameObject>("KingdomArt/"+name));
   for(int ch=0;ch<6;ch++)
   {
    game.save.hasCheckpoint=false;game.LoadChapter(ch,true);game.CloseMenus();foreach(var enemy in KingdomEnemy.All)if(enemy)enemy.enabled=false;
    yield return new WaitForSeconds(.8f);
    var renderers=FindObjectsByType<Renderer>(FindObjectsSortMode.None);bool missing=false,outlineCasting=false;int outlines=0;
    foreach(var renderer in renderers)
    {
     foreach(var mat in renderer.sharedMaterials)if(!mat||!mat.shader||!mat.shader.isSupported||mat.shader.name.Contains("InternalError"))missing=true;
     if(renderer.name=="Comic ink"){outlines++;if(renderer.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off)outlineCasting=true;}
    }
    Check("Chapter "+ch+" no missing materials",!missing);Check("Chapter "+ch+" ink does not cast extra shadows",!outlineCasting&&outlines>0);
    float dt=0;for(int frame=0;frame<30;frame++){yield return null;dt+=Time.unscaledDeltaTime;}
    report.chapters.Add(new ChapterSample{chapter=ch,renderers=renderers.Length,outlineRenderers=outlines,drawCalls=UnityStats.drawCalls,meanFrameMs=dt/30*1000});
    Check("Chapter "+ch+" fixed camera preserved",Camera.main.orthographic&&Mathf.Abs(Camera.main.transform.eulerAngles.x-35)<.01f&&Mathf.Abs(Mathf.DeltaAngle(Camera.main.transform.eulerAngles.y,0))<.01f);
    yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/kingdom-comic-shots/Chapter"+ch+".png"));yield return new WaitForSecondsRealtime(.2f);
    if(ch==3||ch==5){game.Player.Teleport(new Vector3(0,.12f,ch==3?47:51));yield return new WaitForSeconds(.6f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/kingdom-comic-shots/Chapter"+ch+"-vista.png"));yield return new WaitForSecondsRealtime(.2f);}
   }
   Restore();report.status=report.failed==0?"passed":"failed";Write();Debug.Log("KINGDOM_COMIC_AUDIT_DONE "+report.passed+" passed "+report.failed+" failed");Destroy(gameObject);
  }
  void Restore(){if(restored||!game)return;restored=true;game.save=JsonUtility.FromJson<KingdomSave>(saved);game.LoadChapter(game.save.chapter,false);game.Player.RestoreState(savedHeroes,false);game.OpenMenu("title");if(diskExisted)File.WriteAllBytes(game.SavePath,savedDisk);else if(File.Exists(game.SavePath))File.Delete(game.SavePath);}
  void OnDestroy(){Restore();}
 }
}
#endif
