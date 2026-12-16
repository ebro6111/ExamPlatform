using System;

namespace ExamPlatform.Models
{
    public static class SessionStatus
    {
        public const string InProgress = "InProgress";
        public const string Submitted = "Submitted";   // waiting for essay grading
        public const string Graded = "Graded";
    }

    public class ExamSession
    {
        public int SessionID { get; set; }
        public int ExamID { get; set; }
        public int StudentID { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Status { get; set; }
        public decimal Score { get; set; }
        public decimal TotalMarks { get; set; }
    }
}
