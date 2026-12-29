namespace StrayStrayBaseball;
public enum ClubSquad { First, Farm, Staff }
public sealed record ClubMember(string Id,string NameKey,int? Number,string RoleKey,string OccupationKey,
    ClubSquad Squad,int? MatchMember,string PositionKey,string OriginKey,string LanguageKey,string? InterpreterId=null,bool Player=true);
public static class ClubRoster
{
    private static readonly IReadOnlyList<ClubMember>[] Members=Clubs.All.Select(Build).ToArray();
    public static IReadOnlyList<ClubMember> All(Club club)=>Members[club.Id];
    private static IReadOnlyList<ClubMember> Build(Club club){
        var list=new List<ClubMember>();
        for(var i=0;i<PlayerDirectory.Count;i++){
            var person=PlayerDirectory.Get(club,i);
            list.Add(new(person.Id,person.NameKey,person.Number,PlayerDirectory.RoleKey(i),person.OccupationKey,
                i<11?ClubSquad.First:ClubSquad.Staff,i,person.PositionKey,"originLocal","languageCommon"));
        }
        var foreign=club.Id is 0 or 4 or 6;
        for(var i=0;i<9;i++)list.Add(new($"club{club.Id}-farm{i}",$"farm{club.Id}_{i}",21+i,"rolePlayer",Clubs.Player(club,i).OccupationKey,
            ClubSquad.Farm,null,PlayerDirectory.PositionAt(i),foreign&&i==0?"originIslands":"originLocal",foreign&&i==0?"languageIslands":"languageCommon",
            foreign&&i==0?$"club{club.Id}-interpreter":null));
        if(foreign)list.Add(new($"club{club.Id}-interpreter",$"interpreter{club.Id}",null,"roleInterpreter","jobInterpreter",ClubSquad.Staff,null,"posReserve","originLocal","languageBilingual",Player:false));
        return list.AsReadOnly();
    }
}
public sealed record PitchingHistory(int[] Home,int[] Away,bool Complete=true);
