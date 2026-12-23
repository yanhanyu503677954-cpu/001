using UnityEngine;

namespace JadePreview {
    [RequireComponent(typeof(CharacterController))]
    public sealed class JadeTraveler : MonoBehaviour {
        [Header("Scene links")]
        public Camera follow;
        public Transform body, leftLeg, rightLeg, leftArm, rightArm, locks, scarf;
        public Material spirit;
        [Header("Movement (metres, seconds)")]
        public float runSpeed=4.5f, sprint=8f, flySpeed=14, fastFlight=26, jumpHeight=1.55f;
        public float blinkRange=8.5f, blinkDelay=1.15f, sensitivity=2.1f;
        public bool showHints=true;
        public bool Flying {get; private set;}
        public bool Grounded {get; private set;}
        public int Casts {get; private set;}
        public float BlinkReady {get; private set;}

        CharacterController controller;
        WandererRig rig;
        Vector3 spawn, velocity;
        float pendingPower,windup;
        float yaw, pitch, zoom, distance, cycle, gait, swing, nextCast, chargeStart=-1, coyote;
        bool captured, help;
        GUIStyle hint, chip;
        TrailRenderer streak;
        Transform chargeOrb;
        const int Solid=1<<0;

        void Awake(){
            controller=GetComponent<CharacterController>();
            spawn=transform.position;
            rig=body.GetComponentInChildren<WandererRig>();
            // An editor that still has the old scene in memory can play the new model immediately.
            if(!rig){
                var prefab=Resources.Load<WandererRig>("JadeWanderer");
                if(prefab){
                    foreach(Transform child in body)child.gameObject.SetActive(false);
                    rig=Instantiate(prefab,body,false);
                }
            }
            if(rig)rig.Bind(this);
            var wake=new GameObject("Jade wake").transform;
            wake.SetParent(rig&&rig.blade?rig.blade:body,false);
            wake.localPosition=Vector3.up*(rig&&rig.blade?-.24f:1);
            streak=wake.gameObject.AddComponent<TrailRenderer>();
            streak.sharedMaterial=spirit; streak.time=.10f;streak.startWidth=.032f;streak.endWidth=0;
            streak.minVertexDistance=.06f;streak.emitting=false;
            streak.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            ResetView();
        }
        void Start(){Capture(true);}
        void Capture(bool state){
            captured=state;
            Cursor.lockState=state?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!state;
            if(!state)CancelCharge();
        }
        void OnDisable(){Capture(false);}
        void OnApplicationFocus(bool active){if(!active)Capture(false);}
        void CancelCharge(){
            if(chargeOrb)Destroy(chargeOrb.gameObject);
            chargeStart=-1;
        }
        public void ResetView(){
            controller.enabled=false;
            transform.position=spawn;
            controller.enabled=true;
            body.localRotation=Quaternion.identity;
            body.localPosition=Vector3.zero;
            yaw=0;pitch=3.4f;zoom=distance=6.18f;
            velocity=Vector3.zero;
            Flying=false;Grounded=false;coyote=0;gait=swing=0;
            if(rig)rig.ResetPose();
            BlinkReady=nextCast=windup=0;
            CancelCharge();
            streak.Clear();streak.emitting=false;
            PlaceCamera(0);
        }
        void Update(){
            if(Input.GetKeyDown(KeyCode.Escape)){Capture(false);return;}
            if(Input.GetKeyDown(KeyCode.H))showHints=!showHints;
            if(Input.GetKeyDown(KeyCode.Tab))help=!help;
            if(Input.GetKeyDown(KeyCode.R)){ResetView();return;}
            if(!captured||Cursor.lockState!=CursorLockMode.Locked){
                if(captured)Capture(false);
                if(Input.GetMouseButtonDown(0))Capture(true);
                Animate(Vector3.zero,Time.deltaTime);
                return;
            }
            yaw+=Input.GetAxisRaw("Mouse X")*sensitivity;
            pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-69,73);
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.56f,2.8f,11);
            Vector2 axis=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            int rise=(Input.GetKey(KeyCode.Space)?1:0)-(Input.GetKey(KeyCode.LeftControl)?1:0);
            Tick(Mathf.Min(.068f,Time.deltaTime),axis,rise,Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift),
                Input.GetKeyDown(KeyCode.Space),Input.GetKeyDown(KeyCode.F),Input.GetKeyDown(KeyCode.G));
            PlaceCamera(Time.deltaTime);
            if(Input.GetMouseButtonDown(1) && Time.time>=nextCast){
                chargeStart=Time.time;
                chargeOrb=Effect("Gather",PrimitiveType.Sphere).transform;
            }
            if(chargeStart>=0){
                float power=Mathf.Clamp01((Time.time-chargeStart)/1.18f);
                chargeOrb.position=rig ? rig.rightHand.position+body.forward*.24f :
                    transform.position+body.right*.64f+Vector3.up*1.22f+body.forward*.39f;
                chargeOrb.localScale=Vector3.one*(.12f+.38f*power);
                if(Input.GetMouseButtonUp(1)){CancelCharge();Shoot(.45f+.55f*power);}
            }else if(Input.GetMouseButton(0)&&Time.time>=nextCast)Shoot(0);
        }
        public void Tick(float dt,Vector2 axis,int rise,bool fast,bool jump,bool flight,bool blink){
            Quaternion facing=Quaternion.Euler(0,yaw,0);
            Vector3 wish=Vector3.ClampMagnitude(facing*new Vector3(axis.x,0,axis.y),1);
            if(flight){
                Flying=!Flying; velocity.y=0;Grounded=false;coyote=0;
                if(Flying)controller.Move(Vector3.up*.57f);
            }
            if(Flying){
                float rate=fast?fastFlight:flySpeed;
                Vector3 target=Vector3.ClampMagnitude(wish+Vector3.up*rise,1)*rate;
                velocity=Vector3.MoveTowards(velocity,target,dt*88);
                if(transform.position.y>68 && velocity.y>0)velocity.y=0;
            }else{
                float vertical=velocity.y;
                Vector3 planar=Vector3.MoveTowards(new Vector3(velocity.x,0,velocity.z),wish*(fast?sprint:runSpeed),dt*48);
                if(Grounded && vertical<=0){vertical=-2.6f;coyote=.105f;}else coyote-=dt;
                if(jump&&coyote>0){vertical=Mathf.Sqrt(54*jumpHeight);coyote=0;}
                velocity=planar+Vector3.up*Mathf.Max(-41,vertical-27*dt);
            }
            Vector3 turn=wish;
            if(blink && Time.time>=BlinkReady){
                if(turn.sqrMagnitude<.01f)turn=facing*Vector3.forward;
                Vector3 dir=turn.normalized;
                Vector3 from=transform.position;
                float step=blinkRange;
                RaycastHit hit;
                if(Physics.CapsuleCast(from+Vector3.up*.42f,from+Vector3.up*1.79f,.31f,dir,out hit,step,Solid,QueryTriggerInteraction.Ignore))
                    step=Mathf.Max(0,hit.distance-.13f);
                if(step>.38f){
                    streak.emitting=true;
                    for(float left=step;left>0;left-=.32f){
                        var flags=controller.Move(dir*Mathf.Min(.32f,left));
                        if((flags&CollisionFlags.Sides)!=0)break;
                    }
                    BlinkReady=Time.time+blinkDelay;
                    Beam(from+Vector3.up,transform.position+Vector3.up);
                }
            }
            var contact=controller.Move(velocity*dt);
            Grounded=(contact&CollisionFlags.Below)!=0;
            if((contact&CollisionFlags.Above)!=0)velocity.y=Mathf.Min(0,velocity.y);
            if(Grounded && Flying && rise<0){Flying=false;velocity.y=0;}
            streak.emitting=Flying&&fast&&velocity.sqrMagnitude>20;
            if(turn.sqrMagnitude>.01f)
                body.rotation=Quaternion.Slerp(body.rotation,Quaternion.LookRotation(turn),1-Mathf.Exp(-dt*14));
            Animate(wish,dt,fast);
            Vector3 pos=transform.position;
            if(pos.y< -6.86f || Mathf.Abs(pos.x)>95 || pos.z< -74 || pos.z>153)ResetView();
        }
        void Animate(Vector3 wish,float dt,bool fast=false){
            gait=Mathf.MoveTowards(gait,Grounded&&!Flying?wish.magnitude:0,dt*7);
            cycle+=dt*(7+velocity.magnitude*.89f);
            float stride=Mathf.Sin(cycle)*gait;
            swing=Mathf.MoveTowards(swing,0,dt*4);
            float air=Flying?1:Grounded?0:.52f;
            body.localPosition=Vector3.up*(.041f*gait*Mathf.Abs(Mathf.Sin(cycle))+
                (Flying?.083f*Mathf.Sin(Time.time*2.2f):.005f*Mathf.Sin(Time.time*2)));
            if(rig){
                float horizontal=new Vector2(velocity.x,velocity.z).magnitude;
                rig.Pose(dt,wish.magnitude,horizontal,Grounded,Flying,chargeStart>=0,fast);
                body.localPosition=Vector3.up*rig.HoverHeight;
                if(windup>0){
                    windup-=dt;
                    if(windup<=0)Release(pendingPower);
                }
                return;
            }
            leftLeg.localRotation=Quaternion.Euler(24*stride+12*air,0,0);
            rightLeg.localRotation=Quaternion.Euler(-24*stride-8*air,0,0);
            leftArm.localRotation=Quaternion.Euler(-20*stride,0,-air*27);
            rightArm.localRotation=Quaternion.Euler(20*stride-52*swing,0,air*24);
            locks.localRotation=Quaternion.Euler(gait*7+air*15,Mathf.Sin(cycle*.5f)*5,0);
            scarf.localRotation=Quaternion.Euler(gait*13+air*29,Mathf.Sin(cycle*.73f)*7,0);
        }
        void PlaceCamera(float dt){
            var orbit=Quaternion.Euler(pitch,yaw,0);
            Vector3 pivot=transform.position+Vector3.up*2.08f;
            Vector3 shoulder=Quaternion.Euler(0,yaw,0)*Vector3.right*.61f;
            RaycastHit hit;
            if(Physics.SphereCast(pivot,.16f,shoulder.normalized,out hit,shoulder.magnitude,Solid))
                shoulder=shoulder.normalized*Mathf.Max(0,hit.distance-.06f);
            pivot+=shoulder;
            Vector3 back=orbit*Vector3.back;
            float wanted=zoom;
            if(Physics.SphereCast(pivot,.18f,back,out hit,zoom,Solid,QueryTriggerInteraction.Ignore))
                wanted=Mathf.Clamp(hit.distance-.09f,.21f,zoom);
            distance=dt==0||wanted<distance?wanted:Mathf.Lerp(distance,wanted,1-Mathf.Exp(-dt*10));
            follow.transform.SetPositionAndRotation(pivot+back*distance,orbit);
        }
        GameObject Effect(string label,PrimitiveType type){
            var o=GameObject.CreatePrimitive(type);o.name=label;o.layer=2;
            o.GetComponent<Collider>().enabled=false;
            var renderer=o.GetComponent<Renderer>();renderer.sharedMaterial=spirit;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return o;
        }
        void Beam(Vector3 a,Vector3 b){
            if((a-b).sqrMagnitude<.01f)return;
            var o=Effect("Blink echo",PrimitiveType.Sphere);
            o.transform.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(b-a));
            o.transform.localScale=new Vector3(.071f,.071f,Vector3.Distance(a,b));Destroy(o,.104f);
        }
        public void Shoot(float power){
            if(windup>0)return;
            nextCast=Time.time+(power>0?.46f:.18f);
            swing=1;
            if(!rig){Release(power);return;}
            rig.Cast(power>0);
            pendingPower=power;
            windup=power>0?.161f:.108f;
        }
        void Release(float power){
            var ray=follow.ViewportPointToRay(new Vector3(.5f,.5f,0));
            Vector3 target=Physics.Raycast(ray,out var hit,105,Solid)?hit.point:ray.GetPoint(105);
            Vector3 start=rig ? rig.rightHand.position : transform.position+Vector3.up*1.38f;
            var o=Effect(power>0?"Artifact":"Projection",PrimitiveType.Sphere);
            o.transform.SetPositionAndRotation(start,Quaternion.LookRotation(target-start));
            o.transform.localScale=new Vector3(.088f,.088f,.91f)*(1+power*2);
            var shot=o.AddComponent<JadeProjection>();
            shot.power=power;Casts++;
        }
        void OnGUI(){
            if(!showHints)return;
            if(hint==null){
                var font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},18);
                hint=new GUIStyle(GUI.skin.label){font=font,fontSize=15,alignment=TextAnchor.MiddleCenter};
                hint.normal.textColor=new Color(.95f,.98f,.93f);
                chip=new GUIStyle(hint){fontSize=16};
            }
            float scale=Mathf.Clamp(Screen.width/1400f,.63f,1.38f);
            var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            void Label(Rect r,string line){
                var previous=GUI.color;GUI.color=new Color(.026f,.097f,.11f,.76f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=previous;
                GUI.Label(r,line,hint);
            }
            Label(new Rect(22,21,223,34),(Flying?"御空":Grounded?(rig && rig.Gliding?"贴地飞行":gait>.05f?"奔跑":"驻足"):"腾空")+"    ·    "+(BlinkReady<=Time.time?"瞬移就绪":"瞬移  "+(BlinkReady-Time.time).ToString("0.0")+" 秒"));
            if(!captured)Label(new Rect(w*.5f-126,24,252,36),"点击画面继续试玩");
            else GUI.Label(new Rect(w/2-10,h/2-10,20,20),chargeStart>=0?"◉":"·",chip);
            if(help){
                Label(new Rect(w*.5f-365,h-108,730,36),"鼠标转向   滚轮调距离   左键投影   右键蓄力松开发射   R 回起点   Esc 释放鼠标");
                Label(new Rect(w*.5f-365,h-71,730,36),"WASD 奔跑   Shift 贴地飞行或御空加速   空格跳跃或上升   Ctrl 下降   F 飞行   G 瞬移   H 隐藏界面");
            }else Label(new Rect(w*.5f-265,h-62,530,34),"Shift  贴地飞行    F  御空    空格  上升    Ctrl  下降    G  瞬移    Tab  帮助");
            GUI.matrix=old;
        }
    }
}
