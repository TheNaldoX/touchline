using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Calage des temps forts : le direct s'ouvre avant l'action (copie d'anticipation de MatchBroadcast), sans flash du tableau de bord,
    // et sans rien changer au match joué.
    public class HighlightLeadTests
    {
        const float Frame=1f/60; // s réelles par image simulée
        Database db;Career career;string opponent;
        [OneTimeSetUp] public void Setup(){db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);var clubs=db.clubs.Where(c=>c.playable).Take(2).ToArray();career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);opponent=clubs[1].id;}
        MatchSimulation Create(uint seed=751){var independent=new Career{club=career.club,lineup=(string[])career.lineup.Clone(),tactic=JsonUtility.FromJson<Tactic>(JsonUtility.ToJson(career.tactic))};return MatchSimulation.Create(db,independent,opponent,seed,2700);}
        sealed class Viewing{public List<float> open=new List<float>(),close=new List<float>(),quietSeconds=new List<float>();public MatchBroadcast view;public MatchSimulation sim;}
        // Regarde la première période image par image ; note chaque fenêtre de direct et la durée réelle de chaque retour au tableau de bord.
        Viewing Watch(MatchViewingMode mode,int speed=1,uint seed=751,Action<MatchSimulation> during=null)
        {
            var sim=Create(seed);var m=sim.State;var view=new MatchBroadcast(sim);view.SetMode(mode);view.QuietSpeed=60;
            var v=new Viewing{view=view,sim=sim};bool live=false;int quietFrames=0,frames=0;
            while(!m.halfTime){
                view.Advance(Frame,speed);bool now=!view.Quiet&&!m.halfTime;
                if(++frames==4000)during?.Invoke(sim);
                if(now&&!live){v.open.Add(m.clock);if(v.close.Count>0)v.quietSeconds.Add(quietFrames*Frame);}
                if(!now&&live){v.close.Add(m.clock);quietFrames=0;}
                if(!now)quietFrames++;live=now;
            }
            if(live)v.close.Add(m.clock);return v;
        }
        static List<float> Leads(Viewing v)
        {
            var leads=new List<float>();
            foreach(var e in v.sim.State.events.Where(e=>e.kind=="shot")){int at=v.open.FindLastIndex(o=>o<=e.time+.05f);if(at>=0&&e.time<=v.close[at]+.25f)leads.Add(e.time-v.open[at]);}
            return leads;
        }
        [Test] public void ForkReplaysTheMatchAndLeavesItUntouched()
        {
            var sim=Create();sim.Advance(300);string before=JsonUtility.ToJson(sim.State);
            var fork=sim.Fork();fork.Advance(60);
            Assert.AreEqual(before,JsonUtility.ToJson(sim.State),"Avancer la copie ne doit rien changer au match");
            Assert.AreNotSame(sim.State.homeTactic,fork.State.homeTactic);Assert.AreNotSame(sim.State.events,fork.State.events);Assert.AreNotSame(sim.State.actors[0],fork.State.actors[0]);
            sim.Advance(60);Assert.AreEqual(JsonUtility.ToJson(fork.State),JsonUtility.ToJson(sim.State),"La copie doit jouer la même suite que le match");
        }
        [Test] public void HighlightsOpenBeforeTheActionNotOnTheShot()
        {
            var v=Watch(MatchViewingMode.Highlights);var leads=Leads(v);leads.Sort();
            Assert.Greater(leads.Count,5,"la période doit contenir des tirs affichés");
            Assert.GreaterOrEqual(leads[0],MatchBroadcast.MinContext-.5f,"aucun tir ne doit arriver moins de 3 s après l'ouverture du direct");
            Assert.GreaterOrEqual(leads[leads.Count/2],5,"tir médian : au moins 5 s de contexte (1,3 s avant l'anticipation)");
            Assert.AreEqual(1,v.view.ScoutResyncs,"sans intervention, la copie suit le match toute la période");
        }
        [Test] public void FasterViewingShowsMoreMatchTimeBeforeTheShot()
        {
            var normal=Leads(Watch(MatchViewingMode.Highlights));var fast=Leads(Watch(MatchViewingMode.Highlights,3));normal.Sort();fast.Sort();
            Assert.GreaterOrEqual(fast[0],MatchBroadcast.MinContext*3-.5f,"à x3, au moins 9 s de match (3 s réelles) avant le tir");
            Assert.Greater(fast[fast.Count/2],normal[normal.Count/2]);
        }
        [TestCase(MatchViewingMode.Highlights)][TestCase(MatchViewingMode.KeyMoments)][TestCase(MatchViewingMode.Extended)]
        public void DashboardNeverFlashesBetweenTwoHighlights(MatchViewingMode mode)
        {
            var v=Watch(mode);Assert.Greater(v.quietSeconds.Count,3);
            Assert.GreaterOrEqual(v.quietSeconds.Min(),MatchBroadcast.MinQuietSeconds-2*Frame,"un retour au tableau de bord dure au moins une seconde réelle");
            for(int i=1;i<v.open.Count;i++)Assert.GreaterOrEqual(v.open[i]-v.close[i-1],MatchBroadcast.BridgeGap-.35f,"deux temps forts proches s'enchaînent sans coupure");
        }
        [Test] public void WatchingHighlightsPlaysTheSameMatchAsTheFullView()
        {
            var plain=Create();plain.Advance(2700);
            var v=Watch(MatchViewingMode.Highlights);
            Assert.AreEqual(JsonUtility.ToJson(plain.State),JsonUtility.ToJson(v.sim.State),"la copie d'anticipation ne doit consommer aucun tirage du match affiché");
        }
        [Test] public void ManagerChangeRestartsTheLookAheadFromTheNewMatch()
        {
            var untouched=Watch(MatchViewingMode.Highlights);
            var v=Watch(MatchViewingMode.Highlights,1,751,sim=>{sim.State.homeTactic.line=.9f;sim.State.homeTactic.pressing=.95f;sim.State.homeTactic.mentality=.95f;});
            Assert.Greater(v.view.ScoutResyncs,1,"une consigne change la suite : la copie doit repartir du match affiché");
            Assert.AreNotEqual(JsonUtility.ToJson(untouched.sim.State),JsonUtility.ToJson(v.sim.State));
            var leads=Leads(v);leads.Sort();Assert.Greater(leads.Count,5);Assert.GreaterOrEqual(leads[leads.Count/2],5,"l'anticipation reprend après la consigne");
        }
        [Test] public void FullViewNeverRunsALookAheadCopy()
        {
            var sim=Create();var view=new MatchBroadcast(sim);view.SetMode(MatchViewingMode.Full);
            for(int i=0;i<600;i++)view.Advance(Frame,1);
            Assert.AreEqual(0,view.ScoutResyncs);Assert.IsFalse(view.Quiet);Assert.That(sim.State.clock,Is.EqualTo(10f).Within(.11f));
        }
    }
}
