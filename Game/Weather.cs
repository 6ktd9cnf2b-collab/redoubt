using Godot;
using Redoubt;

public partial class Main
{
    private readonly ColorRect weatherLayer=new() { MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false };
    private readonly ShaderMaterial sky=new();

    private string WinterConditions => view.Whiteout ? "Schneetreiben" : view.Weather switch
    {
        Conditions.Fog=>"Nebel", Conditions.Rain=>"Regen", _=>"Klare Sicht"
    };

    private float saturation;
    private int weatherTick=-1;
    private Vector4? lastClimate;

    private void SetClimate()
    {
        bool rain=view.Weather==Conditions.Rain && !Location.IsWinter;
        if (weatherTick<0 || view.Tick<weatherTick || view.Tick==0)
            saturation=rain ? 1 : 0;
        else
            saturation=Mathf.MoveToward(saturation,rain ? 1 : 0,
                (view.Tick-weatherTick)/((rain ? 6f : 24f)*Battle.TicksPerSecond));
        weatherTick=view.Tick;
        float mist=Location.IsNimy ? view.Mist : view.Weather==Conditions.Fog ? 1 : 0;
        if (Location.IsNimy)
            landscape.UpdateCanal(view,Mathf.Clamp((float)(elapsed/Session.StepSeconds),0,1));
        float time=(float)(view.Tick*Session.StepSeconds+elapsed);
        var climate=new Vector4(saturation,mist,time,view.Whiteout ? 1 : 0);
        if (lastClimate==climate) return;
        RenderingServer.GlobalShaderParameterSet("front_weather",climate);
        lastClimate=climate;
    }

    private void UpdateWeather()
    {
        SetClimate();
        if (Location.IsNimy && !Stopped && !Tactical && !Inspecting &&
            (view.Bridges[0].OpenFraction is >0 and <1 || view.Bridges[2].OpenFraction is >0 and <1))
            Motion?.Invoke();
        weatherLayer.Visible=view.Weather!=Conditions.Clear && !Tactical && !Inspecting;
        if (!weatherLayer.Visible) return;
        if (!Stopped) Motion?.Invoke();
        weatherLayer.Position=FieldArea.Position;
        weatherLayer.Size=FieldArea.Size;
        sky.SetShaderParameter("rain",view.Weather==Conditions.Rain);
        sky.SetShaderParameter("phase",(float)(view.Tick*Session.StepSeconds+elapsed));
    }

    private void DrawWeather()
    {
        if (view.Weather==Conditions.Clear && view.Forecast==null) return;
        var weather=view.Forecast ?? view.Weather;
        string text=weather switch
        {
            Conditions.Rain=>"Regen",
            Conditions.Fog=>"Nebel",
            _=>"Aufklaren"
        };
        if (view.Forecast!=null) text+=$" in {(view.ChangeIn+3)/4} s";
        if (weather==Conditions.Fog) text+=view.Whiteout && view.Forecast==null ? " · Schneetreiben bis 2 Felder" : " · Bodensicht bis 3 Felder";
        if (weather==Conditions.Rain) text+=" · Offener Boden +0,25 s";
        float width=52+interfaceFont.GetStringSize(text,fontSize:15).X;
        var box=new Rect2(FieldArea.End.X-width-12,Header+8,width,30);
        Fill(box,Ink);
        Frame(box,view.Forecast!=null ? Brass : Muted);
        var at=box.Position+new Vector2(17,15);
        for (int i=-1;i<=1;i++)
        {
            if (weather==Conditions.Fog) Line(at+new Vector2(-8,i*5),at+new Vector2(8,i*5),Ivory,2);
            if (weather==Conditions.Rain) Line(at+new Vector2(3+i*5,-6),at+new Vector2(-2+i*5,6),Mine,2);
        }
        if (weather==Conditions.Clear) canvas.DrawCircle(at,7,Brass);
        Text(text,at.X+17,at.Y+5,15,Ivory);
    }
}
