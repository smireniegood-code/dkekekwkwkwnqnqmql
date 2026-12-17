using System;
using System.IO;
using static Match;

class Program {
    static void Check(bool ok,string reason) {
        if(!ok) throw new Exception(reason);
    }
    static void Main(){
        float remaining=1;
        for(int i=0;i<=100;i++){
            float t=DrinkSeconds*(i/100f);
            var pose=new DrinkPose(t,false);
            Check(pose.grip>=0&&pose.grip<=1&&!pose.consumed,"glass stays visible");
            Check(pose.remaining<=remaining&&pose.remaining>=0,"glass drains once");
            remaining=pose.remaining;
            if(i==0||i==100)Check(pose.grip==0&&pose.tilt==0,"glass rests on table");
            if(i>=54&&i<=74)Check(pose.grip==1,"grip while drinking");
            if(i==67)Check(pose.tilt==65,"glass tilted toward mouth");
        }
        Check(remaining==0,"empty after drinking");
        Check(!new DrinkPose(DrinkSeconds*.65f,true).consumed&&
              new DrinkPose(DrinkSeconds*.75f,true).consumed,"candy disappears during bite");
        var test=new Match();
        test.start(false);
        test.t=4;test.update();
        test.card(false);test.choose(0);
        Check(test.known[0]&&test.looks==0&&test.state==READY,"peek");
        test.me=29;test.v[0]=35;test.choose(0);
        test.t=2;test.update();
        Check(test.me==64&&test.looks==2&&test.swaps==2,"both thresholds");
        test.go(READY);test.card(true);
        Check(test.round==1&&test.swaps==1&&!test.known[0],"replace");
        test.start(true);test.mark=5;test.card(true);
        test.t=2;test.update();test.t=2;test.update();test.card(true);
        Check(test.passed&&test.spent==1&&test.state==READY,"single pass");
        int clips=0;
        test.play=id=>{if(id==41)clips++;};
        test.go(DRINK);test.ate=true;test.beat=0;
        test.t=.6f;test.update();test.update();
        Check(clips==1,"one voice per event");
        TestCards();TestSave();
        int visited=1, outcomes=0;
        for(int n=0;n<2000;n++){
            var m=new Match{rng=new Random(n)};
            m.profile.chapter=1+n%3;
            m.start(n%2==0,n/2);
            for(int i=0;i<20000&&m.state!=RECAP;i++){
                visited|=1<<m.state;
                if(m.state==READY){
                    if(!m.wheel && n%5==1)for(int slot=0;slot<3;slot++)m.Use(slot,i%3);
                    if(m.wheel)m.card(i%2==0);
                    else{if(m.looks>0){m.card(false);m.choose(1);}m.choose(n%10==3?Array.IndexOf(m.v,Math.Min(m.v[0],Math.Min(m.v[1],m.v[2]))):i%3);}
                }
                m.t+=.1f;m.update();
                Check(m.spent<6&&m.looks>=0&&m.swaps>=0,"state bounds");
            }
            visited|=1<<m.state;
            outcomes|=1<<m.ending;
            Check(m.profile.endings==(1<<m.ending)&&m.profile.coins==(m.lives==0?4:1),"reward once");
            Check(m.state==RECAP&&m.mine*m.lives==0,"match "+n);
        }
        Check(visited==(1<<(RECAP+1))-1,"state coverage "+visited);
        Check(outcomes==31,"missing endings "+outcomes);
        Console.WriteLine("1000 duels + 1000 wheel games, all states and endings, cards and saves passed");
    }
    static Match Ready(){
        var m=new Match();
        m.start(false,31);m.t=4;m.update();
        return m;
    }
    static void TestCards(){
        var m=Ready();
        m.choose(-1);m.choose(3);
        Check(m.state==READY&&!m.Use(-1,0)&&!m.Use(2,3),"indices");
        m.paused=true;m.card(false);m.choose(2);
        Check(!m.peek&&!m.Use(0,0)&&m.state==READY,"paused input");
        m.paused=false;m.choose(2);m.choose(1);
        Check(m.chosen==2&&m.state==LIFT&&!m.Use(0,0),"double tap");
        m.paused=true;m.t=4;m.update();Check(m.state==LIFT,"pause");
        Check(Cards.Length==15,"count");
        for(int id=0;id<15;id++){
            m=Ready();m.energy=6;m.me=40;m.her=10;
            m.hand[0]=id;m.v=new[]{20,10,35};
            if(id==3){m.hand[1]=2;Check(m.Use(1,0),"setup echo");}
            Check(m.Use(0,0),"play "+id);
            Check(id==8?m.hand[0]>=0&&m.hand[0]!=8:!m.Use(0,0),"consume "+id);
            bool[] result={m.known[0],m.known[1]&&m.v[1]==20,m.me==25,m.me==10,m.me==10&&m.her==40,
                m.swaps==1,m.v[2]==25,m.hint.Contains("20"),m.energy==6,m.known[1],
                m.v[0]==10,m.v[0]==35,Array.TrueForAll(m.known,k=>k),m.her==20,m.looks==2};
            Check(result[id],"effect "+id);
        }
        m.profile.coins=12;
        Check(m.Upgrade(3)&&m.Upgrade(3)&&!m.Upgrade(3)&&m.profile.coins==3,"upgrade limit");
        m.profile.events=34;m.start(false,5);
        Check(m.energy==4&&m.swaps==1,"hall perks");
    }
    static void TestSave(){
        string path=Directory.CreateTempSubdirectory("melody-").FullName;
        try{
            var m=new Match();
            Check(!m.Load(path),"new");
            m.start(false,42);m.t=5;m.update();m.choose(1);m.t=.43f;
            m.profile.events=35;m.paused=true;Check(m.Save(),"suspend");
            m.home();m.profile.mute=true;Check(m.Save(),"menu save");
            var b=new Match();
            Check(b.Load(path)&&b.profile.mute&&b.Resume()&&!b.paused&&b.state==LIFT&&b.t==.43f,"resume");
            File.WriteAllText(Path.Combine(path,"melody.sav"),"bad");
            var c=new Match();
            Check(c.Load(path)&&c.Resume()&&c.profile.events==35,"backup");
            Check(c.Save(),"repair");
            for(int i=0;i<10;i++){
                b.t=c.t=6;b.update();c.update();
                Check(b.state==c.state&&b.talk==c.talk&&string.Join(",",b.v)==string.Join(",",c.v)
                    &&string.Join(",",b.hand)==string.Join(",",c.hand),"rng resume");
            }
            c.go(FALL);c.mine=0;c.t=10;c.update();
            Check(!c.CanResume&&c.profile.coins==1,"completed");
            var d=new Match();
            Check(d.Load(path)&&!d.CanResume&&d.profile.chapter==2,"progress");
            using(var stream=new MemoryStream())
            using(var w=new BinaryWriter(stream)){
                foreach(int value in new[]{1,2,6,1,1,1,1,3})w.Write(value);
                for(int i=0;i<15;i++)w.Write(2);
                Check(new SaveManager(path).Write(stream.ToArray()),"write v1");
            }
            Check(d.Load(path)&&d.profile.coins==6&&d.profile.levels[3]==2&&d.profile.sway&&d.Save(),"v1 migration");
        }finally{Directory.Delete(path,true);}
    }
}
