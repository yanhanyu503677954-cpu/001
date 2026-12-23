using System;
using System.Collections.Generic;
using UnityEngine;
namespace JadePreview {
    public sealed class WandererRig : MonoBehaviour {
        public Transform leftHand,rightHand,blade;
        public GameObject model;
        public AnimationClip run,jump,point,throwSpell;
        // Null for the procedural breathing, glide and flight poses.
        public AnimationClip ActiveClip { get; private set; }
        public bool Gliding {get; private set;}
        public float HoverHeight {get; private set;}
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        Transform[] joints;
        Quaternion[] previous,neutral,lowerPose;
        Vector3[] positions,rest,lowerPosition;
        bool[] upper;
        Transform hips;
        float time,castTime,castTail,airTime,phase,orbit,orbitWeight,bladePitch;
        bool strong;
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
            previous=new Quaternion[joints.Length];neutral=new Quaternion[joints.Length];
            positions=new Vector3[joints.Length]; upper=new bool[joints.Length];
            var spine=Bone("Spine");
            for(int i=0;i<joints.Length;i++)upper[i]=joints[i].IsChildOf(spine);
            rest=new Vector3[joints.Length];
            lowerPosition=new Vector3[joints.Length];lowerPose=new Quaternion[joints.Length];
            for(int i=0;i<joints.Length;i++){
                neutral[i]=joints[i].localRotation;
                rest[i]=joints[i].localPosition;
            }
        }
        void Stand(){
            for(int i=0;i<joints.Length;i++){
                joints[i].localRotation=neutral[i];
                joints[i].localPosition=rest[i];
            }
        }
        public void ResetPose(){
            Init();
            time=castTime=castTail=airTime=phase=orbit=orbitWeight=HoverHeight=bladePitch=0;
            strong=Gliding=false;
            ActiveClip=null;
            Stand();
            Sword(0,false,false,false);
        }
        void Tilt(string joint,float angle){
            var bone=Bone(joint);
            bone.rotation=Quaternion.AngleAxis(angle,transform.right)*bone.rotation;
        }
        void FloatPose(float lean,bool flying){
            Stand();
            float breath=Mathf.Sin(time*1.77f);
            var chest=Bone("Spine");
            chest.position+=transform.up*(.009f*breath);
            Tilt("Spine",-.98f*breath);
            Tilt("Neck",.62f*breath);
            Tilt("LeftArm",1.4f*breath);
            Tilt("RightArm",1.25f*breath);
            if(!flying&&!Gliding)return;
            // Pitch around the pelvis. Keep the gaze level and let the toes trail.
            float travel=lean/60f;
            Tilt("Hips",lean);
            Tilt("Neck",-.37f*lean);
            Tilt("Head",-.4f*lean);
            Tilt("LeftArm",3+travel*11);
            Tilt("RightArm",2+travel*8);
            Tilt("LeftUpLeg",-5-travel*6);
            Tilt("LeftLeg",9+travel*9);
            Tilt("RightUpLeg",2);
            Tilt("RightLeg",3);
            Tilt("LeftFoot",12+travel*8);
            Tilt("RightFoot",13+travel*8);
        }
        void Sword(float dt,bool flying,bool moving,bool fast){
            if(!blade)return;
            // Return by the shorter arc on landing. Never interpolate through the torso.
            orbitWeight=Mathf.MoveTowards(orbitWeight,flying?1:0,dt*2.7f);
            orbit=flying?Mathf.Repeat(orbit+dt*(fast?148:101),360):Mathf.MoveTowardsAngle(orbit,0,dt*275);
            float a=orbit*Mathf.Deg2Rad;
            float bob=Mathf.Sin(time*2.42f);
            float radius=.84f+.055f*Mathf.Sin(time*1.59f)+orbitWeight*.50f;
            var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            float target=flying?52:Gliding?63:moving?35:0;
            bladePitch=Mathf.Lerp(bladePitch,target,1-Mathf.Exp(-dt*8));
            var center=radial*radius+new Vector3(0,1.24f+.086f*bob+.14f*orbitWeight*Mathf.Sin(2*a),
                (-.27f-bladePitch*.004f)*(1-orbitWeight));
            var turn=Quaternion.AngleAxis(-orbit,Vector3.up);
            var orientation=turn*Quaternion.Euler(-bladePitch-8-4*bob,12*Mathf.Sin(time*1.7f),190+5*Mathf.Sin(time*2));
            blade.localRotation=orientation;
            blade.localPosition=center-orientation*Vector3.up*.378f;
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
        public void Pose(float dt,float input,float speed,bool grounded,bool flying,bool charging,bool fast=false){
            Init();
            for(int i=0;i<joints.Length;i++){
                previous[i]=joints[i].localRotation;
                positions[i]=joints[i].localPosition;
            }
            time+=dt;
            bool moving=input>.08f&&speed>.2f;
            // Keep the glide stable over seams between adjacent ground colliders.
            airTime=grounded||flying?0:airTime+dt;
            Gliding=!flying&&fast&&moving&&(grounded||(Gliding&&airTime<=.065f));
            float hover=flying?.055f*Mathf.Sin(time*2.1f):Gliding?.16f+.016f*Mathf.Sin(time*3.5f):0;
            HoverHeight=Mathf.Lerp(HoverHeight,hover,1-Mathf.Exp(-dt*14));
            ActiveClip=null;
            // Short ground contact gaps on steps must not restart the jump animation.
            if(flying||Gliding){
                float lean=Gliding?21f:Mathf.Clamp01(speed/13f)*(fast?60f:43f);
                FloatPose(lean,flying);
            }else if(airTime>.065f){
                ActiveClip=jump;
                Sample(jump,Mathf.Min(1.58f,.43f+airTime*3.4f));
            }else if(moving){
                phase=Mathf.Repeat(phase+dt*speed/6.30f,1);
                ActiveClip=run;
                Sample(run,phase*run.length);
            }else FloatPose(0,false);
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
                // Apply the spell only to the upper body, including when hovering.
                for(int i=0;i<joints.Length;i++)if(!upper[i]){
                    lowerPose[i]=joints[i].localRotation;
                    lowerPosition[i]=joints[i].localPosition;
                }
                ActiveClip=strong?throwSpell:point;
                Sample(ActiveClip,castTime);
                for(int i=0;i<joints.Length;i++)if(!upper[i]){
                    joints[i].localRotation=lowerPose[i];
                    joints[i].localPosition=lowerPosition[i];
                }
            }
            float w=1-Mathf.Exp(-dt*(casting?27:ActiveClip==run?24:13));
            for(int i=0;i<joints.Length;i++){
                var t=joints[i];
                t.localRotation=Quaternion.Slerp(previous[i],t.localRotation,w);
                t.localPosition=Vector3.Lerp(positions[i],t.localPosition,w);
            }
            Sword(dt,flying,moving,fast);
        }
    }
}
