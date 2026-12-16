using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    sealed class SkyAttack
    {
        readonly Transform root,group;
        readonly Transform[,] shapes=new Transform[4,5];
        readonly LineRenderer[] trails=new LineRenderer[5];
        readonly Vector3[] origin=new Vector3[5],delta=new Vector3[5];
        Volley shot;
        int serial;
        public SkyAttack(Studio art,Transform parent)
        {
            root=parent;
            group=Studio.Joint(root,"Guardian volleys");
            for(int k=0;k<5;k++)
            {
                var beam=trails[k]=art.Circle(group,"FFD788",1,.09f,19);
                beam.loop=false;
                beam.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.58f,1),new Keyframe(1,.14f));
                for(int j=0;j<4;j++)
                {
                    shapes[j,k]=art.Set.Place(group,((Pattern)j).ToString());
                    shapes[j,k].gameObject.SetActive(false);
                }
            }
            group.gameObject.SetActive(false);
        }

        public void Advance(Volley attack,Transform frame)
        {
            if(attack==null || attack.Broken || attack.Close)
            {
                group.gameObject.SetActive(false);
                shot=null;
                return;
            }
            int j=(int)attack.Shape;
            bool fresh=shot!=attack || attack.Serial!=serial;
            if(fresh)
            {
                shot=attack;
                serial=shot.Serial;
                group.gameObject.SetActive(true);
                for(int row=0;row<4;row++) for(int k=0;k<5;k++) shapes[row,k].gameObject.SetActive(j==row);
            }
            Vector3 Point(int lane,float u)=>root.InverseTransformPoint(frame.TransformPoint(shot.At(lane,u)));
            float t=shot.Progress;
            for(int k=0;k<5;k++)
            {
                int lane=k-2;
                var part=shapes[j,k];
                var next=Point(lane,t);
                origin[k]=fresh?Point(lane,0):part.localPosition;
                delta[k]=next-origin[k];
                var direction=Point(lane,t+.015f)-next;
                float spin=j==0?Mathf.Sin(t*7+lane)*12:j==1?lane*34+360*t:540*t+lane*72;
                if(direction.sqrMagnitude>.000001f)
                    part.localRotation=Quaternion.LookRotation(direction)*Quaternion.Euler(0,0,spin);
                part.localPosition=next;
                part.localScale=Vector3.one*(.76f+.62f*shot.Power)*Mathf.SmoothStep(.3f,1,t*5);
                var beam=trails[k];
                var tint=j==0?new Color(1,.14f,.035f):j==1?new Color(.11f,.87f,1):j==2?new Color(.19f,.92f,.43f):new Color(.56f,.28f,1);
                beam.startColor=tint;
                beam.endColor=Color.Lerp(tint,Color.white,.68f);
                beam.widthMultiplier=(j==3?.135f:.078f)*(1+shot.Power);
                for(int h=0;h<19;h++)
                    beam.SetPosition(h,Point(lane,Mathf.Max(0,t-(18-h)*(j==3?.042f:.018f))));
            }
        }

        public bool Pierced { get; private set; }
        public void Intercept(InkRelief wave,StormView stage)
        {
            if(shot==null || shot.Broken) return;
            float width=shot.Shape==Pattern.Quill?.85f:1.38f;
            for(int k=0;k<5;k++)
                wave.Check(100+k,new Bounds(origin[k],Vector3.one*width),delta[k]);
            if(wave.Target<100) return;
            var result=shot.Resolve(wave.Charge);
            Pierced=result==Clash.EnemyBreaks;
            if(shot.Broken) group.gameObject.SetActive(false);
            stage.ClashAt(wave,result,shot.Shape);
        }
    }
}
