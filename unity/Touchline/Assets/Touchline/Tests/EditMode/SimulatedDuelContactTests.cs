using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class SimulatedDuelContactTests
    {
        [TestCase(7919u)] [TestCase(15838u)] [TestCase(23757u)] [TestCase(31676u)]
        public void ActualMatchTacklesMeetTheirBallAtTheRecordedImpact(uint seed)
        {
            var db=JsonUtility.FromJson<Database>(Resources.Load<TextAsset>("Data/database").text);
            var clubs=db.clubs.Where(c=>c.playable&&c.league=="eng.1").Take(2).ToArray();
            int checkedContacts=0,pressureContacts=0;float worst=0;
            {
                var career=new Career{club=clubs[0].id};career.lineup=Career.Select(db,career.club,career.tactic);
                var sim=MatchSimulation.Create(db,career,clubs[1].id,seed);var views=new PlayerView[22];int eventIndex=0;
                try{
                    for(int tick=0;tick<7200;tick++){
                        if(sim.State.halfTime)sim.ResumeHalf();sim.Advance(.1);var state=sim.State;
                        for(int index=0;index<22;index++){
                            var actor=state.actors[index];
                            // En jeu le joueur est rendu à chaque image : un défenseur qui presse près du ballon l'est avant son tacle (anticipation du contact).
                            var pressing=(actor.intent=="press"||actor.intent=="delay")&&Point.Distance(actor.position,state.ball.position)<4;
                            if(pressing){var pv=views[index];if(pv==null){var pgo=new GameObject("Simulated defender "+index);pv=views[index]=pgo.AddComponent<PlayerView>();pv.Build(db.Find(actor.id),actor.side,actor.slot,Color.white);pgo.transform.rotation=Quaternion.Euler(0,actor.angle*Mathf.Rad2Deg,0);}if(pv.PlayerId!=actor.id)pv.ChangeIdentity(db.Find(actor.id));pv.Render(actor,1,.1f,new Vector3(state.ball.position.x,state.ball.height,state.ball.position.z),PlayerMotionContext.From(state,actor,1));}
                            if(!((actor.action=="tackle"&&(actor.actionKind==MatchSimulation.StandingDuel||actor.actionKind==MatchSimulation.CarrierPressurePoke))||(actor.action=="slide"&&actor.actionKind==MatchSimulation.SlidingDuel)))continue;
                            var view=views[index];if(view==null){var go=new GameObject("Simulated defender "+index);view=views[index]=go.AddComponent<PlayerView>();view.Build(db.Find(actor.id),actor.side,actor.slot,Color.white);go.transform.rotation=Quaternion.Euler(0,actor.angle*Mathf.Rad2Deg,0);}
                            if(view.PlayerId!=actor.id)view.ChangeIdentity(db.Find(actor.id));
                            for(int sample=0;sample<=6;sample++){
                                float alpha=sample/6f;var p=Point.Lerp(state.ball.previous,state.ball.position,alpha);
                                var ball=new Vector3(p.x,Mathf.Lerp(state.ball.previousHeight,state.ball.height,alpha),p.z);
                                view.Render(actor,alpha,1f/60,ball,PlayerMotionContext.From(state,actor,alpha));
                            }
                        }
                        for(;eventIndex<state.events.Count;eventIndex++){
                            var e=state.events[eventIndex];if(e.kind!="tackle")continue;
                            int index=System.Array.FindIndex(state.actors,a=>a.id==e.player);var actor=state.actors[index];var view=views[index];
                            Assert.IsNotNull(view,"A successful tackle must have a preparation pose");
                            Assert.AreEqual(actor.actionKind==MatchSimulation.SlidingDuel?"slide":"tackle",actor.action,"Do not replace the contact pose in the same tick");
                            var impact=new Vector3(actor.actionTarget.x,actor.actionHeight,actor.actionTarget.z);
                            float distance=Mathf.Min(Vector3.Distance(view.BootContactPosition(true),impact),Vector3.Distance(view.BootContactPosition(false),impact));
                            worst=Mathf.Max(worst,distance);checkedContacts++;
                            if(actor.actionKind==MatchSimulation.CarrierPressurePoke)pressureContacts++;
                            // Le rendu lisse la racine (#229) : elle suit la position simulée avec un retard borné (vitesse x 0,15 s, jamais plus de 0,9 m) ; c'est le
            // bassin et l'IK de contact qui rattrapent ce retard, vérifié par la distance du pied au point d'impact ci-dessous.
            Assert.Less(Vector3.Distance(view.transform.position,new Vector3(actor.position.x,0,actor.position.z)),.9f,"The contact audit must render the current actor, including pressure pokes");
                            if(distance>=.18f)TestContext.WriteLine("CONTACT_DIAGNOSTIC actor="+JsonUtility.ToJson(actor)+" root="+view.transform.position+" left="+view.BootContactPosition(true)+" right="+view.BootContactPosition(false)+" impact="+impact);
                            Assert.Less(distance,.18f,"Natural contact at "+state.clock+" seed "+seed+" player "+actor.id);
                            Assert.Less(distance,.01f,"Contact boot distance "+distance+" m ("+actor.action+"/"+actor.actionKind+") seed "+seed);
                        }
                    }
                }finally{foreach(var view in views)if(view!=null)Object.DestroyImmediate(view.gameObject);}
            }
            TestContext.WriteLine(checkedContacts+" actual match contacts; maximum distance "+worst+" m");
            Assert.GreaterOrEqual(checkedContacts,3,"The test must exercise actual successful interventions");
            Assert.Greater(pressureContacts,0,"Each seeded match must cover the formerly omitted pressure-poke rendering path");
        }
    }
}
