using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using Random=System.Random;

namespace JadePreview {
    public static class ValleyForest {
        const string Path="Assets/JadeValley/Meadow.jadegeo";
        const float Tau=6.2831853f;
        static Vector3 Up=Vector3.up;
        static float Hash(Vector3 p){
            return Mathf.Repeat(Mathf.Sin(p.x*12.9898f+p.z*78.233f+p.y*9.17f)*43758.54f,1);
        }
        static bool Trail(Vector3 p){
            float z=p.z,x=p.x;
            if(z<1.6f&&z>-2.3f&&Mathf.Abs(x+.45f)<1.82f)return true;
            if(z>1&&z<17&&Mathf.Abs(x-Mathf.Lerp(0,18,Mathf.InverseLerp(4,12,z)))<2.35f)return true;
            if(z>=16&&z<27&&Mathf.Abs(x-18)<1.65f)return true;
            if(z>34&&z<46&&Mathf.Abs(x-14.5f)<1.65f)return true;
            return z>39&&z<78&&Mathf.Abs(x-Mathf.Lerp(6,13.5f,(z-40)/32))<2;
        }
        static void Arrange(Transform root){
            int rocks=0,hidden=0;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
                if(r.name=="Sun kissed canopy"||r.name=="Canopy"&&r.transform.parent.name=="Canopy")
                    r.transform.position+=new Vector3(-.32f,.54f,0);
                if(!r.name.StartsWith("Boulder"))continue;
                var group=r.transform.parent.name;
                if(group=="Cascades"||group=="Shore"||group=="Gate")continue;
                var b=r.bounds; float size=Mathf.Max(b.size.y,Mathf.Max(b.size.x,b.size.z)*.7f);
                rocks++;
                if(group=="Canopy" || size<.84f || (size<2.85f && (Hash(b.center)<.85f||Trail(b.center))) ||
                    (size<4.35f&&Hash(b.center)<.57f&&b.center.y>-5)){
                    hidden++;r.gameObject.SetActive(false);
                }
            }
            var heights=new List<float>();
            var terrain=root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.sharedMaterial.name=="Turf")
                .Select(r=>r.GetComponent<Collider>()).Where(c=>c).ToArray();
            // Reserve the shrine, entry sightline and bridgehead, and separate overlapping trunks.
            var planted=new List<Vector3>();
            Physics.SyncTransforms();
            bool Clear(Vector3 point){
                if(Trail(point)||(point.z>69&&point.z<85&&Mathf.Abs(point.x-13.5f)<9))return false;
                if(point.z>18&&point.z<40&&point.x>-10&&point.x<4)return false;
                if(point.z>15&&point.z<28&&point.x>12&&point.x<18)return false;
                if(point.z>30&&point.z<48&&point.x>6&&point.x<19)return false;
                if(point.z>34&&point.z<41&&point.x>1&&point.x<6)return false;
                foreach(var other in planted)if((point-other).sqrMagnitude<14)return false;
                return true;
            }
            Vector3 Spread(Vector3 home){
                if(home.z<14||home.z>93||Mathf.Abs(home.x)>46||home.y>9)return home;
                if(Clear(home))return home;
                for(int i=0;i<130;i++){
                    float angle=i*2.4f+Hash(home)*Tau;
                    var sample=home+Rad(angle)*(2+i*.112f);
                    if(sample.z<16||sample.z>99)continue;
                    var ray=new Ray(new Vector3(sample.x,13,sample.z),Vector3.down);
                    foreach(var bed in terrain){
                        if(!bed.Raycast(ray,out var ground,20)||ground.normal.y<.86f||ground.point.y< -5.4f)continue;
                        var candidate=ground.point-Up*.062f;
                        if(!Clear(candidate))continue;
                        if(Physics.Raycast(candidate+Up*2,Vector3.down,out var hit,3,1)&&hit.point.y-candidate.y>.32f)continue;
                        return candidate;
                    }
                }
                return home;
            }
            foreach(var group in root.GetComponentsInChildren<LODGroup>()){
                Transform t=group.transform;
                if(t.name=="AncientTree"){t.localScale=Vector3.Scale(t.localScale,new Vector3(1.215f,1.065f,1.065f));continue;}
                if(!t.name.StartsWith("GardenTree"))continue;
                Vector3 p=Spread(t.position);planted.Add(p);float z=p.z,x=p.x;
                float seed=Hash(p);
                bool vista=x>-4&&x<21&&z>15&&z<83;
                float height=Mathf.Clamp(t.localScale.y*1.34f+2.9f+seed*1.95f,4.35f,10.5f);
                if(vista)height=Mathf.Lerp(3.85f,5.3f,seed);
                if(z>17&&z<32&&x>10&&x<24)height=4.65f+seed*.76f;
                if(z>21&&z<50&&x>-18&&x<3)height=Mathf.Min(height,4.28f+seed*1.55f);
                if(z>42&&z<68&&x>21&&x<29)height=Mathf.Min(height,5.1f+seed*1.09f);
                if(z>34&&z<48&&x>6&&x<13)height=3.9f+seed*.36f;
                if(z<1&&z>-3&&x<0){height=8.55f;p.x-=1.2f;}
                if(z<0&&x>-7&&x<0&&z<-2){height=6.5f;p.x-=1.15f;}
                if(z>80&&Mathf.Abs(x-15)<22)height=Mathf.Min(height,6.6f);
                if(Mathf.Abs(x)>22&&p.y<8)height*=1.22f;
                float ratio=height/t.localScale.y;
                float width=(vista?.74f:.86f)+seed*.09f;
                p.y-=Mathf.Max(0,height-t.localScale.y)*.046f;
                t.position=p;
                t.localScale=Vector3.Scale(t.localScale,new Vector3(ratio*width,ratio,ratio*width));
                var trunk=t.GetComponent<CapsuleCollider>();
                if(trunk)trunk.radius=.048f;
                var lod=group.GetLODs();
                lod[0].screenRelativeTransitionHeight=.38f;
                lod[1].screenRelativeTransitionHeight=.117f;
                group.SetLODs(lod);
                heights.Add(lod[0].renderers[0].bounds.size.y);
            }
            heights.Sort();
            Debug.Log("JADE arranged "+heights.Count+" trees min/median/max "+heights[0]+"/"+heights[heights.Count/2]+"/"+heights.Last()+" hidden rocks "+hidden+" of "+rocks);
        }
        class Patch{
            public List<Vector3> pos=new List<Vector3>(),norm=new List<Vector3>();
            public List<Color> colors=new List<Color>();
            public List<int> ix=new List<int>();
            void Add(Vector3 v,Vector3 n,Color c,float wind){
                pos.Add(v);norm.Add(n);c.a=wind;colors.Add(c);
            }
            void Tri(int a,int b,int c){ix.Add(a);ix.Add(b);ix.Add(c);}
            public void Leaf(Vector3 p,Vector3 dir,Vector3 side,Color baseColor,Color top,float curve,float wind){
                int k=pos.Count;
                var n=(Up+new Vector3(dir.x,0,dir.z)*1.6f).normalized;
                var mid=p+dir*.48f+Up*curve;
                if(curve>.01f){
                    Vector3 bend=mid+Up*side.magnitude*.54f;
                    Add(p,n,baseColor,0);
                    Add(mid-side,(n-side*3).normalized,Color.Lerp(baseColor,top,.49f),wind*.38f);
                    Add(bend,n,Color.Lerp(baseColor,top,.8f),wind*.4f);
                    Add(mid+side,(n+side*3).normalized,Color.Lerp(baseColor,top,.63f),wind*.38f);
                    Add(p+dir,n,top,wind);
                    Tri(k,k+1,k+2);Tri(k,k+2,k+3);Tri(k+1,k+2,k+4);Tri(k+2,k+3,k+4);
                    return;
                }
                Add(p,n,baseColor,0);
                Add(mid-side,n,Color.Lerp(baseColor,top,.61f),wind*.36f);
                Add(mid+side,n,Color.Lerp(baseColor,top,.78f),wind*.36f);
                Add(p+dir,n,top,wind);
                Tri(k,k+1,k+2);Tri(k+2,k+1,k+3);
            }
            public void Blade(Vector3 p,Vector3 dir,Vector3 side,Color root,Color tip){
                int k=pos.Count;Vector3 n=Up+side*8;
                Add(p-side,n,root,0);Add(p+side,n,root,0);Add(p+dir,n,tip,.94f);
                Tri(k,k+1,k+2);
            }
            public void Write(BinaryWriter file,string name){
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(name);
                file.Write(bytes.Length);file.Write(bytes);
                file.Write(pos.Count);file.Write(ix.Count);
                for(int i=0;i<pos.Count;i++){
                    var p=pos[i];var n=norm[i];var c=colors[i];
                    file.Write(p.x);file.Write(p.y);file.Write(p.z);file.Write(n.x);file.Write(n.y);file.Write(n.z);
                    file.Write(0f);file.Write(0f);file.Write(c.r);file.Write(c.g);file.Write(c.b);file.Write(c.a);
                }
                foreach(var j in ix)file.Write(j);
            }
        }
        static Vector3 Rad(float a){return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));}
        static void Meadow(Transform root){
            var patches=new SortedDictionary<string,Patch>(StringComparer.Ordinal);
            var random=new Random(78123);
            float R()=>(float)random.NextDouble();
            Patch Get(Vector3 p){
                string id="Grove_"+Mathf.FloorToInt(p.x/12)+"_"+Mathf.FloorToInt(p.z/12);
                if(!patches.TryGetValue(id,out var b))patches[id]=b=new Patch();
                return b;
            }
            var dark=new Color(.022f,.102f,.019f);var moss=new Color(.098f,.31f,.028f);
            var lime=new Color(.43f,.68f,.095f);var fern=new Color(.09f,.38f,.09f);
            var light=new Color(.62f,.74f,.14f);
            int shrubs=0,flowers=0,blades=0;
            void Bush(Vector3 p,float size){
                var b=Get(p);shrubs++;
                float phase=R()*Tau;
                var color=Color.Lerp(fern,lime,R()*.76f);
                size*=.82f;
                for(int j=0;j<16;j++){
                    float a=phase+2.4f*j;float h=(j+1)/16f;
                    Vector3 d=Rad(a),side=Rad(a+1.57f);
                    var v=d*(.74f-.5f*h)+Up*(.18f+.7f*h+R()*.21f);
                    b.Leaf(p,v*size,side*(size*(.059f+.081f*R())),dark,color*(.67f+.56f*h),size*.246f,.32f);
                }
            }
            void Flower(Patch b,Vector3 p,float h,Color tint){
                var top=p+Up*h;
                b.Blade(p,Up*(h+.036f),Vector3.right*.014f,dark,moss);
                float a=R()*Tau;float r=h*.122f;
                for(int i=0;i<5;i++){
                    a+=Tau/5;
                    b.Leaf(top,Rad(a)*r+Up*r*(.15f+.41f*R()),Rad(a+1.57f)*r*.39f,new Color(1,.59f,.05f),tint,.005f,.22f);
                }
                flowers++;
            }
            var ground=new HashSet<Collider>();
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
                if(r.sharedMaterial.name=="Turf"||r.name=="MeadowTrail"||r.name.StartsWith("Bed_")){
                    var c=r.GetComponent<Collider>();if(c)ground.Add(c);
                }
            }
            bool Place(Vector3 seed,out Vector3 p){
                p=Vector3.zero;
                if(!Physics.Raycast(seed,Vector3.down,out var hit,34,1)||!ground.Contains(hit.collider)||hit.normal.y<.58f||hit.point.y< -6.58f)return false;
                p=hit.point-Up*.03f;return true;
            }
            // Clumps along the banks, with a clear walking line through the middle.
            for(int i=0;i<54000;i++){
                float x=R()*97-44,z=R()*137-27;
                if(i<15500){x=R()*44-20;z=R()*45-14;}
                if(i<4200){x=R()*17-8;z=R()*12-7;}
                if(!Place(new Vector3(x,18,z),out var p))continue;
                if(z>-1.28f&&z<1.14f&&Mathf.Abs(x+.4f)<1.7f)continue;
                if(z>68&&z<84&&Mathf.Abs(x-13.5f)<8.5f)continue;
                float f=Mathf.PerlinNoise(26+x*.32f,72+z*.30f);
                bool path=Trail(p);bool close=z<12&&Mathf.Abs(x)<12;
                if(!path&&f>.57f&&R()<(close?.044f:.148f)){
                    float size=(.4f+R()*.68f)*(close?.64f:1);
                    Bush(p,size);
                    for(int j=0;j<3;j++){
                        var near=p+Rad(j*2.32f)*size*.68f;
                        if(Place(near+Up*1.4f,out var q)&&Mathf.Abs(q.y-p.y)<.5f)Bush(q,size*(.46f+R()*.33f));
                    }
                }
                var b=Get(p);
                int n=path?1:close?16:8;
                float grow=(path?.12f:.23f+f*.30f)*(.68f+.6f*R());
                float heading=1.4f+f*4;
                var tip=Color.Lerp(lime,light,R())*(.61f+.51f*f);
                for(int j=0;j<n;j++){
                    var d=Rad(heading+R()*2.2f-1.1f);
                    var pos=p+Rad(R()*Tau)*R()*.17f;
                    var v=(Up+d*(.23f+R()*.56f))*grow*(.64f+.55f*R());
                    b.Blade(pos,v,Rad(R()*Tau)*(.012f+R()*.016f),moss*.78f,tip);blades++;
                }
                if(!path&&f>.46f&&R()<(close?.135f:.032f)){
                    Color tint=R()<.61f?new Color(1,1,.91f):new Color(.29f,.65f,1);
                    for(int j=0;j<3;j++)Flower(b,p+Rad(R()*Tau)*R()*.23f,grow*(1.07f+.22f*R()),tint);
                }
            }
            foreach(var tree in root.GetComponentsInChildren<LODGroup>()){
                if(!tree.name.StartsWith("GardenTree"))continue;
                var center=tree.transform.position;
                for(int j=0;j<8;j++){
                    var seed=center+Rad(R()*Tau)*(.5f+R()*1.36f);
                    if(Place(seed+Up*1.9f,out var p)&&!Trail(p)&&Mathf.Abs(p.y-center.y)<1.19f)Bush(p,.59f+R()*.94f);
                }
            }
            using(var w=new BinaryWriter(File.Create(Path))){
                w.Write(314159);w.Write(patches.Count);
                foreach(var pair in patches)pair.Value.Write(w,pair.Key);
                w.Write(0);
            }
            AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
            var grass=AssetDatabase.LoadAssetAtPath<Material>("Assets/JadeValley/Materials/Grass.mat");
            var undergrowth=new GameObject("Meadow and understory").transform;undergrowth.SetParent(root,false);
            var meshes=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Mesh>().OrderBy(m=>m.name).ToArray();
            if(meshes.Length!=patches.Count)throw new InvalidDataException("Meadow import failed");
            foreach(var m in meshes){
                var tile=new GameObject(m.name);tile.transform.SetParent(undergrowth,false);
                tile.AddComponent<MeshFilter>().sharedMesh=m;
                var r=tile.AddComponent<MeshRenderer>();r.sharedMaterial=grass;r.shadowCastingMode=ShadowCastingMode.Off;
            }
            Debug.Log("JADE meadow "+patches.Count+" patches "+shrubs+" shrubs "+flowers+" flowers "+blades+" blades");
        }
        public static void Apply(Transform valley){
            if(valley.Find("Meadow and understory"))throw new InvalidOperationException("Meadow already installed");
            Arrange(valley);
            // A shallow bevel over the raised paving seam on the east end.
            var seam=new GameObject("Bridge paving seam");
            seam.transform.SetParent(valley,false);
            seam.transform.SetPositionAndRotation(new Vector3(13.94f,-4.352f,26.68f),Quaternion.Euler(0,20,0));
            seam.AddComponent<BoxCollider>().size=new Vector3(1.76f,.266f,1.32f);
            Physics.SyncTransforms();
            Meadow(valley);
        }
    }
}
