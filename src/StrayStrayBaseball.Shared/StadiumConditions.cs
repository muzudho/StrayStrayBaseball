namespace StrayStrayBaseball;
public enum StadiumShape { AccessLimited, BuildingWalls, Hillside, ReusedYard, RiverBank }
public sealed record StadiumCondition(StadiumShape Shape,string ConstraintKey,string BudgetKey,bool Lavish=false);
public static class StadiumConditions
{
    private static readonly StadiumCondition[] Conditions=[
        new(StadiumShape.AccessLimited,"siteAccess","budgetLavish",true),new(StadiumShape.BuildingWalls,"siteBuildings","budgetStands"),
        new(StadiumShape.Hillside,"siteSlope","budgetEarthwork"),new(StadiumShape.ReusedYard,"siteCargo","budgetReuse"),
        new(StadiumShape.Hillside,"siteSlope","budgetEarthwork"),new(StadiumShape.RiverBank,"siteRiver","budgetRiver"),
        new(StadiumShape.Hillside,"siteSlope","budgetEarthwork"),new(StadiumShape.RiverBank,"siteRiver","budgetRiver"),
        new(StadiumShape.AccessLimited,"siteBus","budgetAccess"),new(StadiumShape.BuildingWalls,"siteBuildings","budgetReuse")];
    public static StadiumCondition Get(int stadium)=>Conditions[stadium];
}
