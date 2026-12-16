class Program {
 static void Main(){
  for(int n=0;n<200;n++){
   Match m=new Match();m.rng=new System.Random(n);m.start(n%2==0);
   for(int i=0;i<20000&&m.state!=Match.RECAP;i++){
    if(m.state==Match.READY){
     if(m.wheel)m.card(i%2==0);
     else{if(m.looks>0){m.card(false);m.choose(1);}m.choose(i%3);}
    }
    m.t+=.1f;m.update();
   }
   if(m.state!=Match.RECAP||m.mine*m.lives!=0)throw new System.Exception();
  }
  System.Console.WriteLine("200 matches passed");
 }
}
