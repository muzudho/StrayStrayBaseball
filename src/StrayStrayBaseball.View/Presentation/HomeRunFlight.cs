using Microsoft.Xna.Framework;

namespace StrayStrayBaseball.Presentation;

// Scripted replay trajectory, independent of the match's simplified scoring rules.
public static class HomeRunFlight
{
    public const float ContactTime = 1.2f;
    public const float LandingTime = 8.4f;
    public const float Duration = 11.2f;
    public const int LandingRow = 4, LandingColumn = 43;
    public static Vector3 SeatPosition(int row, int column)
    {
        var angle = -.9f + (column + .5f) / 64 * 1.8f;
        var radius = 112 + row * 3.4f + 1.2f;
        return new(MathF.Sin(angle) * radius, 1 + row * 1.2f, -MathF.Cos(angle) * radius);
    }
    public static Vector3 Landing => SeatPosition(LandingRow, LandingColumn) + Vector3.Up * .9f;

    public static Vector3 BallAt(float seconds,float? angle=null,BattedSpin? spin=null){
        var flight=FlightSeconds(seconds,spin);
        var ball=OriginalBallAt(flight);
        if(angle is {} a&&seconds>=ContactTime)ball=Vector3.Transform(ball,Rotation(a));
        if(spin is not null&&seconds>=ContactTime&&flight<=LandingTime){var t=Math.Clamp((flight-ContactTime)/(LandingTime-ContactTime),0,1);ball.Y+=132*t*(1-t)*(SpinRules.Lift(spin)-1);ball+=SpinRules.Bend(angle is {} b?Vector3.Transform(Landing,Rotation(b)):Landing,t,spin);}
        return ball;
    }
    private static Matrix Rotation(float angle)=>Matrix.CreateRotationY(-MathHelper.ToRadians(angle-TimingRules.Bearing(Landing)));
    private static Vector3 OriginalBallAt(float seconds)
    {
        if (seconds < ContactTime)
            return Vector3.Lerp(new(0, 1.8f, -18.4f), new(0, 1.1f, 0), Math.Clamp(seconds / ContactTime, 0, 1));
        var t = Math.Clamp((seconds - ContactTime) / (LandingTime - ContactTime), 0, 1);
        var ball = Vector3.Lerp(new(0, 1.1f, 0), Landing, t);
        ball.Y += 132 * t * (1 - t);
        if (seconds > LandingTime)
        {
            var after = seconds - LandingTime;
            ball.Y += MathF.Abs(MathF.Sin(after * 6)) * MathF.Exp(-after * 2) * 1.2f;
        }
        return ball;
    }

    public static (Vector3 Position, Vector3 Target, float Fov) CameraAt(float seconds,float? angle=null,BattedSpin? spin=null){
        var flight=FlightSeconds(seconds,spin);var camera=OriginalCameraAt(flight);
        if(angle is {} a&&flight>=1.55f){var rotation=Rotation(a);camera=(Vector3.Transform(camera.Position,rotation),Vector3.Transform(camera.Target,rotation),camera.Fov);}
        if(spin is not null&&flight>=1.55f)camera=(camera.Position,camera.Target+BallAt(seconds,angle,spin)-BallAt(flight,angle),camera.Fov);
        return camera;
    }
    public static float SpinLandingTime(BattedSpin? spin)=>ContactTime+(LandingTime-ContactTime)*SpinRules.Hang(spin);
    private static float FlightSeconds(float seconds,BattedSpin? spin)=>seconds<ContactTime?seconds:ContactTime+(seconds-ContactTime)/SpinRules.Hang(spin);
    private static (Vector3 Position, Vector3 Target, float Fov) OriginalCameraAt(float seconds)
    {
        if (seconds < 1.55f) return (new(0, 4.5f, -55), new(0, 1.2f, 0), 28);
        var ball = BallAt(seconds);
        if (seconds < 6.8f)
        {
            var zoom = Math.Clamp((seconds - 1.55f) / 5.25f, 0, 1);
            return (new(-42, 26, 12), ball, MathHelper.Lerp(48, 24, zoom));
        }
        return (Landing + new Vector3(-13, 12, 16), ball, 44);
    }
}
