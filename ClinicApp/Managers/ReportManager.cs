using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Звіти «іншої природи» (групування, топ-N, виручка по місяцях). AnalyticsManager відповідає за статистику
// по лікарях і пацієнтах для сортування, а цей клас — за агреговані звіти: кожен звіт — один вираз запиту, без циклів.
// Джерела даних ті самі, що й в AnalyticsManager, і передаються ззовні через конструктор.
public class ReportManager
{
    private readonly AppointmentManager _appointments;
    private readonly DoctorManager _doctors;
    private readonly PatientManager _patients;
    private readonly AnalyticsManager _analytics;

    public ReportManager(AppointmentManager appointments, DoctorManager doctors, PatientManager patients)
    {
        _appointments = appointments ?? throw new ArgumentNullException(nameof(appointments));
        _doctors = doctors ?? throw new ArgumentNullException(nameof(doctors));
        _patients = patients ?? throw new ArgumentNullException(nameof(patients));

        // Статистика по лікарях (прийоми, виручка, остання дата) для топу потрібна та сама, що й для сортування.
        // Не дублюємо її логіку, а перевикористовуємо AnalyticsManager з тих самих джерел даних.
        _analytics = new AnalyticsManager(appointments, doctors, patients);
    }

    // Для кожної спеціальності: кількість лікарів, їхніх прийомів і виручка; найприбутковіші — першими.
    // Порожні дані (немає лікарів) — порожня послідовність, а не null і не виняток.
    public IEnumerable<SpecialityReport> GetSpecialityStats()
    {
        Appointment[] appointments = GetAppointments();

        return _doctors.GetAll()
            .GroupBy(d => d.Speciality)   // «стопка» лікарів на кожну спеціальність; g.Key — спеціальність (enum)
            .Select(g =>
            {
                // Прийоми цієї спеціальності = прийоми будь-кого з її лікарів: збираємо ID лікарів групи й шукаємо їх у прийомах.
                int[] doctorIds = g.Select(d => d.Id).ToArray();
                Appointment[] groupAppointments = appointments.Where(a => doctorIds.Contains(a.DoctorId)).ToArray();

                return new SpecialityReport(g.Key, g.Count(), groupAppointments.Count(), groupAppointments.Sum(a => a.GetCost()));
            })
            .OrderByDescending(r => r.TotalRevenue)   // за виручкою спадно
            .ThenBy(r => r.Speciality);               // при рівній виручці порядок визначений, а не випадковий
    }

    // Ім'я лікаря з найбільшою кількістю прийомів. null — лише коли лікарів немає взагалі.
    // FirstOrDefault (на відміну від First) на порожній послідовності не кидає виняток, а повертає null.
    public string? FindBusiestDoctorName()
    {
        DoctorStats? busiest = _analytics.ComputeDoctorStats()
            .OrderByDescending(s => s.AppointmentCount)
            .FirstOrDefault();

        return busiest?.DoctorName;
    }

    // Імена пацієнтів, у яких щонайменше minVisits прийомів; найактивніші — першими, за рівної активності — за алфавітом.
    // Пацієнти без жодного прийому сюди не потрапляють: вони не мають групи прийомів, а Join — внутрішнє з'єднання.
    public IEnumerable<string> GetPatientsWithMultipleVisits(int minVisits)
    {
        return GetAppointments()
            .GroupBy(a => a.PatientId)               // прийоми, розкладені «стопками» за пацієнтом
            .Where(g => g.Count() >= minVisits)      // залишаємо стопки достатньої висоти
            .Join(_patients.GetAll(),                // JOIN: група прийомів ↔ пацієнт
                  g => g.Key,                        //   ключ групи — PatientId
                  p => p.Id,                         //   ключ пацієнта — Id
                  (g, p) => new { p.FullName, Visits = g.Count() })
            .OrderByDescending(x => x.Visits)
            .ThenBy(x => x.FullName)
            .Select(x => x.FullName);
    }

    // n лікарів з найбільшою виручкою. Take ставиться ПІСЛЯ сортування, інакше ми взяли б просто перших n лікарів.
    // n <= 0 дає порожній результат, n більше за кількість лікарів — усіх лікарів.
    public IEnumerable<DoctorStats> GetTopEarners(int n)
    {
        return _analytics.ComputeDoctorStats()
            .OrderByDescending(s => s.TotalRevenue)
            .Take(n);
    }

    // Чи є хоч один терміновий прийом. Any зупиняється на першому збігу (Count(...) > 0 перебирав би все).
    // Порожні комірки масиву (null) безпечні: null is UrgentAppointment — просто false.
    public bool HasAnyUrgentAppointments()
    {
        return _appointments.GetAll().Any(a => a is UrgentAppointment);
    }

    // Унікальні спеціальності лікарів клініки, упорядковані (за порядком оголошення в enum).
    public IEnumerable<Speciality> GetActiveSpecialities()
    {
        return _doctors.GetAll()
            .Select(d => d.Speciality)
            .Distinct()
            .OrderBy(s => s);
    }

    // Виручка по кожному місяцю, за роком, потім за місяцем. Місяці без прийомів у звіт не потрапляють.
    public IEnumerable<(int Year, int Month, decimal Total)> GetMonthlyRevenue()
    {
        return GetAppointments()
            // Анонімний тип як ключ групування: рік і місяць разом. Два анонімні об'єкти з однаковими
            // значеннями полів вважаються рівними, тому прийоми одного місяця потрапляють в одну групу.
            .GroupBy(a => new { a.ScheduledAt.Year, a.ScheduledAt.Month })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .Select(g => (Year: g.Key.Year, Month: g.Key.Month, Total: g.Sum(a => a.GetCost())));
    }

    // Усі прийоми без «порожніх» (null) комірок масиву. Масив беремо один раз на звіт — не всередині запиту.
    private Appointment[] GetAppointments()
    {
        return _appointments.GetAll().Where(a => a != null).ToArray();
    }
}
