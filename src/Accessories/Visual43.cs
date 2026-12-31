using System;
using System.Collections.Generic;
using Il2CppMenace.Tactical;
using Il2CppMenace.Tactical.TileEffects;
namespace YD.AC43;

// Reuse AC42 tile identity, edge clipping, foreign ownership and presence checks.
internal sealed class Visual43 {
    internal TileEffectTemplate Template;
    internal void Clear()=>created.Clear();
    sealed class Owned {
        public readonly Ledger43 Owner;
        public readonly Tile Tile;
        public readonly TileEffectHandler Instance;
        public Owned(Link43 owner, Tile tile, TileEffectHandler instance){Owner=owner.Ledger;Tile=tile;Instance=instance;}
    }
    readonly Dictionary<IntPtr,Owned> created=new();
    bool Present(Tile t,TileEffectHandler effect) =>
        effect!=null && effect.Pointer!=IntPtr.Zero && effect.GetTemplate()?.Pointer==Template.Pointer &&
        effect.GetTile()?.Pointer==t.Pointer && t.GetEffect(Template)?.Pointer==effect.Pointer;
    // IG05. One native smoke object per distinct tile, one debit per verified area.
    // GetNextTile's bool clips at map boundaries. Never use a neighbour as the owner's tile.
    static readonly Direction[] Around = {
        Direction.N, Direction.NE, Direction.E, Direction.SE,
        Direction.S, Direction.SW, Direction.W, Direction.NW
    };
    sealed class Cell {
        public readonly Tile Tile;
        public TileEffectHandler Effect;
        public bool Foreign, Refresh;
        public Cell(Tile t){Tile=t;}
    }
    bool Inspect(Cell cell,Link43 owner) {
        var tile=cell.Tile;
        var current=tile.GetEffect(Template);
        if(current!=null){
            if(!Present(tile,current))return false;
            cell.Effect=current;
            cell.Refresh=created.TryGetValue(tile.Pointer,out var prior) &&
                ReferenceEquals(prior.Owner,owner.Ledger) && prior.Tile.Pointer==tile.Pointer &&
                prior.Instance.Pointer==current.Pointer;
            cell.Foreign=!cell.Refresh;
            return true;
        }
        var others=tile.GetEffects();
        if(others!=null)foreach(var other in others){
            if(other==null||other.GetTemplate()==null)return false;
            if(other.GetTemplate().Type==TileEffectType.Smoke){
                if(other.Pointer==IntPtr.Zero||other.GetTile()?.Pointer!=tile.Pointer)return false;
                cell.Effect=other;
                cell.Foreign=true;
                break;
            }
        }
        return true;
    }
    bool Verified(List<Cell> area){
        foreach(var c in area){
            if(!c.Foreign){
                if(!Present(c.Tile,c.Effect))return false;
            } else {
                var tpl=c.Effect.GetTemplate();
                if(tpl==null||tpl.Type!=TileEffectType.Smoke ||
                   c.Effect.GetTile()?.Pointer!=c.Tile.Pointer ||
                   c.Tile.GetEffect(tpl)?.Pointer!=c.Effect.Pointer)return false;
            }
        }
        return true;
    }

    internal bool Emit(Link43 owner, Tile center, int round) {
        bool Ready()=>Template!=null && center!=null && owner.Valid() &&
            TacticalManager.Get().GetRound()==round && owner.Owner.HasTile() &&
            owner.Owner.GetTile()?.Pointer==center.Pointer && center.GetActor()?.Pointer==owner.Owner.Pointer;
        if(!Ready())return false;
        var cells=new List<Cell>(9){new Cell(center)};
        var seen=new HashSet<IntPtr>{center.Pointer};
        foreach(var dir in Around){
            if(center.GetNextTile(dir,out Tile cell)&&cell!=null&&cell.Pointer!=IntPtr.Zero&&seen.Add(cell.Pointer))
                cells.Add(new Cell(cell));
        }
        foreach(var c in cells)if(!Inspect(c,owner))return false;
        bool changed=false;
        bool Reject(){
            if(changed)throw new InvalidOperationException("partial output");
            return false;
        }
        foreach(var c in cells){
            if(c.Foreign)continue;
            if(!Ready())return Reject();
            var t=c.Tile;
            if(c.Refresh){
                if(!Present(t,c.Effect))return Reject();
                changed=true;
                c.Effect.Refresh();
            }else{
                var instance=Template.Create(0f);
                if(instance==null||instance.Pointer==IntPtr.Zero||instance.GetTemplate()?.Pointer!=Template.Pointer||
                    instance.GetTile()!=null||instance.GetDelay()!=0f||!Ready()||!Inspect(c,owner)||c.Effect!=null)return Reject();
                c.Effect=instance;
                changed=true;
                t.AddEffect(instance);
            }
            if(!Present(t,c.Effect))return Reject();
            created[t.Pointer]=new Owned(owner,t,c.Effect);
        }
        if(!changed)return false;
        if(!Ready()||!Verified(cells))return Reject();
        return true;
    }
}
