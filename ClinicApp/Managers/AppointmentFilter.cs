using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Збирає умови відбору записів ПО ОДНІЙ і комбінує їх через «і», «або», «не».
// Раніше умови зліплювали в одну лямбду, і скласти їх з окремих частин було неможливо.
// Усередині — лише одне поле: поточний комбінований предикат. Методи Add / And / Or / Negate повертають this,
// тому викликаються ланцюжком (fluent): filter.Add(...).And(...).Or(...).
public class AppointmentFilter
{
    // Поточна комбінована умова. null — фільтр порожній, і він пропускає все.
    private Func<Appointment, bool>? _predicate;

    // Додає умову через «і». Якщо фільтр порожній, умова стає першою.
    public AppointmentFilter Add(Func<Appointment, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        if (_predicate == null)
        {
            _predicate = predicate;
            return this;
        }

        // ПАСТКА ЗАМИКАННЯ. Лямбда зберігає посилання на ЗМІННУ, а не копію значення. Якби тут було
        // a => _predicate(a) && predicate(a), лямбда звернулась би до ПОЛЯ, а після присвоєння поле
        // вже містить цю саму лямбду — вона викликала б сама себе нескінченно (StackOverflowException).
        // Тому поточну умову спершу копіюємо в ЛОКАЛЬНУ змінну: після створення лямбди вона вже не змінюється,
        // і нова умова посилається на ПОПЕРЕДНЮ, а не на поле, яке за мить зміниться.
        Func<Appointment, bool> previous = _predicate;
        _predicate = a => previous(a) && predicate(a);
        return this;
    }

    // Те саме, що Add; існує лише для читабельності ланцюга: .Add(x).And(y).
    public AppointmentFilter And(Func<Appointment, bool> predicate)
    {
        return Add(predicate);
    }

    // Додає умову через «або». Якщо фільтр порожній, умова стає першою (як і в Add): «або» потребує, з чим поєднувати.
    public AppointmentFilter Or(Func<Appointment, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        if (_predicate == null)
        {
            _predicate = predicate;
            return this;
        }

        Func<Appointment, bool> previous = _predicate;   // знову локальна копія — з тієї ж причини, що й в Add
        _predicate = a => previous(a) || predicate(a);
        return this;
    }

    // Заперечує ВСЮ поточну комбіновану умову: (x і y) → не (x і y). Порожній фільтр заперечувати нема чого — нічого не змінюється.
    public AppointmentFilter Negate()
    {
        if (_predicate == null) return this;

        Func<Appointment, bool> previous = _predicate;
        _predicate = a => !previous(a);
        return this;
    }

    // Порожній фільтр повертає всю колекцію, інакше — відібрані записи. Результат ледачий (LINQ): умова
    // спрацює під час перебору. Порожні (null) комірки масиву, який повертає GetAll(), відкидаємо одразу —
    // інакше лямбда на кшталт a => !a.IsPaid упала б на них.
    public IEnumerable<Appointment> Apply(IEnumerable<Appointment> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        IEnumerable<Appointment> existing = source.Where(a => a != null);

        // Умову фіксуємо в локальну змінну зараз: пізніший Reset() чи Add() не змінить уже повернутий запит.
        Func<Appointment, bool>? predicate = _predicate;
        return predicate == null ? existing : existing.Where(predicate);
    }

    // Очищає фільтр: він знову пропускає все.
    public void Reset()
    {
        _predicate = null;
    }
}
