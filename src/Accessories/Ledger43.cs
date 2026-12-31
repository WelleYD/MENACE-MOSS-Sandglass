using System;
namespace YD.AC43;
public static class Keys { public const string Smoke="accessory.yd_vehicle_cloud_symbol"; }
public record Identity(string Owner,string Instance,string Template,string Scope);
public record Signal(Identity Key,long Sequence,bool Equipped);

// A single serial stream per mission, owner and item. Reuse the Data31 threshold math.
// A request changes neither the last trigger nor the use count until the visual is confirmed.
public sealed class Ledger43 {
    CloudState state;
    int hp;
    bool entering;
    public bool Uncertain {get;private set;}
    public void StopUncertain()=>Uncertain=true;
    // Refresh only the baseline. Carry same-round progress and successful uses across a remount.
    public bool Resume(int round,int value,int max){
        if(entering||round<state.Turn||max!=state.MaximumLife||value<0||value>max)return false;
        hp=value;
        BeginRound(round);
        return true;
    }
    public void BeginRound(int round){
        if(round>state.Turn && !entering)
            state=state with {Turn=round,CumulativeLifeLost=0,AtLastTrigger=0};
    }
    public int Remaining => 3-state.Used;
    public long Accumulated => state.CumulativeLifeLost-state.AtLastTrigger;
    public long Round => state.Turn;
    public Ledger43(Identity key,int round,int initial,int maximum) {
        if(key==null || maximum<1 || initial<0 || initial>maximum || round<1)throw new ArgumentException();
        hp=initial;
        state=new(key,1,0,round,maximum,0,0,BasisAfterTrigger.SinceLastTrigger);
    }
    public string Accept(int round,int value,int max,Func<bool> emit){
        if(Uncertain)return "UNCERTAIN";
        if(entering)return "BUSY";
        if(round<state.Turn || max!=state.MaximumLife || value<0 || value>max)return "STALE";
        if(Remaining==0)return "EMPTY";
        bool nextRound=state.Turn!=round;
        long total=(nextRound?0:state.CumulativeLifeLost)+Math.Max(0,hp-value);
        var proposed=Smoke13.Read(state,new Signal(state.Key,state.Last+1,true),round,max,total);
        if(proposed.Status.StartsWith("HOLD",StringComparison.Ordinal))return proposed.Status;
        hp=value;
        if(!proposed.Request){state=proposed.Next;return proposed.Status;}
        // Retain unspent HP loss on a refused output, never retry the same event.
        var observed=proposed.Next with {Used=state.Used,AtLastTrigger=nextRound?0:state.AtLastTrigger};
        state=observed;
        entering=true;
        try{
            if(!emit())return "NO_EFFECT";
            state=proposed.Next;
            return "COMMITTED";
        }catch {Uncertain=true;throw;}finally { entering=false; }
    }
}
