using UnityEngine;
using UnityEditor;
using System.Linq;
using System;
using UnityEngine.Rendering;
namespace JadePreview {
 public static class CanopySetup {
    const string Folder="Assets/JadeValley/Grove/";
    static readonly string[] Species={"Broadleaf_Large_1","Broadleaf_Large_2","Broadleaf_Medium_1","Broadleaf_Medium_2","Birch_Large_1","Birch_Medium_2"};
    static Mesh[] Models(string name,int count){
        var meshes=AssetDatabase.LoadAllAssetsAtPath(Folder+name+".fbx").OfType<Mesh>().OrderByDescending(m=>m.vertexCount).ToArray();
        if(meshes.Length!=count)throw new InvalidOperationException(name);
        return meshes;
    }
    static Material Surface(string name,string image,string shadow,string sun,float cut,float size){
        var path=Folder+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(Shader.Find("JadePreview/Canopy"));AssetDatabase.CreateAsset(mat,path);}
        mat.enableInstancing=true;
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+image+".png");
        if(!mat.mainTexture)throw new InvalidOperationException(image);
        ColorUtility.TryParseHtmlString("#"+shadow,out var lo);
        ColorUtility.TryParseHtmlString("#"+sun,out var hi);
        mat.SetColor("_Shade",lo);mat.SetColor("_Sun",hi);
        mat.SetFloat("_Cut",cut);mat.SetFloat("_Height",size);
        EditorUtility.SetDirty(mat);return mat;
    }
    public static void Apply(Transform root){
        var models=Species.Select(s=>Models(s,3)).ToArray();
        var oak=Surface("WarmWood","Broadleaf_Bark_Albedo","493836","AE8755",0,18);
        var birch=Surface("PearlWood","Birch_Bark","706751","D7CBB0",0,18);
        var leaves=new[]{
            Surface("Jade","Broadleaf_Leaves","194E41","96C85D",.31f,18),
            Surface("Tea","Broadleaf_Leaves","225537","A8CD54",.31f,15),
            Surface("Spring","Broadleaf_Leaves","366547","D8DC6A",.31f,17)};
        var bush=Models("Bush_Medium",2);
        var herb=Surface("Understory","Bush_Leaves","1C593B","B4D94A",.32f,1.38f);
        int[] counts=new int[6];int shrubs=0;
        var rand=new System.Random(373);
        var bed=new GameObject("Bankside foliage").transform;bed.SetParent(root,false);
        Physics.SyncTransforms();
        foreach(var group in root.GetComponentsInChildren<LODGroup>()){
            Transform t=group.transform;
            if(!t.name.StartsWith("GardenTree"))continue;
            Vector3 p=t.position;
            bool vista=p.x>-10&&p.x<21&&p.z>15&&p.z<79;
            int kind=rand.Next(6);
            if(vista&&kind<2)kind+=2;
            if(p.z<0&&Mathf.Abs(p.x)<9)kind=rand.Next(2);
            counts[kind]++;
            var lod=group.GetLODs();
            float height=lod[0].renderers[0].bounds.size.y;
            if(p.z>30&&p.z<80&&Mathf.Abs(p.x-7)<24)height=Mathf.Max(3.82f,height*.88f);
            var model=models[kind];
            var main=model[0].bounds;
            float scale=height/main.max.y;
            float variation=Mathf.Repeat(Mathf.Sin(p.x*7+p.z*21)*1301f,1);
            float width=scale*(vista?.71f:.84f)*Mathf.Lerp(.82f,1.19f,variation);
            if(p.z>=18&&p.z<65&&p.x<0) width*=.83f;
            if(p.z<0&&p.x<0&&p.x>-11) width*=1.06f;
            var mats=new[]{kind>=4?birch:oak,leaves[kind/2]};
            t.name="GardenTree "+Species[kind];
            for(int level=0;level<3;level++){
                var r=lod[level].renderers.Single();
                var m=model[level];
                if(m.subMeshCount!=2)throw new InvalidOperationException(m.name);
                r.GetComponent<MeshFilter>().sharedMesh=m;
                r.sharedMaterials=mats;
                var s=t.lossyScale;
                r.transform.localScale=new Vector3(width/s.x,scale/s.y,width*(1.22f-variation*.41f)/s.z);
                r.shadowCastingMode=level==2?ShadowCastingMode.Off:ShadowCastingMode.On;
                lod[level].screenRelativeTransitionHeight=new[]{.34f,.112f,.008f}[level];
            }
            group.SetLODs(lod);group.RecalculateBounds();
            if(p.y>8||p.z>99||Mathf.Abs(p.x)>42)continue;
            for(int j=0;j<2;j++){
                float angle=(float)rand.NextDouble()*6.283f;
                Vector3 pos=p+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(.92f+.44f*j);
                if(pos.z>18&&pos.z<45&&pos.x>0&&pos.x<20)continue;
                if(!Physics.Raycast(pos+Vector3.up*1.65f,Vector3.down,out var hit,2.5f,1)||hit.normal.y<.72f)continue;
                var land=hit.collider.GetComponent<MeshRenderer>();
                if(!hit.collider.name.StartsWith("Bed_")&&(!land||!land.sharedMaterial||land.sharedMaterial.name!="Turf"))continue;
                var obj=new GameObject("Brush");obj.transform.SetParent(bed,false);
                obj.transform.position=hit.point-Vector3.up*.085f;
                obj.transform.localScale=Vector3.one*(.59f+.55f*(float)rand.NextDouble());
                obj.transform.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
                obj.AddComponent<MeshFilter>().sharedMesh=bush[1];
                var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=herb;r.shadowCastingMode=ShadowCastingMode.Off;
                shrubs++;
            }
        }
        if(counts.Sum()!=378)throw new InvalidOperationException("Tree count "+counts.Sum());
        Debug.Log("LEAF counts "+string.Join(",",counts)+" shrubs "+shrubs);
    }
 }
}
