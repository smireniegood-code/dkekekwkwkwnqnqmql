using System;

public sealed class ProgressProfile {
    public int chapter=1, coins, endings, achievements, keys, items, events, quality=1;
    public bool mute, sway=true;
    public int[] levels=new int[15];
    public ProgressProfile(){for(int i=0;i<levels.Length;i++) levels[i]=1;}
}

public partial class Match {
    public ProgressProfile profile=new ProgressProfile();
    public int[] hand={-1,-1,-1};
    public int energy;
    public string hint="";
    int previous=-1, targetIndex, awarded;
    static Ability[] cards;
    public static Ability[] Cards => cards ?? (cards=Ability.Build());

    // Keep the random state portable between Mono, IL2CPP and the test runner.
    uint randomState;
    void Seed(int seed){randomState=seed==0?0x9E3779B9u:unchecked((uint)seed);}
    int Next(int limit){
        uint x=randomState;
        x^=x<<13; x^=x>>17; x^=x<<5;
        randomState=x;
        return (int)(((ulong)x*(uint)limit)>>32);
    }

    int Draw(){
        // Finite candidate pool, common cards carry three tickets and legendary cards one.
        int total=0;
        for(int i=0;i<Cards.Length;i++)
            if(Array.IndexOf(hand,i)<0)total+=4-Cards[i].cost;
        int ticket=Next(total);
        for(int i=0;i<Cards.Length;i++)
            if(Array.IndexOf(hand,i)<0 && (ticket-=4-Cards[i].cost)<0)return i;
        throw new InvalidOperationException("Empty deck");
    }
    void DealCards(){
        energy=round==1?3+((profile.events&2)!=0?1:0):Math.Min(6,energy+2);
        previous=-1;
        for(int i=0;i<3;i++)hand[i]=-1;
        for(int i=0;i<3;i++)hand[i]=Draw();
    }

    public int Cost(int slot){
        if(slot<0||slot>=3||hand[slot]<0||hand[slot]>=Cards.Length)return 0;
        int id=hand[slot],level=profile.levels[id];
        return level==3?0:Math.Max(0,Cards[id].cost-level+1);
    }
    public bool Upgrade(int id){
        if(id<0||id>=Cards.Length)return false;
        int level=profile.levels[id];
        if(level>=3||profile.coins<3*level)return false;
        profile.coins-=3*level;
        profile.levels[id]++;
        profile.achievements|=4;
        Save();
        return true;
    }

    int Lowest(){
        int i=v[0]<=v[1]?0:1;
        return v[i]<=v[2]?i:2;
    }
    bool Possible(int id,int i){
        switch(id){
            case 0:case 7:return !known[i];
            case 2:return me>0;
            case 3:return previous>=0 && previous!=3 && previous!=8 && Possible(previous,targetIndex);
            case 4:return me>her;
            case 6:return v[0]>25 || v[1]>25 || v[2]>25;
            case 9:return !known[Lowest()];
            case 10:return v[i]>5;
            case 11:return v[i]<55;
            case 12:return !known[0]||!known[1]||!known[2];
            case 13:return her<99;
            default:return true;
        }
    }
    public bool CanUse(int slot,int target){
        return state==READY&&!paused&&!wheel&&!peek&&slot>=0&&slot<3&&target>=0&&target<3
            &&hand[slot]>=0&&hand[slot]<Cards.Length&&energy>=Cost(slot)&&Possible(hand[slot],target);
    }
    public bool Use(int slot,int target){
        if(!CanUse(slot,target))return false;
        int id=hand[slot];
        energy-=Cost(slot);
        hand[slot]=id==8?Draw():-1;
        if(id==3){id=previous;target=targetIndex;}
        else{previous=id;targetIndex=target;}
        hint=Cards[id].title;
        switch(id){
            case 0:known[target]=true;break;
            case 1:
                int j=(target+1)%3,a=v[target];
                v[target]=v[j];v[j]=a;
                known[target]=known[j];known[j]=true;
                break;
            case 2:me=Math.Max(0,me-15);break;
            case 4:int score=her;her=me;me=score;break;
            case 5:swaps++;break;
            case 6:for(int i=0;i<3;i++) v[i]=Math.Min(25,v[i]);break;
            case 7:hint="№ "+(target+1)+(v[target]<20?" меньше 20":" от 20");energy++;break;
            case 8:energy++;break;
            case 9:known[Lowest()]=true;break;
            case 10:v[target]=Math.Max(5,v[target]-10);break;
            case 11:v[target]=Math.Min(55,v[target]+15);break;
            case 12:for(int i=0;i<3;i++) known[i]=true;break;
            case 13:her=Math.Min(99,her+10);break;
            case 14:energy+=2;looks++;break;
        }
        energy=Math.Min(6,energy);
        Save();
        return true;
    }
    void Finish(){
        profile.coins+=lives==0?4:1;
        profile.endings|=1<<ending;
        profile.achievements|=1;
        if(lives==0)profile.achievements|=2;
        if(profile.endings==31)profile.achievements|=8;
        profile.chapter=profile.endings==0?1:(profile.endings&(profile.endings-1))==0?2:3;
        Save();
    }
}
