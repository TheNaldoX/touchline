using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Un tir placé sur le terrain, toujours ramené vers le but adverse à droite (u 0 = son but, 1 = but adverse ; v 0..1 d'une touche à l'autre).
    public sealed class ShotDot
    {
        public int side,minute;
        public string player,outcome;   // but, arrêt, poteau, contré, non cadré
        public float u,v,xg;
    }

    // Cartes tirées des événements du moteur : tirs avec leur issue, zones d'activité par équipe ou par joueur.
    // Les événements ne contiennent que les actions marquantes (tirs, duels, fautes, interceptions), pas chaque passe.
    public static class MatchMaps
    {
        public const float PitchHalfLength=52.5f,PitchHalfWidth=34f;
        // Délai maximal (s de jeu) entre un tir et son issue enregistrée.
        const float OutcomeWindow=10f;
        static readonly HashSet<string> Administrative=new HashSet<string>{"kickoff","interval","fulltime","shout","assistant","substitution","substitution-cancelled","setup","opponent-adjustment","opponent-plan","opponent-talk","abandoned","injury"};

        public static (float u,float v) Normalise(MatchState m,MatchEvent e)
        {
            int dir=(e.side==0?1:-1)*(e.time>=m.HalfDuration?-1:1);
            float u=Clamp01(.5f+e.position.x*dir/(2*PitchHalfLength));
            float v=Clamp01(.5f+e.position.z*dir/(2*PitchHalfWidth));   // même sens de lecture pour les deux camps
            return (u,v);
        }
        static float Clamp01(float x)=>x<0?0:x>1?1:x;

        public static List<ShotDot> Shots(MatchState m)
        {
            var dots=new List<ShotDot>();
            for(int i=0;i<m.events.Count;i++)
            {
                var e=m.events[i];if(e.kind!="shot")continue;
                string outcome="non cadré";
                for(int j=i+1;j<m.events.Count&&m.events[j].time-e.time<=OutcomeWindow;j++)
                {
                    var f=m.events[j];
                    if(f.kind=="goal"&&f.side==e.side&&f.player==e.player){outcome="but";break;}
                    if(f.kind=="woodwork"){outcome="poteau";break;}
                    if(f.kind=="save"&&f.side!=e.side){outcome="arrêt";break;}
                    if(f.kind=="block"){outcome="contré";break;}
                    if(f.kind=="shot")break;
                }
                var (u,v)=Normalise(m,e);
                dots.Add(new ShotDot{side=e.side,minute=m.MinuteAt(e.time),player=e.player,outcome=outcome,u=u,v=v,xg=e.xg});
            }
            return dots;
        }

        // Grille d'activité (colonnes dans le sens de l'attaque, lignes d'une touche à l'autre) pour une équipe, ou un joueur si id est renseigné.
        public static int[,] Heat(MatchState m,int side,int columns,int rows,string playerId=null)
        {
            var grid=new int[columns,rows];
            foreach(var e in m.events)
            {
                if(Administrative.Contains(e.kind)||e.side!=side)continue;
                if(playerId!=null&&e.player!=playerId)continue;
                var (u,v)=Normalise(m,e);
                grid[Math.Min(columns-1,(int)(u*columns)),Math.Min(rows-1,(int)(v*rows))]++;
            }
            return grid;
        }
        public static int Peak(int[,] grid){int p=0;foreach(var c in grid)p=Math.Max(p,c);return p;}

        // Part des actions d'une équipe dans le tiers adverse (indicateur de domination territoriale), 0 si aucune action.
        public static float FinalThirdShare(MatchState m,int side)
        {
            int total=0,final=0;
            foreach(var e in m.events){if(Administrative.Contains(e.kind)||e.side!=side)continue;total++;if(Normalise(m,e).u>=2f/3f)final++;}
            return total==0?0:(float)final/total;
        }
    }
}
