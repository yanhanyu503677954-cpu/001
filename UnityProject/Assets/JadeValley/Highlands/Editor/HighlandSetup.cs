using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

namespace JadePreview {
    public static class HighlandSetup {
        const string Root="Assets/JadeValley/Highlands/";
        static Texture2D Map(string file,bool linear){
            var path=Root+file;
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer.sRGBTexture==linear || importer.maxTextureSize!=4096){
                importer.sRGBTexture=!linear;
                importer.maxTextureSize=4096;
                importer.mipmapEnabled=true;
                importer.anisoLevel=4;
                importer.SaveAndReimport();
            }
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!texture)throw new InvalidOperationException(path);
            return texture;
        }
        static Material MaterialFor(string key){
            var path=Root+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){
                m=new Material(Shader.Find("JadePreview/Highland")){name=key};
                AssetDatabase.CreateAsset(m,path);
            }
            m.enableInstancing=true;
            m.mainTexture=Map(key+"_Base.jpg",false);
            m.SetTexture("_RoughMetal",Map(key+"_RM.jpg",true));
            m.SetTexture("_DetailNormal",Map(key+"_N.png",true));
            m.SetFloat("_Gain",key=="StoneGate"?1.15f:key=="AncientTree"?1.07f:1f);
            EditorUtility.SetDirty(m);
            return m;
        }
        public static void Apply(Transform valley){
            if(valley.GetComponentInChildren<LODGroup>())throw new InvalidOperationException("Highland models are already installed");
            var meshes=new Dictionary<string,Mesh>();
            var materials=new Dictionary<string,Material>();
            foreach(var key in new[]{"MoonBridge","StoneGate","AncientTree","GardenTree"}){
                foreach(var mesh in AssetDatabase.LoadAllAssetsAtPath(Root+key+".jadegeo").OfType<Mesh>())
                    meshes[mesh.name]=mesh;
                materials[key]=MaterialFor(key);
            }
            if(meshes.Count!=24)throw new InvalidOperationException("Expected 24 detail meshes");
            int trees=0, landmarks=0;
            foreach(var old in valley.GetComponentsInChildren<MeshRenderer>()){
                var t=old.transform;
                string key;
                int variant=0;
                string meshID=t.GetComponent<MeshFilter>().sharedMesh.name;
                var parent=t.parent.name;
                // Sink the outcrop that protrudes through the west landing.
                if(parent=="Valley" && t.name=="Boulder 03" && (t.localPosition-new Vector3(1.033f,-7.954f,33.39f)).sqrMagnitude<.01f)
                    t.localPosition+=Vector3.down*.84f;
                if(t.name=="Boughs - emerald crown" || (parent=="Canopy" && t.name=="Canopy" && t.GetComponent<MeshCollider>())){
                    t.gameObject.SetActive(false);continue;
                }
                if(meshID.StartsWith("Pine",StringComparison.Ordinal)){
                    key="GardenTree"; trees++;
                    int original=int.Parse(meshID.Substring(4).Trim())-1;
                    variant=new[]{0,1,2,4,3}[original];
                    t.localRotation*=Quaternion.Euler(0,90,0);
                    // Leave the gate opening clear for the player.
                    if(Mathf.Abs(t.localPosition.x-14.418f)<.02f&&Mathf.Abs(t.localPosition.z-39.808f)<.02f)
                        t.localPosition=new Vector3(8,-2.49f,37);
                    if(Mathf.Abs(t.localPosition.x-13.462f)<.02f&&Mathf.Abs(t.localPosition.z-41.769f)<.02f)
                        t.localPosition=new Vector3(11,-2.36f,45);
                    t.localPosition+=Vector3.down*(t.localScale.y*.012f);
                }else if(parent=="Bridge" && meshID.StartsWith("Bridge",StringComparison.Ordinal)){
                    key="MoonBridge";landmarks++;
                    t.localPosition=new Vector3(9.39f,-8.60f,29.58f);
                    t.localScale=new Vector3(16.55f,15.30f,9.21f);
                    t.localRotation=Quaternion.Euler(-9,20,-3.7f);
                }else if(parent=="Gate" && t.name=="Gate" && t.GetComponent<MeshCollider>()){
                    key="StoneGate";landmarks++;
                    t.localPosition=new Vector3(14.69f,-5.54f,40.81f);
                    t.localScale=new Vector3(11.1f,9.04f,6.55f);
                    t.localRotation=Quaternion.identity;
                }else if(parent=="WorldTree"){
                    key="AncientTree";landmarks++;
                    t.localScale=new Vector3(78.7f,61.34f,50);
                    t.localRotation=Quaternion.Euler(0,-1.14f,0);
                }else continue;
                var go=t.gameObject;
                var collider=go.GetComponent<MeshCollider>();
                Object.DestroyImmediate(old);Object.DestroyImmediate(go.GetComponent<MeshFilter>());
                go.name=key+(key=="GardenTree"?" "+(variant+1):"");
                var lodGroup=go.AddComponent<LODGroup>();
                var levels=new LOD[3];
                bool tree=key=="GardenTree";
                float[] thresholds=tree?new[]{.245f,.075f,.0038f}:new[]{.18f,.05f,.002f};
                for(int level=0;level<3;level++){
                    var mesh=meshes["HD_"+key+variant+"_"+level];
                    var obj=new GameObject("LOD"+level);obj.transform.SetParent(t,false);
                    obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=materials[key];
                    if(tree&&level==2)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    levels[level]=new LOD(thresholds[level],new Renderer[]{renderer});
                    if(level==1 && collider)collider.sharedMesh=mesh;
                }
                lodGroup.SetLODs(levels);lodGroup.RecalculateBounds();
            }
            if(trees==0||landmarks!=3)throw new InvalidOperationException("Replacement mismatch "+trees+" / "+landmarks);
            Debug.Log("JADE installed "+trees+" trees and "+landmarks+" landmarks");
        }
    }
}
