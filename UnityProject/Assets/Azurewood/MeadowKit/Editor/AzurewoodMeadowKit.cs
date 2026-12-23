using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;
using R=UnityEngine.Random;
public static class AzurewoodMeadowKit {
 const string Root="Assets/Azurewood/";
 const string Kit=Root+"MeadowKit/";
 const string Source=Root+"Azurewood.scene";
 static string A;
 [System.Serializable] public class View {public int byteOffset,byteLength;}
 [System.Serializable] public class Data {public View[] bufferViews;}
 static Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
 static Dictionary<string,Material> mats=new Dictionary<string,Material>();
 static T Save<T>(T o,string path) where T:Object {var old=AssetDatabase.LoadAssetAtPath<T>(A+path);if(old){EditorUtility.CopySerialized(o,old);EditorUtility.SetDirty(old);return old;}AssetDatabase.CreateAsset(o,A+path);return o;}
 static void Import(string n){
 var b=File.ReadAllBytes(Kit+"Editor/"+n+".bytes");int l=System.BitConverter.ToInt32(b,12);
 var views=JsonUtility.FromJson<Data>(System.Text.Encoding.UTF8.GetString(b,20,l)).bufferViews;
 var r=new BinaryReader(new MemoryStream(b));
 int Seek(int i){r.BaseStream.Position=28+l+views[i].byteOffset;return views[i].byteLength;}
 Vector3[] Vec(int i){var a=new Vector3[Seek(i)/12];for(int j=0;j<a.Length;j++)a[j]=new Vector3(-r.ReadSingle(),r.ReadSingle(),r.ReadSingle());return a;}
 var t=new int[Seek(7)/4];for(int i=0;i<t.Length;i++)t[i]=r.ReadInt32();System.Array.Reverse(t);
 var uv=new Vector2[Seek(6)/8];for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
 var m=new Mesh{vertices=Vec(3),normals=Vec(4),uv=uv,triangles=t};m.RecalculateBounds();meshes[n]=Save(m,n+".asset");
 var path=A+n+".jpg";File.WriteAllBytes(path,r.ReadBytes(Seek(0)));AssetDatabase.ImportAsset(path);
 mats[n]=Save(new Material(Shader.Find("Standard")){mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path)},n+".mat");mats[n].SetFloat("_Glossiness",0.07f);
 }
 static GameObject Put(string n,float x,float y,float z,float w,float yaw=0){var m=meshes[n];var o=new GameObject(n);o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterial=mats[n];o.transform.position=new Vector3(x,y,z);o.transform.localScale=Vector3.one*w/m.bounds.size.x;o.transform.eulerAngles=new Vector3(0,yaw,0);return o;}
 static void Split(string n){
 var m=meshes[n];var v=m.vertices;var normals=m.normals;var uv=m.uv;var tri=m.triangles;
 int[] parent=new int[v.Length];
 int Find(int a){while(parent[a]!=a){parent[a]=parent[parent[a]];a=parent[a];}return a;}
 var weld=new Dictionary<Vector3Int,int>();
 for(int i=0;i<v.Length;i++){var key=Vector3Int.RoundToInt(v[i]*10000);if(!weld.ContainsKey(key))weld[key]=i;parent[i]=weld[key];}
 for(int i=0;i<tri.Length;i+=3){parent[Find(tri[i])]=Find(tri[i+1]);parent[Find(tri[i+2])]=Find(tri[i+1]);}
 var clusters=new Dictionary<int,List<int>>();
 for(int i=0;i<v.Length;i++){int id=Find(i);if(!clusters.ContainsKey(id))clusters[id]=new List<int>();clusters[id].Add(i);}
 var parts=new List<List<int>>(clusters.Values);parts.Sort((x,y)=>y.Count.CompareTo(x.Count));
 if(parts.Count<5)throw new System.IO.InvalidDataException("无法识别模型分组 "+n);var bounds=new Bounds[5];for(int i=0;i<5;i++){bounds[i]=new Bounds(v[parts[i][0]],Vector3.zero);foreach(int k in parts[i])bounds[i].Encapsulate(v[k]);}
 for(int i=5;i<parts.Count;i++){var p=Vector3.zero;foreach(int k in parts[i])p+=v[k];p/=parts[i].Count;int nearest=0;for(int j=1;j<5;j++)if((bounds[j].center-p).sqrMagnitude<(bounds[nearest].center-p).sqrMagnitude)nearest=j;parts[nearest].AddRange(parts[i]);}
 for(int i=0;i<5;i++){
 var map=new Dictionary<int,int>();var vs=new List<Vector3>();var ns=new List<Vector3>();var us=new List<Vector2>();var ts=new List<int>();
 var pivot=bounds[i].center;pivot.y=bounds[i].min.y;
 foreach(int k in parts[i]){map[k]=vs.Count;vs.Add(v[k]-pivot);ns.Add(normals[k]);us.Add(uv[k]);}
 foreach(int k in tri)if(map.TryGetValue(k,out int idx))ts.Add(idx);
 var piece=new Mesh{vertices=vs.ToArray(),normals=ns.ToArray(),uv=us.ToArray(),triangles=ts.ToArray()};piece.RecalculateBounds();
 meshes[n+i]=Save(piece,n+i+".asset");mats[n+i]=mats[n];}
}
 [MenuItem("Tools/Azurewood/Create Meadow Scene")]
 public static void Build(){
 if(EditorApplication.isPlayingOrWillChangePlaymode){EditorUtility.DisplayDialog("青木灵境","请先退出播放模式。","确定");return;}
 if(!File.Exists(Source)){EditorUtility.DisplayDialog("青木灵境","未找到基础场景 "+Source+"，请将导入包放进原青木灵境工程。","确定");return;}
 if(!Shader.Find("Azurewood/SoftField") || !Shader.Find("Azurewood/Breeze")){EditorUtility.DisplayDialog("青木灵境","请等待着色器导入完成后重试。","确定");return;}
 if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
 var state=R.state;
 try {
 string output=AssetDatabase.GenerateUniqueAssetPath(Root+"AzurewoodMeadow.scene");
 if(!AssetDatabase.CopyAsset(Source,output))throw new System.IO.IOException("无法创建场景副本");
 A=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(Kit.TrimEnd('/'),Path.GetFileNameWithoutExtension(output)))+"/";
 if(A=="/")throw new System.IO.IOException("无法创建输出资源目录");
 EditorUtility.DisplayProgressBar("青木灵境","正在拆分树木与浮岛",.2f);
 var scene=EditorSceneManager.OpenScene(output);
foreach(var n in new[]{"CloudIsle","ArchBridge","Pine"})Import(n);
var group=new GameObject("Azurewood additions").transform;
void Place(string n,Vector3 pos,float scale,float yaw,float yScale=1){
var o=Put(n,pos.x,pos.y,pos.z,meshes[n].bounds.size.x*scale,yaw);o.transform.localScale=new Vector3(scale,scale*yScale,scale);o.transform.SetParent(group);}
Split("CloudIsle");Split("Pine");
var ground=new List<MeshCollider>();
var meadow=Save(new Material(Shader.Find("Azurewood/SoftField")),"SoftField.mat");
foreach(var f in Object.FindObjectsOfType<MeshFilter>()){
if(f.name=="Overlook"||f.name=="Meadow"||f.name=="Summit"){
 f.GetComponent<MeshRenderer>().sharedMaterial=meadow;var collider=f.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=f.sharedMesh;ground.Add(collider);}}
Physics.SyncTransforms();
float Ground(Vector3 p){
float height=-100;var ray=new Ray(new Vector3(p.x,50,p.z),Vector3.down);
foreach(var col in ground)if(col.Raycast(ray,out var hit,100))height=Mathf.Max(height,hit.point.y);
return height;}
int treeId=0,islandId=0;
foreach(var o in Object.FindObjectsOfType<MeshRenderer>()){
var p=o.transform.position;var n=o.name;
if(n=="Island"){
var id="CloudIsle"+(islandId++%5);float s=o.transform.localScale.x*1.20f/meshes[id].bounds.size.z;
Place(id,p-Vector3.up*meshes[id].bounds.size.y*s*.7f,s,90+p.x*.42f);}
if(n=="tree"&&p.y<5){
bool close=p.z<5;var id="Pine"+(close?0:treeId++%5);float h=close?5.25f:o.transform.localScale.x*.96f;
if(close)p=new Vector3(-4.02f,0,1.5f);
p.y=Ground(p)-h*.035f;
if(p.y>-30)Place(id,p,h/meshes[id].bounds.size.y,close?92:90+p.x*2.7f);}
if(n=="Island"||n=="Bridge"||n=="Post"||(n=="tree"&&p.z<90)||(n.StartsWith("montion")&&p.y>8))o.gameObject.SetActive(false);
}
Vector3 endA=new Vector3(3,0,36.3f),endB=new Vector3(15,0,26);
endA.y=Ground(endA);endB.y=Ground(endB);if(endA.y< -30)endA.y=-3.5f;if(endB.y< -30)endB.y=-4.1f;Debug.Log("GROVE shores "+endA+" "+endB);
var midpoint=(endA+endB)/2;float len=Vector3.Distance(endA,endB);
midpoint.y-=.253f*len*.86f;
Place("ArchBridge",midpoint,len,0,.86f);
group.GetChild(group.childCount-1).rotation=Quaternion.LookRotation(endA-endB);
foreach(var col in ground)Object.DestroyImmediate(col);
EditorUtility.DisplayProgressBar("青木灵境","正在生成草叶和小花",.68f);
var turf=Save(new Material(Shader.Find("Azurewood/Breeze")),"Breeze.mat");
R.InitState(148);int index=0;
foreach(var obj in Object.FindObjectsOfType<MeshFilter>()){
bool near=obj.name=="Overlook";if(!near&&obj.name!="Meadow")continue;
var mesh=obj.sharedMesh;var verts=mesh.vertices;var tris=mesh.triangles;
var vs=new List<Vector3>();var cs=new List<Color>();var uv=new List<Vector2>();var ns=new List<Vector3>();var ts=new List<int>();
void V(Vector3 pos,Color color,float wind){vs.Add(pos);cs.Add(color);uv.Add(new Vector2(0,wind));ns.Add(Vector3.up);}
float F()=>R.value;
for(int k=0;k<tris.Length;k+=3){
Vector3 a=obj.transform.TransformPoint(verts[tris[k]]),b=obj.transform.TransformPoint(verts[tris[k+1]]),c=obj.transform.TransformPoint(verts[tris[k+2]]);
var cross=Vector3.Cross(b-a,c-a);if(cross.y<=0)continue;
int count=(int)(cross.y*.5f*(near?1540:15)+F());
for(int j=0;j<count;j++){
float u=F(),v=F();if(u+v>1){u=1-u;v=1-v;}var p=a+(b-a)*u+(c-a)*v;
if(near&&(p.z< -2.6f||Mathf.Abs(p.x)>(p.z+5)*.96f))continue;
float patch=Mathf.PerlinNoise(p.x*.84f+7,p.z*.84f+8);
float h=(near?.24f:.32f)*(.43f+F()*.63f)*(.6f+patch);
if(near&&Vector3.Distance(p,new Vector3(-.38f,0,0))<.52f)h*=.38f;
var side=Quaternion.Euler(0,150*F()-75,0)*Vector3.right*(near?.012f:.077f);
var top=p+new Vector3(-h*(patch*.8f+F()*.28f),h,h*(F()-.5f));
var col=Color.Lerp(new Color(.095f,.245f,.04f),new Color(.48f,.68f,.15f),patch*.74f+F()*.38f);
int m=vs.Count;V(p-side-Vector3.up*.014f,col*.53f,0);V(p+side-Vector3.up*.014f,col*.53f,0);V(top,col*1.23f,1);ts.Add(m);ts.Add(m+1);ts.Add(m+2);
if(near&&F()<.004f&&h>.14f){
var flower=F()<.5f?new Color(.36f,.67f,1):Color.white;
for(int l=0;l<5;l++){var angle=Quaternion.Euler(0,0,l*72);int start=vs.Count;V(top,Color.yellow,1);V(top+angle*new Vector3(.009f,.021f,0),flower,1);V(top+angle*new Vector3(-.009f,.021f,0),flower,1);ts.Add(start);ts.Add(start+1);ts.Add(start+2);}}
}}
var blades=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};blades.SetVertices(vs);blades.SetColors(cs);blades.SetUVs(0,uv);blades.SetNormals(ns);blades.SetTriangles(ts,0);blades.RecalculateBounds();
var go=new GameObject("Wind meadow");go.transform.SetParent(group);go.AddComponent<MeshFilter>().sharedMesh=Save(blades,"Blades"+index+++".asset");var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=turf;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
if(!EditorSceneManager.SaveScene(scene,output))throw new System.IO.IOException("场景保存失败");
AssetDatabase.SaveAssets();
Debug.Log("青木灵境草地场景已保存到 "+output);
Selection.activeGameObject=group.gameObject;
}finally{EditorUtility.ClearProgressBar();R.state=state;}
}
}
