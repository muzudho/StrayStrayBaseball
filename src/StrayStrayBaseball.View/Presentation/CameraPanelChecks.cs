using System.Text.Json;
using StrayStrayBaseball.Persistence;
namespace StrayStrayBaseball.Presentation;
public static class CameraPanelChecks
{
    public static void Run(){
        if(LowerViewSelector.IndexOf(LowerView.Camera)!=LowerViewSelector.IndexOf(LowerView.Owner)+1||(int)LowerView.Players!=1||(int)LowerView.ClubData!=5)throw new Exception("Camera menu changed persisted view IDs.");
        var panel=new CameraPanel(null!,null!,null!);
        foreach(var preset in CameraPanel.Presets){var index=(int)preset;
            if(!GameLayout.StoryArea.Contains(CameraPanel.Button(index))||!panel.Click(CameraPanel.Button(index).Center)||panel.TakeRequest()!=preset||panel.TakeRequest() is not null)throw new Exception("Camera button selection did not consume exactly one request.");
            var config=CameraPanel.Configuration(preset);
            var active=(config.Center?1:0)+(config.Uniform?1:0)+(config.Action?1:0)+(config.Venue>0?1:0)+(config.Dugout>0?1:0)+(config.Supporters?1:0)+(config.Broadcast?1:0);
            if(active!=(preset==CameraPreset.Wide?0:1))throw new Exception("Camera preset retained incompatible modes.");
        }
        panel.Focused=0;panel.Move(-1,0);panel.Confirm();if(panel.TakeRequest()!=CameraPreset.HomeRun)throw new Exception("Camera grid did not wrap.");
        var save=SaveChecks.Snapshot(new Match(7)) with{BrowserView=6,SupporterCamera=true,CameraFocus=10};
        var restored=SaveStore.Parse(JsonSerializer.Serialize(save));if(restored.BrowserView!=6||!restored.SupporterCamera||restored.CameraFocus!=10)throw new Exception("Camera state did not restore.");
        Console.WriteLine("Camera panel PASS: Owner/Camera menu order, stable saved IDs, 12 buttons, exclusive modes, keyboard wrapping and saved state.");
    }
}
