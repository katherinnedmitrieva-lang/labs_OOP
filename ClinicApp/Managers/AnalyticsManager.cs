using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Збирає аналітику по лікарях і пацієнтах. Джерела даних (менеджери) отримує ЗЗОВНІ через конструктор
// (dependency injection), а не створює сам: клас не знає, звідки менеджери взялися, і його легко тестувати.
public class AnalyticsManager
{
    private readonly AppointmentManager _appointments;
    private readonly DoctorManager _doctors;
    private readonly PatientManager _patients;

    public AnalyticsManager(AppointmentManager appointments, DoctorManager doctors, PatientManager patients)
    {
        // Перевірка тут, у конструкторі: запит виконується відкладено (під час перебору),
        // тому помилка в аргументах інакше спливла б не там, де її допущено.
        _appointments = appointments ?? throw new ArgumentNullException(nameof(appointments));
        _doctors = doctors ?? throw new ArgumentNullException(nameof(doctors));
        _patients = patients ?? throw new ArgumentNullException(nameof(patients));
    }

    // Статистика по кожному лікарю. Раніше — вкладені цикли з лічильниками (ЯК перебирати), тепер — запит (ЩО отримати):
    // «для кожного лікаря знайди його прийоми, порахуй їх, склади вартість, знайди найпізнішу дату».
    // Лінивість збережено: Select не обчислює нічого, доки не почнеться перебір, і рахує DoctorStats по одному —
    // тож перебір можна зупинити будь-коли (break / Take), а решта лікарів не обчислюватиметься.
    public IEnumerable<DoctorStats> ComputeDoctorStats()
    {
        // Масив прийомів беремо ОДИН раз ПЕРЕД Select: GetAll() кожного разу копіює масив, і виклик усередині Select
        // повторювався б для кожного лікаря. GetAll() повертає масив із «порожніми» (null) комірками —
        // відфільтровуємо їх тут один раз, тож нижче перевіряти на null не потрібно.
        Appointment[] appointments = _appointments.GetAll().Where(a => a != null).ToArray();

        // Лямбда з тілом у фігурних дужках (і return) — бо потрібна проміжна змінна: прийоми поточного лікаря.
        return _doctors.GetAll().Select(d =>
        {
            Appointment[] mine = appointments.Where(a => a.DoctorId == d.Id).ToArray();   // фільтрація

            // Max() на порожній послідовності кидає виняток, тому для лікаря без прийомів — DateTime.MinValue.
            DateTime last = mine.Any() ? mine.Max(a => a.ScheduledAt) : DateTime.MinValue;

            // Count() і Sum() на порожній множині безпечні: 0 і 0. Віртуальний GetCost() дає свою ціну для кожного типу запису.
            return new DoctorStats(d.Id, d.FullName, mine.Count(), mine.Sum(a => a.GetCost()), last);
        });
    }

    // Те саме для пацієнтів: кількість візитів, витрачена сума, дата останнього візиту.
    public IEnumerable<PatientStats> ComputePatientStats()
    {
        Appointment[] appointments = _appointments.GetAll().Where(a => a != null).ToArray();

        return _patients.GetAll().Select(p =>
        {
            Appointment[] visits = appointments.Where(a => a.PatientId == p.Id).ToArray();
            DateTime last = visits.Any() ? visits.Max(a => a.ScheduledAt) : DateTime.MinValue;
            return new PatientStats(p.Id, p.FullName, visits.Count(), visits.Sum(a => a.GetCost()), last);
        });
    }
}
