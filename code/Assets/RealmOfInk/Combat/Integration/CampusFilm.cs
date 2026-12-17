using UnityEngine;
using RealmOfInk.Spatial;

namespace RealmOfInk.Combat.Integration
{
    public sealed partial class CombatJourney
    {
        const float SchoolHold=8.6f, GateHold=8.4f;
        internal const int FilmEndingFrames=30*18;
        float gateTime;
        bool Touring => recording && State==Phase.Courtyard && pack!=null && pack.Cleared &&
            (pack.North ? gateTime<GateHold : transit<SchoolHold);
        Vector2 gaze=new(90,-9), gazeSpeed, filmMouse;
        OrbitCamera filmRig;
        float aimError;
        int dragonPens;

        // Angles are yaw and pitch in degrees. A held stroke consumes the mouse.
        public static Vector2 TurnTowards(Vector2 current,Vector2 target,ref Vector2 velocity,
            float dt,bool drawing,bool tracking)
        {
            if(drawing) { velocity=Vector2.zero; return current; }
            var error=new Vector2(Mathf.DeltaAngle(current.x,target.x),Mathf.Clamp(target.y,-78,78)-current.y);
            float speed=tracking?192:86;
            if(dt<=0) return current;
            var desired=Vector2.ClampMagnitude(error*(tracking?10:4.3f),speed);
            velocity=Vector2.MoveTowards(velocity,desired,dt*(tracking?1420:345));
            var change=velocity*dt;
            if(change.sqrMagnitude>=error.sqrMagnitude && Vector2.Dot(change,error)>=0)
            {
                velocity=Vector2.zero;
                return current+error;
            }
            var result=current+change;
            result.y=Mathf.Clamp(result.y,-78,78);
            return result;
        }

        static Vector2 Bearing(Vector3 direction)
        {
            if(direction.sqrMagnitude<.0001f) return Vector2.zero;
            var a=Quaternion.LookRotation(direction).eulerAngles;
            return new Vector2(a.y,Mathf.DeltaAngle(0,a.x));
        }

        void Steer(Vector2 target,bool tracking,bool held,float vertical)
        {
            var next=TurnTowards(gaze,target,ref gazeSpeed,Time.deltaTime,held,tracking);
            filmMouse=new Vector2((next.x-gaze.x)/3,(gaze.y-next.y)/vertical);
            gaze=next;
            aimError=new Vector2(Mathf.DeltaAngle(gaze.x,target.x),gaze.y-target.y).magnitude;
        }

        void CampusLook()
        {
            if(!filmRig) filmRig=trial.View.GetComponent<OrbitCamera>();
            if(crossing.Drawing)
            {
                filmMouse=gazeSpeed=Vector2.zero;
                return;
            }
            if(trial.AvenueOpen && trial.AwaitingAwakening && trial.View.transform.position.z<-21)
            {
                gaze=Bearing(trial.View.transform.forward);
                gazeSpeed=filmMouse=Vector2.zero;
                return;
            }
            var target=new Vector2(0,2);
            bool tracking=false;
            if(!pack.Cleared)
            {
                target=Bearing(sky.World(pack.Position[pack.Focus])-trial.View.transform.position);
                tracking=true;
            }
            else if(!pack.North && trial.AvenueOpen)
                target=new Vector2(0,26);
            else if(!pack.North)
            {
                if(transit<1.25f) target=new Vector2(90,-9);
                else if(transit<2.96f) target=new Vector2(122,-16);
                else if(transit<4.25f) target=new Vector2(94,-20);
                else if(transit<5.92f) target=new Vector2(61,-6);
                else if(transit<6.95f) target=new Vector2(28,1);
            }
            else
            {
                if(gateTime<1.9f) target=new Vector2(-37,-4);
                else if(gateTime<3.55f) target=new Vector2(-9,4);
                else if(gateTime<5.1f) target=new Vector2(36,-6);
                else if(gateTime<7.1f) target=Bearing(new Vector3(0,9.12f,7)-trial.View.transform.position);
            }
            Steer(target,tracking,tracking && reader.Drawing,2.5f);
            filmRig.Turn(filmMouse.x,filmMouse.y);
        }

        Vector2 DragonLook(Vector2 current)
        {
            gaze=current;
            var target=Bearing(battle.Fight.DragonHead-battle.Fight.Body-Vector3.up*1.72f);
            Steer(target,true,reader.Drawing,2);
            return filmMouse;
        }

        void HallPanorama()
        {
            float t=stateTime;
            if(t<1.6f) { filmMouse=Vector2.zero; return; }
            var hall=Bearing(new Vector3(0,8.4f,50)-battle.transform.TransformPoint(overlook));
            Vector2 target=t<3.2f?hall:t<4.9f?hall+new Vector2(-43,6):
                t<6.1f?hall+new Vector2(-8,-2):t<8f?hall+new Vector2(44,3):hall;
            Steer(target,false,false,2);
            angles=gaze;
        }

        void FilmCaption(Color gold,Color paper)
        {
            if(stateTime<10.3f) return;
            if(stateTime>=15.7f)
            {
                Band(300,599,680,62);
                Text(610,"博学    审问    慎思    明辨    笃行",26,gold);
                return;
            }
            Band(506,606,268,48);
            Text(611,washed?"怀士堂    ·    彩墨":"怀士堂    ·    原色",21,paper);
        }
    }
}
