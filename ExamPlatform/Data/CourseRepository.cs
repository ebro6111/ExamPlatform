using System;
using System.Collections.Generic;
using System.Data;
using ExamPlatform.Models;
using static ExamPlatform.Data.DatabaseHelper;

namespace ExamPlatform.Data
{
    public static class CourseRepository
    {
        private static Course Map(DataRow r)
        {
            return new Course
            {
                CourseID = r.Val<int>("CourseID"),
                CourseName = r.Val<string>("CourseName"),
                Description = r.Val<string>("Description"),
                TeacherID = r.Val<int?>("TeacherID"),
                TeacherName = r.Val<string>("TeacherName")
            };
        }

        private const string BaseSelect =
            @"SELECT c.CourseID, c.CourseName, c.Description, c.TeacherID, u.FullName AS TeacherName
              FROM Courses c LEFT JOIN Users u ON u.UserID = c.TeacherID";

        /// <summary>teacherId = null returns every course.</summary>
        public static List<Course> GetList(int? teacherId)
        {
            DataTable dt = ExecuteTable(
                BaseSelect + " WHERE (@t IS NULL OR c.TeacherID = @t) ORDER BY c.CourseName",
                PInt("@t", teacherId));
            var list = new List<Course>();
            foreach (DataRow r in dt.Rows) list.Add(Map(r));
            return list;
        }

        public static Course GetById(int id)
        {
            DataTable dt = ExecuteTable(BaseSelect + " WHERE c.CourseID = @id", P("@id", id));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        public static DataTable GetTable(int? teacherId)
        {
            return ExecuteTable(
                @"SELECT c.CourseID, c.CourseName AS Course, c.Description,
                         ISNULL(u.FullName, '(unassigned)') AS Teacher,
                         (SELECT COUNT(*) FROM Enrollments e WHERE e.CourseID = c.CourseID) AS Students
                  FROM Courses c LEFT JOIN Users u ON u.UserID = c.TeacherID
                  WHERE (@t IS NULL OR c.TeacherID = @t)
                  ORDER BY c.CourseName",
                PInt("@t", teacherId));
        }

        public static DataTable GetForStudentTable(int studentId)
        {
            return ExecuteTable(
                @"SELECT c.CourseName AS Course, ISNULL(u.FullName, '-') AS Teacher
                  FROM Enrollments e
                  JOIN Courses c ON c.CourseID = e.CourseID
                  LEFT JOIN Users u ON u.UserID = c.TeacherID
                  WHERE e.StudentID = @s ORDER BY c.CourseName",
                P("@s", studentId));
        }

        public static int Add(Course c)
        {
            object id = ExecuteScalar(
                @"INSERT INTO Courses (CourseName, Description, TeacherID) VALUES (@n, @d, @t);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                P("@n", c.CourseName), P("@d", c.Description), PInt("@t", c.TeacherID));
            return Convert.ToInt32(id);
        }

        public static void Update(Course c)
        {
            ExecuteNonQuery(
                "UPDATE Courses SET CourseName = @n, Description = @d, TeacherID = @t WHERE CourseID = @id",
                P("@n", c.CourseName), P("@d", c.Description), PInt("@t", c.TeacherID), P("@id", c.CourseID));
        }

        public static void Delete(int courseId)
        {
            ExecuteNonQuery("DELETE FROM Courses WHERE CourseID = @id", P("@id", courseId));
        }

        public static List<int> GetEnrolledStudentIds(int courseId)
        {
            DataTable dt = ExecuteTable("SELECT StudentID FROM Enrollments WHERE CourseID = @c", P("@c", courseId));
            var ids = new List<int>();
            foreach (DataRow r in dt.Rows) ids.Add(r.Val<int>("StudentID"));
            return ids;
        }

        public static void SetEnrollments(int courseId, IEnumerable<int> studentIds)
        {
            InTransaction((con, tx) =>
            {
                using (var del = Cmd(con, tx, "DELETE FROM Enrollments WHERE CourseID = @c", P("@c", courseId)))
                    del.ExecuteNonQuery();

                foreach (int sid in studentIds)
                {
                    using (var ins = Cmd(con, tx,
                        "INSERT INTO Enrollments (CourseID, StudentID) VALUES (@c, @s)",
                        P("@c", courseId), P("@s", sid)))
                        ins.ExecuteNonQuery();
                }
            });
        }
    }
}
