using Godot;
using Redoubt;
using System;

internal sealed partial class Troops
{
    private static readonly StringName Gesture="gesture";

    private static Vector4 SampleClip(Vector4[] keys,float fraction)
    {
        float frame=Mathf.Clamp(fraction,0,1)*(keys.Length-1);
        int i=Math.Min((int)frame,keys.Length-2);
        return keys[i].Lerp(keys[i+1],frame-i);
    }

    // Only observed events start an action. No look-ahead to the next
    // order, an unseen gun or the other player's platoon membership.
    private struct SquadAction
    {
        public bool Cover, Advance, Pressure;
        public Cell? Partner;
        public float Watch, Stride, Aid, Retreat, Low, Hurt, Flinch, Signal;
        private int health;
        private float time;

        public readonly bool Active => Flinch>0 || Hurt>0 || Signal>0 || Aid>0 ||
            Low is >0 and <1 || Retreat is >0 and <1 || Stride is >0 and <1 || Watch>0;

        public void Observe(BattleView view,Piece p,bool tick)
        {
            Cover=Advance=false;
            Partner=null;
            Pressure=p.UnderArtilleryFire(view.Tick) || view.Pressure(p).Slowed;
            if (tick)
            {
                if (health>p.Health) Hurt=1;
                health=p.Health;
                foreach (var hit in view.Explosions)
                    if (hit.Born==view.Tick && hit.At.Within(p.Cell,hit.Width))
                    {
                        Flinch=1;
                        break;
                    }
            }
            if (p.Side!=view.Side) { Signal=0; return; }
            bool leader=false;
            if (p.PlatoonNumber is int n)
                foreach (var platoon in view.Platoons)
                    if (platoon.Number==n && platoon.Bound is { } bound)
                    {
                        Cover=bound.Covering.Contains(p.Id);
                        Advance=bound.Moving.Contains(p.Id);
                        leader=platoon.Leader==p.Id && p.Kind==Kind.Infantry;
                        if (leader && tick && bound.Started==view.Tick) Signal=1;
                        break;
                    }
            if (p.Treating!=null || p.Health<p.Stats.Health)
                foreach (var other in view.Own)
                    if (other.ReceivingAid(p,view.Tick) || p.ReceivingAid(other,view.Tick))
                    {
                        Partner=other.Cell;
                        break;
                    }
            if (Flinch>0 || Hurt>0 || p.Withdrawing || Pressure || p.Firing(view.Tick) ||
                !leader || Partner!=null) Signal=0;
        }

        public Posture Blend(Piece p,Posture stance,bool moving,bool firing,float dt)
        {
            bool treat=Partner!=null && !moving && !firing && !p.Withdrawing;
            if (treat && Aid==0) time=0;
            if (treat) time+=dt;
            Aid=Mathf.MoveToward(Aid,treat ? 1 : 0,dt*2.7f);
            Watch=Mathf.MoveToward(Watch,Cover && !moving && !firing ? 1 : 0,dt*4);
            Stride=Mathf.MoveToward(Stride,Advance && moving ? 1 : 0,dt*4);
            Retreat=Mathf.MoveToward(Retreat,p.Withdrawing ? 1 : 0,dt*4);
            Low=Mathf.MoveToward(Low,Pressure ? 1 : 0,dt*4);
            Flinch=Mathf.MoveToward(Flinch,0,dt*2);
            Hurt=Mathf.MoveToward(Hurt,0,dt*1.25f);
            Signal=Mathf.MoveToward(Signal,0,dt*1.35f);
            if (!moving && !firing && p.Preference==Posture.Auto && stance==Posture.Stand &&
                (treat || Cover || Pressure)) return Posture.Kneel;
            return stance;
        }

        // The helper and the wounded man close only the gap between the
        // miniatures. The squad root remains the target and selection point.
        public readonly Vector4 Hands(int index,bool medic,float support)
        {
            if (medic && Aid>0)
            {
                var clip=SampleClip(DrillClips.Dress,time%1);
                clip.W=-Aid;
                return clip;
            }
            if (support>0) return SampleClip(DrillClips.Support,support);
            return index==0 && Signal>0 ? SampleClip(DrillClips.Signal,1-Signal) : default;
        }
    }

    // On the lip, probe the patch beneath the free hand. The offset is
    // limited by arm reach and blended away before the overview.
    private void PlantHand(ref Vector4 hand,Transform3D frame,Vector3 slot,float scale,
        Vector3 rotation,float lean,float zoom,float press)
    {
        if (hand.W<=0 || !camera.IsPositionInFrustum(frame*slot)) return;
        // Same shoulder pivot as Uniform.gdshader. Sample beneath the palm
        // after leaning, turning, and shifting the weight onto the front knee.
        var arm=Basis.FromEuler(rotation);
        var shoulder=new Vector3(-19.52f,44.53f,-.61f).Rotated(Vector3.Right,-lean)+Vector3.Up*FigureMesh.Hip;
        var palm=shoulder+new Vector3(hand.X,hand.Y,hand.Z);
        var probe=frame*(slot+arm*palm*(scale*FigureMesh.Scale));
        float target=hand.Y+3+(landscape.FloorAt(probe)-probe.Y)/(scale*Centimetre*arm.Y.Y);
        float reach=Mathf.Sqrt(67*67-hand.Z*hand.Z-hand.X*hand.X);
        hand.Y=Mathf.Lerp(hand.Y,Mathf.Clamp(target,-reach,reach),press*(1-Mathf.SmoothStep(3,6,zoom)));
    }
}
