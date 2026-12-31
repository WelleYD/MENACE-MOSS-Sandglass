using System;
using System.Collections.Generic;
using Jiangyu.Sdk;
using Il2CppMenace.Items;
using Il2CppMenace.Tools;
using Il2CppMenace.Tactical;
using Il2CppMenace.Tactical.Skills;
using Il2CppMenace.Tactical.Skills.Effects;
using Il2CppMenace.Tactical.TileEffects;
using Tags=Il2CppSystem.Collections.Generic.List<Il2CppMenace.Tags.TagTemplate>;
namespace YD.AC43;

// Retain the native configuration schema, not a second native spending handler.
[JiangyuType("K08Cloud43")]
public sealed partial class CloudTemplate43 : LimitedPassiveUses {
    public override SkillEventHandler Create() => new CloudHandler43 { Capacity=MaxUses, RoundRestore=RestoreUsesPerRound };
}

[JiangyuType("K08CloudRuntime43")]
public sealed partial class CloudHandler43 : SkillEventHandler {
    internal int Capacity;
    internal bool RoundRestore;
    internal int BindingTicket;
    [NonSerialized] internal Link43 Link;
    public override void OnAdded()=>CloudBus43.Connect(this);
    public override void OnMissionStarted()=>CloudBus43.Connect(this);
    public override void OnRoundStart()=>CloudBus43.Connect(this);
    public override void OnRefresh()=>CloudBus43.Connect(this);
    public override void OnRemoved()=>CloudBus43.Disconnect(this);
    public override void OnMissionFinished()=>CloudBus43.Disconnect(this);
    public override bool HasStackCountDisplayed()=>true;
    public override bool IsHidden()=>false;
    public override bool IsEnabled()=>Link==null || Link.Ledger.Remaining>0;
}

// All gameplay state belongs to a bound accessory. The bus only routes the public UI HP notice.
internal sealed class Link43 {
    internal readonly Actor Owner;
    internal readonly Item Item;
    internal readonly Skill Skill;
    internal readonly CloudHandler43 Handler;
    internal readonly string Guid,Id;
    internal readonly IntPtr Manager;
    internal readonly Ledger43 Ledger;
    internal readonly Queue<(int round,int hp,int max,Tile tile)> Pending=new();
    internal bool Scheduled,Closed;
    internal bool Uncertain=>Ledger.Uncertain;
    internal Link43(Actor owner,Item item,Skill skill,CloudHandler43 handler,IntPtr manager,Ledger43 ledger){
        Owner=owner;Item=item;Skill=skill;Handler=handler;Manager=manager;
        Guid=item.GetGuid();Id=owner.ID.ToString();Ledger=ledger;
    }
    internal bool Valid(){
        if(Closed || TacticalManager.Get()?.Pointer!=Manager || Owner.ID.ToString()!=Id ||
           Item.GetGuid()!=Guid || Handler.ParentSkill?.Pointer!=Skill.Pointer ||
           !CloudBus43.Equipped(Owner,Skill,Item))return false;
        return ReferenceEquals(Handler.Link,this);
    }
    internal void Show(){
        Skill.StackCount=Ledger.Remaining;
        var bag=Skill.GetContainer();
        if(bag!=null)bag.UiNeedsUpdate=true;
    }
}

public sealed class CloudBus43 : JiangyuSystem {
    const string SkillId="passive.yd_k08_cloud_quota39", FireId="passive.yd_k08_auto_fire43";
    internal const string VisualId="tile_effect.smoke_grenade";
    static CloudBus43 bus;
    readonly List<IDisposable> hooks=new();
    readonly Dictionary<IntPtr,Link43> bound=new();
    // Retain a detached item's own ledger only until this mission ends. Rebinding cannot refill it.
    readonly Dictionary<(string,string),Ledger43> retained=new();
    readonly Visual43 visual=new();
    IntPtr manager;
    int epoch,thread;
    internal void Note(string msg){try {Context.Log.Info("AC43 "+msg);}catch{}}
    public override void OnInit(){
        bus=this;thread=Environment.CurrentManagedThreadId;
        hooks.Add(Context.Hooks.Subscribe<HitpointsChangedContext>(OnHealth));
        hooks.Add(Context.Hooks.Subscribe<MissionFinishedContext>(_=>Finish()));
    }
    public override void OnTemplatesApplied(){
        foreach(string id in new[]{SkillId,FireId}){
            if(!DataTemplateLoader.TryGet<SkillTemplate>(id,out var skill)||skill==null){Note("MISSING "+id);continue;}
            if(skill.Tags==null)skill.Tags=new Tags();
            Note("TEMPLATE "+id+" visible="+(!skill.IsHidden)+" type="+skill.Type);
        }
        if(DataTemplateLoader.TryGet<TileEffectTemplate>(VisualId,out var t)&&t!=null&&
            t.GetID()==VisualId&&t.Type==TileEffectType.Smoke)visual.Template=t;
        Note("OBSERVE ready="+(visual.Template!=null));
    }
    public override void OnUnload(){
        foreach(var h in hooks)try{h.Dispose();}catch{}
        hooks.Clear();Finish();if(ReferenceEquals(bus,this))bus=null;
    }
    void Finish(){
        foreach(var l in bound.Values){l.Closed=true;l.Pending.Clear();l.Handler.Link=null;}
        bound.Clear();retained.Clear();visual.Clear();manager=IntPtr.Zero;epoch++;
    }
    internal static void Connect(CloudHandler43 handler){
        try{
            var b=bus;
            if(b==null||Environment.CurrentManagedThreadId!=b.thread)return;
            int ticket=++handler.BindingTicket;
            b.Attach(handler);
            var tm=TacticalManager.Get();
            if(handler.Link==null&&tm!=null&&handler.ParentSkill!=null&&handler.Capacity==3&&!handler.RoundRestore)
                b.Context.Coroutines.Start(b.AfterGrant(handler,ticket,tm.Pointer,b.epoch));
        }catch(Exception e){bus?.Note("BIND "+e.GetType().Name);}
    }
    System.Collections.IEnumerator AfterGrant(CloudHandler43 handler,int ticket,IntPtr scope,int expectedEpoch){
        yield return null;
        try{
            if(ReferenceEquals(bus,this)&&epoch==expectedEpoch&&ticket==handler.BindingTicket&&
               handler.Link==null&&TacticalManager.Get()?.Pointer==scope)Attach(handler);
        }catch(Exception e){Note("BIND_DELAYED "+e.GetType().Name);}
    }
    internal static void Disconnect(CloudHandler43 h){
        try{
            h.BindingTicket++;var l=h.Link;if(l==null)return;
            l.Closed=true;l.Pending.Clear();h.Link=null;
            if(bus!=null && bus.bound.TryGetValue(l.Owner.Pointer,out var other)&&ReferenceEquals(l,other))
                bus.bound.Remove(l.Owner.Pointer);
        }catch(Exception e){bus?.Note("DETACH "+e.GetType().Name);}
    }
    internal static bool Equipped(Actor owner,Skill sk,Item item){
        if(item==null||sk==null||sk.IsGarbage()||item.GetTemplate()?.GetID()!=Keys.Smoke||
           sk.GetTemplate()?.GetID()!=SkillId||sk.GetItem()?.Pointer!=item.Pointer||
           sk.GetEntity()?.Pointer!=owner.Pointer)return false;
        var gear=owner.GetItems();var bag=owner.GetSkills();
        if(gear==null||bag==null||gear.GetOwner()?.Pointer!=owner.Pointer||
            bag.GetOwner()?.Pointer!=owner.Pointer||bag.Pointer!=sk.GetContainer()?.Pointer||
            bag.GetSkillByTemplate(sk.GetTemplate().TryCast<SkillTemplate>(),item)?.Pointer!=sk.Pointer)return false;
        var items=gear.GetAllItemsAtSlotCopy(ItemSlot.VehicleAccessory);
        if(items!=null)foreach(var equipped in items)
            if(equipped!=null&&equipped.Pointer==item.Pointer)return true;
        return false;
    }
    void Attach(CloudHandler43 h){
        if(h.Capacity!=3||h.RoundRestore){Note("UNSUPPORTED_QUOTA "+h.Capacity+" "+h.RoundRestore);return;}
        var tm=TacticalManager.Get();if(tm==null||tm.Pointer==IntPtr.Zero)return;
        // Establish the mission generation before either owner can queue a delayed grant.
        if(manager!=tm.Pointer){Finish();manager=tm.Pointer;}
        var sk=h.ParentSkill;var a=sk?.GetEntity()?.TryCast<Actor>();var i=sk?.GetItem();
        if(a==null||i==null||!Equipped(a,sk,i)||string.IsNullOrWhiteSpace(i.GetGuid()))return;
        if(h.Link!=null&&h.Link.Valid()){
            if(h.Link.Pending.Count==0)h.Link.Ledger.BeginRound(tm.GetRound());
            h.Link.Show();return;
        }
        if(h.Link!=null)Disconnect(h);
        if(bound.TryGetValue(a.Pointer,out var other)){
            if(other.Valid())return; // non-stacking, at most one active instance on this actor
            Disconnect(other.Handler);
        }
        int max=a.GetHitpointsMax();if(max<=0)return;
        var key=(a.ID.ToString(),i.GetGuid());
        if(!retained.TryGetValue(key,out var ledger)){
            ledger=new(new Identity(key.Item1,key.Item2,Keys.Smoke,epoch.ToString()),System.Math.Max(1,tm.GetRound()),a.GetHitpoints(),max);
            retained.Add(key,ledger);
        }else if(!ledger.Resume(System.Math.Max(1,tm.GetRound()),a.GetHitpoints(),max)){
            Note("BASELINE_MISMATCH owner="+key.Item1);return;
        }
        var l=new Link43(a,i,sk,h,manager,ledger);
        bound[a.Pointer]=l;h.Link=l;l.Show();
        Note("BOUND owner="+l.Id+" remaining="+ledger.Remaining);
    }
    void OnHealth(HitpointsChangedContext e){
        try{
            if(Environment.CurrentManagedThreadId!=thread || e?.Entity is not Entity a ||
                !bound.TryGetValue(a.Pointer,out var l)||l.Uncertain||!l.Valid())return;
            int round=TacticalManager.Get().GetRound(),max=a.GetHitpointsMax();
            if(round<1||max<1||!float.IsFinite(e.Percent)||e.Percent<0||e.Percent>1||l.Ledger.Remaining<1)return;
            int hp=(int)System.Math.Round(e.Percent*(double)max,MidpointRounding.AwayFromZero);
            if(System.Math.Abs(hp-e.Percent*(double)max)>0.01)hp=a.GetHitpoints();
            var tile=l.Owner.HasTile()?l.Owner.GetTile():null;
            l.Pending.Enqueue((round,hp,max,tile));
            if(l.Scheduled)return;
            l.Scheduled=true;
            try{
                if(Context.Coroutines.Start(Drain(l))!=null)return;
                Note("QUEUE_REJECTED owner="+l.Id);
            }catch(Exception ex){Note("QUEUE_START owner="+l.Id+" "+ex.GetType().Name);}
            l.Scheduled=false;l.Pending.Clear();
        }catch(Exception ex){Note("HP_NOTICE "+ex.GetType().Name);}
    }
    System.Collections.IEnumerator Drain(Link43 l){
        try{
            yield return null;
            while(l.Pending.Count>0&&!l.Closed&&!l.Uncertain){
                var ev=l.Pending.Dequeue();
                try{
                    if(!l.Valid()){Disconnect(l.Handler);break;}
                    var result=l.Ledger.Accept(ev.round,ev.hp,ev.max,()=>visual.Emit(l,ev.tile,ev.round));
                    if(result=="COMMITTED")l.Show();
                    Note(result+" owner="+l.Id+" round="+ev.round+" accumulated="+l.Ledger.Accumulated+" remaining="+l.Ledger.Remaining);
                }catch(Exception ex){
                    l.Ledger.StopUncertain();Note("OUTPUT_UNCERTAIN owner="+l.Id+" "+ex.GetType().Name);
                }
            }
        }finally{l.Scheduled=false;}
    }
}
