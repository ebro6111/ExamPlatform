using System;
using System.Data;
using ExamPlatform.Models;
using static ExamPlatform.Data.DatabaseHelper;

namespace ExamPlatform.Data
{
    public static class ExamSessionRepository
    {
        private static ExamSession Map(DataRow r)
        {
            return new ExamSession
            {
                SessionID = r.Val<int>("SessionID"),
                ExamID = r.Val<int>("ExamID"),
                StudentID = r.Val<int>("StudentID"),
                StartTime = r.Val<DateTime>("StartTime"),
                EndTime = r.Val<DateTime?>("EndTime"),
                Status = r.Val<string>("Status"),
                Score = r.Val<decimal>("Score"),
                TotalMarks = r.Val<decimal>("TotalMarks")
            };
        }

        public static ExamSession GetById(int sessionId)
        {
            DataTable dt = ExecuteTable("SELECT * FROM ExamSessions WHERE SessionID = @id", P("@id", sessionId));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        public static ExamSession GetInProgress(int examId, int studentId)
        {
            DataTable dt = ExecuteTable(
                @"SELECT TOP 1 * FROM ExamSessions
                  WHERE ExamID = @e AND StudentID = @s AND Status = 'InProgress'
                  ORDER BY SessionID",
                P("@e", examId), P("@s", studentId));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        /// <summary>Starts a new session, or resumes the one still in progress.</summary>
        public static ExamSession Start(int examId, int studentId)
        {
            ExamSession existing = GetInProgress(examId, studentId);
            if (existing != null) return existing;

            int allowed = Convert.ToInt32(ExecuteScalar(
                @"SELECT COUNT(*) FROM Exams e
                  JOIN Enrollments en ON en.CourseID = e.CourseID
                  WHERE e.ExamID = @e AND e.IsPublished = 1 AND en.StudentID = @s",
                P("@e", examId), P("@s", studentId)));
            if (allowed == 0)
                throw new InvalidOperationException("This exam is not available to you.");

            int taken = Convert.ToInt32(ExecuteScalar(
                @"SELECT COUNT(*) FROM ExamSessions
                  WHERE ExamID = @e AND StudentID = @s AND Status IN ('Submitted', 'Graded')",
                P("@e", examId), P("@s", studentId)));
            if (taken > 0)
                throw new InvalidOperationException("You have already taken this exam.");

            object id = ExecuteScalar(
                @"INSERT INTO ExamSessions (ExamID, StudentID, StartTime, Status)
                  VALUES (@e, @s, GETDATE(), 'InProgress');
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                P("@e", examId), P("@s", studentId));
            return GetById(Convert.ToInt32(id));
        }

        /// <summary>Auto-grades multiple-choice answers, closes the session and totals the score.</summary>
        public static void Submit(int sessionId)
        {
            ExecuteNonQuery(
                @"UPDATE a SET a.MarksAwarded = CASE WHEN ISNULL(o.IsCorrect, 0) = 1 THEN q.Marks ELSE 0 END
                  FROM Answers a
                  JOIN Questions q ON q.QuestionID = a.QuestionID
                  LEFT JOIN Options o ON o.OptionID = a.SelectedOptionID
                  WHERE a.SessionID = @s AND q.QuestionType = 'MCQ';

                  UPDATE a SET a.MarksAwarded = 0
                  FROM Answers a JOIN Questions q ON q.QuestionID = a.QuestionID
                  WHERE a.SessionID = @s AND q.QuestionType = 'Essay'
                    AND (a.AnswerText IS NULL OR LTRIM(RTRIM(a.AnswerText)) = '');

                  UPDATE ExamSessions SET EndTime = GETDATE(), Status = 'Submitted'
                  WHERE SessionID = @s AND Status = 'InProgress';",
                P("@s", sessionId));
            RecalculateScore(sessionId);
        }

        /// <summary>Recomputes Score/TotalMarks and sets Status to Graded when nothing is pending.</summary>
        public static void RecalculateScore(int sessionId)
        {
            ExecuteNonQuery(
                @"UPDATE s SET
                      s.Score = ISNULL((SELECT SUM(a.MarksAwarded) FROM Answers a WHERE a.SessionID = s.SessionID), 0),
                      s.TotalMarks = ISNULL((SELECT SUM(q.Marks) FROM Questions q WHERE q.ExamID = s.ExamID), 0),
                      s.Status = CASE
                          WHEN s.Status = 'InProgress' THEN 'InProgress'
                          WHEN EXISTS (SELECT 1 FROM Answers a WHERE a.SessionID = s.SessionID AND a.MarksAwarded IS NULL)
                               THEN 'Submitted'
                          ELSE 'Graded' END
                  FROM ExamSessions s WHERE s.SessionID = @s",
                P("@s", sessionId));
        }

        private const string ResultColumns =
            @"s.SessionID, c.CourseName AS Course, e.Title AS Exam, s.Score, s.TotalMarks AS [Total],
              CAST(CASE WHEN s.TotalMarks = 0 THEN 0 ELSE s.Score * 100.0 / s.TotalMarks END AS DECIMAL(5,1)) AS [Percent],
              s.Status,
              CASE WHEN s.Status <> 'Graded' THEN '-'
                   WHEN s.TotalMarks > 0 AND s.Score * 100.0 / s.TotalMarks >= e.PassPercent THEN 'Pass'
                   ELSE 'Fail' END AS Result,
              s.StartTime AS [Date]";

        public static DataTable GetStudentResults(int studentId)
        {
            return ExecuteTable(
                "SELECT " + ResultColumns + @"
                 FROM ExamSessions s
                 JOIN Exams e ON e.ExamID = s.ExamID
                 JOIN Courses c ON c.CourseID = e.CourseID
                 WHERE s.StudentID = @s AND s.Status <> 'InProgress'
                 ORDER BY s.StartTime DESC",
                P("@s", studentId));
        }

        /// <summary>teacherId = null returns all results (admin).</summary>
        public static DataTable GetResults(int? teacherId)
        {
            return ExecuteTable(
                @"SELECT s.SessionID, u.FullName AS Student, c.CourseName AS Course, e.Title AS Exam,
                         s.Score, s.TotalMarks AS [Total],
                         CAST(CASE WHEN s.TotalMarks = 0 THEN 0 ELSE s.Score * 100.0 / s.TotalMarks END AS DECIMAL(5,1)) AS [Percent],
                         s.Status,
                         CASE WHEN s.Status <> 'Graded' THEN '-'
                              WHEN s.TotalMarks > 0 AND s.Score * 100.0 / s.TotalMarks >= e.PassPercent THEN 'Pass'
                              ELSE 'Fail' END AS Result,
                         s.StartTime AS [Date]
                  FROM ExamSessions s
                  JOIN Exams e ON e.ExamID = s.ExamID
                  JOIN Courses c ON c.CourseID = e.CourseID
                  JOIN Users u ON u.UserID = s.StudentID
                  WHERE s.Status <> 'InProgress' AND (@t IS NULL OR c.TeacherID = @t)
                  ORDER BY s.StartTime DESC",
                PInt("@t", teacherId));
        }
    }
}
