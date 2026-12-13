using System;
using System.Collections.Generic;

namespace CourseStudentRegistration.Models
{
    public static class Cur
    {
        public const string AFN = "AFN";
        public const string USD = "USD";
        public const string Unknown = "";   // legacy data where the currency was never recorded
    }

    public class Student
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string FatherName { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsLegacy { get; set; }
    }

    public class Course
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Fee { get; set; }
        public string Currency { get; set; }
        public int DurationMonths { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public int StudentCount { get; set; }
    }

    /// <summary>One enrollment of a student in a course, with its own frozen fee, discount and exchange rate.</summary>
    public class EnrollmentView
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int CourseId { get; set; }
        public string StudentName { get; set; }
        public string FatherName { get; set; }
        public string Phone { get; set; }
        public string CourseName { get; set; }
        public DateTime EnrollDate { get; set; }
        public decimal Fee { get; set; }
        public decimal Discount { get; set; }
        public string Currency { get; set; }
        public decimal Rate { get; set; }
        public string Notes { get; set; }
        public bool IsLegacy { get; set; }
        /// <summary>Total paid, expressed in the enrollment currency.</summary>
        public decimal Paid { get; set; }

        public decimal NetFee { get { return Math.Max(0m, Fee - Discount); } }
        public decimal Remaining { get { return Math.Max(0m, NetFee - Paid); } }
        public bool CurrencyUnknown { get { return string.IsNullOrEmpty(Currency); } }
    }

    public class PaymentView
    {
        public int Id { get; set; }
        public int EnrollmentId { get; set; }
        public int StudentId { get; set; }
        public int CourseId { get; set; }
        public string StudentName { get; set; }
        public string CourseName { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public decimal Rate { get; set; }
        public string Notes { get; set; }
        public bool IsLegacy { get; set; }
        public bool CurrencyUnknown { get { return string.IsNullOrEmpty(Currency); } }
    }

    public class MonthPoint
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
    }

    /// <summary>Numbers shown on the "Final Balance" (dashboard) page. All money is in the display currency.</summary>
    public class DashboardStats
    {
        public int TotalStudents { get; set; }
        public int TotalCourses { get; set; }
        public int TotalEnrollments { get; set; }
        public decimal TotalFees { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalRemaining { get; set; }
        public int LegacyUnknownCurrencyCount { get; set; }
        public string DisplayCurrency { get; set; }
        public List<MonthPoint> MonthlyPayments { get; set; }
        public List<EnrollmentView> RecentEnrollments { get; set; }
        public List<PaymentView> RecentPayments { get; set; }

        public DashboardStats()
        {
            MonthlyPayments = new List<MonthPoint>();
            RecentEnrollments = new List<EnrollmentView>();
            RecentPayments = new List<PaymentView>();
        }
    }
}
