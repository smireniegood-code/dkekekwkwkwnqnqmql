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
        var camp=new Match{rng=new Random(123)};camp.startCampaign();camp.t=4;camp.update();
        Check(camp.campaign&&camp.chapter==1&&camp.cools==1&&camp.state==READY,"campaign initial state");
        camp.me=20;camp.cool();Check(camp.me==10&&camp.cools==0,"cool card");
        camp.coins=3;camp.reroll();Check(camp.coins==0&&camp.state==FILL&&camp.round==1,"paid reroll");
        camp.t=4;camp.update();camp.v[0]=10;camp.choose(0);camp.t=2;camp.update();Check(camp.experience==10&&camp.coins==2&&camp.looks==2,"earn card and coins");
        camp.go(REACT);camp.her=0;camp.opponentDrinks=2;camp.t=2;camp.update();Check(camp.houseRule==1&&camp.state==FILL,"third opponent drink changes rule");
        camp.lose(true);camp.t=6;camp.update();Check(camp.state==EXPLORE&&camp.duelWins==1,"explore after win");
        camp.coins=40;Check(camp.buyCharm(0)&&camp.charms[0]==1&&camp.coins==28,"charm purchase");
        Check(!camp.buyCharm(-1),"invalid charm");camp.returnToTable();Check(camp.state==FILL&&camp.round==1&&camp.charms[0]==1,"return from exploration");
        camp.lose(false);camp.t=6;camp.update();Check(camp.state==EXPLORE&&camp.restRoom&&camp.candles==1&&camp.mine==1,"candle retry");
        string checkpoint=camp.checkpoint();var restored=new Match();Check(restored.restore(checkpoint)&&restored.state==EXPLORE&&restored.restRoom&&restored.charms[0]==1&&restored.candles==1,"checkpoint roundtrip");
        Check(!restored.restore("1,-1,0,0,0,0,0,0,0,0"),"invalid checkpoint");restored.returnToTable();restored.t=4;restored.update();restored.v[0]=10;restored.v[1]=15;restored.v[2]=25;restored.water();restored.lure();restored.choose(0);Check(restored.other==2,"lure selects high glass");restored.t=2;restored.update();Check(restored.me==5&&!restored.waterActive,"dilution");
        for(int n=0;n<100;n++){
            var c=new Match{rng=new Random(n)};c.startCampaign();
            for(int i=0;i<20000&&c.state!=RECAP;i++){
                if(c.state==EXPLORE)c.returnToTable();
                if(c.state==READY){if(c.me>=20)c.cool();c.choose(i%3);}
                c.t+=.1f;c.update();Check(c.coins>=0&&c.chapter>=1&&c.chapter<=3,"campaign bounds");
            }
            Check(c.state==RECAP,"campaign terminates "+n);
        }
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
        Console.WriteLine("300 matches and focused rule tests passed");
    }
}
