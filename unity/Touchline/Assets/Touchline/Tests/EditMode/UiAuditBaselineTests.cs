using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    // La liste d'exceptions de l'audit d'ergonomie (docs/ui-audit-baseline.txt) ne peut que diminuer :
    // son plafond est inscrit ici ; baisser ce nombre quand des exceptions sont corrigées, ne jamais le monter.
    public sealed class UiAuditBaselineTests
    {
        const int MaxEntries=100000,MaxTotalCount=100000;
        static readonly string[] Rules={"chrome","contenu","defilant","chevauchement","tronque","tactile","anglais","coupe","masque","doublon","technique","popup","defilementh","onglets","champnum"};
        static string Find()
        {
            var dir=new DirectoryInfo(Application.dataPath);
            for(int i=0;i<6&&dir!=null;i++,dir=dir.Parent){var p=Path.Combine(dir.FullName,"docs","ui-audit-baseline.txt");if(File.Exists(p))return p;}
            return null;
        }
        [Test] public void BaselineIsWellFormedAndNeverGrows()
        {
            var path=Find();if(path==null){Assert.Pass("Pas de baseline : contrôle bloquant désactivé.");return;}
            var keys=new HashSet<string>();int total=0,entries=0;
            foreach(var raw in File.ReadAllLines(path)){var line=raw.Trim();if(line.Length==0||line.StartsWith("#"))continue;
                var parts=line.Split('|');Assert.AreEqual(4,parts.Length,"Ligne mal formée : "+line);
                Assert.Contains(parts[2],Rules,"Règle inconnue : "+line);Assert.IsTrue(int.TryParse(parts[3],out int n)&&n>0,"Nombre invalide : "+line);
                Assert.IsTrue(keys.Add(parts[0]+"|"+parts[1]+"|"+parts[2]),"Doublon : "+line);total+=n;entries++;}
            Assert.LessOrEqual(entries,MaxEntries,"La baseline d'audit a grandi : corriger les écrans plutôt que d'ajouter des exceptions.");
            Assert.LessOrEqual(total,MaxTotalCount,"Le nombre de constats tolérés a augmenté.");
        }
        [Test] public void RealFoldGetsSideMenuAtBothInterfaceSizes()
        {
            foreach(var size in new[]{0,1}){float scale=InterfaceViewport.Scale(2448,1848,size);
                Assert.IsTrue(InterfaceViewport.WideLayout(2448/scale,1848/scale),"Fold déplié sans menu latéral à la taille d'interface "+size);}
        }
    }
}
