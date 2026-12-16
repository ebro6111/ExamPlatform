using System.Collections.Generic;
using System.Data;
using ExamPlatform.Models;
using static ExamPlatform.Data.DatabaseHelper;

namespace ExamPlatform.Data
{
    public static class AnswerRepository
    {
        public static List<Answer> GetBySession(int sessionId)
        {
            DataTable dt = ExecuteTable(
                @"SELECT AnswerID, SessionID, QuestionID, SelectedOptionID, AnswerText, MarksAwarded, Feedback
                  FROM Answers WHERE SessionID = @s",
                P("@s", sessionId));
            var list = new List<Answer>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new Answer
                {
                    AnswerID = r.Val<int>("AnswerID"),
                    SessionID = r.Val<int>("SessionID"),
                    QuestionID = r.Val<int>("QuestionID"),
                    SelectedOptionID = r.Val<int?>("SelectedOptionID"),
                    AnswerText = r.Val<string>("AnswerText"),
                    MarksAwarded = r.Val<decimal?>("MarksAwarded"),
                    Feedback = r.Val<string>("Feedback")
                });
            }
            return list;
        }

        /// <summary>Insert or update the student's answer. Ignored once the session is no longer in progress.</summary>
        public static void Save(int sessionId, int questionId, int? selectedOptionId, string answerText)
        {
            ExecuteNonQuery(
                @"IF NOT EXISTS (SELECT 1 FROM ExamSessions WHERE SessionID = @s AND Status = 'InProgress') RETURN;
                  IF EXISTS (SELECT 1 FROM Answers WHERE SessionID = @s AND QuestionID = @q)
                      UPDATE Answers SET SelectedOptionID = @o, AnswerText = @t
                      WHERE SessionID = @s AND QuestionID = @q;
                  ELSE
                      INSERT INTO Answers (SessionID, QuestionID, SelectedOptionID, AnswerText)
                      VALUES (@s, @q, @o, @t);",
                P("@s", sessionId), P("@q", questionId), PInt("@o", selectedOptionId), P("@t", answerText));
        }

        /// <summary>Essay answers still waiting for a teacher's mark. teacherId = null means all teachers.</summary>
        public static DataTable GetUngradedEssays(int? teacherId)
        {
            return ExecuteTable(
                @"SELECT a.AnswerID, s.SessionID, u.FullName AS Student, e.Title AS Exam,
                         q.QuestionText AS Question, a.AnswerText AS Answer, q.Marks AS [Max Marks]
                  FROM Answers a
                  JOIN Questions q ON q.QuestionID = a.QuestionID AND q.QuestionType = 'Essay'
                  JOIN ExamSessions s ON s.SessionID = a.SessionID AND s.Status = 'Submitted'
                  JOIN Exams e ON e.ExamID = s.ExamID
                  JOIN Courses c ON c.CourseID = e.CourseID
                  JOIN Users u ON u.UserID = s.StudentID
                  WHERE a.MarksAwarded IS NULL AND (@t IS NULL OR c.TeacherID = @t)
                  ORDER BY s.EndTime, a.AnswerID",
                PInt("@t", teacherId));
        }

        public static void AwardMarks(int answerId, decimal marks, string feedback)
        {
            ExecuteNonQuery(
                @"UPDATE a SET a.MarksAwarded = CASE WHEN @m > q.Marks THEN q.Marks
                                                     WHEN @m < 0 THEN 0 ELSE @m END,
                               a.Feedback = @f
                  FROM Answers a JOIN Questions q ON q.QuestionID = a.QuestionID
                  WHERE a.AnswerID = @a",
                PDecimal("@m", marks), P("@f", string.IsNullOrWhiteSpace(feedback) ? null : feedback),
                P("@a", answerId));
        }
    }
}
