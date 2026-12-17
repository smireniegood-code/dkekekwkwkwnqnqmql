using UnityEngine;
using static Match;

// All rectangles use the safe area's centered 960+ × 600 logical canvas.
public partial class Tavern {
    enum Sheet { None, Settings, Rules, Replace, Collection, Hand, Card, Upgrade, Journal, Credits }
    Sheet sheet;
    int page, selected=-1, targetSlot=-1, cardID, handSlot;
    bool pendingWheel;
    string warning;
    float shownMe,shownHer,warningUntil,nextTap,openedAt;
    readonly GUIContent content=new GUIContent();
    static readonly Color ink=new Color(.025f,.03f,.075f);
    static readonly Color panel=new Color(.05f,.06f,.12f,.96f);
    static readonly Color navy=new Color(.06f,.18f,.33f,.98f);
    static readonly Color bronze=new Color(.51f,.35f,.2f,.86f);
    static readonly Color gold=new Color(1f,.76f,.38f);
    static readonly Color rose=new Color(1,.43f,.43f);
    static readonly Color azure=new Color(.36f,.81f,1);
    static readonly string[] profiles={"Низкое   ·   30","Среднее   ·   30","Высокое   ·   60"};
    static readonly string[] positions={"слева","в центре","справа"};
    static readonly string[] discoveries={"Портрет","Граммофон","Шкатулка","Часы","Тайная дверь","Записка"};
    static readonly string[] milestones={"Первая партия","Первая победа","Улучшение карты","Пять финалов"};
    readonly int[] values=new int[3];

    void InitializeInterface(){
        m.Load(Application.persistentDataPath);
        mute=m.profile.mute;
        voice.mute=mute;
        ApplyQuality();
    }
    void ApplyQuality(){
        m.profile.quality=Mathf.Clamp(m.profile.quality,0,2);
        ApplyMobileProfile(m.profile.quality);
    }
    void SaveGame(){
        if(!m.Save()){
            warning="Не удалось записать сохранение";
            warningUntil=Time.unscaledTime+2;
        }
    }
    void OnApplicationPause(bool paused){
        if(!paused||voice==null)return;
        if(exploring)SetHallPause(true);
        if(!m.paused&&m.state>MENU&&m.state<END){
            Open(Sheet.None);
            Pause();
        }
        else SaveGame();
    }
    void ToggleSound(){
        mute=!mute;
        m.profile.mute=voice.mute=mute;
        SaveGame();
    }
    bool Click(Rect rect,GUIContent label,GUIStyle style){
        if(!GUI.Button(rect,label,style)||Time.unscaledTime<nextTap)return false;
        nextTap=Time.unscaledTime+.19f;
        return true;
    }
    void Open(Sheet next){
        sheet=next;
        openedAt=Time.unscaledTime;
    }
    void ClearSelection(){selected=targetSlot=-1;}
    void Back(){
        if(sheet==Sheet.Card)Open(handSlot>=0?Sheet.Hand:Sheet.Collection);
        else if(sheet==Sheet.Upgrade)Open(Sheet.Card);
        else Open(Sheet.None);
    }
    void RequestMatch(bool wheel){
        pendingWheel=wheel;
        if(m.CanResume||m.paused)Open(Sheet.Replace);
        else BeginMatch();
    }
    void BeginMatch(){
        ClearSelection();
        shownMe=shownHer=0;
        Open(Sheet.None);
        m.start(pendingWheel);
    }
    void Dim(float w){
        RectFill(new Rect(0,0,w,600),new Color(.01f,.018f,.05f,.78f));
    }
    void MainMenu(float w){
        float x=w*.25f;
        RectFill(new Rect(x-212,0,424,600),new Color(.018f,.025f,.065f,.83f));
        RectFill(new Rect(x+211,0,1,600),bronze);
        Tile(x,84,352,92,"Мелодия",56);
        Icon(star,x-148,84,24,gold);
        Icon(star,x+148,84,24,gold);
        if(m.CanResume){
            if(Tile(x,176,352,62,"Продолжить партию",26,true)){
                ClearSelection();
                if(!m.Resume()){
                    warning="Не удалось загрузить сохранение";
                    warningUntil=Time.unscaledTime+2;
                }
                return;
            }
        }else Tile(x,176,352,62,"Глава "+m.profile.chapter+"    ·    Таверна в полночь",21);
        if(Tile(x,248,352,62,"Исследовать таверну",25,true)){EnterHall();return;}
        if(Tile(x-91,320,170,62,"Дуэль на рюмках",20,true))RequestMatch(false);
        if(Tile(x+91,320,170,62,"Русская рулетка",20,true))RequestMatch(true);
        if(Tile(x-91,394,170,58,"Колода",22,true)){page=0;Open(Sheet.Collection);}
        if(Tile(x+91,394,170,58,"Дневник",22,true))Open(Sheet.Journal);
        if(Tile(x-91,460,170,58,"Правила",21,true))Open(Sheet.Rules);
        if(Tile(x+91,460,170,58,"Настройки",21,true))Open(Sheet.Settings);
        if(Tile(x,532,352,58,"Об игре",20,true))Open(Sheet.Credits);
    }
    void Intermission(float w){
        Dim(w);
        float x=w*.5f;
        if(m.paused){
            Tile(x,88,540,80,"Пауза",44);
            if(Tile(x,184,356,64,"Продолжить",25,true))Pause();
            if(Tile(x-92,264,172,62,"Правила",21,true))Open(Sheet.Rules);
            if(Tile(x+92,264,172,62,"Настройки",21,true))Open(Sheet.Settings);
        }else{
            Tile(x,84,620,80,m.endings[m.ending][0],32);
            Tile(x,198,620,124,m.endings[m.ending][1],22);
            if(Tile(x,299,356,60,"Дневник   ·   "+m.profile.coins+" монет",22,true))Open(Sheet.Journal);
        }
        if(Tile(x,376,356,62,m.paused?"Начать заново":"Ещё партию",23,true))RequestMatch(m.wheel);
        if(Tile(x,457,356,62,"К режимам",22,true)){
            SaveGame();
            ClearSelection();
            m.home();
        }
    }
    void DrawSheet(float w){
        Dim(w);
        float x=w*.5f;
        // A brief entrance without moving touch targets after they become active.
        float ease=Mathf.SmoothStep(0,1,(Time.unscaledTime-openedAt)/.16f);
        GUI.matrix=GUI.matrix*Matrix4x4.Translate(new Vector3(0,12*(1-ease),0));
        switch(sheet){
            case Sheet.Settings:
                Tile(x,92,560,76,"Настройки",40);
                if(Tile(x,196,478,66,mute?"Звук выключен":"Звук включён",24,true))ToggleSound();
                if(Tile(x,278,478,66,m.profile.sway?"Покачивание камеры включено":"Покачивание камеры выключено",23,true)){
                    m.profile.sway=!m.profile.sway;SaveGame();
                }
                if(Tile(x,360,478,66,"Качество   ·   "+profiles[m.profile.quality]+" FPS",23,true)){
                    m.profile.quality=(m.profile.quality+1)%3;ApplyQuality();SaveGame();
                }
                Tile(x,440,478,58,"Число FPS задаёт верхний предел.",18);
                break;
            case Sheet.Rules:
                Tile(x,78,684,74,"Правила таверны",40);
                Tile(x,212,684,166,"Дуэль на рюмках\nВнизу указана крепость напитков, от слабого к крепкому. Порядок на столе случайный. Выберите рюмку, затем подтвердите глоток. Мелодия возьмёт одну из двух оставшихся. При 100 очках сгорает сердце.",22);
                Tile(x,354,684,96,"Взгляд раскроет одну рюмку. Замена обновит весь ряд. Нажмите «Карты», чтобы потратить энергию на способность.",21);
                Tile(x,458,684,92,"Русская рулетка\nОдна из шести звёзд отнимает жизнь. Передать ход можно один раз за ряд.",21);
                break;
            case Sheet.Replace:
                Tile(x,205,524,122,"Начать новую партию?\nТекущая партия будет потеряна. Колода и дневник сохранятся.",22);
                if(Tile(x,330,324,64,"Начать заново",23,true))BeginMatch();
                break;
            case Sheet.Hand:
            case Sheet.Collection:
                CardList(x,sheet==Sheet.Hand);
                break;
            case Sheet.Card: CardDetail(x);break;
            case Sheet.Upgrade:
                Tile(x,198,530,122,"Улучшить карту «"+Cards[cardID].title+"» за "+3*m.profile.levels[cardID]+" монет?",24);
                if(Tile(x,328,322,66,"Улучшить",24,true)){
                    if(m.Upgrade(cardID))SaveGame();
                    Open(Sheet.Card);
                }
                break;
            case Sheet.Journal:
                Journal(x);
                break;
            case Sheet.Credits:
                Tile(x,120,520,84,"Мелодия",44);
                Tile(x,253,520,130,"Автор   ·   @ko3aky\nГолос   ·   Екатерина, ElevenLabs\nШрифты   ·   PT Sans и PT Serif",23);
                if(Tile(x,391,374,60,"Канал разработчика",23,true))Application.OpenURL("https://t.me/plugkids");
                break;
        }
        if(Tile(x,550,246,60,"Назад",22,true))Back();
    }
    void Journal(float x){
        Tile(x,64,844,74,"Глава "+m.profile.chapter+"    ·    Дневник    ·    "+m.profile.coins+" монет",28);
        Tile(x-216,144,412,62,"Развязки",25);
        Tile(x+216,144,412,62,"Таверна",25);
        for(int i=0;i<m.endings.Length;i++)
            Tile(x-216,208+50*i,412,44,(m.profile.endings&(1<<i))!=0?m.endings[i][0]:"Не открыто",20);
        for(int i=0;i<6;i++)
            Tile(x+114+204*(i%2),208+50*(i/2),196,44,(m.profile.events&(1<<i))!=0?discoveries[i]:"?",20);
        Tile(x+216,381,412,88,((m.profile.keys&1)!=0?"Ключ найден":"Нет ключа")+"    ·    "+((m.profile.items&1)!=0?"Пластинка найдена":"Нет пластинки"),20);
        for(int i=0;i<4;i++)
            Tile(x+(i-1.5f)*212,474,206,56,(m.profile.achievements&(1<<i))!=0?milestones[i]:"Достижение "+(i+1),19);
    }
    void CardList(float x,bool hand){
        Tile(x,76,798,74,hand?"На руках    ·    Энергия "+m.energy:"Колода    ·    Монеты "+m.profile.coins,28);
        for(int i=0;i<3;i++){
            int id=hand?m.hand[i]:page*3+i;
            float cx=x+(i-1)*270;
            float cy=277+26*(1-Mathf.SmoothStep(0,1,(Time.unscaledTime-openedAt-i*.05f)/.22f));
            if(id<0||id>=Cards.Length){
                Tile(cx,cy,252,268,"Сыграна",21);
                continue;
            }
            Ability card=Cards[id];
            if(Tile(cx,cy,252,268,"",21,true)){
                cardID=id;handSlot=hand?i:-1;Open(Sheet.Card);
            }
            // The whole card is one input target. Details below are labels only.
            DrawSeal(cx,cy-74,id,72);
            Tile(cx,cy,234,50,card.title,23);
            Tile(cx,cy+74,234,80,card.rarity+"   ·   Ур. "+m.profile.levels[id]+"\nЭнергия   "+Price(id),20);
        }
        if(hand)Tile(x,471,620,62,"Нажмите на карту, чтобы прочитать её действие",20);
        else{
            int last=(Cards.Length-1)/3;
            if(Tile(x-264,470,220,62,"Предыдущие",21,page>0))page--;
            Tile(x,470,180,62,(page+1)+" / "+(last+1),22);
            if(Tile(x+264,470,220,62,"Следующие",21,page<last))page++;
        }
    }
    int Price(int id){
        int level=m.profile.levels[id];
        return level==3?0:Mathf.Max(0,Cards[id].cost+1-level);
    }
    void CardDetail(float x){
        Ability card=Cards[cardID];
        int level=m.profile.levels[cardID];
        Tile(x,88,546,98,card.title,33);
        DrawSeal(x-210,88,cardID,66);
        Tile(x,166,546,52,card.rarity+"   ·   Уровень "+level+"   ·   Энергия "+Price(cardID),21);
        Tile(x,263,546,126,card.description,24);
        if(handSlot>=0){
            bool valid=m.CanUse(handSlot,0)||m.CanUse(handSlot,1)||m.CanUse(handSlot,2);
            Tile(x,368,546,58,"Осталось энергии   "+m.energy,21);
            if(Tile(x,452,394,66,!valid?"Сейчас недоступно":card.targeted?"Выбрать рюмку":"Применить",24,valid)){
                if(card.targeted)targetSlot=handSlot;
                else m.Use(handSlot,0);
                Open(Sheet.None);
            }
        }else{
            Tile(x,368,546,58,level==3?"Высший уровень":level==2||Price(cardID)<=1?"После улучшения карта бесплатна":"Улучшение снижает стоимость на 1",20);
            if(level<3&&Tile(x,452,394,66,"Улучшить за "+3*level+" монет",23,m.profile.coins>=3*level))Open(Sheet.Upgrade);
        }
    }
    void DrawSeal(float x,float y,int id,float size){
        var card=Cards[id];
        Color tint=card.cost==3?gold:card.cost==2?azure:Color.white;
        if(card.icon!=null){
            var r=card.icon.textureRect;
            var t=card.icon.texture;
            GUI.DrawTextureWithTexCoords(new Rect(x-size/2,y-size/2,size,size),t,
                new Rect(r.x/t.width,r.y/t.height,r.width/t.width,r.height/t.height));
            return;
        }
        // Each mark has a different constellation with the same four-point star.
        int rays=3+id%5;
        Icon(id>=10?heart:star,x,y,size*(id<5?.45f:.32f),tint);
        for(int k=0;k<rays;k++){
            float a=k*2*Mathf.PI/rays;
            Icon(id>=5&&id<10?heart:star,x+Mathf.Sin(a)*size*.39f,y-Mathf.Cos(a)*size*.39f,size*.18f,tint);
        }
    }
    void DuelHUD(float x,float a){
        bool ready=m.state==READY;
        if(Tile(a,261,175,65,"Карты   ·   "+m.energy,23,ready&&!m.peek)){
            ClearSelection();
            Open(Sheet.Hand);
        }
        if(ready){
            if(m.hint.Length!=0)Tile(a,338,175,68,m.hint,19);
            if(targetSlot>=0)Tile(x,45,414,58,Cards[m.hand[targetSlot]].title+"   ·   Выберите цель",21);
            else if(m.peek)Tile(x,45,414,58,"Какую рюмку открыть?",21);
            else if(selected<0)Tile(x,45,414,58,"Выберите рюмку",21);
        }
    }
    void DrawGlass(Rect r,int i){
        bool eligible=targetSlot>=0?m.CanUse(targetSlot,i):!m.peek||!m.known[i];
        if(eligible&&Click(r,GUIContent.none,GUIStyle.none)){
            if(targetSlot>=0){
                if(m.Use(targetSlot,i))ClearSelection();
            }else if(m.peek)m.choose(i);
            else selected=i==selected?-1:i;
        }
        if(i==selected||eligible&&(targetSlot>=0||m.peek)){
            Color tint=i==selected?gold:azure;
            Icon(star,r.center.x,r.center.y-47,25,tint);
            RectFill(new Rect(r.center.x-33,r.center.y+39,66,4),tint);
        }
    }
    void ActionBar(float w){
        float x=w*.5f;
        bool ready=m.state==READY;
        if(targetSlot>=0||selected>=0){
            if(Tile(130,551,220,62,"Отмена",22,true))ClearSelection();
            if(selected>=0){
                Tile(x,551,336,62,"Рюмка "+positions[selected],22);
                if(Tile(w-130,551,220,62,"Выпить",24,ready)){
                    m.choose(selected);
                    ClearSelection();
                }
            }
            return;
        }
        if(Tile(130,551,220,62,m.wheel?"Испытать удачу":m.peek?"Отмена":"Взгляд  ×"+m.looks,21,ready&&(m.wheel||m.looks>0)))m.card(false);
        if(Tile(w-130,551,220,62,m.wheel?"Передать":"Замена  ×"+m.swaps,21,ready&&(m.wheel?!m.passed:m.swaps>0)))m.card(true);
        System.Array.Copy(m.v,values,3);
        System.Array.Sort(values);
        Tile(x,551,336,58,m.wheel?"Одна метка из "+(6-m.spent):"Раунд "+m.round+"    ·    "+values[0]+" / "+values[1]+" / "+values[2],19);
    }
}
