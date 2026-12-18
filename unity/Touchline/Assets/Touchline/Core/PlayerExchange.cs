using System;
using System.Linq;

namespace Touchline.Core
{
    // Échange de joueurs : un joueur du club géré est proposé au club vendeur en contrepartie de la cible. L'IA lui reconnaît une part de sa valeur
    // (ExchangeValueShare) à condition qu'il l'intéresse (niveau proche de son effectif, disponible, pas en prêt) ; le reste se paie en argent.
    public partial class Career
    {
        public const float ExchangeValueShare=.85f;
        public const float ExchangeLevelTolerance=8f;     // points sous la moyenne de l'effectif vendeur encore acceptés
        public const int ExchangeMaxUnavailableDays=45;
        public const int ExchangeMaxAge=36,ExchangeMinAge=18;

        // Le joueur proposé intéresse-t-il le club vendeur ?
        public bool ExchangeAcceptable(Database db,PlayerData given,string seller)
        {
            if(given==null||string.IsNullOrEmpty(seller)||given.team!=club||seller==club||seller=="free")return false;
            if(HasActiveLoan(given.id)||PlayingCareerEnded(given)||given.age<ExchangeMinAge||given.age>ExchangeMaxAge||given.unavailableDays>ExchangeMaxUnavailableDays)return false;
            var squad=db.Squad(seller);if(squad.Count==0)return false;
            return given.rating+given.development>=(float)squad.Average(x=>x.rating+x.development)-ExchangeLevelTolerance;
        }
        // Valeur créditée par l'IA pour le joueur échangé (0 si l'échange n'est plus possible).
        public long ExchangeCredit(Database db,TransferOffer o)
        {
            if(o==null||string.IsNullOrEmpty(o.exchange))return 0;
            var given=db.Find(o.exchange);return ExchangeAcceptable(db,given,o.seller)?(long)(given.value*ExchangeValueShare):0;
        }
        void ValidateExchange(Database db,PlayerData target,string exchange,bool renewal,bool loan,bool precontract)
        {
            if(renewal||loan||precontract||target.team=="free")throw new InvalidOperationException("Un échange n’est possible que pour un transfert définitif depuis un autre club.");
            var given=db.Find(exchange);if(given==null||given.team!=club)throw new InvalidOperationException("Le joueur proposé en échange n’appartient pas à votre effectif.");
            if(given.id==target.id)throw new InvalidOperationException("Un joueur ne peut pas être échangé contre lui-même.");
            if(!ExchangeAcceptable(db,given,target.team))throw new InvalidOperationException(given.name+" n’intéresse pas "+(db.clubs.FirstOrDefault(c=>c.id==target.team)?.name??"ce club")+" ou n’est pas disponible.");
        }
        void CompleteExchange(Database db,TransferOffer o)
        {
            if(string.IsNullOrEmpty(o.exchange))return;var given=db.Find(o.exchange);if(given==null||given.team!=club)return;
            SettlePermanentDepartureGrowth(given);given.team=o.seller;var contract=Contract(db,given.id);if(contract!=null)contract.club=o.seller;
            AfterFinancialTermsChange(db,club,o.seller);life.players.RemoveAll(x=>x.id==given.id);SavePlayer(given);lineup=Select(db,club,tactic);
            DeadlineBreaking("deal",given.id,o.seller,"OFFICIEL · "+given.name+" part en échange.");
            Mail("Secrétariat","Échange confirmé",given.name+" rejoint "+(db.clubs.FirstOrDefault(c=>c.id==o.seller)?.name??"son nouveau club")+" dans le cadre de l’échange.",given.id,"transfer");
        }
    }
}
