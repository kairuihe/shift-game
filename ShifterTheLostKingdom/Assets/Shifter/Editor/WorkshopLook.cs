using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ShifterGame
{
    public static class WorkshopLook
    {
        const string Art = "Assets/Shifter/Art/Scenery/";

        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(WorkshopBuild.ScenePath);
            var session=Object.FindFirstObjectByType<ShifterSession>();
            var level=session.GetComponentInChildren<ShifterLevel>();
            var camera=session.GetComponentInChildren<Camera>();
            camera.transform.position=level.Spawn+ShifterSession.CameraOffset;
            camera.transform.rotation=Quaternion.LookRotation(-ShifterSession.CameraOffset,Vector3.up);
            camera.orthographicSize=6.55f;
            camera.backgroundColor=new Color(.43f,.57f,.60f);
            var cameraData=camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing=true;
            cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality=AntialiasingQuality.High;
            var sun=RenderSettings.sun;
            sun.transform.rotation=Quaternion.Euler(41,64,0);
            sun.color=new Color(1f,.89f,.71f);
            sun.intensity=1.42f;
            sun.shadows=LightShadows.Hard;
            sun.shadowStrength=.98f;
            sun.shadowBias=.035f;
            sun.shadowNormalBias=.20f;
            RenderSettings.ambientSkyColor=new Color(.73f,.81f,.85f);
            RenderSettings.ambientEquatorColor=new Color(.62f,.69f,.70f);
            RenderSettings.ambientGroundColor=new Color(.61f,.54f,.45f);
            RenderSettings.fogColor=new Color(.43f,.57f,.60f);
            RenderSettings.fogStartDistance=34;
            RenderSettings.fogEndDistance=77;

            var prior=session.transform.Find("Foundry scenery");
            if(prior) Object.DestroyImmediate(prior.gameObject);
            var set=new GameObject("Foundry scenery").transform;
            set.SetParent(session.transform,false);
            var arcade=SceneryMaterial("CanalArcade");
            var foundry=SceneryMaterial("EmberFoundry");
            Plate(set,arcade,new Vector3(-12.1f,-2.4f,-3.7f),13.3f,38);
            Plate(set,foundry,new Vector3(14.0f,-2.2f,5.2f),14.5f,-36);
            Plate(set,arcade,new Vector3(-13.8f,-2.7f,15.8f),18,57);
            Plate(set,foundry,new Vector3(-13.7f,-2.7f,32f),17,50);
            Plate(set,arcade,new Vector3(13.8f,-3.3f,55f),17,-58);
            Plate(set,arcade,new Vector3(-14f,-3.3f,75f),18,56);
            Plate(set,foundry,new Vector3(0,-.15f,113.3f),23,0);

            var guild=MaterialAt("KingfisherGuild","Shifter/Guild mosaic");
            guild.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"KingfisherGuild.png"));
            guild.SetFloat("_Ink",.69f);
            Mosaic(set,guild,new Vector3(0,.009f,-15.05f),2.05f,3.15f,-7);
            Mosaic(set,guild,new Vector3(-4.15f,.009f,11.58f),2.9f,4.1f,10);
            Mosaic(set,guild,new Vector3(-4.04f,.009f,54.79f),2.65f,3.5f,-8);
            Mosaic(set,guild,new Vector3(5.52f,.009f,93.6f),2.36f,3.17f,11);
            foreach(var t in level.GetComponentsInChildren<Transform>())
                if(t.name=="Beacon placement") Brazier(set,t.position+Vector3.up*(1.25f*t.lossyScale.y));

            var volume=set.gameObject.AddComponent<Volume>();
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Art+"WorkshopDusk.asset");
            if(!profile)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Workshop dusk";
                AssetDatabase.CreateAsset(profile,Art+"WorkshopDusk.asset");
                var bloom=profile.Add<Bloom>();AssetDatabase.AddObjectToAsset(bloom,profile);
                var tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.Neutral);
                AssetDatabase.AddObjectToAsset(tone,profile);
                var grade=profile.Add<ColorAdjustments>();AssetDatabase.AddObjectToAsset(grade,profile);
            }
            if(profile.TryGet<Tonemapping>(out var press))
            {
                press.mode.Override(TonemappingMode.None);EditorUtility.SetDirty(press);
            }
            if(profile.TryGet<Bloom>(out var glow))
            {
                glow.intensity.Override(.07f);glow.threshold.Override(1.10f);glow.scatter.Override(.43f);
                EditorUtility.SetDirty(glow);
            }
            if(profile.TryGet<ColorAdjustments>(out var inks))
            {
                inks.contrast.Override(2f);inks.saturation.Override(1f);EditorUtility.SetDirty(inks);
            }
            volume.isGlobal=true;volume.priority=2;volume.sharedProfile=profile;

            var ink=MaterialAt("EngravedContours","Shifter/Engraved contours");ink.SetFloat("_LineStrength",1f);
            foreach(string name in new[]{"PC_Renderer","Mobile_Renderer"})
            {
                var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/"+name+".asset");
                var feature=data.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(f=>f.name=="Etched edges");
                if(!feature)
                {
                    feature=ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); feature.name="Etched edges";
                    AssetDatabase.AddObjectToAsset(feature,data); data.rendererFeatures.Add(feature);
                }
                feature.passMaterial=ink;feature.fetchColorBuffer=true;
                feature.injectionPoint=FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
                feature.requirements=ScriptableRenderPassInput.Depth;feature.Create();
                EditorUtility.SetDirty(feature);EditorUtility.SetDirty(data);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Canal daylight, illustrated architecture and silhouette ink saved.");
        }

        static Material MaterialAt(string file,string shader)
        {
            string path=Art+file+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m)
            {
                var sh=Shader.Find(shader);
                if(!sh)throw new InvalidOperationException("Missing workshop shader "+shader);
                m=new Material(sh){name=file};AssetDatabase.CreateAsset(m,path);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
        static Material SceneryMaterial(string name)
        {
            var m=MaterialAt(name,"Shifter/Illustrated scenery");
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+name+".png");
            if(!tex)throw new InvalidOperationException("Missing scenery plate "+name);
            m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",new Color(.90f,.91f,.88f));
            return m;
        }
        static void Mosaic(Transform set,Material material,Vector3 centre,float width,float depth,float yaw)
        {
            var tile=GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(tile.GetComponent<Collider>());
            tile.name="Kingfisher guild inlay";tile.transform.SetParent(set,false);
            tile.transform.localPosition=centre;
            tile.transform.localRotation=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(90,0,0);
            tile.transform.localScale=new Vector3(width,depth,1);
            var r=tile.GetComponent<MeshRenderer>();
            r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
        }
        static void Plate(Transform parent,Material material,Vector3 floor,float width,float yaw)
        {
            var tex=material.GetTexture("_BaseMap");
            float height=width*tex.height/tex.width;
            var frame=new GameObject(material.name).transform;
            frame.SetParent(parent,false);
            frame.localPosition=floor;
            frame.localRotation=Quaternion.Euler(0,yaw,0);
            var front=GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(front.GetComponent<Collider>());
            front.name="Illustrated facade";front.transform.SetParent(frame,false);
            front.transform.localPosition=Vector3.up*(height/2);
            front.transform.localScale=new Vector3(width,height,1);
            var renderer=front.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;

            const string source="Assets/Shifter/Workshop/";
            var basalt=AssetDatabase.LoadAssetAtPath<Material>(source+"Masonry · cut basalt.mat");
            var ledge=AssetDatabase.LoadAssetAtPath<Material>(source+"Capstones · damp limestone.mat");
            var copper=AssetDatabase.LoadAssetAtPath<Material>(source+"Copper · verdigris.mat");
            // These abutments give the canal buildings a visible roof, returns, and foundations at the waterline.
            float depth=width*.088f;
            if(material.name=="CanalArcade")
            {
                foreach(float column in new[]{-.43f,-.155f,.155f,.43f})
                {
                    float x=width*column;
                    Block(frame,basalt,new Vector3(x,height*.38f,depth*.54f),new Vector3(width*.046f,height*.79f,depth));
                    Block(frame,ledge,new Vector3(x,height*.105f,depth*.48f),new Vector3(width*.105f,height*.23f,depth*1.21f));
                    Block(frame,ledge,new Vector3(x,height*.735f,depth*.50f),new Vector3(width*.075f,height*.075f,depth*1.05f));
                }
                Block(frame,basalt,new Vector3(0,height*.784f,depth*.53f),new Vector3(width*.91f,height*.10f,depth));
                Block(frame,copper,new Vector3(0,height*.846f,depth*.53f),new Vector3(width*.90f,height*.028f,depth*1.04f));
            }
            else
            {
                Block(frame,basalt,new Vector3(0,height*.245f,depth*.55f),new Vector3(width*.78f,height*.51f,depth));
                Block(frame,copper,new Vector3(0,height*.493f,depth*.57f),new Vector3(width*.76f,height*.035f,depth*1.05f));
                Block(frame,ledge,new Vector3(0,height*.06f,depth*.50f),new Vector3(width*.94f,height*.14f,depth*1.12f));
                foreach(float stack in new[]{-.25f,.25f})
                {
                    Block(frame,basalt,new Vector3(width*stack,height*.56f,depth*.48f),new Vector3(width*.065f,height*.28f,depth*.75f));
                    Block(frame,copper,new Vector3(width*stack,height*.69f,depth*.48f),new Vector3(width*.079f,height*.026f,depth*.80f));
                }
            }
        }
        static void Block(Transform parent, Material material, Vector3 center, Vector3 size)
        {
            var stone=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(stone.GetComponent<Collider>());
            stone.name=material.name;stone.transform.SetParent(parent,false);
            stone.transform.localPosition=center;stone.transform.localScale=size;
            stone.GetComponent<MeshRenderer>().sharedMaterial=material;
            GameObjectUtility.SetStaticEditorFlags(stone,StaticEditorFlags.BatchingStatic);
        }
        static void Brazier(Transform parent,Vector3 flame)
        {
            var light = new GameObject("Brazier light").AddComponent<Light>();
            light.transform.SetParent(parent,false); light.transform.position=flame+Vector3.up*.12f;
            light.type=LightType.Point;light.range=3.4f;light.intensity=1.7f;
            light.color=new Color(1f,.52f,.20f);light.shadows=LightShadows.None;
        }
    }
}
