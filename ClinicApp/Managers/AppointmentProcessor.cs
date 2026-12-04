using System;
using System.Collections.Generic;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Накопичує дії над записом і виконує їх усі разом. Дії визначаються під час роботи програми, тому замість
// фіксованого foreach із дією всередині тут список дій: List<Action<Appointment>>.
// Run / RunIf / Combine повертають this — їх можна ланцюжити.
public class AppointmentProcessor
{
    private readonly List<Action<Appointment>> _actions = new List<Action<Appointment>>();

    // Додає дію в список.
    public AppointmentProcessor Run(Action<Appointment> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _actions.Add(action);
        return this;
    }

    // Додає ОДНУ дію, що виконує action лише для записів, які задовольняють predicate.
    // Нічого не виконується зараз: ми будуємо НОВУ лямбду й кладемо її в список; умова перевіриться пізніше, під час Execute.
    // predicate й action потрапляють у лямбду як замикання, тож вона пам'ятає їх до самого виконання.
    public AppointmentProcessor RunIf(Func<Appointment, bool> predicate, Action<Appointment> action)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(action);

        _actions.Add(appointment =>
        {
            if (predicate(appointment)) action(appointment);
        });
        return this;
    }

    // Додає ОДНУ дію, що викликає first, потім second. Це дія, побудована з двох інших: у списку вона займає одне місце,
    // а виконується як пара (відрізняється від двох окремих Run тим, що пару можна передати далі як одну дію, наприклад в RunIf).
    public AppointmentProcessor Combine(Action<Appointment> first, Action<Appointment> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        _actions.Add(appointment =>
        {
            first(appointment);
            second(appointment);
        });
        return this;
    }

    // Для кожного запису виконує всі дії зі списку: зовнішній цикл — по записах, внутрішній — по діях,
    // тож над одним записом спершу відпрацюють усі дії, і лише потім береться наступний запис.
    // Список дій не очищується сам: повторний Execute виконає їх ще раз (для цього є Clear).
    public void Execute(IEnumerable<Appointment> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        // Знімок списку дій: якщо дія сама додасть чи очистить дії, перебір не зламається (змінювати List під час foreach не можна).
        Action<Appointment>[] actions = _actions.ToArray();

        foreach (Appointment appointment in source)
        {
            if (appointment == null) continue;   // порожні комірки масиву GetAll()

            foreach (Action<Appointment> action in actions)
            {
                action(appointment);
            }
        }
    }

    // Очищає список дій.
    public void Clear()
    {
        _actions.Clear();
    }
}
