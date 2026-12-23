using System;
using System.Collections.Generic;
using UnityEngine;
namespace JadePreview {
    // The six Generic clips target the FBX child, not the capsule or the camera.
    public sealed class WandererRig : MonoBehaviour {
        public Transform leftHand,rightHand,blade;
        public Quaternion swordGrip;
        public Transform[] fingers;
        public Quaternion[] curled;
        void Grip(float weight){
            if(!blade||weight<=0)return;
            rightHand.rotation=Quaternion.Slerp(rightHand.rotation,transform.rotation*swordGrip,weight);
            for(int i=0;i<fingers.Length;i++)fingers[i].localRotation=Quaternion.Slerp(fingers[i].localRotation,curled[i],weight);
        }
        public GameObject model;
        public AnimationClip idle,walk,run,lift,point,throwSpell;
        public AnimationClip ActiveClip { get; private set; }
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        Transform[] joints;
        Quaternion[] previous,basePose;
        Vector3[] positions;
        bool[] upper;
        Transform hips;
        Vector3 gripScale;
        float time,castTime,castTail,airTime,weapon,phase;
        bool strong,air;
        public Transform Bone(string key){
            if(bones.Count==0){
                foreach(var t in GetComponentsInChildren<Transform>(true))
                    if(t.name.StartsWith("mixamorig:",StringComparison.Ordinal))bones.Add(t.name.Substring(10),t);
            }
            return bones[key];
        }
        public void Bind(JadeTraveler player){
            player.leftLeg=Bone("LeftUpLeg");player.rightLeg=Bone("RightUpLeg");
            player.leftArm=Bone("LeftArm");player.rightArm=Bone("RightArm");
            leftHand=Bone("LeftHand");rightHand=Bone("RightHand");
            player.locks=Bone("Head");player.scarf=Bone("Spine");
        }
        void Init(){
            if(joints!=null)return;
            hips=Bone("Hips");joints=new List<Transform>(bones.Values).ToArray();
            previous=new Quaternion[joints.Length];basePose=new Quaternion[joints.Length];
            positions=new Vector3[joints.Length]; upper=new bool[joints.Length];
            var spine=Bone("Spine");
            for(int i=0;i<joints.Length;i++)upper[i]=joints[i].IsChildOf(spine);
            if(blade)gripScale=blade.localScale;
        }
        public void ResetPose(){
            Init();
            time=castTime=castTail=airTime=phase=weapon=0;
            strong=air=false;
            if(idle){ActiveClip=idle;Sample(idle,0);}
            if(blade)blade.localScale=gripScale;
            Grip(1);
        }
        // The source hips translate along FBX X (forward) and Y (sideways).
        // Only retain the vertical motion; movement comes from CharacterController.
        void Sample(AnimationClip clip,float at){
            clip.SampleAnimation(model,Mathf.Clamp(at,0,clip.length));
            var p=hips.localPosition;
            hips.localPosition=new Vector3(-.046f,.006f,p.z);
        }
        public void Cast(bool charged){
            if(charged){strong=true;castTime=Mathf.Max(castTime,1.14f);castTail=.47f;}
            else if(!strong||castTail<=0){
                if(strong||castTail<=0)castTime=.24f;
                strong=false;castTail=.38f;
            }
        }
        public void Pose(float dt,float gait,float speed,bool grounded,bool flying,bool charging){
            if(!idle)return;
            Init();
            for(int i=0;i<joints.Length;i++){
                previous[i]=joints[i].localRotation;positions[i]=joints[i].localPosition;
            }
            time+=dt;
            var airborne=flying||!grounded;
            if(airborne&&!air)airTime=0;
            air=airborne;
            bool moving=gait>.08f&&speed>.2f;
            bool running=speed>4.65f;
            var locomotion=moving?(running?run:walk):idle;
            // Horizontal travel per recorded cycle, in metres at the prefab scale.
            if(moving)phase=Mathf.Repeat(phase+dt*speed/(running?6.30f:3.24f),1);
            float at=moving?phase*locomotion.length:time%idle.length;
            if(airborne){
                airTime+=dt;
                locomotion=lift;
                at=Mathf.Min(1.58f,.43f+airTime*(flying?2.55f:3.4f));
                if(flying&&at>=1.58f)at+=.11f*Mathf.Sin((airTime-.45f)*2.6f);
            }
            ActiveClip=locomotion;
            Sample(locomotion,at);
            if(charging){
                if(!strong||castTail<=0)castTime=0;
                strong=true;castTail=.47f;
                castTime=Mathf.Min(1.14f,castTime+dt*1.34f);
            }else if(castTail>0){
                castTime+=dt*(strong?1.76f:2.17f);
                if(!strong&&castTail>.22f)castTime=Mathf.Min(castTime,.77f);
                castTail-=dt;
            }
            bool casting=charging||castTail>0;
            if(casting){
                for(int i=0;i<joints.Length;i++)basePose[i]=joints[i].localRotation;
                Vector3 p=hips.localPosition;
                ActiveClip=strong?throwSpell:point;
                Sample(ActiveClip,castTime);
                if(moving||airborne){
                    hips.localPosition=p;
                    for(int i=0;i<joints.Length;i++)if(!upper[i])joints[i].localRotation=basePose[i];
                }
            }
            float w=1-Mathf.Exp(-dt*(casting?27:21));
            for(int i=0;i<joints.Length;i++){
                var t=joints[i];
                t.localRotation=Quaternion.Slerp(previous[i],t.localRotation,w);
                t.localPosition=Vector3.Lerp(positions[i],t.localPosition,w);
            }
            weapon=Mathf.MoveTowards(weapon,casting?1:0,dt*10);
            Grip(1-weapon);
            if(blade)blade.localScale=gripScale*Mathf.Max(.0001f,1-weapon);
        }
    }
}
