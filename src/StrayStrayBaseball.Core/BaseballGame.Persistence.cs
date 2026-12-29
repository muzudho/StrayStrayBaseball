using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StrayStrayBaseball.Persistence;
using StrayStrayBaseball.ChannelLink;
using StrayStrayBaseball.Presentation;

namespace StrayStrayBaseball;

public sealed partial class BaseballGame
{
    public const double TitleWaitSeconds=3, ResultsWaitSeconds=6;
    private bool watchTest;
    private int watchCaptures;
    private bool autoWatching=true,persistenceReady,persistenceBlocked,channelExiting,updatePending;
    private double titleAge,resultsAge,saveAge,heartbeatAge;
    private SaveStore? saves;
    private string? channelSession;
    private string saveMessage="";
    public int ChannelExitCode {get;private set;}
    private bool InspectionMode=>smokeTest||homeRunTest||introTest||resizeTest||levelTourTest||clubTourTest||dugoutTourTest||motionTourTest||rosterTourTest||staffTourTest||leagueTourTest;
    public void ConfigureRuntime(string[] args)
    {
        string? Value(string flag)
        {
            var i=Array.IndexOf(args,flag);
            return i<0?null:i+1<args.Length?args[i+1]:throw new ArgumentException("Missing "+flag);
        }
        watchTest=args.Contains("--watch-test")||args.Contains("--roster-watch-test");
        if(args.Contains("--roster-watch-test"))playerDataVisible=true;
        if(watchTest){IsFixedTimeStep=false;graphics.SynchronizeWithVerticalRetrace=false;}
        channelSession=Value("--channel-session");
        var channelSave=Value("--channel-save");
        if((channelSession is null)!=(channelSave is null) ||
            (channelSession is not null && (!Path.IsPathFullyQualified(channelSession)||!Path.IsPathFullyQualified(channelSave!))))
            throw new ArgumentException("Channel session/save require absolute paths.");
        var save=channelSave??Value("--save-file")??(watchTest?Path.GetFullPath(Path.Combine("artifacts","watch-tests",Guid.NewGuid().ToString("N"),"autosave.json")):null)??Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StrayStrayBaseball","autosave.json");
        if(!InspectionMode)saves=new SaveStore(save);
    }
    private void InitializePersistence()
    {
        if(InspectionMode)return;
        saves??=new SaveStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StrayStrayBaseball","autosave.json"));
        try
        {
            var save=saves.Load();
            if(save is not null)RestoreSession(save);
            persistenceReady=true;
            TrySave();
            WriteChannelStatus("ready","観戦を開始しました。");
        }
        catch(Exception error) when(error is IOException or System.Text.Json.JsonException or ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            persistenceBlocked=true;autoWatching=false;paused=true;playing=false;introActive=false;television=false;
            saveMessage=ui["saveLoadError"];
            LogPersistence(error);
            if(channelSession is not null)
            {
                WriteChannelStatus("resume-failed",saveMessage);
                ChannelExitCode=ChannelProtocol.ResumeFailedExitCode;channelExiting=true;Exit();
            }
        }
    }
    internal SessionSave CaptureSession()=>new(SaveStore.Schema,SaveStore.Product,schedule.CompletedGames,match.Capture(),
        autoWatching,paused,playing,matchStarted,introActive,intro.Age,activePlay is not null,elapsed,
        television,scene.Seconds,scene.Paused,titleAge,resultsAge,centerCamera,scene.UniformCamera,
        scene.ActionCamera,scene.VenueView,scene.DugoutCamera?(scene.AwayDugout?2:1):0,DateTimeOffset.UtcNow,playerDataVisible,playerData.Opponent,playerData.Selected,playerData.Page,schedule.Capture(),playerData.Source,playerData.SelectedReserve,standingsVisible,live?.Capture(),(int)CurrentLowerView,browser.Stadium,1,playerData.SelectedPitcher,playerData.SelectedMember,clubData.ClubId,clubData.Group,clubData.Selected,scene.SupporterCamera,cameraPanel.Focused,cameraDemo);
    private void RestoreSession(SessionSave s)
    {
        SaveStore.Validate(s);schedule.Restore(s.CompletedGames,s.League);match=Match.Restore(s.Match,schedule.Current);
        live=s.Live is null?null:LiveLeague.Restore(schedule,s.Live);browser.Stadium=s.Stadium;browserView=(LowerView)s.BrowserView;
        autoWatching=s.AutoWatching;paused=s.Paused;playing=s.Playing;matchStarted=s.MatchStarted;
        introActive=s.IntroActive;intro.Seek(s.IntroAge);activePlay=s.ActivePlay?match.LastEvent:null;
        elapsed=s.Elapsed;television=s.Television;cameraDemo=s.CameraDemo;cameraDemoMatch=cameraDemo?new Match(7,(live?.Watched.Match??match).Fixture):null;scene.Seek(s.BroadcastSeconds);scene.Paused=s.BroadcastPaused;
        titleAge=s.TitleAge;resultsAge=s.ResultsAge;centerCamera=s.CenterCamera;
        scene.SetFixture(match.Fixture);scene.SetVenueView(s.VenueView);
        scene.UniformCamera=s.UniformCamera;scene.ActionCamera=s.ActionCamera;scene.SupporterCamera=s.SupporterCamera;cameraPanel.Focused=s.CameraFocus;
        scene.DugoutCamera=false;if(s.DugoutView!=0)scene.SetDugoutView(s.DugoutView==1);
        playerDataVisible=s.PlayerDataVisible;playerData.Opponent=s.OpponentData;playerData.Selected=s.SelectedPlayer;playerData.Page=s.RosterViewVersion==0&&s.RosterSource!=2?s.PlayerDataPage switch{1=>3,2=>4,_=>0}:s.PlayerDataPage;playerData.Source=s.RosterSource<0?(s.OpponentData?1:0):s.RosterSource;playerData.SelectedReserve=s.SelectedReserve;standingsVisible=s.StandingsVisible;if(standingsVisible)playerDataVisible=false;
        playerData.SelectedPitcher=s.SelectedPitcher;playerData.SelectedMember=s.RosterViewVersion==0?match.PlayerIndex(playerData.Source==1?!match.Fixture.FocusAtHome:match.Fixture.FocusAtHome,s.SelectedPlayer):s.SelectedMember;
        if(!standingsVisible&&(playerDataVisible||browserView is LowerView.BattingOrder or LowerView.Pitchers)){
            playerDataVisible=true;var section=PlayerDataPanel.RestoredSection(s.BrowserView,playerData.Source,playerData.Page);playerData.SelectSection(section,preserve:true);browserView=section;
        }
        clubData.ClubId=s.ClubDataClub;clubData.Group=s.ClubDataGroup;clubData.Selected=s.ClubDataSelected;
    }
    private bool TrySave()
    {
        if(!persistenceReady||persistenceBlocked||saves is null)return false;
        try{saves.Write(CaptureSession());saveAge=0;saveMessage="";return true;}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException)
        {saveMessage=ui["saveWriteError"];LogPersistence(e);return false;}
    }
    private void LogPersistence(Exception e)
    {
        try
        {
            var dir=Path.GetDirectoryName(saves!.PathName)!;Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir,"save.log"),$"{DateTimeOffset.Now:o} {e}\n");
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    private void BeginOrResumeMatch()
    {
        if(persistenceBlocked)return;
        if(live is not null){playing=true;titleAge=resultsAge=0;return;}
        if(match.Finished || matchStarted&&match.Fixture.Rainout)
        {
            schedule.Complete(match);match=new Match(Random.Shared.Next(),schedule.Current,schedule.StartingLineup(schedule.Current.Home.Id),schedule.StartingLineup(schedule.Current.Away.Id));
            scene.SetFixture(match.Fixture);matchStarted=false;elapsed=0;paused=false;activePlay=null;
        }
        titleAge=0;resultsAge=0;
        if(match.Fixture.Rainout){introActive=false;playing=true;matchStarted=true;}
        else if(!matchStarted){intro.Reset();introActive=true;playing=false;}else playing=true;
        TrySave();
    }
    private void AutomaticAdvance(double elapsedSeconds)
    {
        if(live is not null||InspectionMode||persistenceBlocked||!autoWatching||paused)return;
        if(!playing&&!introActive&&!television)
        {
            titleAge+=elapsedSeconds;
            if(titleAge>=TitleWaitSeconds)BeginOrResumeMatch();
        }
        else if(playing&&(match.Finished||match.Fixture.Rainout)&&activePlay is null&&!television)
        {
            resultsAge+=elapsedSeconds;
            if(resultsAge>=ResultsWaitSeconds)BeginOrResumeMatch();
        }
    }
    private void ServicePersistence(double elapsedSeconds)
    {
        if(InspectionMode||!persistenceReady||channelExiting)return;
        saveAge+=elapsedSeconds;heartbeatAge+=elapsedSeconds;
        if(saveAge>=10)TrySave();
        if(heartbeatAge>=1)
        {
            heartbeatAge=0;
            if(channelSession is not null)
            {
                var command=ChannelProtocol.Read<ChannelCommand>(Path.Combine(channelSession,"command.json"));
                updatePending=command is {Protocol:1,Action:"update",Time:{} time} &&
                    DateTimeOffset.UtcNow-time<TimeSpan.FromSeconds(15) && time-DateTimeOffset.UtcNow<TimeSpan.FromSeconds(5);
                WriteChannelStatus("ready",updatePending?"更新待ち：次のプレーの区切りで保存します。":"観戦中です。");
            }
        }
        var safe=autoWatching&&!paused&&!television&&!introActive&&activePlay is null&&
            ((!playing&&titleAge<TitleWaitSeconds)||(playing&&elapsed<.05));
        if(updatePending&&safe&&TrySave())
        {
            WriteChannelStatus("saved-exit","保存しました。更新のため終了します。");
            ChannelExitCode=ChannelProtocol.UpdateExitCode;channelExiting=true;Exit();
        }
    }
    private void WriteChannelStatus(string state,string message)
    {
        if(channelSession is null)return;
        try
        {
            ChannelProtocol.Write(Path.Combine(channelSession,"status.json"),
                new ChannelStatus(1,Environment.ProcessId,state,autoWatching&&!paused&&(!television||!scene.Paused)?"watching":"manual",
                    match.Capture().PlayNumber,typeof(BaseballGame).Assembly.GetName().Version?.ToString()??"",
                    message,DateTimeOffset.UtcNow));
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    private void DrawTimer(SpriteBatch batch,bool active)
    {
        if(persistenceBlocked)
        {
            batch.Draw(pixel,new Rectangle(55,350,850,45),ink);
            textRenderer.Draw(saveMessage,new Rectangle(65,358,830,28),cream,16);return;
        }
        var progress=0f;string label;
        if(paused || television&&scene.Paused)label=ui["paused"];
        else if(live is not null&&(live.Primary.Done||!live.Primary.Started))label=ui["timerLiveWaiting"];
        else if(introActive)
        {
            var start=intro.Step==IntroStep.Lilifa?0:MatchIntro.CheerSeconds;
            var duration=intro.Step==IntroStep.Lilifa?MatchIntro.CheerSeconds:MatchIntro.Duration-MatchIntro.CheerSeconds;
            progress=(intro.Age-start)/duration;label=ui["timerIntro"];
        }
        else if(television){progress=scene.Seconds/HomeRunFlight.Duration;label=ui["timerBroadcast"];}
        else if(playing&&activePlay is not null)
        {progress=(float)elapsed/PlayMotion.Duration(activePlay);label=ui[activePlay.Change is not null?"timerPitchChange":PlayMotion.IsExchange(activePlay,(float)elapsed)?"timerExchange":"timerPlay"];}
        else if(playing&&(match.Finished||match.Fixture.Rainout))
        {progress=(float)(resultsAge/ResultsWaitSeconds);label=autoWatching?ui.Format("timerNext",Math.Max(0,(int)Math.Ceiling(ResultsWaitSeconds-resultsAge))):ui["finished"];}
        else if(playing){progress=(float)elapsed/PlayMotion.PitchSeconds;label=ui["timerPitch"];}
        else{progress=(float)(titleAge/TitleWaitSeconds);label=autoWatching?ui.Format("timerStart",Math.Max(0,(int)Math.Ceiling(TitleWaitSeconds-titleAge))):ui["watch"];}
        if(!string.IsNullOrEmpty(saveMessage))label=saveMessage;
        else if(updatePending)label=ui["timerUpdate"];
        var compact=active&&CurrentLowerView!=LowerView.Owner;
        var y=compact?515:active?495:405;var x=compact?520:350;var width=compact?425:575;
        batch.Draw(pixel,new Rectangle(x,y,width,16),ink*.85f);
        textRenderer.Draw(label,new Rectangle(x+8,y,width-16,16),cream,10);
        batch.Draw(pixel,new Rectangle(0,534,960,6),ink);
        batch.Draw(pixel,new Rectangle(0,534,(int)(960*Math.Clamp(progress,0,1)),6),new Color(123,239,222));
    }
}
