using System;
using Touchline.Core;

namespace Touchline
{
    // Presentation only : déplacement de l'arbitre central (jamais dans le moteur de match). Il suit le jeu en diagonale,
    // en gardant le ballon entre lui et la ligne de touche opposée, à vitesse bornée.
    public sealed class RefereeMovement
    {
        public const float StandOffMetres=13f;   // m : distance visée au ballon
        public const float MaxSpeed=5.2f;        // m/s : vitesse maximale (course soutenue d'un arbitre)
        public const float Acceleration=3.2f;    // m/s² : changement de vitesse maximal
        public const float HalfLength=50f,HalfWidth=32f; // m : zone de déplacement (à l'intérieur des lignes)
        public Point position,velocity;public float angle;bool initialized;
        public static Point Target(Point ball,Point ballVelocity)
        {
            float side=ball.z>=0?-1:1;                       // se place du côté du terrain opposé au ballon (diagonale)
            float lead=Math.Sign(ballVelocity.x==0?1:ballVelocity.x);
            var target=new Point(ball.x-lead*StandOffMetres*.55f,ball.z+side*StandOffMetres*.8f);
            target.x=Math.Max(-HalfLength,Math.Min(HalfLength,target.x));target.z=Math.Max(-HalfWidth,Math.Min(HalfWidth,target.z));
            return target;
        }
        public void Step(Point ball,Point ballVelocity,float dt)
        {
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return;
            var target=Target(ball,ballVelocity);
            if(!initialized){position=target;initialized=true;}
            var toTarget=target-position;float distance=toTarget.Length;
            // vitesse voulue : ralentit à l'approche, jamais au-delà de MaxSpeed
            var desired=distance>.05f?toTarget.Normalized*Math.Min(MaxSpeed,distance*1.2f):new Point();
            var change=desired-velocity;float maxChange=Acceleration*dt;
            if(change.Length>maxChange)change=change.Normalized*maxChange;
            velocity=velocity+change;position=position+velocity*dt;
            var look=ball-position;if(look.Length>.5f)angle=(float)Math.Atan2(look.x,look.z);
        }
    }
}
