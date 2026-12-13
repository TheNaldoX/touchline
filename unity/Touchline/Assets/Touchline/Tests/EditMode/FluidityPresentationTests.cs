using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    public class FluidityPresentationTests
    {
        [Test]
        public void CappedEasedTurnNeverExceedsCapAndStartsFromZeroRate()
        {
            var facing=new LocomotionFacing();facing.Sample(0,0,0,true);float previous=0,maximum=0;
            for(int i=0;i<60;i++){facing.Sample(150,0,1f/30,false,300,900);float rate=Mathf.Abs(Mathf.DeltaAngle(previous,facing.Angle))*30;if(i==0)Assert.Less(rate,60,"first frame eases in");maximum=Mathf.Max(maximum,rate);previous=facing.Angle;}
            Assert.LessOrEqual(maximum,305);Assert.AreEqual(150,facing.Angle,.5f);
        }

        [Test]
        public void OccluderBetweenCameraAndSubjectRaisesCameraAndSubjectNeighbourhoodDoesNot()
        {
            var camera=new Vector3(0,3.4f,-12);var subject=new Vector3(0,.9f,0);
            var blocking=new[]{new Vector3(.2f,0,-8)};var beside=new[]{new Vector3(6,0,-8)};var atSubject=new[]{new Vector3(1,0,0)};
            // À 3,4 m la caméra passe déjà au-dessus de la tête (1,9 m + 0,4 m) de l'obstructeur à 8 m : la hauteur requise est 3,0 m.
            // On teste donc avec une caméra plus basse (2,6 m), pour laquelle la remontée est bien nécessaire.
            Assert.Greater(BroadcastFraming.ClearOccluders(camera,subject,blocking,2.6f),2.6f);
            Assert.AreEqual(3.4f,BroadcastFraming.ClearOccluders(camera,subject,beside,3.4f),1e-4f);
            Assert.AreEqual(3.4f,BroadcastFraming.ClearOccluders(camera,subject,atSubject,3.4f),1e-4f);
        }

        [Test]
        public void PlayerCloseInFrontOfCameraBacksItOffAndOneBehindDoesNot()
        {
            var camera=new Vector3(0,3.4f,-12);var subject=new Vector3(0,.9f,0);
            Assert.Greater(BroadcastFraming.NearCameraBackoff(camera,subject,new[]{new Vector3(1,0,-9)}),0);
            Assert.AreEqual(0,BroadcastFraming.NearCameraBackoff(camera,subject,new[]{new Vector3(3,0,-15)}),1e-4f);
        }
    }
}
