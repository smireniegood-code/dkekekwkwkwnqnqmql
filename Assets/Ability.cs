using System;

// In Unity these definitions are ScriptableObjects. The same factory and rules run in the CLI tests.
public sealed class Ability
#if UNITY_5_3_OR_NEWER
    : UnityEngine.ScriptableObject
#endif
{
    public int id, cost;
    public string title, description, rarity;
    public bool targeted;
#if UNITY_5_3_OR_NEWER
    public UnityEngine.Sprite icon;
    public UnityEngine.AnimationClip animation;
    public UnityEngine.AudioClip sound;
#endif

    static Ability Make(int id, string name, string text, int cost, bool targeted=false) {
#if UNITY_5_3_OR_NEWER
        var a = UnityEngine.Resources.Load<Ability>("Cards/"+id);
        if(a!=null && a.id==id && a.cost>=1 && a.cost<=3 && a.targeted==targeted) return a;
        a = CreateInstance<Ability>();
#else
        var a = new Ability();
#endif
        a.id=id;
        a.title=name;
        a.description=text;
        a.cost=cost;
        a.rarity=cost==1?"Обычная":cost==2?"Редкая":"Легендарная";
        a.targeted=targeted;
        return a;
    }

    public static Ability[] Build() => new[]{
        Make(0,"Взгляд","Раскрыть выбранную рюмку.",1,true),
        Make(1,"Перестановка","Раскрыть рюмку и поменять её с соседней справа по кругу.",1,true),
        Make(2,"Лёд","Снять 15 очков со своей шкалы.",2),
        Make(3,"Эхо","Повторить прошлую карту с той же целью. Обмен повторить нельзя.",2),
        Make(4,"Зеркало","Если ваша шкала выше, поменяться шкалами с Мелодией.",3),
        Make(5,"Запасной ход","Получить дополнительную замену разлива.",1),
        Make(6,"Тишина","Убрать все значения выше 25, снизив их до 25.",2),
        Make(7,"Предчувствие","Узнать, меньше ли значение рюмки 20. Вернуть одну энергию.",1,true),
        Make(8,"Обмен","Сменить эту карту на другую и вернуть одну энергию.",1),
        Make(9,"Лунный свет","Показать самую лёгкую рюмку.",2),
        Make(10,"Мёд","Снизить значение выбранной рюмки на 10 до минимума 5.",1,true),
        Make(11,"Перец","Добавить 15 к значению рюмки до максимума 55.",1,true),
        Make(12,"Звездочёт","Раскрыть все рюмки.",3),
        Make(13,"Янтарь","Добавить 10 Мелодии до максимума 99.",2),
        Make(14,"Искра","Получить две энергии и один обычный взгляд.",1)
    };
}
