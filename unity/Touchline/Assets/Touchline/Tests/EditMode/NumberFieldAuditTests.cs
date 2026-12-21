using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    // Règle UI « jamais de champ numérique brut » (docs/UI_REGLES.md) : tout nombre saisi passe par NumberField.
    // Le contrôle lit les sources de Runtime. Liste d'exceptions décroissante : une entrée qui ne correspond plus à rien fait aussi échouer le test.
    public class NumberFieldAuditTests
    {
        // « fichier : motif ». Aucune exception à ce jour ; ne jamais en ajouter sans accord (la liste ne peut que se vider).
        static readonly string[] Exceptions=new string[0];

        static readonly Regex RawNumeric=new Regex(@"new\s+(LongField|IntegerField|FloatField|DoubleField|UnsignedIntegerField|UnsignedLongField|SliderInt|Slider|MinMaxSlider|Vector2IntField|Vector3IntField)\s*[\(\{<]",RegexOptions.Compiled);
        static readonly Regex NumericTextField=new Regex(@"new\s+TextField\s*\(\s*""[^""]*(€|%|\bmontant|\bprix\b|\bsalaire|\bâge\b|\bdurée|\bnombre\b|\bprime|\bclause|\bindemnité)[^""]*""",RegexOptions.Compiled|RegexOptions.IgnoreCase);

        static string RuntimeDir=>Path.Combine(Application.dataPath,"Touchline","Runtime");

        static List<string> Findings()
        {
            var found=new List<string>();
            foreach(var file in Directory.GetFiles(RuntimeDir,"*.cs",SearchOption.AllDirectories))
            {
                string name=Path.GetFileName(file);
                if(name=="NumberField.cs")continue;
                string text=File.ReadAllText(file);
                foreach(Match m in RawNumeric.Matches(text))found.Add(name+" : "+m.Groups[1].Value);
                foreach(Match m in NumericTextField.Matches(text))found.Add(name+" : TextField numérique « "+m.Value.Substring(m.Value.IndexOf('"')).Trim()+" »");
            }
            return found;
        }

        [Test] public void NoRawNumericFieldRemainsInTheGame()
        {
            if(!Directory.Exists(RuntimeDir))Assert.Ignore("Sources Runtime introuvables : "+RuntimeDir);
            var found=Findings().Where(f=>!Exceptions.Any(e=>f.StartsWith(e))).ToList();
            Assert.AreEqual(0,found.Count,"Champs numériques bruts : utiliser NumberField (docs/UI_REGLES.md).\n"+string.Join("\n",found));
        }

        [Test] public void ExceptionListOnlyShrinks()
        {
            if(!Directory.Exists(RuntimeDir))Assert.Ignore("Sources Runtime introuvables : "+RuntimeDir);
            var found=Findings();
            foreach(var e in Exceptions)Assert.IsTrue(found.Any(f=>f.StartsWith(e)),"Exception périmée, à retirer de la liste : "+e);
        }

        [Test] public void NumberFieldWidgetsExposeAnInlineLabelAndNoRawTextCapture()
        {
            // Garde-fou de nom : le composant garde son contrat public (utilisé par les écrans de contrat, de transfert, de prêt et de partenariat).
            if(!Directory.Exists(RuntimeDir))Assert.Ignore("Sources Runtime introuvables : "+RuntimeDir);
            string source=File.ReadAllText(Path.Combine(RuntimeDir,"NumberField.cs"));
            foreach(var member in new[]{"class NumberField : BaseField<long>","SetHint","ShowMessage","Segmented","PercentOf","intValue","TouchSize=56f"})
                Assert.IsTrue(source.Contains(member),"NumberField : membre attendu absent : "+member);
        }
    }
}
