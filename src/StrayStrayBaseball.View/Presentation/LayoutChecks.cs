using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

public static class LayoutChecks
{
    public static void Run()
    {
        var cases = new[] { new Point(1920, 1080), new(1280, 720), new(960, 540), new(1000, 1000), new(2560, 1080), new(720, 1280), new(1001, 777), new(1, 1), new(1, 1000), new(1000, 1), new(3840, 2160) };
        foreach (var size in cases) Check(size.X, size.Y);
        for (var width = 1; width <= 65; width++) for (var height = 1; height <= 65; height++) Check(width, height);
        if (!GameLayout.Fit(0, 1080).IsEmpty || !GameLayout.Fit(1920, 0).IsEmpty || !GameLayout.Fit(-1, 1).IsEmpty)
            throw new InvalidOperationException("Minimized or invalid window sizes must be empty.");
        if (GameLayout.Fit(1920, 1080) != new Rectangle(0, 0, 1920, 1080))
            throw new InvalidOperationException("Full-HD aspect layout changed.");
        if (GameLayout.UpperHalf.Height != GameLayout.LowerHalf.Height || GameLayout.UpperHalf.Bottom != GameLayout.LowerHalf.Top)
            throw new InvalidOperationException("Opening must split vertically in a 1:1 ratio.");
        var field = GameLayout.UpperHalf; var board = GameLayout.Scoreboard; var story = GameLayout.StoryArea;
        if (board.Height * 4 != story.Height || board.Top != field.Bottom || story.Top != board.Bottom || story.Bottom != GameLayout.RenderHeight)
            throw new InvalidOperationException("Lower half must split scoreboard/story in a 1:4 ratio without gaps.");
        if (field.Height != 270 || board.Height != 54 || story.Height != 216 || field.Width != board.Width || board.Width != story.Width)
            throw new InvalidOperationException("Game regions must cover 50/10/40 percent of the 16:9 canvas.");
        var menu=new LowerViewSelector(null!,null!,null!);
        if(!board.Contains(LowerViewSelector.Header)||LowerViewSelector.Popup.Top!=story.Top||!story.Contains(LowerViewSelector.Popup))
            throw new InvalidOperationException("Lower-view selector escaped scoreboard/story regions.");
        foreach(var choice in Enum.GetValues<LowerView>()){
            if(!menu.Click(LowerViewSelector.Header.Center,LowerView.Owner,out var unchanged)||unchanged!=LowerView.Owner||!menu.IsOpen)
                throw new InvalidOperationException("Dropdown did not open without switching the panel.");
            if(!menu.Click(LowerViewSelector.Item(LowerViewSelector.IndexOf(choice)).Center,LowerView.Owner,out var selected)||selected!=choice||menu.IsOpen)
                throw new InvalidOperationException("Dropdown selected the wrong lower panel.");
        }
        menu.Open(LowerView.Players);menu.Move(1);
        if(menu.Confirm()!=LowerView.Standings||menu.IsOpen)throw new InvalidOperationException("Keyboard selection did not commit.");
        menu.Open(LowerView.ClubData);menu.Move(1);
        if(menu.Confirm()!=LowerView.Owner)throw new InvalidOperationException("Dropdown selection did not wrap.");
        menu.Open(LowerView.Players);
        if(!menu.Click(new(20,400),LowerView.Players,out var retained)||retained!=LowerView.Players||menu.IsOpen||menu.Click(new(20,400),LowerView.Players,out _))
            throw new InvalidOperationException("Outside click was not consumed exclusively while open.");
        CameraPanelChecks.Run();
        var intro = new MatchIntro();
        if (intro.Step != IntroStep.Lilifa) throw new InvalidOperationException("Opening must start with Lilifa.");
        intro.Update(4.49f);
        if (intro.Step != IntroStep.Lilifa) throw new InvalidOperationException("Cheer ended early.");
        intro.Update(.02f);
        if (intro.Step != IntroStep.Umpire) throw new InvalidOperationException("Umpire did not follow Lilifa.");
        intro.Update(3);
        if (intro.Step != IntroStep.Finished) throw new InvalidOperationException("Opening did not finish automatically.");
        intro.Reset(); intro.Advance();
        if (intro.Step != IntroStep.Umpire) throw new InvalidOperationException("Manual advance skipped umpire.");
        intro.Advance();
        if (intro.Step != IntroStep.Finished) throw new InvalidOperationException("Manual advance did not finish.");
        Console.WriteLine("Layout PASS: 4236 window sizes, minimized cases, centered 16:9, 50/10/40 field/scoreboard/story regions; automatic/manual intro order, dropdown selection and click consumption.");
    }
    private static void Check(int width, int height)
    {
        var frame = GameLayout.Fit(width, height);
        if (frame.Width < 1 || frame.Height < 1 || frame.X < 0 || frame.Y < 0 || frame.Right > width || frame.Bottom > height)
            throw new InvalidOperationException("Game frame escaped the window.");
        if (Math.Abs(frame.Width * 9L - frame.Height * 16L) > 16 ||
            Math.Abs(frame.Left - (width - frame.Right)) > 1 || Math.Abs(frame.Top - (height - frame.Bottom)) > 1)
            throw new InvalidOperationException("Aspect ratio or centering failed.");
        if (frame.Width != width && frame.Height != height) throw new InvalidOperationException("Game did not use the available area.");
    }
}
