using System;
public partial class Match {
 public Random rng=new Random();
 public Action<int> play=delegate{};
 public bool paused,wheel,peek,secret,ate,mel,passed,hit,mogg;
 public int[] v=new int[3], lastLine=new int[12];
 public bool[] known=new bool[3];
 public int state,round,lives,mine,me,her,looks,swaps,chosen,other,spent,mark,remaining,ending,beat;
 public string talk="";
 public float t;
 public const float DrinkSeconds=2.52f;
 public const int MENU=0,FILL=1,READY=2,LIFT=3,PICK=4,DRINK=5,REACT=6,VISIT=7,FALL=8,SPIN=9,RESULT=10,END=11,CREDITS=12,RECAP=13;

string[] phrases = {"Ну что, сыграем?", "Ещё по одной?", "Теперь я!", "Ох, крепкая!", "Как водичка!", "Ой! Одним меньше.", "Кому выпадет метка?", "Пусто!", "Смотри внимательно.", "До встречи в полночь!", "Я так ждала тебя!", "Весь вечер только для нас.", "Не спеши. Я рядом.", "Ну, какую выберешь?", "Дай-ка угадаю…", "А теперь моя очередь!", "Ой, даже щёки горят!", "Ух! Вот это да!", "А мне понравилось.", "Сладко, как сироп.", "Ай, не повезло!", "Звёздочка моя…", "Посмотрим, кто счастливчик.", "Слышишь, как сердце стучит?", "Пронесло!", "Ничего! Ещё разок?", "Не отводи глаз.", "Доверься мне.", "Подглядываешь?", "Хитро придумано!", "Ладно, начнём сначала.", "Снова меняем?", "Ты ведь вернёшься завтра?", "Кажется, я немного устала…", "А теперь твоя смена!", "Забирай свой билет домой.", "А я тебе оставила леденец!", "Ты сегодня со мной, правда?", "До завтра, солнышко.", "Я буду ждать тебя здесь."} ;
int[][] choices = {new int[]{0, 10, 11, 37}, new int[]{1, 12, 13}, new int[]{2, 14, 15}, new int[]{3, 16, 17}, new int[]{4, 18, 19}, new int[]{5, 20, 21}, new int[]{6, 22, 23}, new int[]{7, 24, 25}, new int[]{8, 26, 27}, new int[]{9, 38, 39}, new int[]{28, 29}, new int[]{30, 31}} ;

public string[][] sceneLines = {new string[]{"Мелодия закрывает бар. На стойке осталась одна рюмка.", "На дне проступают два слова. «До завтра»."}, new string[]{"Мелодия засыпает, уронив голову на руки.", "Из-под ладони выкатывается жетон. За дверью светает."}, new string[]{"Последняя звезда гаснет. В зеркале вы уже за стойкой.", "Мелодия подмигивает. «Завтра твоя смена!»"}, new string[]{"Вместо дробовика на стол падает золотая монета.", "Монета взлетает, и витраж открывается, как дверь."}, new string[]{"Мелодия раскусывает последнюю стопку, как леденец.", "В кармане звякает ещё одна. Подарок на дорогу."}} ;
int[] melody = {659, 740, 784, 988, 880, 784, 740, 587, 523, 659, 784, 1047, 988, 880, 784, 659, 554, 659, 740, 880, 784, 740, 659, 494, 523, 587, 659, 784, 740, 587, 494, 392} ;
public string[][] endings= {new string[]{"Вечный посетитель", "Мелодия закрывает бар, но оставляет ваш стакан на стойке. На дне проступает надпись «До завтра»."}, new string[]{"Последний заказ", "Мелодия засыпает на стойке. Из-под её ладони выкатывается золотой жетон. За дверью уже рассвет."}, new string[]{"По ту сторону зеркала", "Последняя звезда гаснет. В зеркале за стойкой вы видите себя в форме бармена. «Твоя смена!»"}, new string[]{"Билет домой", "Фантомный дробовик рассыпается искрами. Мелодия подбрасывает монету, и в витраже открывается выход."}, new string[]{"Сладкий секрет", "Мелодия признаётся, что стопки сделаны из леденцов. На прощание она прячет одну вам в карман."}} ;  public void say(int k){
   int i=k+20;
   if(k<12){int[] a=choices[k];do{i=a[Next(a.Length)];}while(i==lastLine[k]);lastLine[k]=i;}
   talk=phrases[i];play(i);
  }
  public void go(int s){state=s;t=0;if(s==READY)Save();}
  public void home(){Save();paused=false;play(-1);go(MENU);}
  public void start(bool r){start(r,rng.Next());}
  public void start(bool r,int seed){
   Seed(seed);Array.Clear(lastLine,0,lastLine.Length);
   ate=mel=passed=hit=mogg=false;
   beat=spent=mark=remaining=chosen=other=ending=energy=0;
   for(int i=0;i<3;i++)hand[i]=-1;
   wheel=r;secret=paused=false;lives=9;mine=1;round=0;reset();Save();}
  public void reset(){looks=1;swaps=me=her=awarded=0;if(!wheel&&(profile.events&32)!=0)swaps++;deal(false);}
  public void deal(bool replace){
   peek=false;hint="";if(!replace)round++;
   if(wheel){spent=0;mark=Next(6);passed=false;say(6);go(READY);return;}
   Array.Clear(known,0,3);
   if(!replace)DealCards();
   previous=-1;
   v[0]=5+5*Next(3);v[1]=20+5*Next(2);v[2]=30+5*Next(3);
   for(int i=2;i>0;i--){int j=Next(i+1),a=v[i];v[i]=v[j];v[j]=a;}
   if(profile.chapter>=2 && round%3==0){
    for(int i=0;i<3;i++)v[i]+=5;
    hint="Полночь  +5 во всех рюмках";
   }else if(!replace && profile.chapter>=3 && round%2==0){
    energy=Math.Max(0,energy-1);
    hint="Туман  −1 энергия";
   }
   go(FILL);say(replace?11:round==1?0:1);
  }
  public void spin(bool opponent){
   mel=opponent;go(SPIN);if(mel)talk="Моя очередь…";else say(8);
  }
  public void lose(bool opponent){
   mel=opponent;if(mel)lives--;else mine--;
   mogg=mel&&!wheel&&Next(100000)/100000.0<.05;go(FALL);
  }
  public float pourTime(){return round==1?.66f:.48f;}
  public void update(){
   if(paused)return;
   switch(state){
    case FILL:if(t>.36+3*pourTime())go(READY);break;
    case LIFT:if(t>1.05){
     int old=me;me+=v[chosen];if(me>=100){lose(false);break;}
     for(int n=30;n<=60;n+=30)if(old<n&&me>=n&&awarded<n){looks++;swaps++;awarded=n;}
     go(PICK);known[other]=true;say(2);
    }break;
    case PICK:if(t>1.65){
     double r=Next(100000)/100000.0;ate=r<.03;secret|=ate;beat=0;
     if(!ate&&r<.11){go(VISIT);play(40);}else go(DRINK);
    }break;
    case VISIT:if(t>2.65)go(DRINK);break;
    case DRINK:if(ate&&t>.58&&beat==0){play(41);beat=1;}if(t>DrinkSeconds){her+=v[other];go(REACT);if(ate)talk="М-м-м…";else say(v[other]>=30?3:4);}break;
    case REACT:if(t>1.85){if(her>=100)lose(true);else deal(false);}break;
    case SPIN:if(t>(mel?.96:1.75)){hit=spent==mark;go(RESULT);if(hit){if(mel)say(5);else talk="Минус сердечко!";}else say(7);}break;
    case RESULT:if(t>1.63){
     if(hit)lose(mel);
     else{spent++;if(remaining-->0)spin(true);else{talk="Теперь твой ход.";go(READY);}}
    }break;
    case FALL:if(t>(mel?3.12:2.12)+(mogg?1.55:0)){
     if(lives*mine==0){ending=secret?4:(wheel?2:0)+(lives==0?1:0);go(END);beat=-1;Finish();}
     else{if(!wheel)round=0;reset();Save();}
    }break;
    case END:if(t>3.65&&beat<0){say(12+ending);beat=0;}if(t>6.5)credits();break;
    case CREDITS:if(t>8.6&&beat<0){say(9);beat=0;}if(t>12.2)go(RECAP);break;
   }
  }
  public void credits(){play(-1);go(CREDITS);beat=-1;}

 public void choose(int i){
    if(wheel||state!=READY||paused||i<0||i>2)return;
    if(peek){if(!known[i]){known[i]=true;looks--;peek=false;say(10);Save();}}
    else{chosen=i;other=(i+1+Next(2))%3;known[i]=true;go(LIFT);}
 }
 public void card(bool right){
    if(state!=READY||paused)return;
    if(wheel){if(!right||!passed){passed|=right;remaining=right?0:2;spin(right);}}
    else if(right&&swaps>0){swaps--;deal(true);Save();}
    else if(!right&&looks>0)peek=!peek;
 }
}
