using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace JadePreview {
    public static class ValleyBuilder {
        const string Root="Assets/JadeValley/";
        const string Geo=Root+"Art/Azurewood.jadegeo";
        const string Output=Root+"JadeValley.scene";
        static float F(string value)=>float.Parse(value,CultureInfo.InvariantCulture);
        static Transform Make(string name,Transform parent=null) {
            Transform t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        static Material Surface(string key){
            string file=Root+"Materials/"+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(file);
            var shader=Shader.Find(key=="Veil"?"JadePreview/Aurora":"JadePreview/Landscape");
            if(!shader)throw new InvalidDataException("Missing JadePreview shader");
            if(!m){m=new Material(shader){name=key};AssetDatabase.CreateAsset(m,file);}
            m.shader=shader;
            int family=Array.IndexOf(new[]{"Texture","Stone","Grass","Leaf","Turf","Water","Falls","Foam","Jade","Hero"},key);
            if(family<0){
                string tex=Root+"Art/"+key+(key=="Veil"?".png":".jpg");
                if(key=="Veil"){
                    var settings=AssetImporter.GetAtPath(tex) as TextureImporter;
                    if(settings.wrapMode!=TextureWrapMode.Clamp){
                        settings.wrapMode=TextureWrapMode.Clamp;settings.maxTextureSize=4096;settings.SaveAndReimport();
                    }
                }
                m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
                if(!m.mainTexture)throw new InvalidDataException(tex);
            }
            if(key!="Veil"){m.SetFloat("_Kind",Mathf.Max(0,family));m.enableInstancing=true;}
            EditorUtility.SetDirty(m);return m;
        }
        static Vector3 Joint(string n){
            switch(n){
                case "ArmL":return new Vector3(-.213f,1.61f,0);
                case "ArmR":return new Vector3(.213f,1.61f,0);
                case "LegL":return new Vector3(-.13f,1.02f,0);
                case "LegR":return new Vector3(.13f,1.02f,0);
                case "Locks":return new Vector3(-.067f,2.049f,-.16f);
                case "Scarf":return new Vector3(-.052f,1.17f,-.197f);
                default:return Vector3.zero;
            }
        }
        // For offline validation from the command line. Never replace an open editor scene.
        public static void ValidateImport(){
            if(!Application.isBatchMode)return;
            EditorSceneManager.OpenScene(Output);
            var hero=UnityEngine.Object.FindObjectOfType<JadeTraveler>();
            if(!hero || !hero.follow || !hero.spirit || !hero.body || !hero.leftArm || !hero.rightArm ||
                !hero.leftLeg || !hero.rightLeg || !hero.scarf || !hero.locks || !RenderSettings.skybox)
                throw new InvalidDataException("Traveler links missing");
            var all=UnityEngine.Object.FindObjectsOfType<MeshRenderer>();
            if(all.Length<1200 || all.Any(r=>!r.sharedMaterial || !r.sharedMaterial.shader ||
                !r.GetComponent<MeshFilter>().sharedMesh))throw new InvalidDataException("Missing mesh or shader");
            Physics.SyncTransforms();
            if(!Physics.Raycast(hero.transform.position+Vector3.up,Vector3.down,2,1))
                throw new InvalidDataException("Missing ground");
            Debug.Log("JADE verified player, camera, spawn and "+all.Length+" renderers");
        }
        [MenuItem("Tools/Azurewood/Build Jade Valley Playtest")]
        public static void Build(){
            if(!Application.isBatchMode && (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ||
                (File.Exists(Output)&&!EditorUtility.DisplayDialog("青木灵境","重新生成会覆盖 JadeValley.scene 和本场景的材质。是否继续？","重新生成","取消"))))return;
            var objects=AssetDatabase.LoadAllAssetsAtPath(Geo);
            var meshes=objects.OfType<Mesh>().ToDictionary(x=>x.name);
            var layout=objects.OfType<TextAsset>().Single().text;
            if(!AssetDatabase.IsValidFolder(Root+"Materials"))AssetDatabase.CreateFolder("Assets/JadeValley","Materials");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var mats=new Dictionary<string,Material>();
            var groups=new Dictionary<string,Transform>();
            var parts=new Dictionary<string,Transform>();
            var root=Make("Jade Valley");
            var player=Make("Traveler");
            Vector3 origin=new Vector3(-.426f,.163f,-.073f);
            player.position=origin;
            var body=Make("Figure",player);
            foreach(var row in layout.Split('\n')){
                var item=row.Replace(" | "," - ").Split('|');
                string group=item[1],name=item[2],type=item[3];
                var mesh=meshes[item[0]];
                if(!mats.TryGetValue(type,out var material))mats[type]=material=Surface(type);
                if(!groups.TryGetValue(group,out var parent)){
                    groups[group]=parent=group=="Hero"?body:Make(group,root);
                }
                if(group=="Hero"){
                    parent=Make(name,body);parts[name]=parent;parent.localPosition=Joint(name);
                }
                var child=Make(name,parent);
                var go=child.gameObject;
                child.position=new Vector3(F(item[5]),F(item[6]),F(item[7]));
                child.rotation=Quaternion.Euler(0,F(item[8]),0);
                child.localScale=new Vector3(F(item[9]),F(item[10]),F(item[11]));
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
                if(group=="Hero"){go.layer=2;parent.gameObject.layer=2;}
                if(type=="Foam"||type=="Water"||type=="Jade"||type=="Falls"||type=="Grass"||type=="Leaf"||type=="Bloom")
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                if(item[4]=="1"){
                    var col=go.AddComponent<MeshCollider>();col.sharedMesh=mesh;
                }else if(item[4]=="2"){
                    var trunk=go.AddComponent<CapsuleCollider>();trunk.center=Vector3.up*.285f;
                    trunk.radius=.059f;trunk.height=.57f;
                }
            }
            player.position=new Vector3(origin.x,.194f,origin.z);player.gameObject.layer=2;body.gameObject.layer=2;
            var motor=player.gameObject.AddComponent<CharacterController>();
            motor.height=2.13f;motor.center=new Vector3(0,1.065f,0);motor.radius=.353f;
            motor.slopeLimit=51;motor.skinWidth=.033f;motor.stepOffset=.34f;motor.minMoveDistance=0;
            var camera=Make("Main Camera").gameObject.AddComponent<Camera>();
            camera.tag="MainCamera";camera.gameObject.AddComponent<AudioListener>();
            camera.transform.SetPositionAndRotation(new Vector3(.184f,2.64f,-6.242f),Quaternion.Euler(3.4f,0,0));
            camera.fieldOfView=51.8f;
            camera.nearClipPlane=.06f;camera.farClipPlane=425;camera.allowHDR=true;
            camera.renderingPath=RenderingPath.Forward;camera.clearFlags=CameraClearFlags.Skybox;
            var hero=player.gameObject.AddComponent<JadeTraveler>();hero.body=body;hero.follow=camera;
            hero.leftLeg=parts["LegL"];hero.rightLeg=parts["LegR"];hero.leftArm=parts["ArmL"];hero.rightArm=parts["ArmR"];
            hero.locks=parts["Locks"];hero.scarf=parts["Scarf"];hero.spirit=mats["Jade"];
            WandererSetup.Attach(hero);
            HighlandSetup.Apply(root);
            ValleyForest.Apply(root);
            CanopySetup.Apply(root);
            StrataSetup.Apply(root);
            var sunlight=Make("Late afternoon").gameObject.AddComponent<Light>();
            sunlight.type=LightType.Directional;sunlight.color=new Color(1,.902f,.721f);sunlight.intensity=2.17f;
            sunlight.transform.rotation=Quaternion.LookRotation(new Vector3(1,-.69f,-.64f));
            sunlight.shadows=LightShadows.Soft;sunlight.shadowStrength=.87f;sunlight.shadowBias=.027f;sunlight.shadowNormalBias=.25f;
            RenderSettings.sun=sunlight;RenderSettings.skybox=Surface("Veil");
            RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.63f,.75f,.83f);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,Output))throw new IOException(Output);
            Debug.Log("JADE saved "+Output+" meshes="+meshes.Count+" groups="+groups.Count);
        }
    }
}

