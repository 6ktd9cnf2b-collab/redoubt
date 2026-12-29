using Godot;
using Redoubt;

public partial class Main
{
    private enum Confirmation { None, Restart, Discard }
    private Confirmation confirmation;
    internal bool ConfirmingRestart => confirmation==Confirmation.Restart;
    internal bool ConfirmingDiscard => confirmation==Confirmation.Discard;
    private bool ConfirmationOpen => confirmation!=Confirmation.None;
    private bool previouslyPaused;
    private int confirmSelected;
    private int ChoiceCount => ConfirmingRestart && CanRepeatBattle ? 3 : 2;
    private const float RestartPictureHeight=165;
    private Vector2 RestartCenter => (Size+Vector2.Down*RestartPictureHeight)*.5f;
    internal Rect2 ConfirmationButton(int index)
    {
        int width=ChoiceCount==3 ? 182 : 232;
        float left=(index-ChoiceCount*.5f)*(width+16)+8;
        return new(RestartCenter+new Vector2(left,24),new(width,46));
    }

    private void RequestRestart()
    {
        if (Connection!=null || ConfirmationOpen) return;
        if (session.Ended || (Practice || Exercise!=null) && session.DraftCount==0)
        {
            Restart();
            return;
        }
        Ask(Confirmation.Restart);
    }

    private void RequestDiscard()
    {
        if (session.DraftCount==0) EndPlan(false);
        else Ask(Confirmation.Discard);
    }

    private void Ask(Confirmation question)
    {
        previouslyPaused=session.Match.Paused;
        confirmation=question;
        confirmSelected=0;
        session.Match.Paused=true;
        PrepareHelp();
        actions.Hide();
        PausePolicy.Root.Hide();
        hud.QueueRedraw();
    }

    private void Answer(int index)
    {
        bool discard=ConfirmingDiscard;
        confirmation=Confirmation.None;
        if (index==0)
        {
            session.Match.Paused=previouslyPaused;
            if (previouslyPaused && !session.Planning) ShowActions();
        }
        else if (discard) EndPlan(false);
        else Restart(index==2);
        hud.QueueRedraw();
    }

    // Consume every event before GUI focus, F1 and map input can act on it.
    internal bool ConfirmationInput(InputEvent input)
    {
        if (!ConfirmationOpen) return false;
        if (input is InputEventKey { Pressed:true,Echo:false } key)
        {
            switch (key.Keycode)
            {
                case Key.Escape: Answer(0); break;
                case Key.Left: confirmSelected=Mathf.Max(0,confirmSelected-1); break;
                case Key.Right: confirmSelected=Mathf.Min(ChoiceCount-1,confirmSelected+1); break;
                case Key.Tab: confirmSelected=(confirmSelected+(key.ShiftPressed ? ChoiceCount-1 : 1))%ChoiceCount; break;
                case Key.Enter or Key.KpEnter or Key.Space: Answer(confirmSelected); break;
            }
        }
        else if (input is InputEventMouseMotion motion) cursor=motion.Position;
        else if (input is InputEventMouseButton { Pressed:true,ButtonIndex:MouseButton.Left } click)
        {
            for (int i=0;i<ChoiceCount;i++)
                if (ConfirmationButton(i).HasPoint(click.Position)) { Answer(i); break; }
        }
        hud.QueueRedraw();
        return true;
    }

    private void DrawConfirmation()
    {
        var c=RestartCenter;
        DrawReport(new(c-new Vector2(322,104),new(644,208)),RestartPictureHeight);
        Title(ConfirmingDiscard ? "Plan verwerfen?" : "Gefecht neu starten?",c.X,c.Y-51,33,Ivory,true);
        string note=ConfirmingDiscard ? "Der Entwurf entfällt. Das Gefecht läuft mit den bisherigen Aufträgen weiter." :
            CanRepeatBattle ? "Der aktuelle Verlauf geht verloren. „Gleiche Lage“ behält den Startwert." :
            "Spielstand, Aufträge und Auswahlgruppen gehen verloren.";
        Text(note,c.X,c.Y-14,FitTextSize(note,594,17),Muted,true);
        for (int i=0;i<ChoiceCount;i++)
        {
            var button=ConfirmationButton(i);
            string label=i==0 ? "Abbrechen   Esc" : i==2 ? "Gleiche Lage" :
                ConfirmingDiscard ? "Plan verwerfen" : "Neu starten";
            Fill(button,button.HasPoint(cursor) ? Hover : Slate);
            Frame(button,i==confirmSelected ? Brass : Trim,i==confirmSelected ? 3 : 1);
            Text(label,button.GetCenter().X,button.GetCenter().Y+6,17,Ivory,true);
        }
    }
}
