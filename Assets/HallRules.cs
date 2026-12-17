using System;

// All positions are in metres, with +Z toward the bar. Bounds include body clearance.
public static class HallRules {
    public const int Picture=1, Music=2, Chest=4, Clock=8, Door=16, Letter=32;
    public static bool Clear(float x,float z,bool open){
        x=Math.Abs(x);
        if(z>-.52f||z< -12.47f)return false;
        if(z< -9.34f)return x<=2.51f&&!Within(x,z,0,-11.65f,.91f);
        if(z< -6.55f)return open&&x<.58f;
        if(x>4.42f||x<1.53f&&z> -1.66f)return false;
        return !Within(x,z,3.54f,-1,.91f)&&!Within(x,z,3.54f,-5.56f,.91f)
              &&!Within(x,z,3.54f,-4.56f,.55f)&&!Within(x,z,2.51f,-5.56f,.55f);
    }
    static bool Within(float x,float z,float a,float b,float r){
        return (x-a)*(x-a)+(z-b)*(z-b)<r*r;
    }
    public static string Inspect(int bit,ref int events,ref int items,ref int keys){
        switch(bit){
            case Picture:
                events|=Picture;
                return "«Наша улица перед рассветом. В последнем окне всегда горел свет». На обороте картины вырезан узор замка шкатулки.";
            case Chest:
                if((events&Picture)==0)return "Под крышкой щёлкает замок. На нём выгравированы дома с картины.";
                events|=Chest;items|=1;
                return "В шкатулке лежала пластинка «Двенадцатый такт». На этикетке почерк Мелодии.";
            case Music:
                if((items&1)==0)return "Игла скользит в пустоте. Нужна пластинка из шкатулки.";
                events|=Music;
                return "Граммофон играет вальс. Стрелка часов дрогнула. В первом раунде каждой дуэли у вас теперь на единицу энергии больше.";
            case Clock:
                if((events&Music)==0)return "До полуночи один такт. Часы ждут, когда заиграет граммофон.";
                events|=Clock;keys|=1;
                return "Часы пробили полночь. Из-за циферблата выпал латунный ключ с ромбом.";
            case Door:
                if((keys&1)==0)return "За дверью тикают вторые часы. В скважине видна латунная пружина.";
                events|=Door;
                return "Ключ повернулся. За коридором мерцает свет витражей.";
            case Letter:
                if((events&Door)==0)return "";
                events|=Letter;
                return "«Я поставила часы на повтор, чтобы ты успел вернуться домой. М.» Теперь каждое сердце в дуэли даёт дополнительную замену.";
            default:return "";
        }
    }
}
