using System;
public class Match {
 public Random rng=new Random();
 public Action<int> play=delegate{};
 public bool paused,wheel,peek,secret,ate,mel,passed,hit,mogg;
 public int[] v=new int[3], lastLine=new int[12];
 public bool[] known=new bool[3];
 public int state,round,lives,mine,me,her,looks,swaps,chosen,other,spent,mark,remaining,ending,beat;
 public string talk="";
 public float t;
 public int rewardVersion, rewardCards;
 public bool campaign;
 public int[] charms=new int[3];
 public int candles, duelWins;
 public int lures, waters;
 public bool lureActive, waterActive;
 public string lastReward="";
 public string checkpoint(){if(!campaign||state!=EXPLORE)return "";return string.Join(",",new[]{1,lives,candles,coins,experience,charms[0],charms[1],charms[2],restRoom?1:0,secret?1:0});}
 public bool restore(string data){
   if(string.IsNullOrEmpty(data))return false;
   var parts=data.Split(',');if(parts.Length!=10)return false;
   var a=new int[10];for(int i=0;i<a.Length;i++)if(!int.TryParse(parts[i],out a[i])||a[i]<0)return false;
   if(a[0]!=1||a[1]<1||a[1]>9||a[2]>2||a[3]>1000000||a[4]>1000000||a[5]>3||a[6]>3||a[7]>3||a[8]>1||a[9]>1)return false;
   startCampaign();lives=a[1];duelWins=9-lives;candles=a[2];coins=a[3];experience=a[4];for(int i=0;i<3;i++)charms[i]=a[5+i];secret=a[9]!=0;explore(a[8]!=0);return true;
 }
 public void lure(){if(campaign&&state==READY&&!paused&&lures>0&&!lureActive){lures--;lureActive=true;talk="Приманка: Мелодия выберет более крепкую из оставшихся рюмок.";}}
 public void water(){if(campaign&&state==READY&&!paused&&waters>0&&!waterActive){waters--;waterActive=true;talk="Разбавление: следующая рюмка на 5 очков слабее.";}}
 public string explorationText="";
 public bool restRoom;
 public const int EXPLORE=14;
 public bool finished => state>=END&&state<=RECAP;
 public int charmCost(int i)=>i>=0&&i<3?12+8*charms[i]:int.MaxValue;
 public bool buyCharm(int i){if(state!=EXPLORE||paused||i<0||i>=3||charms[i]>=3||coins<charmCost(i))return false;coins-=charmCost(i);charms[i]++;explorationText="Талисман улучшен до уровня "+charms[i]+".";return true;}
 public void returnToTable(){if(state!=EXPLORE||paused)return;round=0;reset();}
 void explore(bool lost){restRoom=lost;explorationText=lost?"Осталась свеча. Соберись и вернись за стол.":"Дуэль выиграна. Найди талисманы или возвращайся к Мелодии.";play(-1);go(EXPLORE);}
 public int coins, cools, opponentDrinks, houseRule, experience;
 public int chapter => 1+Math.Min(2,(9-lives)/3);
 public int playerLimit => campaign?55+Math.Min(35,experience/15)+charms[0]*5:100;
 public int opponentLimit => campaign?35+chapter*10:100;
 public string ruleName => houseRule==1?"Крепкий налив":houseRule==2?"Туман":houseRule==3?"Щедрый стол":houseRule==4?"Двойные монеты":houseRule==5?"Крепкий характер":houseRule==6?"Лёгкий вечер":"Обычный налив";
 public void startCampaign(){start(false);campaign=true;cools=1;lures=1;waters=1;deal(true);}
 public void cool(){if(campaign&&state==READY&&!paused&&cools>0&&me>=10){cools--;int reduction=10+charms[1]*5;me=Math.Max(0,me-reduction);talk="Передышка: −"+reduction+" очков.";}}
 public void reroll(){if(campaign&&state==READY&&!paused&&coins>=3){coins-=3;deal(true);}}
 void earn(int value){if(!campaign)return;experience+=value;coins+=(1+value/10+charms[2])*(houseRule==4?2:1);if(value<=10){looks=Math.Min(5,looks+1);lastReward="Взгляд";}else if(value<=15){waters=Math.Min(5,waters+1);lastReward="Разбавление";}else if(value<=20){swaps=Math.Min(5,swaps+1);lastReward="Замена";}else if(value<=25){lures=Math.Min(5,lures+1);lastReward="Приманка";}else{cools=Math.Min(5,cools+1);lastReward="Передышка";}rewardVersion++;}
 void advanceRule(){if(!campaign)return;opponentDrinks++;if(opponentDrinks%3==0)houseRule=1+(houseRule%6);}

 public Match(){for(int i=0;i<lastLine.Length;i++)lastLine[i]=-1;}
 public const int MENU=0,FILL=1,READY=2,LIFT=3,PICK=4,DRINK=5,REACT=6,VISIT=7,FALL=8,SPIN=9,RESULT=10,END=11,CREDITS=12,RECAP=13;

string[] phrases = {"Ну что, сыграем?", "Ещё по одной?", "Теперь я!", "Ох, крепкая!", "Как водичка!", "Ой! Одним меньше.", "Кому выпадет метка?", "Пусто!", "Смотри внимательно.", "До встречи в полночь!", "Я так ждала тебя!", "Весь вечер только для нас.", "Не спеши. Я рядом.", "Ну, какую выберешь?", "Дай-ка угадаю…", "А теперь моя очередь!", "Ой, даже щёки горят!", "Ух! Вот это да!", "А мне понравилось.", "Сладко, как сироп.", "Ай, не повезло!", "Звёздочка моя…", "Посмотрим, кто счастливчик.", "Слышишь, как сердце стучит?", "Пронесло!", "Ничего! Ещё разок?", "Не отводи глаз.", "Доверься мне.", "Подглядываешь?", "Хитро придумано!", "Ладно, начнём сначала.", "Снова меняем?", "Ты ведь вернёшься завтра?", "Кажется, я немного устала…", "А теперь твоя смена!", "Забирай свой билет домой.", "А я тебе оставила леденец!", "Ты сегодня со мной, правда?", "До завтра, солнышко.", "Я буду ждать тебя здесь."} ;
int[][] choices = {new int[]{0, 10, 11, 37}, new int[]{1, 12, 13}, new int[]{2, 14, 15}, new int[]{3, 16, 17}, new int[]{4, 18, 19}, new int[]{5, 20, 21}, new int[]{6, 22, 23}, new int[]{7, 24, 25}, new int[]{8, 26, 27}, new int[]{9, 38, 39}, new int[]{28, 29}, new int[]{30, 31}} ;

public string[][] sceneLines = {new string[]{"Мелодия закрывает бар. На стойке осталась одна рюмка.", "На дне проступают два слова. «До завтра»."}, new string[]{"Мелодия засыпает, уронив голову на руки.", "Из-под ладони выкатывается жетон. За дверью светает."}, new string[]{"Последняя звезда гаснет. В зеркале вы уже за стойкой.", "Мелодия подмигивает. «Завтра твоя смена!»"}, new string[]{"Вместо дробовика на стол падает золотая монета.", "Монета взлетает, и витраж открывается, как дверь."}, new string[]{"Мелодия раскусывает последнюю стопку, как леденец.", "В кармане звякает ещё одна. Подарок на дорогу."}} ;
int[] melody = {659, 740, 784, 988, 880, 784, 740, 587, 523, 659, 784, 1047, 988, 880, 784, 659, 554, 659, 740, 880, 784, 740, 659, 494, 523, 587, 659, 784, 740, 587, 494, 392} ;
public string[][] endings= {new string[]{"Вечный посетитель", "Мелодия закрывает бар, но оставляет ваш стакан на стойке. На дне проступает надпись «До завтра»."}, new string[]{"Последний заказ", "Мелодия засыпает на стойке. Из-под её ладони выкатывается золотой жетон. За дверью уже рассвет."}, new string[]{"По ту сторону зеркала", "Последняя звезда гаснет. В зеркале за стойкой вы видите себя в форме бармена. «Твоя смена!»"}, new string[]{"Билет домой", "Фантомный дробовик рассыпается искрами. Мелодия подбрасывает монету, и в витраже открывается выход."}, new string[]{"Сладкий секрет", "Мелодия признаётся, что стопки сделаны из леденцов. На прощание она прячет одну вам в карман."}} ;  public void say(int k){
   int i=k+20;
   if(k<12){int[] a=choices[k];do{i=a[rng.Next(a.Length)];}while(i==lastLine[k]);lastLine[k]=i;}
   talk=phrases[i];play(i);
  }
  public void go(int s){state=s;t=0;}
  public void home(){paused=false;play(-1);go(MENU);}
  public void start(bool r){
   play(-1);campaign=false;lures=waters=0;lureActive=waterActive=false;lastReward="";candles=2;duelWins=0;restRoom=false;explorationText="";Array.Clear(charms,0,charms.Length);coins=cools=opponentDrinks=houseRule=experience=0;wheel=r;secret=paused=peek=ate=mel=passed=hit=mogg=false;
   lives=9;mine=1;round=0;chosen=other=spent=mark=remaining=ending=beat=0;
   rewardVersion=rewardCards=0;talk="";Array.Clear(known,0,known.Length);Array.Clear(v,0,v.Length);
   reset();
  }
  public void reset(){looks=1;swaps=me=her=0;ate=hit=mogg=false;remaining=0;opponentDrinks=houseRule=0;if(campaign){cools=lures=waters=1;lureActive=waterActive=false;}deal(false);}
  public void deal(bool replace){
   peek=false;if(!replace)round++;
   if(wheel){spent=0;mark=rng.Next(6);passed=false;go(READY);say(6);return;}
   Array.Clear(known,0,3);
   if(campaign){v[0]=5+5*rng.Next(2);v[1]=10+5*rng.Next(3);v[2]=20+5*rng.Next(3);if(houseRule==1)v[2]+=10;if(houseRule==3)v[0]=0;if(houseRule==5)v[1]+=5;if(houseRule==6){v[1]=Math.Max(0,v[1]-5);v[2]=Math.Max(0,v[2]-5);}}
   else{v[0]=5+5*rng.Next(3);v[1]=20+5*rng.Next(2);v[2]=30+5*rng.Next(3);}
   for(int i=2;i>0;i--){int j=rng.Next(i+1),a=v[i];v[i]=v[j];v[j]=a;}
   go(FILL);say(replace?11:round==1?0:1);
  }
  public void spin(bool opponent){
   mel=opponent;go(SPIN);if(mel)talk="Моя очередь…";else say(8);
  }
  public void lose(bool opponent){
   mel=opponent;if(mel){lives--;if(campaign){duelWins++;coins+=12+chapter*3;}}else mine--;
   mogg=mel&&!wheel&&rng.NextDouble()<.05;go(FALL);
  }
  public float pourTime(){return round==1?.66f:.48f;}
  public void update(){
   if(paused)return;
   switch(state){
    case FILL:if(t>.36+3*pourTime())go(READY);break;
    case LIFT:if(t>1.05){
     int old=me;int strength=v[chosen];me+=Math.Max(0,strength-(waterActive?5:0));waterActive=false;earn(strength);if(me>=playerLimit){lose(false);break;}
     rewardCards=0;
     if(!campaign){for(int n=30;n<=60;n+=30)if(old<n&&me>=n){looks++;swaps++;rewardCards++;}
     if(rewardCards>0)rewardVersion++;}
     go(PICK);known[other]=true;say(2);
    }break;
    case PICK:if(t>1.65){
     double r=rng.NextDouble();ate=r<.03;secret|=ate;beat=0;
     if(!ate&&r<.11){go(VISIT);play(40);}else go(DRINK);
    }break;
    case VISIT:if(t>2.65)go(DRINK);break;
    case DRINK:if(ate&&t>.58&&beat==0){play(41);beat=1;}if(t>2.52){her+=v[other];go(REACT);if(ate)talk="М-м-м…";else say(v[other]>=30?3:4);}break;
    case REACT:if(t>1.85){if(her>=opponentLimit)lose(true);else{advanceRule();deal(false);if(campaign&&opponentDrinks%3==0)talk="Новое правило: "+ruleName;}}break;
    case SPIN:if(t>(mel?.96:1.75)){hit=spent==mark;go(RESULT);if(hit){if(mel)say(5);else talk="Минус сердечко!";}else say(7);}break;
    case RESULT:if(t>1.63){
     if(hit)lose(mel);
     else{spent++;if(remaining-->0)spin(true);else{go(READY);talk="Теперь твой ход.";}}
    }break;
    case FALL:if(t>(mel?3.12:2.12)+(mogg?1.55:0)){
     if(campaign&&lives>0){if(mel){explore(false);break;}if(mine==0&&candles>0){candles--;mine=1;explore(true);break;}}
     if(lives*mine==0){ending=secret?4:(wheel?2:0)+(lives==0?1:0);go(END);beat=-1;}
     else{if(!wheel)round=0;reset();}
    }break;
    case END:if(t>3.65&&beat<0){say(12+ending);beat=0;}if(t>6.5)credits();break;
    case CREDITS:if(t>8.6&&beat<0){say(9);beat=0;}if(t>12.2)go(RECAP);break;
   }
  }
  public void credits(){play(-1);go(CREDITS);beat=-1;}

 public void choose(int i){
    if(wheel||state!=READY||paused||i<0||i>=v.Length)return;
    if(peek){if(looks>0&&!known[i]){known[i]=true;looks--;peek=false;say(10);}}
    else{chosen=i;other=(i+1+rng.Next(2))%3;if(lureActive){int a=(i+1)%3,b=(i+2)%3;other=v[a]>=v[b]?a:b;lureActive=false;}known[i]=true;go(LIFT);}
 }
 public void card(bool right){
    if(state!=READY||paused)return;
    if(wheel){if(!right||!passed){passed|=right;remaining=right?0:2;spin(right);}}
    else if(right&&swaps>0){swaps--;deal(true);}
    else if(!right&&looks>0&&(!campaign||me>=(houseRule==2?15:5)))peek=!peek;
 }
}
