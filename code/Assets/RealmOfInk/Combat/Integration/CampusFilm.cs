using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    public sealed partial class CombatJourney
    {
        // Only the offline recorder directs the camera. Combat stays on the usual demo path.
        const float SchoolHold=8.6f, GateHold=8.4f;
        internal const int FilmEndingFrames=30*18;
        float gateTime;
        Quaternion gateEntry;
        bool Touring => recording && State==Phase.Courtyard && pack!=null && pack.Cleared &&
            (pack.North ? gateTime<GateHold : transit<SchoolHold);

        static float Ease(float time,float start,float end) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,time));

        void LookAround()
        {
            var lens=trial.View;
            if(!pack.North)
            {
                // Wait for the fragments to fall. Follow the roof from the wing to the cupola.
                float t=transit;
                float right=Ease(t,1.4f,3.3f), left=Ease(t,3.4f,6.2f), turn=Ease(t,6.3f,SchoolHold);
                float yaw=90+right*37-left*68-turn*59;
                float pitch=-9-9*right+13*left+13*turn;
                lens.fieldOfView=75-17*(right-left);
                lens.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            }
            else
            {
                // The last attack can end off-axis. Start exactly where the player was looking.
                float t=gateTime;
                float scan=Ease(t,1.7f,4.6f), focus=Ease(t,4.6f,6), leave=Ease(t,7.1f,GateHold);
                var sweep=Quaternion.Euler(-6+9*scan,-46+86*scan,0);
                var gate=Quaternion.LookRotation(new Vector3(0,9.12f,7)-lens.transform.position);
                var look=Quaternion.Slerp(Quaternion.Slerp(gateEntry,sweep,Ease(t,0,1.7f)),gate,focus);
                lens.transform.rotation=Quaternion.Slerp(look,Quaternion.identity,leave);
                lens.fieldOfView=75-36*(focus-leave);
            }
        }

        void HallPanorama()
        {
            var lens=trial.View;
            float t=stateTime;
            float arrive=Ease(t,0,2.5f);
            float left=Ease(t,2.5f,4.6f), right=Ease(t,4.7f,8.1f), center=Ease(t,8.2f,10.1f);
            var eye=new Vector3(0,1.86f,18);
            var hall=Quaternion.LookRotation(new Vector3(0,8.4f,50)-eye);
            var pan=hall*Quaternion.Euler(6*left-4*right-2*center,-51*left+100*right-49*center,0);
            lens.transform.SetPositionAndRotation(Vector3.Lerp(lastEye,eye,arrive),Quaternion.Slerp(lastLook,pan,arrive));
            lens.fieldOfView=Mathf.Lerp(lastFov,67,arrive)-16*center;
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
