using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace JadePreview {
public static class StrataSetup {
    const string Dir="Assets/JadeValley/Strata/";
    static Texture2D Texture(string name){
        var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+name+".png");
        if(!t) throw new System.IO.FileNotFoundException(name);
        return t;
    }
    static Material Surface(string name,string tex,int kind){
        string path=Dir+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){
            m=new Material(Shader.Find("JadePreview/Landscape"));
            AssetDatabase.CreateAsset(m,path);
        }
        m.mainTexture=Texture(tex);
        m.SetFloat("_Kind",kind);
        m.enableInstancing=true;
        EditorUtility.SetDirty(m);
        return m;
    }
    public static void Apply(Transform root){
        var trail=Surface("Highland path","GrassMud_AlbedoSmoothness",10);
        trail.SetTexture("_Gravel",Texture("MudStones_AlbedoSmoothness"));
        trail.SetTexture("_Verge",Texture("MudStonesGrass_AlbedoSmoothness"));
        var bed=Surface("Layered stone","MudStones_AlbedoSmoothness",11);
        var grass=Surface("Hill grass","Grass_AlbedoSmoothness",14);
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){
            if(r.name=="MeadowTrail") r.sharedMaterial=trail;
            else if(r.name.StartsWith("Bed_")||r.name.EndsWith(" - Escarpment")) r.sharedMaterial=bed;
            else if(r.sharedMaterial.name=="Turf") r.sharedMaterial=grass;
        }
        var group=new GameObject("Grasslands - Mountain folds and river cliffs").transform;
        group.SetParent(root,false);
        var meshes=new Dictionary<string,Mesh>();
        var surfaces=new Dictionary<string,Material>();
        // Sizes are in metres. Anchor each decoration by its upper bound, below the path.
        void Place(string model,float x,float top,float z,float width,float height,float depth,float yaw){
            bool far=model.StartsWith("Mountain");
            if(!meshes.TryGetValue(model,out var mesh)){
                var levels=AssetDatabase.LoadAllAssetsAtPath(Dir+model+".fbx").OfType<Mesh>()
                    .OrderByDescending(m=>m.vertexCount).ToArray();
                mesh=levels[model.StartsWith("Clif")?1:0];
                meshes.Add(model,mesh);
            }
            string atlas=model.StartsWith("Stone")?(model=="Stone_1"||model=="Stone_2"?"Stone_1,2":"Stones_7,8,9"):model;
            if(!surfaces.TryGetValue(atlas,out var mat)){
                mat=Surface(atlas,atlas+(atlas.StartsWith("Clif")?"_AlbedoTransparency":"_Albedo"),far?13:12);
                surfaces.Add(atlas,mat);
            }
            var t=new GameObject(model).transform;
            t.SetParent(group,false);
            var b=mesh.bounds;
            t.localScale=new Vector3(width/b.size.x,height/b.size.y,depth/b.size.z);
            t.localRotation=Quaternion.Euler(0,yaw,0);
            t.localPosition=new Vector3(x,top-height*.5f,z)-t.localRotation*Vector3.Scale(b.center,t.localScale);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            if(!far)t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            if(far)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // Leave a saddle around the sacred tree and the floating islands.
        Place("Mountain_1",-46,28,76,64,45,56,32);
        Place("Mountain_2",-31,18,63,35,32,42,-73);
        Place("Mountain_2",-69,40,114,75,61,74,102);
        Place("Mountain_1",68,34,83,61,51,59,173);
        Place("Mountain_2",52,19,56,38,35,36,58);
        Place("Mountain_1",92,47,116,72,68,76,4);
        Place("Mountain_2",-78,25,15,46,41,55,128);
        Place("Mountain_1",74,27,4,51,43,52,225);
        Place("Mountain_2",35,23,-69,65,38,53,231);
        Place("Mountain_1",-42,29,-74,79,52,61,19);

        void Cliff(int id,float x,float top,float z,float span,float height,float angle){
            Place("Clif_"+id,x,top,z,span*.62f,height,span,angle);
        }
        Cliff(3,-31,15,54,16,27,56);
        Cliff(2,-25,10,52,12,22,102);
        Cliff(1,-24,6,46,11,18,12);
        Cliff(3,42,11,57,14,24,72);
        Cliff(1,47,17,64,17,31,138);
        Cliff(2,39,6,48,11,19,-16);
        Cliff(1,-18,2,57,10,15,127);
        Cliff(2,-21,2.7f,54,8,16,74);
        Cliff(3,33,2,56,11,15,14);
        Cliff(1,4,3.3f,68,9,14,117);
        Cliff(3,21,3.1f,68,10,14,43);
        Cliff(2,26,3,70,8,14,120);
        // Broken shelves beneath the turf, leaving the waterfall and arch open.
        Cliff(1,-7,-4.15f,27,8,6,14);
        Cliff(3,-9,-4.2f,23,6,5,36);
        Cliff(2,-4,-3.91f,32.3f,8,6,115);
        Cliff(1,1,-4.24f,29.9f,5.7f,5,72);
        Cliff(3,3.4f,-4.8f,31,4,5,18);
        Cliff(2,10.65f,-4.29f,23.6f,5,4.5f,58);
        Cliff(1,10.45f,-4.34f,18.7f,5.4f,4.6f,66);
        Cliff(3,15,-5.58f,16,7,4,124);
        Cliff(3,18,-3.57f,36,8,6,48);
        Cliff(1,21,-3.77f,39,7,6,18);
        Cliff(2,25,-3,39,9,8,98);
        Cliff(2,-12,-5.9f,17,5,4,64);
        Place("Stone_1",11.8f,-4.32f,17.8f,3.6f,3.8f,3,55);
        Place("Stone_9",10.69f,-4.33f,17.93f,1.9f,3.1f,1.9f,14);
        Place("Stone_2",12.4f,-4.42f,17.28f,2.8f,2.3f,2.5f,92);
        Place("Stone_8",11.63f,-4.47f,22.81f,2.7f,3.6f,2.6f,29);
        Place("Stone_7",.35f,-4.27f,29.47f,2.7f,3.9f,2.2f,44);
        Place("Stone_2",9.95f,-5.1f,21,3.2f,3.8f,3,-5);
        Place("Stone_7",9.72f,-4.64f,19.1f,2.1f,3.9f,2,32);
        Place("Stone_8",-5.3f,-5.1f,24,4,4,4,42);
        Place("Stone_9",-1,-4.8f,29.75f,3,4,3,134);
        Place("Stone_1",3.2f,-5.88f,29.4f,3,3,2.5f,45);
        Place("Stone_2",18,-4.5f,33,5,5,4,43);
    }
}
}
