using UnityEngine;

namespace JadePreview {
    public sealed class JadeProjection : MonoBehaviour {
        public float power;
        float age;
        bool spent;
        void Update(){
            float dt=Time.deltaTime;
            if(spent){transform.localScale*=1+dt*7;return;}
            age+=dt;
            float step=(46+power*20)*dt;
            if(Physics.Raycast(transform.position,transform.forward,out var hit,step,1,QueryTriggerInteraction.Ignore)){
                transform.position=hit.point;transform.localScale=Vector3.one*(.24f+power*.73f);
                spent=true;Destroy(gameObject,.12f);return;
            }
            transform.position+=transform.forward*step;
            if(age>2.4f)Destroy(gameObject);
        }
    }
}
