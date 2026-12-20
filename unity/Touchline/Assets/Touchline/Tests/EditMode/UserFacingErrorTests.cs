using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Touchline.Tests
{
    // Les messages d'erreur montrés au joueur restent en français : un message technique est remplacé, un message du jeu est conservé.
    public class UserFacingErrorTests
    {
        [Test] public void GameMessageIsKept()=>Assert.AreEqual("Aucun match prévu aujourd’hui.",TouchlineApp.FriendlyError(new InvalidOperationException("Aucun match prévu aujourd’hui.")));
        [Test] public void TechnicalMessagesAreReplaced()
        {
            foreach(var e in new Exception[]{new InvalidOperationException("Sequence contains no elements"),new KeyNotFoundException("The given key 'x' was not present"),new NullReferenceException(),new ArgumentOutOfRangeException("i"),new InvalidOperationException("club_missing_key")}){
                var text=TouchlineApp.FriendlyError(e);
                StringAssert.StartsWith("Cette action n’a pas pu aboutir",text,e.GetType().Name);
            }
        }
    }
}
