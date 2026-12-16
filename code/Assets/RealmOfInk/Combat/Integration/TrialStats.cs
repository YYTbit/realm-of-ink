using System;
using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    // One local playtest session per launch. Persist aggregates, never identities or input.
    sealed class TrialStats
    {
        readonly bool[] entered=new bool[3],finished=new bool[3];
        readonly bool enabled=Array.IndexOf(Environment.GetCommandLineArgs(),"-playtest")>=0 && !Application.isEditor;
        bool manual=true;
        const string Prefix="Ground1.";
        public void Stop()=>manual=false;
        static string Key(int index,string stat)=>Prefix+index+"."+stat;
        static void Count(int index,string stat)
        {
            var key=Key(index,stat);
            PlayerPrefs.SetInt(key,PlayerPrefs.GetInt(key)+1);
            PlayerPrefs.Save();
        }
        public void Enter(int index)
        {
            if(!enabled || !manual || entered[index]) return;
            entered[index]=true;
            Count(index,"entered");
        }
        public void End(int index,bool lost)
        {
            if(!enabled || !manual || !entered[index] || finished[index]) return;
            finished[index]=true;
            Count(index,lost?"lost":"won");
        }
        public void Draw()
        {
            if(!enabled) return;
            GUI.Box(new Rect(450,279,400,175),"首战实测    ·    本机累计");
            for(int i=0;i<3;i++)
            {
                int visits=PlayerPrefs.GetInt(Key(i,"entered"));
                int losses=PlayerPrefs.GetInt(Key(i,"lost"));
                int total=losses+PlayerPrefs.GetInt(Key(i,"won"));
                string name=i==0?"红棉兽":i==1?"大鹏":"苍龙";
                string rate=total>0?((float)losses/total).ToString("P1"):"待结算";
                GUI.Label(new Rect(470,317+42*i,375,38),$"{name}    到达 {visits}    战败 {losses} / 已结算 {total}    {rate}");
            }
        }
    }
}
