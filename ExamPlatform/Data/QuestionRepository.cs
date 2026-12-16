using System;
using System.Collections.Generic;
using System.Data;
using ExamPlatform.Models;
using static ExamPlatform.Data.DatabaseHelper;

namespace ExamPlatform.Data
{
    public static class QuestionRepository
    {
        public static List<Question> GetByExam(int examId)
        {
            DataTable qt = ExecuteTable(
                @"SELECT QuestionID, ExamID, QuestionText, QuestionType, Marks, OrderNo
                  FROM Questions WHERE ExamID = @e ORDER BY OrderNo, QuestionID",
                P("@e", examId));
            DataTable ot = ExecuteTable(
                @"SELECT o.OptionID, o.QuestionID, o.OptionText, o.IsCorrect
                  FROM Options o JOIN Questions q ON q.QuestionID = o.QuestionID
                  WHERE q.ExamID = @e ORDER BY o.OptionID",
                P("@e", examId));

            var byId = new Dictionary<int, Question>();
            var list = new List<Question>();
            foreach (DataRow r in qt.Rows)
            {
                var q = new Question
                {
                    QuestionID = r.Val<int>("QuestionID"),
                    ExamID = r.Val<int>("ExamID"),
                    QuestionText = r.Val<string>("QuestionText"),
                    QuestionType = r.Val<string>("QuestionType"),
                    Marks = r.Val<int>("Marks"),
                    OrderNo = r.Val<int>("OrderNo")
                };
                byId[q.QuestionID] = q;
                list.Add(q);
            }

            foreach (DataRow r in ot.Rows)
            {
                Question q;
                if (byId.TryGetValue(r.Val<int>("QuestionID"), out q))
                {
                    q.Options.Add(new Option
                    {
                        OptionID = r.Val<int>("OptionID"),
                        QuestionID = q.QuestionID,
                        OptionText = r.Val<string>("OptionText"),
                        IsCorrect = r.Val<bool>("IsCorrect")
                    });
                }
            }
            return list;
        }

        private static void InsertOptions(System.Data.SqlClient.SqlConnection con,
            System.Data.SqlClient.SqlTransaction tx, int questionId, IEnumerable<Option> options)
        {
            foreach (Option o in options)
            {
                using (var cmd = Cmd(con, tx,
                    "INSERT INTO Options (QuestionID, OptionText, IsCorrect) VALUES (@q, @t, @c)",
                    P("@q", questionId), P("@t", o.OptionText), P("@c", o.IsCorrect)))
                    cmd.ExecuteNonQuery();
            }
        }

        public static int Add(Question q)
        {
            int newId = 0;
            InTransaction((con, tx) =>
            {
                using (var cmd = Cmd(con, tx,
                    @"INSERT INTO Questions (ExamID, QuestionText, QuestionType, Marks, OrderNo)
                      VALUES (@e, @t, @ty, @m, (SELECT ISNULL(MAX(OrderNo), 0) + 1 FROM Questions WHERE ExamID = @e));
                      SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    P("@e", q.ExamID), P("@t", q.QuestionText), P("@ty", q.QuestionType), P("@m", q.Marks)))
                {
                    newId = Convert.ToInt32(cmd.ExecuteScalar());
                }
                InsertOptions(con, tx, newId, q.Options);
            });
            return newId;
        }

        public static void Update(Question q)
        {
            InTransaction((con, tx) =>
            {
                using (var cmd = Cmd(con, tx,
                    "UPDATE Questions SET QuestionText = @t, QuestionType = @ty, Marks = @m WHERE QuestionID = @id",
                    P("@t", q.QuestionText), P("@ty", q.QuestionType), P("@m", q.Marks), P("@id", q.QuestionID)))
                    cmd.ExecuteNonQuery();

                using (var del = Cmd(con, tx, "DELETE FROM Options WHERE QuestionID = @id", P("@id", q.QuestionID)))
                    del.ExecuteNonQuery();

                InsertOptions(con, tx, q.QuestionID, q.Options);
            });
        }

        public static void Delete(int questionId)
        {
            ExecuteNonQuery("DELETE FROM Questions WHERE QuestionID = @id", P("@id", questionId));
        }
    }
}
