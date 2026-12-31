using System;
namespace YD.AC43;
public enum BasisAfterTrigger { Unknown=0, SinceLastTrigger=1, WholeTurn=2 }
public record CloudState(Identity Key, long Last, int Used, long Turn, long MaximumLife,
                         long CumulativeLifeLost, long AtLastTrigger, BasisAfterTrigger Policy);
public record CloudResult(CloudState Next,string Status,bool Request=false);
public static class Smoke13
{
    public static CloudResult Read(CloudState s,Signal e,long turn,long maximumLife,long cumulativeLifeLost)
    {
        if(s?.Key==null || e==null || !e.Equipped || s.Key!=e.Key || s.Key.Template!=Keys.Smoke ||
           string.IsNullOrWhiteSpace(s.Key.Owner) || string.IsNullOrWhiteSpace(s.Key.Instance) ||
           string.IsNullOrWhiteSpace(s.Key.Scope))return new(s,"HOLD_OWNER");
        if(s.Used<0 || s.Used>3 || s.Last<s.Used || s.Turn<0 || s.MaximumLife<0 ||
           s.CumulativeLifeLost<0 || s.AtLastTrigger<0 || s.AtLastTrigger>s.CumulativeLifeLost ||
           (s.AtLastTrigger>0 && (s.Used==0 || 5m*s.AtLastTrigger<=s.MaximumLife)) ||
           (s.Turn==0 && (s.Used!=0 || s.Last!=0 || s.MaximumLife!=0 || s.CumulativeLifeLost!=0)) ||
           (s.Turn>0 && (s.Last==0 || s.MaximumLife==0)) ||
           !Enum.IsDefined(typeof(BasisAfterTrigger),s.Policy))return new(s,"HOLD_LEDGER");
        if(e.Sequence<=s.Last)return new(s,"REPLAY");
        bool same=turn==s.Turn;
        if(turn<1 || turn<s.Turn || maximumLife<=0 || cumulativeLifeLost<0 ||
           (same && (s.MaximumLife!=maximumLife || cumulativeLifeLost<s.CumulativeLifeLost)))
            return new(s,"HOLD_METRIC");
        long previous=same?s.CumulativeLifeLost:0;
        long at=same?s.AtLastTrigger:0;
        var next=s with {Last=e.Sequence,Turn=turn,MaximumLife=maximumLife,
                         CumulativeLifeLost=cumulativeLifeLost,AtLastTrigger=at};
        if(s.Used>=3)return new(next,"MISSION_LIMIT");
        if(cumulativeLifeLost==previous)return new(next,"NO_NEW_LIFE_LOSS");
        bool whole=5m*cumulativeLifeLost>maximumLife;
        bool fresh=5m*(cumulativeLifeLost-at)>maximumLife;
        if(whole!=fresh && s.Policy==BasisAfterTrigger.Unknown)
            return new(next,"HOLD_POST_TRIGGER_BASIS");
        bool above=s.Policy==BasisAfterTrigger.WholeTurn?whole:fresh;
        if(!above)return new(next,"BELOW_OR_EQUAL");
        // One request per distinct event. Caller accepts quotas only on confirmed output.
        return new(next with {Used=s.Used+1,AtLastTrigger=cumulativeLifeLost},"REQUEST",true);
    }
}


