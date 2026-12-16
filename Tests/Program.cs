using System;
using static Match;

class Program {
    static void Check(bool ok,string reason) {
        if(!ok) throw new Exception(reason);
    }
    static void Main(){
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
        test.start(false);test.t=4;test.update();
        test.choose(-1);test.choose(3);Check(test.state==READY,"invalid choices ignored");
        test.paused=true;test.choose(0);test.card(false);Check(test.state==READY&&!test.peek,"paused input ignored");
        test.go(FILL);test.t=10;test.update();Check(test.state==FILL,"paused update ignored");
        test.start(false);test.t=4;test.update();test.me=29;test.v[0]=35;test.choose(0);test.t=2;test.update();
        Check(test.rewardVersion==1&&test.rewardCards==2,"threshold notification");
        test.ate=test.hit=test.mogg=true;test.start(true);
        Check(!test.ate&&!test.hit&&!test.mogg&&!test.paused&&test.rewardVersion==0&&test.rewardCards==0&&test.round==1,"clean restart");
        int clips=0;
        test.play=id=>{if(id==41)clips++;};
        test.go(DRINK);test.ate=true;test.beat=0;
        test.t=.6f;test.update();test.update();
        Check(clips==1,"one voice per event");
        for(int n=0;n<200;n++){
            var m=new Match{rng=new Random(n)};
            m.start(n%2==0);
            for(int i=0;i<20000&&m.state!=RECAP;i++){
                if(m.state==READY){
                    if(m.wheel)m.card(i%2==0);
                    else{if(m.looks>0){m.card(false);m.choose(1);}m.choose(i%3);}
                }
                m.t+=.1f;m.update();
                Check(m.spent<6&&m.looks>=0&&m.swaps>=0,"state bounds");
            }
            Check(m.state==RECAP&&m.mine*m.lives==0,"match "+n);
        }
        Console.WriteLine("200 matches and focused rule tests passed");
    }
}
