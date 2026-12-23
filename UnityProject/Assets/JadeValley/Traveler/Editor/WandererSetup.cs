using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace JadePreview {
    public static class WandererSetup {
        const string Folder="Assets/JadeValley/Traveler/";
        const string Prefab=Folder+"Resources/JadeWanderer.prefab";
        static void StyleWeapon(Transform hand, Transform middle, Transform root) {
            // A light jade blade held in the right hand. The FBX has no weapon mesh.
            var verts=new List<Vector3>();var cols=new List<Color>();var faces=new List<int>();
            Color gold=new Color(.87f,.45f,.067f),grip=new Color(.011f,.128f,.116f);
            void Band(float a,float b,float r,float end,Color c,int n=10,float depth=1){
                int start=verts.Count;
                for(int j=0;j<2;j++)for(int k=0;k<n;k++){
                    float angle=k*2*Mathf.PI/n,rad=j==0?r:end;
                    verts.Add(new Vector3(rad*Mathf.Cos(angle),j==0?a:b,depth*rad*Mathf.Sin(angle)));cols.Add(c);
                }
                for(int k=0;k<n;k++){
                    int x=start+k,y=start+(k+1)%n;
                    faces.AddRange(new[]{x,x+n,y,y,x+n,y+n});
                    if(k>0&&k<n-1)faces.AddRange(new[]{start,x,y,start+n,y+n,x+n});
                }
            }
            Band(-.225f,.114f,.023f,.023f,grip);
            for(int i=0;i<9;i++)Band(-.20f+i*.037f,-.19f+i*.037f,.024f,.024f,gold);
            Band(-.24f,-.204f,.017f,.03f,gold);
            Band(.102f,.137f,.043f,.127f,gold,6,.31f);
            Band(.137f,.166f,.127f,.037f,gold,6,.31f);
            Band(.16f,.215f,.047f,.033f,grip,6,.52f);
            Band(.215f,.85f,.034f,.024f,new Color(.09f,.72f,.73f),4,.37f);
            Band(.85f,.996f,.024f,.0003f,new Color(.52f,.95f,1),4,.37f);
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"JadeBlade.asset");
            if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Folder+"JadeBlade.asset");}
            mesh.Clear();mesh.SetVertices(verts);mesh.SetColors(cols);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var blade=new GameObject("Jade blade");
            blade.AddComponent<MeshFilter>().sharedMesh=mesh;
            blade.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/JadeValley/Materials/Hero.mat");
            blade.transform.position=Vector3.Lerp(hand.position,middle.position,.61f)-root.right*.031f;
            Vector3 dir=(root.right*.48f-Vector3.up*.77f+root.forward*.36f).normalized;
            blade.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(root.forward,dir),dir);
            blade.transform.SetParent(hand,true);
        }
        // In the source mesh some coat vertices follow the fingers. Repair only
        // the separated robe below the waist. The imported FBX stays untouched.
        static void RepairCoat(SkinnedMeshRenderer skin,Transform model) {
            var mesh=Object.Instantiate(skin.sharedMesh);
            var weights=mesh.boneWeights;
            var vertices=mesh.vertices;
            var bones=skin.bones;
            int hips=Array.FindIndex(bones,t=>t.name=="mixamorig:Hips");
            int left=Array.FindIndex(bones,t=>t.name=="mixamorig:LeftUpLeg");
            int right=Array.FindIndex(bones,t=>t.name=="mixamorig:RightUpLeg");
            var arm=bones.Select(t=>t.name.Contains("Hand")||t.name.Contains("Arm")).ToArray();
            var toModel=model.worldToLocalMatrix*skin.transform.localToWorldMatrix;
            int repaired=0;
            for(int i=0;i<weights.Length;i++){
                Vector3 p=toModel.MultiplyPoint3x4(vertices[i]);
                if(p.y>.674f)continue;
                float boundary=Mathf.Lerp(.167f,.098f,Mathf.InverseLerp(.539f,.62f,p.y));
                bool sleeve=p.y>.412f && Mathf.Abs(p.z)>boundary;
                var b=weights[i];
                int[] slots={b.boneIndex0,b.boneIndex1,b.boneIndex2,b.boneIndex3};
                float[] amounts={b.weight0,b.weight1,b.weight2,b.weight3};
                int fallback=p.y>.484f?hips:(p.z<0?left:right);
                if(sleeve){
                    float armWeight=0;
                    for(int n=0;n<4;n++)if(arm[slots[n]])armWeight+=amounts[n];
                    if(armWeight>.98f)continue;
                    fallback=Array.FindIndex(bones,t=>t.name==(p.z<0?"mixamorig:LeftForeArm":"mixamorig:RightForeArm"));
                }
                float remove=0;
                var kept=new Dictionary<int,float>();
                for(int j=0;j<4;j++){
                    if(amounts[j]<=0)continue;
                    if(arm[slots[j]]!=sleeve)remove+=amounts[j];
                    else kept[slots[j]]=amounts[j];
                }
                if(remove<.00001f)continue;
                float sum=kept.Values.Sum();
                if(sum<.5f)kept[fallback]=(kept.TryGetValue(fallback,out float old)?old:0)+remove;
                sum=kept.Values.Sum();
                Array.Clear(slots,0,4);Array.Clear(amounts,0,4);
                int k=0;
                foreach(var pair in kept.OrderByDescending(v=>v.Value)){
                    slots[k]=pair.Key;amounts[k++]=pair.Value/sum;
                }
                weights[i]=new BoneWeight{boneIndex0=slots[0],boneIndex1=slots[1],boneIndex2=slots[2],boneIndex3=slots[3],
                    weight0=amounts[0],weight1=amounts[1],weight2=amounts[2],weight3=amounts[3]};
                repaired++;
            }
            mesh.boneWeights=weights;mesh.name="WandererSkin";
            string asset=Folder+"WandererSkin.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            if(saved){
                EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);
            }else {AssetDatabase.CreateAsset(mesh,asset);saved=mesh;}
            skin.sharedMesh=saved;
            Debug.Log("JADE repaired coat vertices "+repaired);
        }
        public static void Prepare(){
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Wanderer.fbx");
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Wanderer.jpg");
            if(!model||!texture)throw new InvalidOperationException("Wanderer source data missing");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Wanderer.mat");
            if(!mat){mat=new Material(Shader.Find("JadePreview/Landscape"));AssetDatabase.CreateAsset(mat,Folder+"Wanderer.mat");}
            mat.SetFloat("_Kind",9);mat.mainTexture=texture;EditorUtility.SetDirty(mat);
            var root=new GameObject("JadeWanderer");
            var rig=root.AddComponent<WandererRig>();
            try{
                var o=Object.Instantiate(model,root.transform,false);o.name="Wanderer";
                foreach(var anim in o.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(anim);
                var skin=o.GetComponentInChildren<SkinnedMeshRenderer>();
                // This export opens on a running frame. Recover the actual bind pose
                // before fitting the sword and repairing the cuffs.
                var bones=skin.bones;var binds=skin.sharedMesh.bindposes;
                foreach(var b in o.GetComponentsInChildren<Transform>()){
                    int i=Array.IndexOf(bones,b);if(i<0)continue;
                    var rest=skin.transform.localToWorldMatrix*binds[i].inverse;
                    b.SetPositionAndRotation(rest.GetColumn(3),rest.rotation);
                }
                rig.model=o;
                var clips=AssetDatabase.LoadAllAssetsAtPath(Folder+"Wanderer.fbx").OfType<AnimationClip>()
                    .Where(c=>!c.name.StartsWith("__")).ToArray();
                AnimationClip Clip(string prefix)=>clips.Single(c=>c.name.StartsWith(prefix,StringComparison.Ordinal));
                rig.idle=Clip("wait");rig.walk=Clip("walk");rig.run=Clip("run");rig.lift=Clip("蓄力跳");
                rig.point=Clip("右手向前");rig.throwSpell=Clip("右手先向后");
                RepairCoat(skin,o.transform);
                skin.sharedMaterial=mat;skin.updateWhenOffscreen=true;skin.quality=SkinQuality.Bone4;
                o.transform.localRotation=Quaternion.Euler(0,90,0);
                o.transform.localScale=Vector3.one*2.13f;
                o.transform.localPosition=new Vector3(.013f,-.021f,-.088f);
                // Relax the supplied A pose before saving the prefab.
                foreach(var tr in root.GetComponentsInChildren<Transform>()){
                    tr.gameObject.layer=2;
                    if(tr.name=="mixamorig:LeftArm"||tr.name=="mixamorig:RightArm")
                        tr.rotation=Quaternion.AngleAxis(tr.name.Contains("Right")?-10:10,Vector3.forward)*tr.rotation;
                    if(tr.name.Contains("RightHand")&&tr.name.Length>"mixamorig:RightHand".Length&&!tr.name.Contains("Thumb")&&!tr.name.EndsWith("4")){
                        float angle=tr.name.EndsWith("1")?-23:-38;
                        tr.rotation=Quaternion.AngleAxis(angle,Vector3.forward)*tr.rotation;
                    }
                }
                rig.leftHand=rig.Bone("LeftHand");rig.rightHand=rig.Bone("RightHand");
                StyleWeapon(rig.rightHand,rig.Bone("RightHandMiddle1"),root.transform);
                rig.blade=rig.rightHand.Find("Jade blade");
                rig.swordGrip=rig.rightHand.rotation;
                rig.fingers=rig.rightHand.GetComponentsInChildren<Transform>().Where(t=>t!=rig.rightHand&&t!=rig.blade).ToArray();
                rig.curled=rig.fingers.Select(t=>t.localRotation).ToArray();
                rig.ResetPose();
                foreach(var t in root.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
                Debug.Log("JADE bones="+skin.bones.Length+" feet="+rig.Bone("LeftFoot").position+" hands="+rig.rightHand.position);
                if(!PrefabUtility.SaveAsPrefabAsset(root,Prefab))throw new InvalidOperationException("Prefab save failed");
            }finally{Object.DestroyImmediate(root);}
            AssetDatabase.SaveAssets();
        }
        public static void Attach(JadeTraveler hero){
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if(!prefab)throw new InvalidOperationException("JadeWanderer prefab missing");
            var old=hero.body.Cast<Transform>().ToArray();
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(prefab,hero.body);
            visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;
            visual.GetComponent<WandererRig>().Bind(hero);
            foreach(var t in old)if(new[]{"Robe","LegL","LegR","ArmL","ArmR","Scarf","Locks","JadeWanderer"}.Contains(t.name))Object.DestroyImmediate(t.gameObject);
            EditorUtility.SetDirty(hero);
        }
        [MenuItem("Tools/Azurewood/Apply Wanderer to open scene")]
        public static void ApplyToOpenScene(){
            var hero=Object.FindObjectOfType<JadeTraveler>();
            if(!hero||EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(hero.body.GetComponentInChildren<WandererRig>())return;
            Attach(hero);
            EditorSceneManager.MarkSceneDirty(hero.gameObject.scene);
        }
    }
}
