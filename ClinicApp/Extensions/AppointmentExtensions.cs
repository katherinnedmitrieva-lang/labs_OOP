using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Extensions;

// Умови відбору записів, названі одним словом і написані ОДИН раз. Раніше «неоплачені майбутні прийоми» щоразу
// писали LINQ-умовою вручну (у п'яти місцях); тепер це source.Unpaid().Upcoming(). Умова змінилась — правимо тут.
//
// Метод розширення — static-метод у static-класі з параметром this. Викликається так, ніби завжди був
// у типі: source.Unpaid() замість AppointmentExtensions.Unpaid(source). Так влаштований увесь LINQ.
// Усі методи (крім TotalCost) повертають IEnumerable<Appointment>, тому ланцюжаться; обчислення ліниве.
public static class AppointmentExtensions
{
    // Не оплачено і не скасовано. Скасований запис ніхто не оплачуватиме, тож у неоплачені він не потрапляє.
    public static IEnumerable<Appointment> Unpaid(this IEnumerable<Appointment> source)
    {
        return Existing(source).Where(a => !a.IsPaid && !a.IsCancelled);
    }

    // Майбутні: дата попереду і запис ще активний (IsUpcoming уже враховує обидві умови).
    public static IEnumerable<Appointment> Upcoming(this IEnumerable<Appointment> source)
    {
        return Existing(source).Where(a => a.IsUpcoming);
    }

    // Параметр doctorId потрапляє всередину лямбди — це ЗАМИКАННЯ: лямбда «пам'ятає» doctorId
    // і після завершення методу, коли запит нарешті виконується.
    public static IEnumerable<Appointment> ByDoctor(this IEnumerable<Appointment> source, int doctorId)
    {
        return Existing(source).Where(a => a.DoctorId == doctorId);
    }

    public static IEnumerable<Appointment> ByPatient(this IEnumerable<Appointment> source, int patientId)
    {
        return Existing(source).Where(a => a.PatientId == patientId);
    }

    // Прострочені: дата вже в минулому, а запис не скасовано і не оплачено. «Прострочений» — це не просто
    // «в минулому»: оплачений чи скасований запис боргу не створює. Поточний час беремо один раз на виклик,
    // щоб усі записи порівнювались з одним моментом.
    public static IEnumerable<Appointment> Overdue(this IEnumerable<Appointment> source)
    {
        DateTime now = DateTime.Now;
        return Existing(source).Where(a => a.ScheduledAt < now && !a.IsCancelled && !a.IsPaid);
    }

    // Суворо дорожчі за minCost (GetCost() > minCost): запис рівно за minCost не включається.
    public static IEnumerable<Appointment> CostAbove(this IEnumerable<Appointment> source, decimal minCost)
    {
        return Existing(source).Where(a => a.GetCost() > minCost);
    }

    // «Термінальний» метод: повертає число, а не продовження ланцюга, тому ним ланцюг закінчується.
    // Порожня послідовність дає 0. GetCost() віртуальний — кожен тип запису додає свою ціну.
    public static decimal TotalCost(this IEnumerable<Appointment> source)
    {
        return Existing(source).Sum(a => a.GetCost());
    }

    // Спільна «прокладка» для всіх методів. AppointmentManager.GetAll() повертає масив із порожніми (null) комірками,
    // тож без цього фільтра звичайний виклик GetAll().Unpaid() упав би з NullReferenceException.
    // Перевірка source — одразу під час виклику (методи не є ітераторами), а не пізніше під час перебору.
    private static IEnumerable<Appointment> Existing(IEnumerable<Appointment> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Where(a => a != null);
    }
}
