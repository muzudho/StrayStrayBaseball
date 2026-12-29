namespace StrayStrayBaseball;
public sealed record ScheduledMatch(int Id,int Week,int TimeSlot,int Away,int Home,bool Rainout,bool Processed=false,int AwayRuns=0,int HomeRuns=0,bool NoGame=false);
public sealed record SeasonArchive(int Year,int Phase,int[] Ranking);
public sealed record SeasonState(int Seed,int Year,int Phase,int Slot,int[] Participants,ScheduledMatch[] Games,SeasonArchive[] History,int[][] StartingRosters,int? LegacyIndex=null);
public sealed record Standing(Club Club,bool Participating,int Games,int Wins,int Losses,int Draws,int Rainouts,int RunsFor,int RunsAgainst)
{
    public double Percentage=>Wins+Losses==0?0:(double)Wins/(Wins+Losses);
    public int Difference=>RunsFor-RunsAgainst;
}
internal sealed class ScheduleDice(uint seed)
{
    private uint state=seed==0?1:seed;
    public double Next(){var x=state;x^=x<<13;x^=x>>17;x^=x<<5;state=x;return x/4294967296d;}
}
public static class SeasonRules
{
    public static int Weeks(int phase)=>phase==3?3:10;
    public static int Qualifiers(int phase)=>phase switch{0=>6,1=>4,2=>2,_=>1};
    public static string NameKey(int phase)=>phase switch{0=>"seasonSpring",1=>"seasonSummer",2=>"seasonAutumn",_=>"seasonWinter"};
    public static string TimeKey(int slot)=>slot switch{0=>"timeMorning",1=>"timeNoon",_=>"timeEvening"};
    public static ScheduledMatch[] Build(int seed,int year,int phase,IReadOnlyList<int> participants)
    {
        var dice=new ScheduleDice(unchecked((uint)(seed+year*7919+phase*104729)));
        var pairCounts=new Dictionary<(int,int),int>();var byes=participants.ToDictionary(i=>i,_=>0);var games=new List<ScheduledMatch>();
        for(var week=1;week<=Weeks(phase);week++){
            List<(int Away,int Home)>? repeated=null;
            for(var slot=0;slot<3;slot++){
                List<(int Away,int Home)> pairs=[];
                if(week%4==2&&slot>0&&repeated is not null)pairs=repeated.ToList();
                else{
                    var remaining=participants.OrderBy(_=>dice.Next()).ToList();
                    if(remaining.Count%2==1){var bye=remaining.OrderBy(i=>byes[i]).ThenBy(_=>dice.Next()).First();remaining.Remove(bye);}
                    while(remaining.Count>=2){
                        var a=remaining[0];remaining.RemoveAt(0);
                        double Weight(int b){var key=(Math.Min(a,b),Math.Max(a,b));var d=ClubRegions.Distance(a,b);
                            return 1/(1+d*d)*1/Math.Sqrt(1+pairCounts.GetValueOrDefault(key));}
                        var roll=dice.Next()*remaining.Sum(Weight);var b=remaining[^1];
                        foreach(var candidate in remaining){roll-=Weight(candidate);if(roll<=0){b=candidate;break;}}
                        remaining.Remove(b);pairs.Add((week+slot+a+b)%2==0?(a,b):(b,a));
                    }
                    if(slot==0)repeated=pairs.ToList();
                }
                foreach(var id in participants)if(!pairs.Any(p=>p.Away==id||p.Home==id))byes[id]++;
                foreach(var pair in pairs){
                    var key=(Math.Min(pair.Away,pair.Home),Math.Max(pair.Away,pair.Home));pairCounts[key]=pairCounts.GetValueOrDefault(key)+1;
                    var rain=ClubRegions.Get(pair.Home).Outdoor&&dice.Next()<.11;
                    games.Add(new(games.Count+1,week,slot,pair.Away,pair.Home,rain));
                }
            }
        }
        return games.ToArray();
    }
}
