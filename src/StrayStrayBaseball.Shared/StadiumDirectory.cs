namespace StrayStrayBaseball;
public sealed record StadiumInfo(int Id,string NameKey,int? HomeClubId,bool HasLights,string DescriptionKey);
public static class StadiumDirectory
{
    public static IReadOnlyList<StadiumInfo> All {get;}=Clubs.All.Select(c=>new StadiumInfo(c.Id,c.GroundKey,c.Id,c.Id is 0 or 4,"stadiumHomeDescription")).Concat(new[]{
        new StadiumInfo(7,"groundRiver",null,false,"stadiumRiverDescription"),
        new StadiumInfo(8,"groundForest",null,false,"stadiumForestDescription"),
        new StadiumInfo(9,"groundSky",null,true,"stadiumSkyDescription")}).ToArray();
}
