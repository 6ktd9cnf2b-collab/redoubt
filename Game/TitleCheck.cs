using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;

public partial class Lobby
{
    // Godot can cull the lettering while its children still receive clicks.
    // Sample the first label on the rendered surface, including the paper rotation.
    private async Task CheckTitlePrint(TitleScreen.Motif motif)
    {
        await Drawn();
        var window=GetWindow();
        using var frame=window.GetTexture().GetImage();
        var button=window.GuiGetFocusOwner()!;
        var bounds=window.GetFinalTransform()*button.GetGlobalTransformWithCanvas()*new Rect2(Vector2.Zero,button.Size);
        int inkPixels=0, samples=0;
        for (int y=(int)bounds.Position.Y;y<bounds.End.Y;y+=2)
        for (int x=(int)bounds.Position.X;x<bounds.End.X;x+=2)
        {
            float value=frame.GetPixel(x,y).Luminance;
            // Count antialiased gold strokes too at 1024 × 640.
            if (motif==TitleScreen.Motif.Meldeblock ? value<.45f : value>.5f) inkPixels++;
            samples++;
        }
        Require(inkPixels>samples*.01f,$"Schrift auf {motif} bei {window.Size} fehlt ({inkPixels}/{samples})");
    }

    private async Task CheckTitles()
    {
        try
        {
            await CheckStartSize();
            if (OS.GetCmdlineUserArgs().Contains("--klein")) await TestWindow();
            string? Focus() => GetViewport().GuiGetFocusOwner()?.AccessibilityName;
            void Pick(string name)
            {
                var button=title!.FindChildren("*","TextureButton",owned:false)
                    .Cast<TextureButton>().Single(b=>b.AccessibilityName==name);
                var point=button.GetGlobalTransform()*(button.Size*.5f);
                Hover(point);
                Require(Focus()==name,$"Zeiger auf {name}");
                Click(point);
            }

            foreach (var motif in Enum.GetValues<TitleScreen.Motif>())
            {
                var key=(Key)((int)Key.Key1+(int)motif-1);
                Press(key);
                await Frame();
                Require(title?.Picture==motif && title.Texture!=null && !panel.Visible,$"Startbild {motif}");
                Require(Focus()=="Gefecht","Tastaturfokus beim Öffnen");
                await CheckTitlePrint(motif);
                await Capture($"Startbild-{motif}");
                Press(Key.Right);
                Require(Focus()=="Kampagnen","Weiter mit den Pfeiltasten");
                Press(Key.Enter);
                Require(panel.Visible && campaign && title==null,"Kampagnen per Tastatur");

                Press(key);
                Pick("Üben");
                Require(panel.Visible && practice && !campaign,"Übung per Maus");
                Press(key);
                Pick("1 gegen 1");
                Require(pairing.Visible && link==null && !practice,"Netzwerk ohne Einladung");
                Press(Key.Escape);
                Press(key);
                Pick("Gefecht");
                Require(panel.Visible && !practice && !campaign && start.HasFocus(),"Partie einrichten");
                Press(key);
                Pick("Tasten  F1");
                Press(Key.Key1);
                Require(reference.Visible && title?.Picture==motif,"Hilfe vor Startbild");
                Press(Key.Escape);
                Pick("Ton  F4");
                Require(soundShade.Visible,"Ton vom Startbild aus");
                Press(Key.Escape);
                Pick("Lizenzen");
                await Frame();
                GetChildren().OfType<AcceptDialog>().Single(d=>d.Visible).Hide();
                await Frame();
                Press(Key.Escape);
                Require(title==null && panel.Visible,"Zurück zur Spielauswahl");
                await Frame();
            }
            SetMode(3);
            Choose(1);
            Press(Key.Key1);
            Pick("Gefecht");
            Require(moving && location==1,"Spielweise und Ort bleiben erhalten");
            Press(Key.Key1);
            Press(Key.Key2);
            Press(Key.Key3);
            Require(title?.Picture==TitleScreen.Motif.Karpaten,"Direktvergleich");
            Pick("Steuerung lernen");
            Require(game!=null && introActive && title==null,"Geführten Einstieg starten");
            Press(Key.Key2);
            Require(title==null,"Kein Startbild während der Partie");
            await Frame();
            Return();
            await Frame();
            Press(Key.Key2);
            Pick("Beenden");
            Require(quitDeadline!=0 || !IsFullscreen(GetWindow()),"Vollbild verlassen");
            GD.Print("STARTBILDER OK");
            await ToSignal(GetTree().CreateTimer(4),SceneTreeTimer.SignalName.Timeout);
            throw new Exception("Startbild nach Beenden noch offen");
        }
        catch (Exception error)
        {
            GD.PrintErr(error);
            GetTree().Quit(1);
        }
    }
}
