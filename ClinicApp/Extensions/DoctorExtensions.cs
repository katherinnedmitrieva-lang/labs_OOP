using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Extensions;

// Фільтрація лікарів, названа методами.
public static class DoctorExtensions
{
    public static IEnumerable<Doctor> BySpeciality(this IEnumerable<Doctor> source, Speciality speciality)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Where(d => d != null && d.Speciality == speciality);
    }

    // Лікарі, які зараз у робочий час (IsAvailableNow).
    public static IEnumerable<Doctor> Available(this IEnumerable<Doctor> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return source.Where(d => d != null && d.IsAvailableNow);
    }

    // Лікарі, у яких є хоч один запис. Колекція записів — параметр, як і в PatientExtensions.
    public static IEnumerable<Doctor> WithAppointments(this IEnumerable<Doctor> source, IEnumerable<Appointment> appointments)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(appointments);

        Appointment[] existing = appointments.Where(a => a != null).ToArray();
        return source.Where(d => d != null && existing.Any(a => a.DoctorId == d.Id));
    }
}
