using System.Globalization;
using ClinicApp.Enums;
using ClinicApp.Utils;

namespace ClinicApp.Models;

// Звіт по ОДНІЙ спеціальності: кілька чисел про одну групу лікарів одночасно.
// Можна було б повертати кортеж (Speciality, int, int, decimal), але іменований клас читається краще
// (report.DoctorCount замість report.Item2) і дозволяє додати ToString().
// Клас незмінний: усі властивості лише get, значення задаються в конструкторі.
public class SpecialityReport
{
    public Speciality Speciality { get; }
    public int DoctorCount { get; }
    public int AppointmentCount { get; }
    public decimal TotalRevenue { get; }

    public SpecialityReport(Speciality speciality, int doctorCount, int appointmentCount, decimal totalRevenue)
    {
        Speciality = speciality;
        DoctorCount = doctorCount;
        AppointmentCount = appointmentCount;
        TotalRevenue = totalRevenue;
    }

    // Один рядок за зразком DoctorStats.ToString(): «назва | Лікарів: N | Прийомів: N | Виручка: N грн».
    // Українську назву спеціальності дає ClinicFormatter. InvariantCulture — щоб сума завжди була «1830.00», а не «1830,00».
    public override string ToString()
    {
        string revenue = TotalRevenue.ToString("F2", CultureInfo.InvariantCulture);
        return $"{ClinicFormatter.FormatSpeciality(Speciality)} | Лікарів: {DoctorCount} | Прийомів: {AppointmentCount} | Виручка: {revenue} грн";
    }
}
