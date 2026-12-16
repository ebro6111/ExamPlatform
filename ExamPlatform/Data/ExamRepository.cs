using System;
using System.Data;
using ExamPlatform.Models;
using static ExamPlatform.Data.DatabaseHelper;

namespace ExamPlatform.Data
{
    public static class ExamRepository
    {
        private static Exam Map(DataRow r)
        {
            return new Exam
            {
                ExamID = r.Val<int>("ExamID"),
                CourseID = r.Val<int>("CourseID"),
                CourseName = r.Val<string>("CourseName"),
                Title = r.Val<string>("Title"),
                DurationMinutes = r.Val<int>("DurationMinutes"),
                PassPercent = r.Val<int>("PassPercent"),
                ShuffleQuestions = r.Val<bool>("ShuffleQuestions"),
                IsPublished = r.Val<bool>("IsPublished"),
                TotalMarks = r.Val<int>("TotalMarks")
            };
        }

        public static Exam GetById(int id)
        {
            DataTable dt = ExecuteTable(
                @"SELECT e.ExamID, e.CourseID, c.CourseName, e.Title, e.DurationMinutes, e.PassPercent,
                         e.ShuffleQuestions, e.IsPublished,
                         ISNULL((SELECT SUM(q.Marks) FROM Questions q WHERE q.ExamID = e.ExamID), 0) AS TotalMarks
                  FROM Exams e JOIN Courses c ON c.CourseID = e.CourseID
                  WHERE e.ExamID = @id",
                P("@id", id));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        /// <summary>teacherId = null returns every exam.</summary>
        public static DataTable GetTable(int? teacherId)
        {
            return ExecuteTable(
                @"SELECT e.ExamID, e.Title, c.CourseName AS Course, e.DurationMinutes AS [Minutes],
                         (SELECT COUNT(*) FROM Questions q WHERE q.ExamID = e.ExamID) AS Questions,
                         ISNULL((SELECT SUM(q.Marks) FROM Questions q WHERE q.ExamID = e.ExamID), 0) AS [Total Marks],
                         e.PassPercent AS [Pass %], e.IsPublished AS Published
                  FROM Exams e JOIN Courses c ON c.CourseID = e.CourseID
                  WHERE (@t IS NULL OR c.TeacherID = @t)
                  ORDER BY c.CourseName, e.Title",
                PInt("@t", teacherId));
        }

        public static DataTable GetAvailableForStudent(int studentId)
        {
            return ExecuteTable(
                @"SELECT e.ExamID, c.CourseName AS Course, e.Title, e.DurationMinutes AS [Minutes],
                         ISNULL((SELECT SUM(q.Marks) FROM Questions q WHERE q.ExamID = e.ExamID), 0) AS [Total Marks],
                         CASE WHEN EXISTS (SELECT 1 FROM ExamSessions s
                                           WHERE s.ExamID = e.ExamID AND s.StudentID = @s AND s.Status = 'InProgress')
                              THEN 'In progress' ELSE 'Not started' END AS Status
                  FROM Exams e
                  JOIN Courses c ON c.CourseID = e.CourseID
                  JOIN Enrollments en ON en.CourseID = c.CourseID AND en.StudentID = @s
                  WHERE e.IsPublished = 1
                    AND EXISTS (SELECT 1 FROM Questions q WHERE q.ExamID = e.ExamID)
                    AND NOT EXISTS (SELECT 1 FROM ExamSessions s
                                    WHERE s.ExamID = e.ExamID AND s.StudentID = @s
                                      AND s.Status IN ('Submitted', 'Graded'))
                  ORDER BY c.CourseName, e.Title",
                P("@s", studentId));
        }

        public static int Add(Exam e)
        {
            object id = ExecuteScalar(
                @"INSERT INTO Exams (CourseID, Title, DurationMinutes, PassPercent, ShuffleQuestions, IsPublished)
                  VALUES (@c, @t, @d, @p, @sh, @pub);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                P("@c", e.CourseID), P("@t", e.Title), P("@d", e.DurationMinutes), P("@p", e.PassPercent),
                P("@sh", e.ShuffleQuestions), P("@pub", e.IsPublished));
            return Convert.ToInt32(id);
        }

        public static void Update(Exam e)
        {
            ExecuteNonQuery(
                @"UPDATE Exams SET CourseID = @c, Title = @t, DurationMinutes = @d, PassPercent = @p,
                         ShuffleQuestions = @sh, IsPublished = @pub
                  WHERE ExamID = @id",
                P("@c", e.CourseID), P("@t", e.Title), P("@d", e.DurationMinutes), P("@p", e.PassPercent),
                P("@sh", e.ShuffleQuestions), P("@pub", e.IsPublished), P("@id", e.ExamID));
        }

        public static void SetPublished(int examId, bool published)
        {
            ExecuteNonQuery("UPDATE Exams SET IsPublished = @p WHERE ExamID = @id",
                P("@p", published), P("@id", examId));
        }

        public static void Delete(int examId)
        {
            ExecuteNonQuery("DELETE FROM Exams WHERE ExamID = @id", P("@id", examId));
        }

        /// <summary>True when any student has started the exam (questions must then stay unchanged).</summary>
        public static bool HasSessions(int examId)
        {
            object n = ExecuteScalar("SELECT COUNT(*) FROM ExamSessions WHERE ExamID = @id", P("@id", examId));
            return Convert.ToInt32(n) > 0;
        }
    }
}
