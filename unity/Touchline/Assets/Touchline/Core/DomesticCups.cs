namespace Touchline.Core
{
    public partial class Career
    {
        public static string DomesticCupName(string country)
        {
            switch(country){case "fra":return "Coupe de France";case "eng":return "FA Cup";case "ger":return "DFB-Pokal";case "esp":return "Copa del Rey";case "ita":return "Coppa Italia";case "ned":return "KNVB Beker";case "por":return "Taça de Portugal";case "sco":return "Scottish Cup";case "bel":return "Coupe de Belgique";case "tur":return "Coupe de Turquie";case "sui":return "Coupe de Suisse";case "aut":return "Coupe d’Autriche";case "swe":return "Svenska Cupen";case "nor":return "NM Cupen";case "pol":return "Puchar Polski";case "den":return "Coupe du Danemark";case "rou":return "Coupe de Roumanie";case "kor":return "Coupe de Corée du Sud";case "ind":return "Super Cup indienne";case "irl":return "FAI Cup";case "gre":return "Coupe de Grèce";case "cze":return "Coupe de Tchéquie";case "cro":return "Coupe de Croatie";case "srb":return "Coupe de Serbie";case "ukr":return "Coupe d’Ukraine";case "isr":return "Coupe d’Israël";case "cyp":return "Coupe de Chypre";case "hun":return "Coupe de Hongrie";case "mar":return "Coupe du Trône";case "alg":return "Coupe d’Algérie";case "tun":return "Coupe de Tunisie";case "egy":return "Coupe d’Égypte";case "qat":return "Coupe de l’Émir";case "par":return "Copa Paraguay";case "bol":return "Copa de Bolivia";case "ven":return "Copa Venezuela";case "tha":return "Coupe de Thaïlande";case "uae":return "Coupe du Président des EAU";default:return "Coupe nationale · "+country;}
        }
    }
}
