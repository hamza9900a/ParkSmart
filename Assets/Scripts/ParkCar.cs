using UnityEngine;

namespace ParkSmart {
[RequireComponent(typeof(Rigidbody))]
public class ParkCar : MonoBehaviour {
    public ParkGame game;
    public Rigidbody body;
    public bool controlled;
    public float throttle, steering;
    public int hits;
    public float speed;
    float lastHit = -10;
    Transform[] wheels;
    public void Configure(ParkGame owner) {
        game=owner; body=GetComponent<Rigidbody>();
        body.mass=1100; body.drag=.4f; body.angularDrag=5;
        
        var drivingMaterial = new PhysicMaterial("Car Low Friction");
        drivingMaterial.staticFriction = 0f;
        drivingMaterial.dynamicFriction = 0f;
        drivingMaterial.frictionCombine = PhysicMaterialCombine.Minimum;
        drivingMaterial.bounciness = 0f;

        GetComponent<BoxCollider>().material = drivingMaterial;

        body.isKinematic = false;
        body.WakeUp();
        body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        wheels=new Transform[4];
        for(int i=0;i<4;i++) wheels[i]=transform.Find("Wheel"+i);
    }
    void FixedUpdate() {
        if(!body || !game) return;
        if(!controlled) {throttle=0;steering=0;return;}
        if(game.IsHuman) {
            throttle=Input.GetAxisRaw("Vertical"); steering=Input.GetAxisRaw("Horizontal");
            if(Input.GetKey(KeyCode.Space)) {throttle=0;body.velocity*=.85f;}
        }
        speed=Vector3.Dot(body.velocity,transform.forward);
        Vector3 forward=transform.forward*speed;
        Vector3 lateral=body.velocity-forward; lateral.y=0;
        body.AddForce(-lateral*7,ForceMode.Acceleration);
        if((throttle>0 && speed<8)||(throttle<0 && speed>-4))
            body.AddForce(transform.forward*throttle*7,ForceMode.Acceleration);
        if(Mathf.Abs(throttle)<.05f) body.AddForce(-forward*1.4f,ForceMode.Acceleration);
        float turn=steering*52*Mathf.Clamp(speed/2,-1,1)*Time.fixedDeltaTime;
        body.MoveRotation(body.rotation*Quaternion.Euler(0,turn,0));
        if(wheels!=null) for(int i=0;i<4;i++) if(wheels[i]) {
            wheels[i].localRotation=Quaternion.Euler(0,i<2?steering*25:0,90);
        }
    }
    void OnCollisionEnter(Collision c) {
        if(!controlled || c.gameObject.layer!=8 || Time.time-lastHit<.65f) return;
        lastHit=Time.time; hits++; game.RegisterHit();
    }
    public void ResetCar(Vector3 position,Quaternion rotation) {
        body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;
        body.position=position;body.rotation=rotation;
        transform.SetPositionAndRotation(position,rotation);
        hits=0;throttle=0;steering=0;speed=0;
    }
}}
