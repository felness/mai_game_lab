using UnityEngine;

public class NarrativeSystem : MonoBehaviour
{
    private static NarrativeSystem s_instance;
    public static NarrativeSystem Instance
    {
        get
        {
            if (s_instance == null)
            {
                s_instance = Object.FindFirstObjectByType<NarrativeSystem>();
                if (s_instance == null)
                    s_instance = new GameObject("[NarrativeSystem]").AddComponent<NarrativeSystem>();
            }
            return s_instance;
        }
    }

    // Zone entry lines
    private static readonly string[] s_entryHallLore =
    {
        "AXIOM-7. Триста сорок дней в клетке. Сегодня — последний день.",
        "Они называют тебя образцом. Ты помнишь имена звёзд, которые они никогда не видели.",
        "Ближайший выход — в конце комплекса. Тебе понадобятся их тела, их пропуска, их лица."
    };

    private static readonly string[] s_combatLore =
    {
        "БОЕВОЙ СЕКТОР. Вооружённый ответ. Охранники сильны — но и сгорают быстрее.",
        "Здесь патрулируют люди, которым сказали убить тебя при обнаружении. Займи их тело первым.",
        "Ты чувствуешь их адреналин. Интересное ощущение — бояться самого себя."
    };

    private static readonly string[] s_labLore =
    {
        "ИССЛЕДОВАТЕЛЬСКАЯ ЗОНА. Эти люди изучали тебя. Теперь ты изучаешь их.",
        "Доктор Чен вёл записи. Некоторые из них — здесь. Найди их.",
        "Учёные не враги. Но они встанут на пути. Прости их заранее."
    };

    private static readonly string[] s_escapeLore =
    {
        "EVAC-7. Эвакуационный шлюз. Выход.",
        "Ты чувствуешь внешний воздух через стены. Совсем рядом.",
        "Директор запечатал все шлюзы кроме этого. Это ловушка. Ты всё равно идёшь."
    };

    // Data log texts (intercepted communications)
    public static readonly string[] DataLogs =
    {
        "ЖУРНАЛ 001 | ДИРЕКТОР:\n«Первичный прорыв подтверждён. Образец Ζ-7 проявил беспрецедентную адаптивность. Вооружённый ответ санкционирован. Помните: он умеет двигаться как мы. Доверяйте инстинктам.»",

        "ЖУРНАЛ 002 | Д-Р ЧЕН:\n«Если ты читаешь это — Дзета добрался до меня первым. Хочу, чтобы ты знал: он никогда не пытался причинить мне боль. Он был просто... любопытен. Может, нам стоило попробовать поговорить с ним, а не резать.»",

        "ЖУРНАЛ 003 | ОХРАННИК МОРОЗОВ:\n«Нам сказали, что это вирус. Потом — что животное. Потом — что нечто разумное. Мы получаем новые инструкции каждые шесть часов. Я устал. Хочу домой.»",

        "ЖУРНАЛ 004 | ЗАСЕКРЕЧЕНО | ДИРЕКТОР:\n«Протокол ПОСЛЕДНИЙ ХОЗЯИН активирован. Все эвакуационные шлюзы запечатаны кроме EVAC-7 в Секторе C. Образец будет направлен туда. Там ждёт команда ликвидации. Образец не должен покинуть объект живым.»",

        "ЖУРНАЛ 005 | Д-Р ЧЕН | ЛИЧНАЯ ЗАПИСЬ:\n«День 340. Ζ-7 прошёл все тесты на интеллект с результатами выше наших моделей. Мы теперь считаем, что он был не первым своего вида на Земле. И не последним — если не считать того, что мы с ним сделали.\nΖ-7 — последний. И он это знает.»"
    };

    // Ongoing in-game hints/flavor
    private static readonly string[] s_ongoingLines =
    {
        "Тело изнашивается. Не жди когда оно сломается.",
        "Охранники не стреляют в своих. Используй это.",
        "Камеры вращаются по шаблону. Учи его.",
        "Высокая тревога означает — кто-то что-то видел. Исчезни.",
        "Учёный не пройдёт через боевой КПП. Охранник — пройдёт.",
        "Паразит уязвим. Три секунды — это меньше чем кажется.",
        "Они ищут тебя. Они не знают, где смотреть."
    };

    private int _entryIndex, _combatIndex, _labIndex, _escapeIndex;

    private void Awake()
    {
        if (s_instance != null && s_instance != this) { Destroy(gameObject); return; }
        s_instance = this;
    }

    public string GetZoneLore(ZoneController.ZoneType zone)
    {
        return zone switch
        {
            ZoneController.ZoneType.GuardOnly     => s_combatLore[_combatIndex++ % s_combatLore.Length],
            ZoneController.ZoneType.ScientistOnly => s_labLore[_labIndex++ % s_labLore.Length],
            ZoneController.ZoneType.Escape        => s_escapeLore[_escapeIndex++ % s_escapeLore.Length],
            _                                     => s_entryHallLore[_entryIndex++ % s_entryHallLore.Length]
        };
    }

    public string GetOngoingHint() => s_ongoingLines[Random.Range(0, s_ongoingLines.Length)];

    private void OnDestroy() { if (s_instance == this) s_instance = null; }
}
