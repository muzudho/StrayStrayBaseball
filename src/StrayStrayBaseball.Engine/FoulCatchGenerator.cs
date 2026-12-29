using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball;
internal static class FoulCatchGenerator
{
    public static FoulCatchPath? Create(PlayKind kind,int stadium,int number,MatchRandom random){
        // A foul popup before the eventual hit: a wide park gives the defense another out opportunity.
        if(kind is not (PlayKind.Single or PlayKind.Double)||random.NextDouble()>=.13)return null;
        var depth=2+(float)random.NextDouble()*29;var along=48+(float)random.NextDouble()*16;
        if(depth>InfieldParks.Get(stadium).FoulWidth-1)return null;
        var side=number%2==0?1:-1;var target=InfieldParks.Point(side,along,depth);
        return new(target.X,target.Z,side>0?1:2);
    }
}
