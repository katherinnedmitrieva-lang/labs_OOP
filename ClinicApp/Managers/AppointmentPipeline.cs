using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// ФАСАД «фільтр → дія». AppointmentFilter знає, як фільтрувати, AppointmentProcessor — як обробляти, але вони не
// пов'язані: порядок «спершу фільтр, потім дії» кожен складав би сам. Цей клас ховає обидва за простим
// інтерфейсом «опиши умови → опиши дії → запусти». Сам він нічого не вміє — лише делегує двом своїм полям.
public class AppointmentPipeline
{
    private readonly AppointmentFilter _filter;
    private readonly AppointmentProcessor _processor;

    public AppointmentPipeline()
    {
        // Обидва створюються тут, у конструкторі: зовнішньому коду про них знати не потрібно.
        _filter = new AppointmentFilter();
        _processor = new AppointmentProcessor();
    }

    // Додає умову у фільтр (через «і»).
    public AppointmentPipeline Filter(Func<Appointment, bool> predicate)
    {
        _filter.Add(predicate);
        return this;
    }

    // Додає дію в процесор.
    public AppointmentPipeline Then(Action<Appointment> action)
    {
        _processor.Run(action);
        return this;
    }

    // Фільтрує, запускає дії над відібраними записами й повертає, СКІЛЬКИ записів оброблено.
    public int Execute(IEnumerable<Appointment> source)
    {
        // LINQ ліниве: Apply повертає запит, який виконується під час перебору. Якби ми передали його процесору, а потім ще
        // раз перебирали б для підрахунку, фільтр спрацював би ДВІЧІ (а дії, що змінюють записи, могли б вплинути на другий прохід).
        // ToArray() обчислює результат ОДИН раз: масив і обробляється, і дає кількість.
        Appointment[] selected = _filter.Apply(source).ToArray();

        _processor.Execute(selected);
        return selected.Length;
    }

    // Очищає і фільтр, і процесор: конвеєр знову порожній.
    public void Reset()
    {
        _filter.Reset();
        _processor.Clear();
    }
}
