using System.Text.Json;
namespace StrayStrayBaseball.Persistence;

public sealed record SessionSave(int Schema,string Product,int CompletedGames,MatchState Match,
    bool AutoWatching,bool Paused,bool Playing,bool MatchStarted,bool IntroActive,float IntroAge,
    bool ActivePlay,double Elapsed,bool Television,float BroadcastSeconds,bool BroadcastPaused,
    double TitleAge,double ResultsAge,bool CenterCamera,bool UniformCamera,bool ActionCamera,
    int VenueView,int DugoutView,DateTimeOffset SavedAt,bool PlayerDataVisible=false,bool OpponentData=false,int SelectedPlayer=0,int PlayerDataPage=0,SeasonState? League=null,int RosterSource=-1,int SelectedReserve=0,bool StandingsVisible=false,LiveLeagueSave? Live=null,int BrowserView=0,int Stadium=0,int RosterViewVersion=0,int SelectedPitcher=0,int SelectedMember=0,int ClubDataClub=0,int ClubDataGroup=0,int ClubDataSelected=0,bool SupporterCamera=false,int CameraFocus=0,bool CameraDemo=false);
public sealed class FutureSaveException(string message):IOException(message);
public sealed class SaveStore(string path)
{
    public const int Schema=1;
    public const string Product="StrayStrayBaseball";
    public string PathName {get;}=Path.GetFullPath(path);
    private static readonly JsonSerializerOptions JsonOptions=new(){WriteIndented=true};
    public static SessionSave Parse(string json)
    {
        using(var doc=JsonDocument.Parse(json))
        {
            if(doc.RootElement.GetProperty("Product").GetString()!=Product)throw new InvalidDataException("Not an SSB save.");
            if(doc.RootElement.GetProperty("Schema").GetInt32()>Schema)throw new FutureSaveException("A newer game is required for this save.");
        }
        var s=JsonSerializer.Deserialize<SessionSave>(json)??throw new InvalidDataException("Empty save.");
        Validate(s);return s;
    }
    public static void Validate(SessionSave s)
    {
        if(s.Schema!=Schema || s.Product!=Product || s.CompletedGames is <0 or >1000000 ||
            s.Match is null || !double.IsFinite(s.Elapsed) || s.Elapsed is <0 or >120 ||
            !double.IsFinite(s.TitleAge) || s.TitleAge is <0 or >3600 ||
            !double.IsFinite(s.ResultsAge) || s.ResultsAge is <0 or >3600 ||
            !float.IsFinite(s.IntroAge) || s.IntroAge is <0 or >7 ||
            !float.IsFinite(s.BroadcastSeconds) || s.BroadcastSeconds is <0 or >11.2f ||
            s.RosterViewVersion is <0 or >1 || s.SelectedPitcher<0 || s.SelectedPitcher>=PlayerDirectory.Count || s.SelectedMember<0 || s.SelectedMember>=PlayerDirectory.Count || s.ClubDataClub<0 || s.ClubDataClub>=Clubs.All.Count || s.ClubDataGroup is <0 or >2 || s.ClubDataSelected is <0 or >25 || s.CameraFocus is <0 or >11 || s.BrowserView is <0 or >8 || s.Stadium<0 || s.Stadium>=StadiumDirectory.All.Count || s.VenueView is <0 or >4 || s.DugoutView is <0 or >2 || s.SelectedPlayer is <0 or >8 || s.PlayerDataPage is <0 or >4 || s.RosterSource is <-1 or >2 || s.SelectedReserve is <0 or >6 ||
            (s.ActivePlay && s.Match.LastEvent is null) || (s.IntroActive && s.Playing))
            throw new InvalidDataException("Invalid SSB save.");
        var schedule=new SeriesSchedule();schedule.Restore(s.CompletedGames,s.League);
        Match.Restore(s.Match,schedule.Current);
        if(s.Live is not null)LiveLeague.Restore(schedule,s.Live);
    }
    public SessionSave? Load()
    {
        if(!File.Exists(PathName))return null;
        try{return ReadFile(PathName);}
        catch(FutureSaveException){throw;}
        catch(Exception e) when(e is IOException or JsonException or ArgumentException or InvalidOperationException)
        {
            if(!File.Exists(PathName+".bak"))throw;
            var recovered=ReadFile(PathName+".bak");
            File.Copy(PathName,PathName+".unreadable-"+Guid.NewGuid().ToString("N"));
            return recovered;
        }
    }
    private static SessionSave ReadFile(string file)
    {
        if(new FileInfo(file).Length>1024*1024)throw new InvalidDataException("Save exceeds size limit.");
        return Parse(File.ReadAllText(file));
    }
    public void Write(SessionSave save)
    {
        Validate(save);
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        var temporary=PathName+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                JsonSerializer.Serialize(stream,save,JsonOptions);stream.Flush(true);
            }
            if(File.Exists(PathName))File.Replace(temporary,PathName,PathName+".bak");
            else File.Move(temporary,PathName);
        }
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
}
