using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Centre des données, section « Marché » : pépites, bonnes affaires, comparateur sur un radar, besoins de l'effectif, ventes conseillées.
    // Calculs dans Core/DataCenter/RecruitmentDesk.cs ; chaque prix est annoncé comme demandé (liste des transferts) ou estimé (règle du jeu).
    public sealed partial class TouchlineApp
    {
        static readonly string[] MarketViews={"Pépites","Affaires","Comparer","Besoins","Vendre"};
        static readonly (string label,string key)[] BargainKinds={("Toutes",""),("En vente","listed"),("Fin de contrat","contract"),("Sous-cotés","under")};
        string marketView="Pépites",marketBargainKind="";bool marketInBudget,marketAnyLevel;string[] marketCompare=new string[0];
        List<MarketPlayer> marketPool;

        void DataMarket(VisualElement s)
        {
            var views=DataChipRow(s,"market-views");
            foreach(var view in MarketViews){var v=view;DataChip(views,v,v==marketView,()=>{marketView=v;DataRestart();},"market-view-"+v);}
            marketPool=Career.MarketPool(Database);
            switch(marketView){
                case "Affaires":MarketBargains(s);break;
                case "Comparer":MarketCompare(s);break;
                case "Besoins":MarketNeeds(s);break;
                case "Vendre":MarketSales(s);break;
                default:MarketGems(s);break;
            }
        }
        Label MarketTitle(VisualElement s,string text){var t=Text(s,text,"scout-title");t.name="market-title";return t;}
        void MarketOpen(string id)=>PlayerProfile(id,()=>Navigate("Données"),"Retour aux données");
        static string MarketSigned(float v)=>(v>=0?"+":"")+Mathf.RoundToInt(v);
        static string Months(int days)=>days<45?days+" jours":Mathf.RoundToInt(days/30f)+" mois";
        string MarketPrice(MarketPlayer p)=>(p.listed?"prix demandé ":"prix estimé ")+ScoutFinder.Money(p.price);
        // Ce que valent les chiffres : notes des autres clubs estimées, prix estimés, contrats de la partie.
        void MarketSource(VisualElement card,bool notes)
        {
            Text(card,(notes?"Notes des autres clubs estimées à partir des scores (seuls vos matchs passent par le moteur), ajustées au niveau du championnat. ":"")+
                "Prix demandé : celui de la liste des transferts. Prix estimé : règle de mise en vente du jeu d’après la valeur, l’âge, le contrat et le salaire ; le club peut demander plus. Échéances de contrat : celles de votre partie.","dc-help").name=card.name+"-source";
        }
        bool MarketEmpty(VisualElement s)
        {
            if(marketPool.Count>0)return false;
            Text(s,"Pas encore assez de matchs : un joueur est classé à partir de "+PlayerAnalytics.MinMinutesForPercentile+" minutes jouées cette saison. Revenez après quelques journées.","empty-state").name="market-too-early";
            return true;
        }

        // ---- Pépites ----
        void MarketGems(VisualElement s)
        {
            var young=marketPool.Where(p=>p.age<=RecruitmentDesk.GemMaxAge&&p.value>0).ToList();var gems=RecruitmentDesk.Gems(marketPool);
            MarketTitle(s,gems.Count==0?"Aucun joueur de moins de 21 ans ne rend nettement plus que sa valeur":
                gems.Count==1?gems[0].name+" est le seul jeune qui rend nettement plus que sa valeur":gems.Count+" jeunes rendent nettement plus que leur valeur, "+gems[0].name+" en tête");
            if(MarketEmpty(s))return;
            Text(s,young.Count+" joueurs de moins de 21 ans ont joué au moins "+PlayerAnalytics.MinMinutesForPercentile+" minutes cette saison dans les autres clubs.","dc-help").name="market-count";
            var chart=SectionCard(s,"Rendement contre valeur",name:"market-gems-cloud");
            var named=new HashSet<string>(gems.Take(5).Select(g=>g.id));var listed=new HashSet<string>(gems.Select(g=>g.id));
            var dots=young.Select(p=>new ScoutScatterElement.Dot{id=p.id,name=p.name,x=p.valuePct,y=p.ratingPct,kind=named.Contains(p.id)?1:0}).ToList();
            var scatter=new ScoutScatterElement{name="market-gems-scatter",Picked=MarketOpen};chart.Add(scatter);
            scatter.SetData(dots,"Rang de la valeur marchande (100 = le plus cher du poste)","Rang de la note ajustée");
            DataLegend(chart,(ScoutScatterElement.Pick,"Cinq premières pépites"),(ScoutScatterElement.Other,"Autres moins de 21 ans"));
            Text(chart,"En haut à gauche : joue mieux que la plupart des joueurs de son poste et vaut moins. Rangs parmi tous les joueurs du poste, tous âges. Touchez un point pour ouvrir la fiche.","dc-help");
            var card=SectionCard(s,"Pépites",name:"market-gems");
            foreach(var p in gems){var id=p.id;
                ListItem(card,p.name+" · "+p.age+" ans",ClubName(p.club)+" · valeur "+ScoutFinder.Money(p.value)+" · "+MarketPrice(p)+" · note "+F1(p.adjusted)+" ajustée (rang "+Mathf.RoundToInt(p.ratingPct)+" contre "+Mathf.RoundToInt(p.valuePct)+" pour la valeur) · "+p.minutes+" min",
                    ()=>MarketOpen(id),null,null,MarketSigned(p.Gap),ToneLime,"market-gem-"+id);}
            if(gems.Count==0)Text(card,"Une pépite a 20 ans ou moins et un rang de note supérieur d’au moins "+Mathf.RoundToInt(PlayerAnalytics.ValueGapGood)+" points à son rang de valeur.","muted");
            Text(card,"Pastille : rang de la note ajustée moins rang de la valeur, parmi les joueurs du même poste (au moins +"+Mathf.RoundToInt(PlayerAnalytics.ValueGapGood)+").","dc-help");
            MarketSource(card,true);
        }

        // ---- Bonnes affaires ----
        void MarketBargains(VisualElement s)
        {
            long budget=Career.TransferBudget;
            var rows=RecruitmentDesk.Bargains(marketPool,marketBargainKind,marketInBudget?Math.Max(1,budget):0,marketAnyLevel?0:RecruitmentDesk.CloseLevelRatio);
            string scope=marketInBudget?"dans votre budget de "+ScoutFinder.Money(budget):"sur le marché";
            MarketTitle(s,rows.Count==0?"Aucune bonne affaire "+scope+" avec ce filtre":rows.Count==1?"Une seule bonne affaire "+scope+" : "+rows[0].player.name:
                rows.Count+" bonnes affaires "+scope+", "+rows[0].player.name+" en tête");
            if(MarketEmpty(s))return;
            var kinds=DataChipRow(s,"market-bargain-kinds");
            foreach(var (label,key) in BargainKinds){var k=key;DataChip(kinds,label,marketBargainKind==k,()=>{marketBargainKind=k;DataRestart();},"market-bargain-"+(k==""?"all":k));}
            DataChip(kinds,"Dans le budget ("+ScoutFinder.Money(budget)+")",marketInBudget,()=>{marketInBudget=!marketInBudget;DataRestart();},"market-bargain-budget");
            DataChip(kinds,"Championnats de votre niveau",!marketAnyLevel,()=>{marketAnyLevel=!marketAnyLevel;DataRestart();},"market-bargain-level");
            var card=SectionCard(s,"Bonnes affaires",name:"market-bargains");
            foreach(var b in rows){var p=b.player;var id=p.id;
                string why=b.kind=="listed"?"sur la liste des transferts, prix demandé "+ScoutFinder.Money(p.price)+" pour une valeur de "+ScoutFinder.Money(p.value):
                    b.kind=="contract"?"contrat : "+Months(p.contractDays)+" restants, prix estimé "+ScoutFinder.Money(p.price)+" pour une valeur de "+ScoutFinder.Money(p.value)+(p.contractDays<=RecruitmentDesk.ExpiringDays?", précontrat possible":""):
                    "sous-coté : rang de note "+Mathf.RoundToInt(p.ratingPct)+" contre "+Mathf.RoundToInt(p.valuePct)+" pour la valeur, prix estimé "+ScoutFinder.Money(p.price);
                ListItem(card,p.name+" · "+p.age+" ans",ClubName(p.club)+" · "+why+" · note "+F1(p.adjusted)+" ajustée",()=>MarketOpen(id),null,null,MarketSigned(p.Deal),b.kind=="listed"?ToneLime:b.kind=="contract"?ToneOrange:ToneBlue,"market-bargain-row-"+id);}
            if(rows.Count==0)Text(card,"Aucun joueur ne correspond. Une affaire est en vente, à moins de douze mois de la fin de son contrat ou nettement sous-cotée, et son rang de note est au moins médian.","muted");
            DataLegend(card,(new Color(.78f,.96f,.20f),"En vente"),(ScoutScatterElement.Reference,"Fin de contrat"),(ScoutScatterElement.Pick,"Sous-coté"));
            Text(card,"Pastille : rang de la note ajustée moins rang du prix, parmi les joueurs du même poste. Les moins de 21 ans sous-cotés sont dans Pépites. Championnat de votre niveau : la note moyenne de ses joueurs vaut au moins "+Mathf.RoundToInt(RecruitmentDesk.CloseLevelRatio*100)+" % de celle du vôtre.","dc-help");
            MarketSource(card,true);
        }

        // ---- Comparateur ----
        void MarketCompare(VisualElement s)
        {
            var players=Career.ScoutPlayers(Database,false);
            bool thin=players.Count==0||players.Max(p=>p.Minutes)<ScoutFinder.MinSampleMinutes;
            if(thin){
                MarketTitle(s,"Le comparateur attend quelques matchs");
                Text(s,"Il faut au moins "+ScoutFinder.MinSampleMinutes+" minutes jouées cette saison (trois matchs complets) pour comparer des joueurs.","empty-state").name="market-too-early";return;}
            var known=players.ToDictionary(p=>p.id);
            var picked=marketCompare.Where(id=>id!=null&&known.TryGetValue(id,out var p)&&p.Minutes>=ScoutFinder.MinSampleMinutes).Distinct().Take(ScoutFinder.CompareMax).ToList();
            if(picked.Count==0){
                var own=players.Where(p=>p.club==Career.club&&p.Minutes>=ScoutFinder.MinSampleMinutes).OrderByDescending(p=>p.Minutes).FirstOrDefault();
                if(own!=null)picked.Add(own.id);}
            var cmp=ScoutFinder.Compare(players,picked);marketCompare=cmp.players.Select(p=>p.id).ToArray();
            var title=MarketTitle(s,"");
            var slots=SectionCard(s,"Joueurs comparés",name:"market-compare-slots");
            for(int i=0;i<ScoutFinder.CompareMax;i++){
                int slot=i;var p=i<cmp.players.Count?cmp.players[i]:null;
                if(p==null&&i>cmp.players.Count)break;
                var b=Button(slots,p==null?"Ajouter un joueur ▾":p.name+" · "+ClubName(p.club)+" ▾",()=>MarketCompareSheet(slot,players,cmp.group));b.name="market-slot-"+i;b.AddToClassList("market-slot");
                if(p!=null){b.style.borderLeftColor=ScoutRadarElement.Series[i];b.style.borderLeftWidth=6;}
            }
            if(cmp.players.Count<2){title.text=cmp.players.Count==0?"Choisissez deux ou trois joueurs du même poste":"Ajoutez un joueur à comparer à "+cmp.players[0].name;return;}
            // Titre : qui mène sur le plus d'axes.
            var leads=new int[cmp.players.Count];
            for(int a=0;a<cmp.axes.Length;a++){float best=cmp.ranks.Max(r=>r[a]);var top=Enumerable.Range(0,cmp.players.Count).Where(i=>cmp.ranks[i][a]>=best).ToList();if(top.Count==1)leads[top[0]]++;}
            int most=leads.Max();var ahead=Enumerable.Range(0,leads.Length).Where(i=>leads[i]==most).ToList();
            title.text=most==0||ahead.Count>1?"Aucun des "+cmp.players.Count+" joueurs ne domine les autres":cmp.players[ahead[0]].name+" est devant sur "+most+" des "+cmp.axes.Length+" axes";
            var chart=SectionCard(s,"Profils superposés",name:"market-compare-radar");
            var radar=ScoutRadarElement.Compare(cmp.axes.Select(a=>a.label).ToArray(),cmp.ranks);radar.name="market-radar";radar.AddToClassList("market-radar");chart.Add(radar);
            DataLegend(chart,cmp.players.Select((p,i)=>(ScoutRadarElement.Series[i],p.name)).ToArray());
            Text(chart,"Rangs parmi "+cmp.rankPool+" "+ScoutFinder.GroupName(cmp.group,true)+" ayant joué au moins "+ScoutFinder.MinSampleMinutes+" minutes : 100 = meilleur, le cercle clair est la médiane.","dc-help");
            var table=SectionCard(s,"Chiffres par 90 minutes et rangs",name:"market-compare-table");
            void Line(string label,string[] values,int best,bool head=false)
            {
                var row=Row(table,"tl-kv");row.AddToClassList("market-compare-line");Text(row,label,"tl-kv-label");
                for(int i=0;i<values.Length;i++){var cell=Text(row,values[i],"tl-kv-value");cell.AddToClassList("market-cell");if(head)cell.style.color=ScoutRadarElement.Series[i];else if(i==best)cell.style.color=ScoutRadarElement.Third;}
            }
            int Best(Func<ScoutPlayer,float> f,bool low=false)
            {
                var v=cmp.players.Select(f).ToList();float m=low?v.Min():v.Max();return v.Count(x=>x==m)==1?v.IndexOf(m):-1;
            }
            long Price(ScoutPlayer p){var d=Database.Find(p.id);var l=Career.ListingFor(p.id);return l!=null&&!l.loan&&l.asking>0?l.asking:RecruitmentDesk.EstimatedPrice(p.value,p.age,Career.ContractDaysLeft(d),d?.wage??0);}
            Line("",cmp.players.Select(p=>p.name.Substring(p.name.LastIndexOf(' ')+1)).ToArray(),-1,true);
            Line("Âge",cmp.players.Select(p=>p.age.ToString()).ToArray(),Best(p=>p.age,true));
            Line("Valeur",cmp.players.Select(p=>ScoutFinder.Money(p.value)).ToArray(),-1);
            Line("Prix estimé",cmp.players.Select(p=>p.club==Career.club?"vôtre":ScoutFinder.Money(Price(p))).ToArray(),-1);
            Line("Minutes",cmp.players.Select(p=>p.Minutes.ToString()).ToArray(),-1);
            for(int index=0;index<cmp.axes.Length;index++){
                var a=cmp.axes[index];int at=index;bool share=a.key=="saveShare"||a.key=="cleanSheets";
                string Show(ScoutPlayer p)=>a.key=="saveShare"?Mathf.RoundToInt(p.Get(a.key))+" %":a.key=="cleanSheets"?Mathf.RoundToInt(p.Get(a.key)*100)+" %":a.key=="conceded"?F2(-p.Get(a.key)):F2(p.Get(a.key));
                Line(a.key=="conceded"?"Buts encaissés":a.label,cmp.players.Select((p,i)=>Show(p)+"\nrang "+Mathf.RoundToInt(cmp.ranks[i][at])).ToArray(),Best(p=>p.Get(a.key)));
            }
            Text(table,"En vert : la meilleure valeur de la ligne (l’âge le plus bas, le moins de buts encaissés). xG et xA hors penalty.","dc-help");
            long minutes=0,estimated=0;foreach(var p in cmp.players){minutes+=p.line.minutes;estimated+=p.line.estimatedMinutes;}
            Text(table,estimated==0?"Statistiques mesurées par le moteur de match.":"Part estimée (matchs des autres clubs, calculés à partir du score, du poste, du temps de jeu et des attributs) : "+(minutes==0?0:100*estimated/minutes)+" % des minutes comparées. Prix estimé : règle de mise en vente du jeu ; le club peut demander plus.","dc-help").name="market-compare-source";
        }
        void MarketCompareSheet(int slot,List<ScoutPlayer> players,string group)
        {
            var body=DataSheet(slot==0?"Premier joueur":"Joueur à comparer","market-compare-sheet");
            bool free=slot==0||string.IsNullOrEmpty(group);   // le premier joueur fixe le poste des suivants
            void Set(string id)
            {
                var list=marketCompare.ToList();
                if(id==null){if(slot<list.Count)list.RemoveAt(slot);}
                else if(slot==0&&list.Count>0&&players.First(p=>p.id==id).group!=group)list=new List<string>{id};
                else{list.Remove(id);if(slot<list.Count)list[slot]=id;else list.Add(id);}
                marketCompare=list.ToArray();CloseModal();DataRestart();
            }
            var search=new TextField{name="market-compare-search"};search.textEdition.placeholder="Nom du joueur ou du club";search.AddToClassList("scout-search");body.Add(search);
            if(slot<marketCompare.Length)Button(body,"Retirer ce joueur",()=>Set(null)).name="market-compare-remove";
            if(!free)Text(body,"Seuls les "+ScoutFinder.GroupName(group,true)+" sont proposés : le premier joueur fixe le poste.","dc-help");
            var results=new VisualElement{name="market-compare-results"};body.Add(results);
            void Fill()
            {
                results.Clear();var needle=PlayerListView.Fold(search.value?.Trim()??"");
                var pool=players.Where(p=>p.Minutes>=ScoutFinder.MinSampleMinutes&&(free||p.group==group)&&!marketCompare.Where((x,i)=>i!=slot).Contains(p.id));
                // Sans recherche : les joueurs de votre effectif ; avec : tous les joueurs suivis.
                var hits=(needle.Length<2?pool.Where(p=>p.club==Career.club):pool.Where(p=>PlayerListView.Fold(p.name).Contains(needle)||PlayerListView.Fold(ClubName(p.club)).Contains(needle)))
                    .OrderByDescending(p=>p.Minutes).ThenBy(p=>p.id,StringComparer.Ordinal).Take(12).ToList();
                foreach(var p in hits){var id=p.id;ListItem(results,p.name+" · "+p.age+" ans",ClubName(p.club)+" · "+ScoutFinder.GroupName(p.group,false)+" · "+ScoutFinder.Money(p.value)+" · "+p.Minutes+" min",()=>Set(id),null,null,null,null,"market-compare-hit-"+id);}
                if(hits.Count==0)Text(results,needle.Length<2?"Tapez au moins deux lettres pour chercher dans tous les championnats.":"Aucun joueur avec assez de minutes ne correspond.","muted");
            }
            search.RegisterValueChangedCallback(_=>Fill());Fill();
        }

        // ---- Besoins de l'effectif ----
        void MarketNeeds(VisualElement s)
        {
            var needs=Career.SquadNeeds(Database,marketPool);long budget=Career.TransferBudget;
            static string Reasons(SquadNeed n)
            {
                var r=new List<string>();if(n.thin)r.Add("effectif court");if(n.weak)r.Add("niveau dans le dernier tiers du championnat");if(n.ageing)r.Add("titulaires vieillissants");if(n.expiring>0)r.Add("contrats qui finissent");
                return string.Join(", ",r);
            }
            var alerts=needs.Where(n=>n.priority>0).ToList();
            MarketTitle(s,alerts.Count==0?"Aucune ligne de l’effectif n’est en alerte":"Priorité : les "+ScoutFinder.GroupName(alerts[0].group,true)+" ("+Reasons(alerts[0])+")");
            Text(s,"Budget transferts disponible : "+ScoutFinder.Money(budget)+" (hors salaires). Titulaires : les meilleurs de chaque ligne d’après leur note, autant que de places dans le onze.","dc-help").name="market-budget";
            foreach(var n in needs){
                var card=SectionCard(s,char.ToUpperInvariant(ScoutFinder.GroupName(n.group,true)[0])+ScoutFinder.GroupName(n.group,true).Substring(1)+(n.priority>0?" : "+Reasons(n):" : rien à signaler"),name:"market-need-"+n.group);
                KeyValue(card,"Effectif",n.count+" (minimum conseillé "+n.minimum+")",n.thin?ToneOrange:null);
                if(n.starterAge>0){
                    KeyValue(card,"Âge moyen des titulaires",F1(n.starterAge)+" ans");
                    KeyValue(card,"Titulaires de "+RecruitmentDesk.AgeingAge+" ans ou plus",n.oldStarters+" sur "+Math.Min(n.slots,n.count),n.ageing?ToneOrange:null);
                    KeyValue(card,"Niveau des titulaires dans le championnat",n.rank+(n.rank==1?"er":"e")+" sur "+n.clubs,n.weak?ToneOrange:null);
                    KeyValue(card,"Titulaires en fin de contrat (six mois)",n.expiring.ToString(),n.expiring>0?ToneOrange:null);
                    if(n.starterNote>0)KeyValue(card,"Note de saison des titulaires",F1(n.starterNote));
                }
                if(n.priority==0)continue;
                Text(card,n.freeLeads?"Aucune piste dans le budget : joueurs en fin de contrat (précontrat possible)":n.leads.Count==0?"Aucune piste dans le budget":"Pistes dans le budget","dc-compare-title");
                foreach(var p in n.leads){var id=p.id;
                    ListItem(card,p.name+" · "+p.age+" ans",ClubName(p.club)+" · "+MarketPrice(p)+(p.contractDays>=0&&p.contractDays<=RecruitmentDesk.BargainContractDays?" · contrat : "+Months(p.contractDays):"")+" · "+p.minutes+" min",()=>MarketOpen(id),null,null,"note "+F1(p.adjusted),ToneBlue,"market-lead-"+n.group+"-"+id);}
                if(n.leads.Count==0)Text(card,marketPool.Count==0?"Les pistes apparaissent quand les joueurs ont joué au moins "+PlayerAnalytics.MinMinutesForPercentile+" minutes cette saison.":
                    "Aucun joueur de "+RecruitmentDesk.LeadMaxAge+" ans ou moins d’un championnat de votre niveau"+(n.starterNote>0?" mieux noté que vos titulaires":"")+" n’a un prix estimé sous "+ScoutFinder.Money(budget)+".","muted");
            }
            var help=SectionCard(s,"Lecture",name:"market-needs-help");
            Text(help,"Vieillissant : la moitié des titulaires ou plus a "+RecruitmentDesk.AgeingAge+" ans ou plus ; le jeu baisse la note d’un joueur chaque été après "+RecruitmentDesk.DeclineAfterAge+" ans. Niveau : moyenne des notes des titulaires, comparée à celle des autres clubs du championnat. Pistes : "+RecruitmentDesk.LeadMaxAge+" ans au plus, championnat de votre niveau ("+Mathf.RoundToInt(RecruitmentDesk.CloseLevelRatio*100)+" % au moins), note ajustée supérieure à la note de saison de vos titulaires quand elle est connue, classées par note ajustée.","dc-help");
            MarketSource(help,true);
        }

        // ---- Vente conseillée ----
        void MarketSales(VisualElement s)
        {
            var sales=Career.SaleAdvices(Database);long loss=sales.Sum(a=>a.Loss);
            MarketTitle(s,sales.Count==0?"Aucun joueur ne devrait perdre de valeur d’ici un an":sales.Count==1?sales[0].name+" devrait perdre "+ScoutFinder.Money(sales[0].Loss)+" de prix de vente d’ici un an (estimation)":
                sales.Count+" joueurs devraient perdre "+ScoutFinder.Money(loss)+" de prix de vente d’ici un an (estimation)");
            var card=SectionCard(s,"Quand vendre",name:"market-sales");
            foreach(var a in sales){var id=a.id;
                string label=a.kind=="expire"?"Libre dans "+Months(a.contractDays):a.kind=="sell"?"Vendre avant la baisse":a.kind=="extend"?"Prolonger ou vendre":"Déclin proche";
                string detail=a.kind=="expire"?"Prix estimé aujourd’hui "+ScoutFinder.Money(a.priceNow)+" ; sans prolongation, il part libre à la fin de son contrat.":
                    "Prix estimé aujourd’hui "+ScoutFinder.Money(a.priceNow)+", dans un an "+ScoutFinder.Money(a.priceNext)+" (−"+Mathf.RoundToInt(a.DropShare*100)+" %)."+
                    (a.kind=="extend"?" La baisse vient du contrat ("+Months(a.contractDays)+" restants) : une prolongation l’annule.":a.kind=="sell"?" Cause : "+(a.contractCause?"âge et contrat ("+Months(a.contractDays)+" restants).":"âge."):
                     " Le jeu baisse sa note chaque été après "+RecruitmentDesk.DeclineAfterAge+" ans.");
                ListItem(card,a.name+" · "+a.age+" ans · "+ScoutFinder.GroupName(a.group,false),detail+" "+a.squadRank+(a.squadRank==1?"er":"e")+" joueur de l’effectif par la note.",()=>MarketOpen(id),null,null,label,a.kind=="decline"?ToneBlue:a.kind=="extend"?ToneLime:ToneOrange,"market-sale-"+id);}
            if(sales.Count==0)Text(card,"Aucun joueur n’est à moins de douze mois de la fin de son contrat, n’a "+RecruitmentDesk.DeclineAfterAge+" ans ou plus, ni ne perdrait "+Mathf.RoundToInt(RecruitmentDesk.SaleDropShare*100)+" % de son prix estimé en un an.","muted");
            Text(card,"Prix estimé : règle de mise en vente du jeu (valeur marchande, remise sous 24 mois de contrat et forte sous 12, remise à 29, 31 et 33 ans, salaire lourd). Dans un an : même valeur marchande, un an de plus et un an de contrat en moins. Une offre réelle peut être plus haute ou plus basse. Joueurs prêtés au club exclus.","dc-help").name="market-sales-source";
        }
    }
}
