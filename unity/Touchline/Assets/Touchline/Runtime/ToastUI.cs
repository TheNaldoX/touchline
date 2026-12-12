using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        // Durée d'affichage d'un toast, en millisecondes.
        const long ToastDurationMs=2400;
        Label toast;
        IVisualElementScheduledItem toastTimer;
        // Retour discret et non bloquant (ne prend pas les touches) pour une action réussie : épingler, copier, enregistrer.
        // Les erreurs et les décisions lourdes restent des modales (Message, Confirm).
        void Toast(string text)
        {
            if(root==null||string.IsNullOrEmpty(text))return;
            if(toast==null||toast.parent!=root){toast=new Label{name="toast",pickingMode=PickingMode.Ignore};toast.AddToClassList("toast");root.Add(toast);}
            toast.text=text;toast.BringToFront();toast.style.display=DisplayStyle.Flex;toast.style.opacity=1;
            toastTimer?.Pause();toastTimer=toast.schedule.Execute(()=>{if(toast!=null)toast.style.display=DisplayStyle.None;});toastTimer.StartingIn(ToastDurationMs);
        }
    }
}
