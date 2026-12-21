using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Retouches communes appliquées après la construction de chaque page (règles de docs/UI_REGLES.md) : pas de titre en double
    // entre l'en-tête de l'application et le contenu, libellé court de la boîte de réception quand l'en-tête manque de place.
    public sealed partial class TouchlineApp
    {
        static string NormTitle(string s)=>(s??"").Trim().ToLowerInvariant();
        void ErgoPostBuild()
        {
            if(content==null||root==null)return;
            var title=root.Q<Label>("page-title");
            if(title!=null){string t=NormTitle(title.text);
                foreach(var h in content.Query<Label>(className:"heading").ToList().Take(2)){string x=NormTitle(h.text);if(x.Length>2&&(t==x||t.StartsWith(x)||x.StartsWith(t))){h.style.display=DisplayStyle.None;break;}}}
            var inbox=root.Q<Button>("header-inbox");
            if(inbox!=null&&document!=null&&viewportWidth/Mathf.Max(.1f,document.panelSettings.scale)<1100f&&inbox.text.StartsWith("Boîte de réception"))inbox.text="Messages"+inbox.text.Substring("Boîte de réception".Length);
        }
    }
}
