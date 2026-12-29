namespace StrayStrayBaseball;
public sealed class SeriesSchedule
{
    public const int GamesPerSeries=3;
    public int CompletedGames {get;private set;}
    private int seed=731,year=1,phase,slot;
    private int? legacyIndex;
    private int[] participants=Enumerable.Range(0,Clubs.All.Count).ToArray();
    private ScheduledMatch[] games;
    private readonly List<SeasonArchive> history=[];
    private int[][] starting=Enumerable.Range(0,Clubs.All.Count).Select(_=>Enumerable.Range(0,9).ToArray()).ToArray();
    public SeriesSchedule(){games=SeasonRules.Build(seed,year,phase,participants);}
    public int Year=>year;
    public int Phase=>phase;
    public int Week=>slot/3+1;
    public int TimeSlot=>slot%3;
    public int Weeks=>SeasonRules.Weeks(phase);
    public bool IsLegacy=>legacyIndex is not null;
    public IReadOnlyList<SeasonArchive> History=>history.ToArray();
    public IReadOnlyList<ScheduledMatch> Games=>games.ToArray();
    private ScheduledMatch Selected=>games.Where(g=>(g.Week-1)*3+g.TimeSlot==slot).OrderByDescending(g=>g.Away==0||g.Home==0).ThenBy(g=>g.Id).First();
    public Fixture Current=>legacyIndex is {} old?At(old):FixtureFor(Selected);
    public Fixture FixtureFor(ScheduledMatch g)=>new(Clubs.All[g.Away],Clubs.All[g.Home],g.Week,g.TimeSlot+1,g.Id,year,phase,g.Week,g.TimeSlot,g.Rainout);
    public static Fixture At(int completedGames){
        ArgumentOutOfRangeException.ThrowIfNegative(completedGames);var series=completedGames/3;
        var opponent=Clubs.Opponents[series%3];return series%2==0?new(opponent,Clubs.Moonstrays,series+1,completedGames%3+1):new(Clubs.Moonstrays,opponent,series+1,completedGames%3+1);
    }
    public int[] StartingLineup(int club)=>(int[])starting[club].Clone();
    public bool AssignStarter(int club,int position,int member){
        if(club<0||club>=Clubs.All.Count||position is <0 or >8||member<0||member>=PlayerDirectory.Count)return false;
        if(starting[club].Where((_,i)=>i!=position).Contains(member))return false;
        starting[club][position]=member;return true;
    }
    public SeasonState Capture()=>new(seed,year,phase,slot,(int[])participants.Clone(),games.ToArray(),history.ToArray(),starting.Select(a=>(int[])a.Clone()).ToArray(),legacyIndex);
    public void Restore(int completedGames,SeasonState? state=null){
        if(completedGames is <0 or >1000000)throw new InvalidDataException("Invalid schedule.");CompletedGames=completedGames;
        if(state is null){legacyIndex=completedGames;return;}
        if(state.Year is <1 or >1000000||state.Phase is <0 or >3||state.Slot<0||state.Slot>=SeasonRules.Weeks(state.Phase)*3||
            state.Participants is null||state.Games is null||state.History is null||state.StartingRosters is null||state.StartingRosters.Length!=Clubs.All.Count||
            state.Participants.Length<2||state.Participants.Length>Clubs.All.Count||state.Participants.Distinct().Count()!=state.Participants.Length||
            state.Participants.Any(i=>i<0||i>=Clubs.All.Count)||state.LegacyIndex is <0 or >1000000)throw new InvalidDataException("Invalid tournament.");
        foreach(var order in state.StartingRosters)if(order is null||order.Length!=9||order.Distinct().Count()!=9||order.Any(i=>i<0||i>=PlayerDirectory.Count))throw new InvalidDataException("Invalid starting order.");
        var expected=SeasonRules.Weeks(state.Phase)*3*(state.Participants.Length/2);
        if(state.Games.Length!=expected||state.Games.Select(g=>g.Id).Distinct().Count()!=expected||state.Games.Any(g=>g.Id<1||g.Week<1||g.Week>SeasonRules.Weeks(state.Phase)||g.TimeSlot is <0 or >2||g.Away==g.Home||!state.Participants.Contains(g.Away)||!state.Participants.Contains(g.Home)||g.AwayRuns<0||g.HomeRuns<0||(g.Rainout||g.NoGame)&&(g.AwayRuns!=0||g.HomeRuns!=0)||g.Processed&&(g.Week-1)*3+g.TimeSlot>state.Slot))
            throw new InvalidDataException("Invalid tournament fixtures.");
        for(var i=0;i<SeasonRules.Weeks(state.Phase)*3;i++){
            var round=state.Games.Where(g=>(g.Week-1)*3+g.TimeSlot==i).ToArray();
            if(round.Length!=state.Participants.Length/2||round.SelectMany(g=>new[]{g.Away,g.Home}).Distinct().Count()!=round.Length*2)throw new InvalidDataException("A club has simultaneous matches.");
        }
        if(state.History.Length>8||state.History.Any(h=>h.Year<1||h.Phase is <0 or >3||h.Ranking is null||h.Ranking.Distinct().Count()!=h.Ranking.Length||h.Ranking.Any(i=>i<0||i>=Clubs.All.Count)))throw new InvalidDataException("Invalid tournament history.");
        seed=state.Seed;year=state.Year;phase=state.Phase;slot=state.Slot;participants=(int[])state.Participants.Clone();games=state.Games.ToArray();
        history.Clear();history.AddRange(state.History);starting=state.StartingRosters.Select(a=>(int[])a.Clone()).ToArray();legacyIndex=state.LegacyIndex;
    }
    public IReadOnlyList<Standing> Standings(){
        return Clubs.All.Select(club=>{
            var played=games.Where(g=>g.Processed&&(g.Home==club.Id||g.Away==club.Id)).ToArray();var official=played.Where(g=>!g.Rainout&&!g.NoGame).ToArray();
            int For(ScheduledMatch g)=>g.Home==club.Id?g.HomeRuns:g.AwayRuns;
            int Against(ScheduledMatch g)=>g.Home==club.Id?g.AwayRuns:g.HomeRuns;
            return new Standing(club,participants.Contains(club.Id),official.Length,official.Count(g=>For(g)>Against(g)),official.Count(g=>For(g)<Against(g)),official.Count(g=>For(g)==Against(g)),played.Count(g=>g.Rainout||g.NoGame),official.Sum(For),official.Sum(Against));
        }).OrderByDescending(s=>s.Participating).ThenByDescending(s=>s.Percentage).ThenByDescending(s=>s.Wins).ThenByDescending(s=>s.Difference).ThenByDescending(s=>s.RunsFor).ThenBy(s=>s.Club.Id).ToArray();
    }
    private bool Process(ScheduledMatch game,Match? observed=null){
        var index=Array.FindIndex(games,g=>g.Id==game.Id);if(games[index].Processed)return false;
        var away=0;var home=0;
        if(!game.Rainout){
            var match=observed??new Match(unchecked(seed+year*2971+phase*313+game.Id*7919),FixtureFor(game),StartingLineup(game.Home),StartingLineup(game.Away));
            if(observed is null)for(var i=0;i<1000&&!match.Finished;i++)match.Advance();
            if(!match.Finished)throw new InvalidOperationException("Incomplete match result.");away=match.AwayScore;home=match.HomeScore;
        }
        var noGame=observed?.NoGame==true&&!game.Rainout;
        games[index]=game with{Processed=true,AwayRuns=noGame?0:away,HomeRuns=noGame?0:home,NoGame=noGame};return true;
    }
    public bool Observe(Match match,float progress){
        if(legacyIndex is not null)return false;var selected=Selected;var changed=false;
        var others=games.Where(g=>(g.Week-1)*3+g.TimeSlot==slot&&g.Id!=selected.Id).OrderBy(g=>g.Id).ToArray();
        for(var i=0;i<others.Length;i++)if(others[i].Rainout||progress>=.72f+i*.13f)changed|=Process(others[i]);
        if((match.Finished||selected.Rainout)&&progress>=1)changed|=Process(selected,match);return changed;
    }
    public bool RecordLive(Match match)=>Process(games.Single(g=>g.Id==match.Fixture.EventId),match);
    public bool AdvanceLiveRound(){
        if(IsLegacy)throw new InvalidOperationException("Legacy round is not live.");
        if(slot==Weeks*3-1 && games.Any(g=>!g.Processed))return false;
        CompletedGames++;slot++;
        if(slot<Weeks*3)return true;
        NextSeason();return true;
    }
    private void NextSeason(){
        var ranks=Standings().Where(s=>s.Participating).Select(s=>s.Club.Id).ToArray();history.Add(new(year,phase,ranks));if(history.Count>8)history.RemoveAt(0);
        if(phase==3){year++;phase=0;participants=Enumerable.Range(0,Clubs.All.Count).ToArray();}
        else{participants=ranks.Take(SeasonRules.Qualifiers(phase)).ToArray();phase++;}
        slot=0;games=SeasonRules.Build(seed,year,phase,participants);
    }
    public void Complete(Match match){
        if(match.Fixture!=Current||!Current.Rainout&&!match.Finished)throw new InvalidOperationException("Only the current completed fixture can advance.");
        if(legacyIndex is not null){legacyIndex=null;CompletedGames++;return;}
        Process(Selected,match);
        foreach(var g in games.Where(g=>(g.Week-1)*3+g.TimeSlot==slot).ToArray())Process(g);
        CompletedGames++;slot++;
        if(slot<Weeks*3)return;
        var ranks=Standings().Where(s=>s.Participating).Select(s=>s.Club.Id).ToArray();history.Add(new(year,phase,ranks));if(history.Count>8)history.RemoveAt(0);
        if(phase==3){year++;phase=0;participants=Enumerable.Range(0,Clubs.All.Count).ToArray();}
        else{participants=ranks.Take(SeasonRules.Qualifiers(phase)).ToArray();phase++;}
        slot=0;games=SeasonRules.Build(seed,year,phase,participants);
    }
}
