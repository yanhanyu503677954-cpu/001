using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;
using R=UnityEngine.Random;
public class Grove {
 const string A="Assets/Azurewood/";
 [System.Serializable] public class View {public int byteOffset,byteLength;}
 [System.Serializable] public class Data {public View[] bufferViews;}
 static Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
 static Dictionary<string,Material> mats=new Dictionary<string,Material>();
 static T Save<T>(T o,string path) where T:Object {var old=AssetDatabase.LoadAssetAtPath<T>(A+path);if(old){EditorUtility.CopySerialized(o,old);EditorUtility.SetDirty(old);return old;}AssetDatabase.CreateAsset(o,A+path);return o;}
 static void Import(string n){
 var b=File.ReadAllBytes(A+n+".bytes");int l=System.BitConverter.ToInt32(b,12);
 var views=JsonUtility.FromJson<Data>(System.Text.Encoding.UTF8.GetString(b,20,l)).bufferViews;
 var r=new BinaryReader(new MemoryStream(b));
 int Seek(int i){r.BaseStream.Position=28+l+views[i].byteOffset;return views[i].byteLength;}
 Vector3[] Vec(int i){var a=new Vector3[Seek(i)/12];for(int j=0;j<a.Length;j++)a[j]=new Vector3(-r.ReadSingle(),r.ReadSingle(),r.ReadSingle());return a;}
 var t=new int[Seek(0)/4];for(int i=0;i<t.Length;i++)t[i]=r.ReadInt32();System.Array.Reverse(t);
 var uv=new Vector2[Seek(2)/8];for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
 var m=new Mesh{vertices=Vec(1),normals=Vec(3),uv=uv,triangles=t};m.RecalculateBounds();meshes[n]=Save(m,n+".asset");
 var path=A+n+".jpg";File.WriteAllBytes(path,r.ReadBytes(Seek(4)));AssetDatabase.ImportAsset(path);
 mats[n]=Save(new Material(Shader.Find("Standard")){mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path)},n+".mat");mats[n].SetFloat("_Glossiness",0.07f);
 }
 static GameObject Put(string n,float x,float y,float z,float w,float yaw=0){var m=meshes[n];var o=new GameObject(n);o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterial=mats[n];o.transform.position=new Vector3(x,y,z);o.transform.localScale=Vector3.one*w/m.bounds.size.x;o.transform.eulerAngles=new Vector3(0,yaw,0);return o;}
 static void Shot(Camera cam,string name,int w=960,int h=540){
 var rt=RenderTexture.GetTemporary(w,h,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(name+".jpg",tex.EncodeToJPG(93));cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);}
 public static void Build(){
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);R.InitState(37);
 var cam=new GameObject("Vista").AddComponent<Camera>();cam.tag="MainCamera";
 var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.eulerAngles=new Vector3(39,48,0);sun.shadows=LightShadows.Soft;
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.63f,.73f,.8f);
 string[] names={"flowe","montion","stone","tree"};foreach(var n in names)Import(n);
float F(float a,float b)=>R.Range(a,b);
Material Mat(string n,string hex,bool glow=false){if(!mats.ContainsKey(n)){ColorUtility.TryParseHtmlString("#"+hex,out var c);var mat=new Material(Shader.Find(glow?"Unlit/Color":"Standard"));mat.color=c;if(!glow)mat.SetFloat("_Glossiness",.03f);mats[n]=Save(mat,n+".mat");}return mats[n];}
GameObject Shape(string n,Material mat,float x,float y,float z,float w,float h,float d,PrimitiveType type=PrimitiveType.Sphere){
var o=GameObject.CreatePrimitive(type);o.name=n;o.transform.position=new Vector3(x,y,z);o.transform.localScale=new Vector3(w,h,d);o.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(o.GetComponent<Collider>());return o;}
cam.transform.position=new Vector3(0,2.15f,-5);cam.fieldOfView=52;cam.transform.eulerAngles=new Vector3(2,0,0);cam.gameObject.AddComponent<AudioListener>();
RenderSettings.skybox=Save(new Material(Shader.Find("Azurewood/Veil")),"Veil.mat");
RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.006f;RenderSettings.fogColor=new Color(.63f,.86f,.85f);
sun.color=new Color(1,.88f,.62f);sun.intensity=1.16f;
var jade=Mat("Jade","087775");var gold=Mat("Gold","EFA536");var silk=Mat("Silk","FFF4D9");var ink=Mat("Ink","261E28");var moss=Mat("Moss","759B3B");var stone=Mat("Ivory","E1DABC");var light=Mat("Spirit","A3FFFF",true);

void Split(string n,int cols,int rows){
var m=meshes[n];var v=m.vertices;var t=m.triangles;var uv=m.uv;var normals=m.normals;
var parent=new int[v.Length];var lookup=new Dictionary<Vector3Int,int>();
int Root(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
for(int j=0;j<v.Length;j++){var key=Vector3Int.RoundToInt(v[j]*10000);if(!lookup.TryGetValue(key,out int index))lookup[key]=index=j;parent[j]=index;}
for(int j=0;j<t.Length;j+=3){parent[Root(t[j])]=Root(t[j+1]);parent[Root(t[j+2])]=Root(t[j+1]);}
var bounds=new Dictionary<int,Bounds>();for(int j=0;j<v.Length;j++){int key=Root(j);if(!bounds.TryGetValue(key,out var box))box=new Bounds(v[j],Vector3.zero);box.Encapsulate(v[j]);bounds[key]=box;}
var sizes=new Dictionary<int,int>();foreach(int j in t){int root=Root(j);if(!sizes.ContainsKey(root))sizes[root]=0;sizes[root]++;}var groups=new List<int>[cols*rows];for(int i=0;i<groups.Length;i++)groups[i]=new List<int>();
for(int i=0;i<t.Length;i+=3){var p=bounds[Root(t[i])].center;float x=(p.x-m.bounds.min.x)/m.bounds.size.x,y=p.y/m.bounds.size.y;
int col=cols==2?(x<.49f?0:1):(x<.327f?0:x<.67f?1:2);
int row=rows==1?0:rows==2?(y<.39f?0:1):(y<.418f?0:y<.768f?1:2);
int k=n=="stone"&&row==0?(x<.485f?0:1):n=="montion"&&row==0?(x<.33f?0:x<.656f?1:2):n=="montion"?(col+3):row*cols+col;
for(int j=0;j<3;j++)groups[k].Add(t[i+j]);}
for(int i=0;i<groups.Length;i++){if(groups[i].Count==0)continue;var g=groups[i];if(n=="montion"){int best=Root(g[0]);foreach(int j in g)if(sizes[Root(j)]>sizes[best])best=Root(j);g.RemoveAll(j=>Root(j)!=best);Debug.Log("GROVE "+i+" "+g.Count+" "+bounds[best]);}var ids=new Dictionary<int,int>();var vs=new List<Vector3>();var us=new List<Vector2>();var ns=new List<Vector3>();
for(int j=0;j<g.Count;j++){int id=g[j];if(!ids.ContainsKey(id)){ids[id]=vs.Count;vs.Add(v[id]);us.Add(uv[id]);ns.Add(normals[id]);}g[j]=ids[id];}
var b=new Bounds(vs[0],Vector3.zero);foreach(var p in vs)b.Encapsulate(p);var offset=new Vector3(b.center.x,b.min.y,b.center.z);
for(int j=0;j<vs.Count;j++)vs[j]-=offset;
var mesh=new Mesh{vertices=vs.ToArray(),uv=us.ToArray(),normals=ns.ToArray(),triangles=g.ToArray()};mesh.RecalculateBounds();meshes[n+i]=Save(mesh,n+i+".asset");mats[n+i]=mats[n];}}
Split("montion",3,2);Split("stone",3,3);Split("flowe",3,1);
void Peak(int id,float x,float y,float z,float w,float h,float ang=0){var n="montion"+id;var o=Put(n,x,y,z,w,ang);o.transform.localScale=new Vector3(w/meshes[n].bounds.size.x,h/meshes[n].bounds.size.y,w/meshes[n].bounds.size.x);}
for(int i=0;i<24;i++)Peak(0,F(-150,150),-26,F(120,195),F(29,65),F(25,53),F(-32,32));
for(int i=0;i<12;i++){float x=(i%2==0?-1:1)*F(31,64);Peak(0,x,-16,F(55,95),F(21,41),F(19,39),F(-25,25));}
Peak(0,-34,-15,64,29,33);Peak(0,46,-13,58,28,28);
Put("tree",14,6,95,67);
Peak(0,13,-18,91,79,26);Shape("Summit",moss,13,4,86,57,5,38);
for(int i=0;i<7;i++){float x=new float[]{-36,-18,-10,32,46,55,-52}[i],y=F(9,24),z=F(62,86),w=F(4,9);
Peak(0,x,y,z,w,-w*1.1f);Shape("Island",moss,x,y,z,w,1,w*.74f);Put("tree",x,y+.25f,z,w*.5f);}
moss.shader=Shader.Find("Azurewood/Field");var pool=Mat("Lagoon","19A6AC");pool.shader=moss.shader;pool.SetFloat("_Water",1);Shape("Lake",pool,0,-8,46,220,.3f,135,PrimitiveType.Cube);
void Hill(float x,float y,float z,float w,float depth){
for(int j=-3;j<=3;j++){float u=j*.135f;Peak(0,x+u*w,y-17,z-depth*(.4f-u*u),w*.38f,17.1f-w*u*u*.38f,j*9);}
Peak(0,x,y-24,z,w*1.22f,24);
Shape("Meadow",moss,x,y-w*.095f,z,w,w*.21f,depth);
for(int i=0;i<7;i++){float u=F(-.38f,.38f),v=F(-.24f,.24f);float h=y+w*(.105f*Mathf.Sqrt(1-4*(u*u+v*v))-.095f);
if(i%2==0)Put("tree",x+u*w,h-.18f,z+v*depth,F(2,5),F(0,360));else Put("stone0",x+u*w,h-.32f,z+v*depth,F(1,3));}}
Hill(-17,-3,27,21,20);Hill(19,-4,26,24,22);Hill(0,-3,49,41,35);Hill(-27,1,52,23,20);Hill(28,0,54,21,20);
for(int i=0;i<34;i++)Shape("Steps",stone,11, -3+i*.28f,54+i*.49f,4,.48f,.6f,PrimitiveType.Cube);
Shape("Ritual",stone,11,6.2f,73,17,.38f,14,PrimitiveType.Cylinder);
for(int i=0;i<12;i++){float a=i*Mathf.PI/6;float x=11+7*Mathf.Cos(a),z=73+6*Mathf.Sin(a);if(z<69)continue;
Shape("Pillar",stone,x,8.4f,z,.65f,4,.65f,PrimitiveType.Cube);Shape("Trim",gold,x,10.2f,z,.83f,.25f,.83f,PrimitiveType.Cube);}
Shape("Beacon",light,11,11,73,.18f,10,.18f);
for(int i=0;i<3;i++)Shape("Rune",light,11,9,73,1.8f,1.8f,.12f,PrimitiveType.Cube).transform.eulerAngles=new Vector3(0,45*i,45);
for(int i=0;i<22;i++){float t=i/21f;float x=6+10*t,z=36-11*t,y=-4+1.35f*Mathf.Sin(t*Mathf.PI);
Shape("Bridge",stone,x,y,z,3,.55f,.8f,PrimitiveType.Cube).transform.eulerAngles=new Vector3(0,-42,0);
if(i%3==0)for(int j=-1;j<=1;j+=2)Shape("Post",stone,x+j,y+.42f,z+j,.25f,1,.25f,PrimitiveType.Cube);}
Shape("Overlook",moss,-1,-1,0,12,2,8);
for(int i=0;i<96;i++){float x=F(-4.3f,4.3f),z=F(-2,2.6f);if(Mathf.Abs(x)<.86f)continue;float y=Mathf.Sqrt(Mathf.Max(0,1-x*x/36-z*z/16))-1;
Put("flowe"+R.Range(0,3),x,y-.04f,z,F(.14f,.49f),F(-50,50));}
for(int j=-5;j<=5;j++)Peak(0,13+j*4,-17,74,14,23-Mathf.Abs(j)*.43f,j*7);
for(int i=0;i<3;i++){float x=new float[]{-11,2,17}[i],y=new float[]{-3.9f,-4.1f,-4.8f}[i],z=new float[]{19,31,16}[i];
Peak(0,x,-12,z+2,7,12+y+.34f);Shape("Spring",pool,x,y-.06f,z+1.1f,3,.32f,3);for(int j=-6;j<=6;j++){Shape("Cascade",j%4==0?light:Mat("Foam","80ECF6"),x+j*.17f,(y-8)/2,z+F(-.2f,.2f),.28f,8+y+.25f,.4f,PrimitiveType.Cube).transform.eulerAngles=new Vector3(8,0,0);Shape("Spray",silk,x+j*.24f,-7.8f,z-.6f,F(.45f,1),F(.22f,.71f),1);}}
for(int j=0;j<65;j++){float x=F(-3.5f,3.5f),z=F(-2.2f,.8f);if(Mathf.Abs(x)<.58f)continue;Put("flowe1",x,Mathf.Sqrt(1-x*x/36-z*z/16)-1.03f,z,F(.11f,.28f),F(-34,34));}
Put("stone0",-2,-.42f,.6f,1.49f);Put("tree",-5,-.75f,1,7);
void Part(Material mat,float x,float y,float w,float h,float d,float tilt=0,float z=0){Shape("Traveler",mat,x-.38f,y,z,w,h,d).transform.eulerAngles=new Vector3(0,0,tilt);}
for(int j=-1;j<=1;j+=2){Part(ink,j*.16f,.28f,.16f,.6f,.19f,j*9);Part(silk,j*.235f,1.11f,.19f,.51f,.24f,j*19);Part(jade,j*.294f,.89f,.14f,.22f,.17f,j*10);}
Part(silk,0,.73f,.55f,.83f,.42f);Part(silk,0,1.18f,.51f,.52f,.32f);Part(jade,0,1,.53f,.15f,.43f);Part(ink,0,1.53f,.32f,.39f,.33f);Part(ink,-.1f,1.33f,.18f,.68f,.16f,-19,-.19f);Part(gold,0,1.69f,.16f,.09f,.16f);Part(ink,0,1.76f,.17f,.15f,.16f);Part(jade,-.17f,.71f,.1f,.69f,.07f,-21,-.21f);Part(light,.51f,.54f,.044f,.85f,.045f,33);
foreach(var obj in scene.GetRootGameObjects()){if(obj.name=="Meadow"||obj.name=="Overlook"||obj.name=="Summit"){
var f=obj.GetComponent<MeshFilter>();var mesh=Object.Instantiate(f.sharedMesh);var vs=mesh.vertices;for(int i=0;i<vs.Length;i++){var q=vs[i];float d=Mathf.PerlinNoise(q.x*9+4,q.z*9+2)-.5f;vs[i]=new Vector3(q.x*(1+d*.27f),q.y+d*(obj.name=="Overlook"?.04f:.24f),q.z*(1+d*.29f));}mesh.vertices=vs;mesh.RecalculateNormals();f.sharedMesh=Save(mesh,obj.name+".asset");}}
var roots=new Dictionary<string,Transform>();foreach(var item in scene.GetRootGameObjects()){string n=item.name;if(n=="Sun"||n=="Vista")continue;string group=n.StartsWith("flowe")||n.StartsWith("stone")?"Wildflowers and stones":n.StartsWith("montion")?"Karst":n=="tree"?"Sacred trees":n=="Traveler"?"Traveler placeholder":n=="Meadow"||n=="Island"||n=="Summit"||n=="Overlook"?"Grasslands":n=="Lake"||n=="Spring"||n=="Cascade"||n=="Spray"?"Water":"Sanctuary";if(!roots.ContainsKey(group))roots[group]=new GameObject(group).transform;item.transform.SetParent(roots[group],true);}
foreach(var mat in mats.Values)EditorUtility.SetDirty(mat);
EditorSceneManager.SaveScene(scene,A+"Azurewood.scene");AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(A+"Azurewood.scene");cam=Camera.main;Shot(cam,"Vista");Shot(cam,"Azurewood",1920,1080);}}
