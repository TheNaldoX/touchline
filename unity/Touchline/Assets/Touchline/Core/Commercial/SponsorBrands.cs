using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Marque réelle proposée comme partenaire dans la simulation : NOM en texte simple, secteur, pays.
    // Aucun logo ni visuel. Les montants des offres sont simulés (SponsorMarket), jamais attribués à la marque réelle.
    public sealed class SponsorBrand
    {
        public string name,sector,country;
        public char scope;       // 'M' mondial (tous pays), 'N' national (pays du club), 'R' régional (clubs listés)
        public int level;        // 1 grand budget, 2 moyen, 3 petit
        public string[] clubs;   // portée régionale : identifiants de clubs (ClubData.id)
        public bool IsKitMaker=>sector==SponsorBrands.KitMaker;
    }

    public static class SponsorBrands
    {
        public const string KitMaker="équipementier",Alcohol="alcool",Betting="paris sportifs";
        // Nom|secteur|pays|portée|niveau|clubs
        const string Table=@"
Emirates|aérien|Émirats arabes unis|M|1|
Qatar Airways|aérien|Qatar|M|1|
Etihad Airways|aérien|Émirats arabes unis|M|1|
Turkish Airlines|aérien|Turquie|M|1|
Riyadh Air|aérien|Arabie saoudite|M|1|
Visit Rwanda|tourisme|Rwanda|M|1|
Spotify|technologie|Suède|M|1|
Samsung|technologie|Corée du Sud|M|1|
Qualcomm|technologie|États-Unis|M|1|
Hisense|électronique|Chine|M|1|
Mastercard|paiement|États-Unis|M|1|
Visa|paiement|États-Unis|M|1|
Standard Chartered|banque|Royaume-Uni|M|1|
Expedia|tourisme|États-Unis|M|1|
Revolut|fintech|Royaume-Uni|M|2|
Coinbase|fintech|États-Unis|M|2|
Toyota|automobile|Japon|M|1|
Hyundai|automobile|Corée du Sud|M|2|
Jeep|automobile|États-Unis|M|1|
MSC Croisières|tourisme|Suisse|M|1|
Heineken|alcool|Pays-Bas|M|1|
Coca-Cola|boissons|États-Unis|M|1|
Red Bull|boissons|Autriche|M|1|
Booking.com|tourisme|Pays-Bas|M|2|
Indeed|services|États-Unis|M|2|
Lenovo|technologie|Chine|M|2|
Nike|équipementier|États-Unis|M|1|
Adidas|équipementier|Allemagne|M|1|
Puma|équipementier|Allemagne|M|1|
New Balance|équipementier|États-Unis|M|2|
Castore|équipementier|Royaume-Uni|M|2|
Hummel|équipementier|Danemark|M|2|
Kappa|équipementier|Italie|M|2|
Macron|équipementier|Italie|M|2|
Joma|équipementier|Espagne|M|2|
Umbro|équipementier|Royaume-Uni|M|2|
Mizuno|équipementier|Japon|M|2|
Le Coq Sportif|équipementier|France|M|3|
Kelme|équipementier|Espagne|M|3|
Erreà|équipementier|Italie|M|3|
Jako|équipementier|Allemagne|M|3|
Kipsta|équipementier|France|M|3|
Robey|équipementier|Pays-Bas|M|3|
Stanno|équipementier|Pays-Bas|M|3|
O'Neills|équipementier|Irlande|M|3|
Orange|télécoms|France|N|1|
TotalEnergies|énergie|France|N|1|
BNP Paribas|banque|France|N|1|
Crédit Agricole|banque|France|N|1|
Société Générale|banque|France|N|2|
AXA|assurance|France|N|1|
Renault|automobile|France|N|1|
Peugeot|automobile|France|N|2|
Carrefour|distribution|France|N|2|
Auchan|distribution|France|N|2|
E.Leclerc|distribution|France|N|2|
Intermarché|distribution|France|N|2|
Boulanger|distribution|France|N|2|
Decathlon|distribution|France|N|2|
Groupama|assurance|France|N|2|
Matmut|assurance|France|N|2|
MAIF|assurance|France|N|3|
Winamax|paris sportifs|France|N|2|
Betclic|paris sportifs|France|N|2|
Parions Sport|paris sportifs|France|N|2|
Free|télécoms|France|N|2|
Bouygues Telecom|télécoms|France|N|2|
Air France|aérien|France|N|1|
Engie|énergie|France|N|2|
Veolia|services|France|N|2|
Vinci|BTP|France|N|2|
Accor|tourisme|France|N|1|
Synergie|intérim|France|N|3|
Hexaom|immobilier|France|N|3|
CMA CGM|transport maritime|France|R|1|176
Corsica Linea|transport maritime|France|R|2|176
La Méridionale|transport maritime|France|R|3|176
Caisse d'Épargne CEPAC|banque|France|R|2|176
Onet|services|France|R|3|176
Airbus Helicopters|aéronautique|France|R|2|176
La Provence|médias|France|R|3|176
Airbus|aéronautique|France|R|1|179
APM Monaco|bijouterie|Monaco|R|2|174
Société des Bains de Mer|tourisme|Monaco|R|2|174
Apicil|assurance|France|R|2|167
Boiron|santé|France|R|3|167
Kiabi|distribution|France|R|3|166,175
McCain|alimentaire|France|R|3|175
Samsic|services|France|R|2|169
Crédit Mutuel Arkéa|banque|France|R|2|6997,273,171,169
Breizh Cola|boissons|France|R|3|171,6997,273
Brittany Ferries|transport maritime|France|R|2|6997,273,171,169,3236
Casino|distribution|France|R|2|178
Lactel|alimentaire|France|R|3|3266
Barclays|banque|Angleterre|N|1|
Lloyds Bank|banque|Angleterre|N|2|
Sky|médias|Angleterre|N|1|
BT|télécoms|Angleterre|N|2|
Tesco|distribution|Angleterre|N|2|
Sainsbury's|distribution|Angleterre|N|2|
Rolls-Royce|industrie|Angleterre|N|1|
Deliveroo|services|Angleterre|N|2|
Monzo|fintech|Angleterre|N|2|
Vitality|assurance|Angleterre|N|2|
Betfred|paris sportifs|Angleterre|N|2|
bet365|paris sportifs|Angleterre|N|2|
Victorian Plumbing|distribution|Angleterre|N|3|
Hill Dickinson|services|Angleterre|R|2|368,364
Peel Ports|transport maritime|Angleterre|R|2|368,364
Greggs|alimentaire|Angleterre|R|2|361,366,369
Boots|santé|Angleterre|R|2|393,374
JD Sports|distribution|Angleterre|R|2|382,360
Santander|banque|Espagne|N|1|
BBVA|banque|Espagne|N|1|
CaixaBank|banque|Espagne|N|1|
Iberdrola|énergie|Espagne|N|1|
Repsol|énergie|Espagne|N|1|
Movistar|télécoms|Espagne|N|1|
Mapfre|assurance|Espagne|N|2|
Mahou|alcool|Espagne|N|2|
Estrella Galicia|alcool|Espagne|N|2|
El Corte Inglés|distribution|Espagne|N|2|
Iberia|aérien|Espagne|N|1|
Cupra|automobile|Espagne|N|1|
Kutxabank|banque|Espagne|R|2|93,89,96
Abanca|banque|Espagne|R|2|85,90
Unicaja|banque|Espagne|R|2|99,244,243
Mercadona|distribution|Espagne|R|2|94,1538,102
Pamesa Cerámica|industrie|Espagne|R|3|102,94,1538
Eni|énergie|Italie|N|1|
Enel|énergie|Italie|N|1|
Fiat|automobile|Italie|N|1|
Pirelli|industrie|Italie|N|1|
Intesa Sanpaolo|banque|Italie|N|1|
UniCredit|banque|Italie|N|1|
Generali|assurance|Italie|N|1|
Barilla|alimentaire|Italie|N|2|
Lavazza|alimentaire|Italie|N|2|
Peroni|alcool|Italie|N|2|
TIM|télécoms|Italie|N|2|
Poste Italiane|services|Italie|N|2|
Banco di Sardegna|banque|Italie|R|3|2925
Sorgesana|boissons|Italie|R|3|114
Mapei|BTP|Italie|R|2|3997,110,103
Deutsche Telekom|télécoms|Allemagne|N|1|
Allianz|assurance|Allemagne|N|1|
Volkswagen|automobile|Allemagne|N|1|
Mercedes-Benz|automobile|Allemagne|N|1|
BMW|automobile|Allemagne|N|1|
SAP|technologie|Allemagne|N|1|
Siemens|industrie|Allemagne|N|1|
Bosch|industrie|Allemagne|N|1|
Lufthansa|aérien|Allemagne|N|1|
REWE|distribution|Allemagne|N|2|
Edeka|distribution|Allemagne|N|2|
DHL|logistique|Allemagne|N|1|
Commerzbank|banque|Allemagne|N|2|
Krombacher|alcool|Allemagne|N|2|
Bitburger|alcool|Allemagne|N|2|
Henkel|industrie|Allemagne|N|2|
Sparkasse|banque|Allemagne|N|3|
Evonik|industrie|Allemagne|R|2|124,133
LBBW|banque|Allemagne|R|2|134
EWE|énergie|Allemagne|R|3|137,127
Betano|paris sportifs|Grèce|N|2|
Galp|énergie|Portugal|N|1|
EDP|énergie|Portugal|N|1|
Millennium bcp|banque|Portugal|N|2|
Caixa Geral de Depósitos|banque|Portugal|N|2|
MEO|télécoms|Portugal|N|2|
NOS|télécoms|Portugal|N|2|
TAP Air Portugal|aérien|Portugal|N|2|
Super Bock|alcool|Portugal|N|2|
Sagres|alcool|Portugal|N|2|
Delta Cafés|alimentaire|Portugal|N|3|
Philips|technologie|Pays-Bas|N|1|
ING|banque|Pays-Bas|N|1|
Rabobank|banque|Pays-Bas|N|2|
ABN AMRO|banque|Pays-Bas|N|2|
KPN|télécoms|Pays-Bas|N|2|
Ziggo|télécoms|Pays-Bas|N|2|
Albert Heijn|distribution|Pays-Bas|N|2|
Jumbo|distribution|Pays-Bas|N|3|
KLM|aérien|Pays-Bas|N|1|
Coolblue|distribution|Pays-Bas|N|3|
TOTO|paris sportifs|Pays-Bas|N|3|
Proximus|télécoms|Belgique|N|2|
KBC|banque|Belgique|N|2|
Belfius|banque|Belgique|N|2|
Jupiler|alcool|Belgique|N|2|
Türk Telekom|télécoms|Turquie|N|2|
Garanti BBVA|banque|Turquie|N|2|
Beko|électronique|Turquie|N|2|
William Hill|paris sportifs|Écosse|N|2|
Tennent's|alcool|Écosse|N|3|
AT&T|télécoms|États-Unis|N|1|
Verizon|télécoms|États-Unis|N|1|
Bank of America|banque|États-Unis|N|1|
Itaú|banque|Brésil|N|2|
Nubank|fintech|Brésil|N|2|
Brahma|alcool|Brésil|N|2|
YPF|énergie|Argentine|N|2|
Mercado Libre|e-commerce|Argentine|N|2|
Quilmes|alcool|Argentine|N|3|
Saudia|aérien|Arabie saoudite|N|1|
STC|télécoms|Arabie saoudite|N|1|
Roshn|immobilier|Arabie saoudite|N|1|
Mitsubishi|industrie|Japon|N|1|
Rakuten|e-commerce|Japon|N|1|
Hyundai Card|banque|Corée du Sud|N|2|
";
        static SponsorBrand[] all;
        public static IReadOnlyList<SponsorBrand> All=>all??=Parse();
        static SponsorBrand[] Parse()=>Table.Split('\n').Select(l=>l.Trim()).Where(l=>l.Length>0).Select(l=>{var f=l.Split('|');
            return new SponsorBrand{name=f[0],sector=f[1],country=f[2],scope=f[3][0],level=int.Parse(f[4]),clubs=f.Length>5&&f[5].Length>0?f[5].Split(','):Array.Empty<string>()};}).ToArray();
        public static SponsorBrand Find(string name)=>All.FirstOrDefault(b=>string.Equals(b.name,name,StringComparison.OrdinalIgnoreCase));

        // Un club de taille clubLevel (1 grand, 2 moyen, 3 petit) peut-il recevoir une offre de cette marque pour cet emplacement ?
        // Règles réelles reprises : loi Évin (pas d'alcool pour un club français) ; Premier League : pas de paris sportifs sur la face du maillot depuis 2026-27.
        public static bool Eligible(SponsorBrand b,string slot,ClubData club,int clubLevel)
        {
            if(b==null||club==null)return false;
            if((slot==SponsorSlots.Kit)!=b.IsKitMaker)return false;
            if(b.sector==Alcohol&&club.country=="France")return false;
            if(b.sector==Betting&&slot==SponsorSlots.Shirt&&club.league=="eng.1")return false;
            switch(b.scope){
                case 'R':return b.clubs.Contains(club.id);
                case 'N':if(b.country!=club.country)return false;break;
                default:if(!b.IsKitMaker&&clubLevel>2)return false;break;
            }
            if(slot==SponsorSlots.Naming&&b.level==3&&clubLevel<3)return false;
            return Math.Abs(b.level-clubLevel)<=1;
        }
    }
}
