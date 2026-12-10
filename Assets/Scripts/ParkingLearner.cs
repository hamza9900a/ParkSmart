using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

namespace ParkSmart {
public class ParkingLearner : Agent {
    public ParkGame game;
    public ParkCar car;
    float previousDistance;
    public override void OnEpisodeBegin() {
        if(!game || !car || !game.Training) return;
        game.BeginTrainingEpisode();
        previousDistance=game.Distance;
    }
    public override void CollectObservations(VectorSensor sensor) {
        Vector3 delta=car.transform.InverseTransformDirection(game.Target-car.transform.position);
        sensor.AddObservation(delta.x/30); sensor.AddObservation(delta.z/40);
        sensor.AddObservation(Vector3.Dot(car.transform.forward,Vector3.forward));
        sensor.AddObservation(Vector3.Dot(car.transform.right,Vector3.forward));
        Vector3 vel=car.transform.InverseTransformDirection(car.body.velocity);
        sensor.AddObservation(vel.x/8);sensor.AddObservation(vel.z/8);
        sensor.AddObservation(car.body.angularVelocity.y/3);
        sensor.AddObservation(game.ParkHold/1.5f);
        Vector3 origin=car.transform.position+Vector3.up*.25f;
        for(int i=0;i<12;i++) {
            Vector3 dir=Quaternion.Euler(0,i*30,0)*car.transform.forward;
            RaycastHit hit;
            sensor.AddObservation(Physics.Raycast(origin,dir,out hit,12,1<<8)?hit.distance/12:1);
        }
    }
    public override void OnActionReceived(ActionBuffers actions) {
        if(!game || !car.controlled) return;
        car.throttle=Mathf.Clamp(actions.ContinuousActions[0],-1,1);
        car.steering=Mathf.Clamp(actions.ContinuousActions[1],-1,1);
        if(!game.Training) return;
        float distance=game.Distance;
        AddReward((previousDistance-distance)*.12f-.001f);
        if(distance<5) AddReward(.002f*Mathf.Max(0,Vector3.Dot(car.transform.forward,Vector3.forward)));
        previousDistance=distance;
    }
    public void Complete(bool success) {
        if(!game.Training) return;
        AddReward(success?5:-1);
        Academy.Instance.StatsRecorder.Add("Parking/Success",success?1:0);
        Academy.Instance.StatsRecorder.Add("Parking/Collisions",car.hits);
        Academy.Instance.StatsRecorder.Add("Parking/Duration",game.Elapsed);
        EndEpisode();
    }
    public void Hit() {if(game.Training) AddReward(-.35f);}
    public override void Heuristic(in ActionBuffers actionsOut) {
        var a=actionsOut.ContinuousActions;
        a[0]=Input.GetAxisRaw("Vertical");a[1]=Input.GetAxisRaw("Horizontal");
    }
}}
