using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using static ExamPlatform.Data.DatabaseHelper;

namespace ExamPlatform.Data
{
    public class StatItem
    {
        public string Title { get; private set; }
        public string Value { get; private set; }

        public StatItem(string title, string value)
        {
            Title = title;
            Value = value;
        }
    }

    /// <summary>Numbers shown on the Overview pages of the dashboards.</summary>
    public static class StatsRepository
    {
        private static string Count(string sql, params SqlParameter[] ps)
        {
            return Convert.ToInt32(ExecuteScalar(sql, ps)).ToString();
        }

        public static List<StatItem> ForAdmin()
        {
            return new List<StatItem>
            {
                new StatItem("Teachers", Count("SELECT COUNT(*) FROM Users WHERE Role = 'Teacher'")),
                new StatItem("Students", Count("SELECT COUNT(*) FROM Users WHERE Role = 'Student'")),
                new StatItem("Courses", Count("SELECT COUNT(*) FROM Courses")),
                new StatItem("Exams", Count("SELECT COUNT(*) FROM Exams")),
                new StatItem("Exams taken", Count("SELECT COUNT(*) FROM ExamSessions WHERE Status <> 'InProgress'")),
                new StatItem("Waiting for grading", Count("SELECT COUNT(*) FROM ExamSessions WHERE Status = 'Submitted'"))
            };
        }

        public static List<StatItem> ForTeacher(int teacherId)
        {
            return new List<StatItem>
            {
                new StatItem("My courses", Count("SELECT COUNT(*) FROM Courses WHERE TeacherID = @t", P("@t", teacherId))),
                new StatItem("My students", Count(
                    @"SELECT COUNT(DISTINCT en.StudentID) FROM Enrollments en
                      JOIN Courses c ON c.CourseID = en.CourseID WHERE c.TeacherID = @t", P("@t", teacherId))),
                new StatItem("My exams", Count(
                    @"SELECT COUNT(*) FROM Exams e JOIN Courses c ON c.CourseID = e.CourseID
                      WHERE c.TeacherID = @t", P("@t", teacherId))),
                new StatItem("Essays to grade", Count(
                    @"SELECT COUNT(*) FROM Answers a
                      JOIN Questions q ON q.QuestionID = a.QuestionID AND q.QuestionType = 'Essay'
                      JOIN ExamSessions s ON s.SessionID = a.SessionID AND s.Status = 'Submitted'
                      JOIN Exams e ON e.ExamID = s.ExamID
                      JOIN Courses c ON c.CourseID = e.CourseID
                      WHERE a.MarksAwarded IS NULL AND c.TeacherID = @t", P("@t", teacherId)))
            };
        }

        public static List<StatItem> ForStudent(int studentId)
        {
            object avg = ExecuteScalar(
                @"SELECT AVG(CASE WHEN TotalMarks = 0 THEN 0 ELSE Score * 100.0 / TotalMarks END)
                  FROM ExamSessions WHERE StudentID = @s AND Status = 'Graded'", P("@s", studentId));
            string average = (avg == null || avg == DBNull.Value) ? "-" : Convert.ToDouble(avg).ToString("0.0") + "%";

            return new List<StatItem>
            {
                new StatItem("My courses", Count("SELECT COUNT(*) FROM Enrollments WHERE StudentID = @s", P("@s", studentId))),
                new StatItem("Exams available", ExamRepository.GetAvailableForStudent(studentId).Rows.Count.ToString()),
                new StatItem("Exams completed", Count(
                    "SELECT COUNT(*) FROM ExamSessions WHERE StudentID = @s AND Status <> 'InProgress'", P("@s", studentId))),
                new StatItem("Average score", average)
            };
        }
    }
}
