using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Extensions;

// Фільтрація пацієнтів, названа методами (раніше була розкидана по коду або відсутня).
public static class PatientExtensions
{
    // Вік 18 і більше (IsAdult — це Age >= 18).
    public static IEnumerable<Patient> Adults(this IEnumerable<Patient> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Where(p => p != null && p.IsAdult);
    }

    public static IEnumerable<Patient> ByBloodType(this IEnumerable<Patient> source, BloodType bloodType)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Where(p => p != null && p.BloodType == bloodType);
    }

    // Пацієнти, у яких є хоч один запис. Прийоми передаються ПАРАМЕТРОМ, а не беруться з клініки напряму:
    // метод розширення не повинен знати, звідки беруться дані — він працює з будь-якою колекцією записів.
    public static IEnumerable<Patient> WithAppointments(this IEnumerable<Patient> source, IEnumerable<Appointment> appointments)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(appointments);

        // Колекцію записів фіксуємо в масив ОДИН раз: Any нижче викликається для кожного пацієнта, і ледача
        // послідовність без цього перераховувалась би заново щоразу. Порожні (null) комірки GetAll() відкидаємо.
        Appointment[] existing = appointments.Where(a => a != null).ToArray();

        // Any зупиняється на першому збігу: нам не потрібно рахувати записи, досить знати, що вони є.
        return source.Where(p => p != null && existing.Any(a => a.PatientId == p.Id));
    }
}
