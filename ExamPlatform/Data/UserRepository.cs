using System;
using System.Collections.Generic;
using System.Data;
using ExamPlatform.Models;
using ExamPlatform.Services;
using static ExamPlatform.Data.DatabaseHelper;

namespace ExamPlatform.Data
{
    public static class UserRepository
    {
        private static User Map(DataRow r)
        {
            return new User
            {
                UserID = r.Val<int>("UserID"),
                FullName = r.Val<string>("FullName"),
                Username = r.Val<string>("Username"),
                PasswordHash = r.Val<string>("PasswordHash"),
                Role = r.Val<string>("Role"),
                MustChangePassword = r.Val<bool>("MustChangePassword"),
                IsActive = r.Val<bool>("IsActive")
            };
        }

        public static User GetByUsername(string username)
        {
            DataTable dt = ExecuteTable("SELECT * FROM Users WHERE Username = @u", P("@u", username));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        public static User GetById(int id)
        {
            DataTable dt = ExecuteTable("SELECT * FROM Users WHERE UserID = @id", P("@id", id));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        public static DataTable GetTable()
        {
            return ExecuteTable(
                @"SELECT UserID, FullName AS [Full Name], Username, Role, IsActive AS Active, CreatedAt AS Created
                  FROM Users ORDER BY Role, FullName");
        }

        public static List<User> GetByRole(string role, bool activeOnly)
        {
            DataTable dt = ExecuteTable(
                "SELECT * FROM Users WHERE Role = @r AND (@a = 0 OR IsActive = 1) ORDER BY FullName",
                P("@r", role), P("@a", activeOnly ? 1 : 0));
            var list = new List<User>();
            foreach (DataRow r in dt.Rows) list.Add(Map(r));
            return list;
        }

        public static int Add(User u, string plainPassword)
        {
            object id = ExecuteScalar(
                @"INSERT INTO Users (FullName, Username, PasswordHash, Role, MustChangePassword, IsActive)
                  VALUES (@n, @u, @p, @r, 1, @a);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                P("@n", u.FullName), P("@u", u.Username),
                P("@p", AuthService.HashPassword(plainPassword)),
                P("@r", u.Role), P("@a", u.IsActive));
            return Convert.ToInt32(id);
        }

        public static void Update(User u)
        {
            ExecuteNonQuery(
                "UPDATE Users SET FullName = @n, Username = @u, Role = @r, IsActive = @a WHERE UserID = @id",
                P("@n", u.FullName), P("@u", u.Username), P("@r", u.Role),
                P("@a", u.IsActive), P("@id", u.UserID));
        }

        public static void SetPassword(int userId, string plainPassword, bool mustChange)
        {
            ExecuteNonQuery(
                "UPDATE Users SET PasswordHash = @p, MustChangePassword = @m WHERE UserID = @id",
                P("@p", AuthService.HashPassword(plainPassword)), P("@m", mustChange), P("@id", userId));
        }

        public static bool UsernameExists(string username, int excludeUserId)
        {
            object n = ExecuteScalar(
                "SELECT COUNT(*) FROM Users WHERE Username = @u AND UserID <> @id",
                P("@u", username), P("@id", excludeUserId));
            return Convert.ToInt32(n) > 0;
        }

        public static void Delete(int userId)
        {
            ExecuteNonQuery("DELETE FROM Users WHERE UserID = @id", P("@id", userId));
        }
    }
}
