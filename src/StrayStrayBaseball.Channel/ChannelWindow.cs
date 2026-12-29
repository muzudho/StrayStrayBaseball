// Adapted from the user-owned FolderVerse.Channel implementation; see README.md.
namespace StrayStrayBaseball.Channel;
public sealed class ChannelWindow:Form
{
    private readonly ChannelController controller;
    private readonly System.Windows.Forms.Timer timer=new(){Interval=1000};
    private readonly NotifyIcon tray;
    private readonly Icon applicationIcon;
    private readonly Label status=new(){AutoSize=true,MaximumSize=new Size(650,0)};
    private readonly Label version=new(){AutoSize=true};
    private bool quitting;
    private readonly Button retry;
    public ChannelWindow(string? directory=null,bool preview=false)
    {
        controller=new(directory??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StrayStrayBaseball.Channel"));
        applicationIcon=new Icon(Path.Combine(AppContext.BaseDirectory,"app.ico"));
        Icon=applicationIcon;
        Text="ストレイストレイベースボール・チャンネル";ClientSize=new(780,620);MinimumSize=new(740,620);
        Font=new("Yu Gothic UI",11);BackColor=Color.FromArgb(38,26,63);ForeColor=Color.FromArgb(250,236,204);
        var layout=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new(28),AutoScroll=true};Controls.Add(layout);
        layout.Controls.Add(new Label{Text="ストレイストレイベースボール・チャンネル",AutoSize=true,Font=new(Font.FontFamily,21,FontStyle.Bold),Margin=new(0,0,0,12)});
        layout.Controls.Add(new Label{Text="宵待商店街ムーンストレイズを、ずっと応援。",AutoSize=true,Margin=new(0,0,0,18)});
        layout.Controls.Add(version);layout.Controls.Add(status);
        var buttons=new FlowLayoutPanel{AutoSize=true,Margin=new(0,18,0,12)};
        AddButton(buttons,"観戦を開始",()=>{controller.StartWatching();return Task.CompletedTask;});
        AddButton(buttons,"更新を確認",()=>{controller.CheckSoon();return Task.CompletedTask;});
        retry=AddButton(buttons,"失敗した版を再試行",()=>{controller.RetryFailedRelease();return Task.CompletedTask;});
        AddButton(buttons,"自動運転を停止",()=>{controller.StopWatching();return Task.CompletedTask;});layout.Controls.Add(buttons);
        var update=new CheckBox{Text="観戦中に自動更新する（操作中は待つ）",Checked=controller.Settings.AutoUpdate,AutoSize=true};
        update.CheckedChanged+=(_,_)=>{controller.Settings.AutoUpdate=update.Checked;controller.SaveSettings();};layout.Controls.Add(update);
        var pre=new CheckBox{Text="Pre-release も受け取る",Checked=controller.Settings.Prerelease,AutoSize=true};
        pre.CheckedChanged+=(_,_)=>{controller.Settings.Prerelease=pre.Checked;controller.SaveSettings();controller.CheckSoon();};layout.Controls.Add(pre);
        var local=new FlowLayoutPanel{AutoSize=true,Margin=new(0,12,0,6)};
        AddButton(local,"手元の対応版を登録",async()=>{using var choose=new FolderBrowserDialog{Description="channel-protocol.json があるゲームのフォルダー"};if(choose.ShowDialog(this)==DialogResult.OK)await controller.RegisterLocal(choose.SelectedPath);});layout.Controls.Add(local);
        AddButton(local,"セーブをコピーして取り込む",()=>{
            using var choose=new OpenFileDialog{Filter="SSB セーブ|*.json",InitialDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StrayStrayBaseball")};
            if(choose.ShowDialog(this)==DialogResult.OK)controller.ImportSave(choose.FileName);return Task.CompletedTask;
        });
        var setup=new FlowLayoutPanel{AutoSize=true,Margin=new(0,8,0,6)};
        AddButton(setup,"デスクトップにショートカットを作成",()=>{string path=DesktopSetup.CreateShortcut(Environment.ProcessPath!);MessageBox.Show(this,"作成しました。\n"+path,Text);return Task.CompletedTask;});
        AddButton(setup,"トレイに収納する",()=>{HideToTray();return Task.CompletedTask;},tick:false);layout.Controls.Add(setup);
        layout.Controls.Add(new Label{Text="Spaceで観戦を一時停止。F8で連続観戦を切り替え。\nAでプレー追尾、Dで両側のダグアウト。\n［トレイに収納する］または×で通知領域へ。アイコンから戻せます。",AutoSize=true,MaximumSize=new(650,0),Margin=new(0,10,0,0)});
        var menu=new ContextMenuStrip();menu.Items.Add("チャンネルを開く",null,(_,_)=>RestoreWindow());menu.Items.Add("チャンネルを終了",null,(_,_)=>{quitting=true;Close();});
        tray=new(){Icon=applicationIcon,Text="ストレイストレイベースボール・チャンネル",Visible=true,ContextMenuStrip=menu};tray.DoubleClick+=(_,_)=>RestoreWindow();
        FormClosing+=(_,e)=>{if(!quitting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideToTray();}};
        timer.Tick+=async(_,_)=>{await controller.Tick();RefreshStatus();};if(!preview)timer.Start();RefreshStatus();
    }
    private Button AddButton(Control parent,string text,Func<Task> action,bool tick=true)
    {
        var button=new Button{Text=text,AutoSize=true,Padding=new(8),BackColor=Color.FromArgb(229,210,171),ForeColor=Color.FromArgb(20,36,46),FlatStyle=FlatStyle.Flat};
        button.Click+=async(_,_)=>{button.Enabled=false;try{await action();if(tick)await controller.Tick();}catch(Exception e){MessageBox.Show(this,e.Message,Text);}finally{button.Enabled=true;RefreshStatus();}};parent.Controls.Add(button);return button;
    }
    private void RefreshStatus(){retry.Enabled=controller.CanRetryFailed;version.Text="ゲーム版："+controller.Version;var state=controller.Status;status.Text=controller.Message+(state==null?"":$"\n{state.Turn} プレー / {(state.Mode=="watching"?"観戦中":"操作中・一時停止")} / {state.Message}");}
    private void HideToTray(){Hide();ShowInTaskbar=false;}
    private void RestoreWindow(){WindowState=FormWindowState.Normal;ShowInTaskbar=true;Show();Activate();}
    protected override void Dispose(bool disposing){if(disposing){timer.Dispose();tray.Dispose();controller.Dispose();applicationIcon.Dispose();}base.Dispose(disposing);}
}
