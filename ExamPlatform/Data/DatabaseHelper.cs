using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using ExamPlatform.Services;

namespace ExamPlatform.Data
{
    public class DatabaseException : Exception
    {
        public DatabaseException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>Reads the connection string from App.config and wraps all ADO.NET access.</summary>
    public static class DatabaseHelper
    {
        public const string DefaultAdminUsername = "admin";
        public const string DefaultAdminPassword = "Admin@123";

        public static string ConnectionString
        {
            get
            {
                ConnectionStringSettings cs = ConfigurationManager.ConnectionStrings["ExamDb"];
                if (cs == null || string.IsNullOrWhiteSpace(cs.ConnectionString))
                    throw new InvalidOperationException("Connection string 'ExamDb' is missing in App.config.");
                return cs.ConnectionString;
            }
        }

        public static SqlConnection GetConnection()
        {
            var con = new SqlConnection(ConnectionString);
            try
            {
                con.Open();
                return con;
            }
            catch (SqlException ex)
            {
                con.Dispose();
                throw new DatabaseException(
                    "Could not connect to the database. Make sure SQL Server / LocalDB is running " +
                    "and the 'ExamDb' connection string in App.config is correct.", ex);
            }
        }

        // ------------------------------------------------------------------
        // Parameters (every query in the app is parameterised)
        // ------------------------------------------------------------------
        public static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        public static SqlParameter PInt(string name, int? value)
        {
            return new SqlParameter(name, SqlDbType.Int) { Value = value.HasValue ? (object)value.Value : DBNull.Value };
        }

        public static SqlParameter PDecimal(string name, decimal value)
        {
            return new SqlParameter(name, SqlDbType.Decimal) { Precision = 8, Scale = 2, Value = value };
        }

        // ------------------------------------------------------------------
        // Execution helpers
        // ------------------------------------------------------------------
        public static int ExecuteNonQuery(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection con = GetConnection())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddRange(ps);
                return cmd.ExecuteNonQuery();
            }
        }

        public static object ExecuteScalar(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection con = GetConnection())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddRange(ps);
                return cmd.ExecuteScalar();
            }
        }

        public static DataTable ExecuteTable(string sql, params SqlParameter[] ps)
        {
            var table = new DataTable();
            using (SqlConnection con = GetConnection())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddRange(ps);
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(table);
                }
            }
            return table;
        }

        public static SqlCommand Cmd(SqlConnection con, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            var cmd = new SqlCommand(sql, con, tx);
            cmd.Parameters.AddRange(ps);
            return cmd;
        }

        public static void InTransaction(Action<SqlConnection, SqlTransaction> work)
        {
            using (SqlConnection con = GetConnection())
            using (SqlTransaction tx = con.BeginTransaction())
            {
                try
                {
                    work(con, tx);
                    tx.Commit();
                }
                catch
                {
                    try { tx.Rollback(); } catch (Exception) { }
                    throw;
                }
            }
        }

        public static bool IsUniqueViolation(Exception ex)
        {
            var sql = ex as SqlException;
            return sql != null && (sql.Number == 2627 || sql.Number == 2601);
        }

        public static bool IsForeignKeyViolation(Exception ex)
        {
            var sql = ex as SqlException;
            return sql != null && sql.Number == 547;
        }

        // ------------------------------------------------------------------
        // Database / schema creation (safe to run on every start-up)
        // ------------------------------------------------------------------
        public static void EnsureDatabase()
        {
            var builder = new SqlConnectionStringBuilder(ConnectionString);
            string dbName = builder.InitialCatalog;
            if (string.IsNullOrWhiteSpace(dbName))
                throw new InvalidOperationException("The 'ExamDb' connection string must contain a Database name.");

            builder.InitialCatalog = "master";
            try
            {
                using (var con = new SqlConnection(builder.ConnectionString))
                {
                    con.Open();
                    // The name comes from our own App.config; ']' is escaped so it cannot break out of [ ].
                    string safeName = dbName.Replace("]", "]]");
                    string create = "IF DB_ID(@n) IS NULL CREATE DATABASE [" + safeName + "]";
                    using (var cmd = new SqlCommand(create, con))
                    {
                        cmd.Parameters.AddWithValue("@n", dbName);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new DatabaseException(
                    "SQL Server reported an error while preparing the database:\n" + ex.Message +
                    "\n\nIf SQL Server cannot be reached, install 'SQL Server LocalDB' (Visual Studio Installer -> " +
                    "Data storage and processing) or fix the 'ExamDb' connection string in App.config.", ex);
            }

            ExecuteNonQuery(SchemaSql);

            int admins = Convert.ToInt32(ExecuteScalar("SELECT COUNT(*) FROM Users WHERE Role = 'Admin'"));
            if (admins == 0)
            {
                ExecuteNonQuery(
                    @"INSERT INTO Users (FullName, Username, PasswordHash, Role, MustChangePassword, IsActive)
                      VALUES ('System Administrator', @u, @h, 'Admin', 1, 1)",
                    P("@u", DefaultAdminUsername),
                    P("@h", AuthService.HashPassword(DefaultAdminPassword)));
            }
        }

        private const string SchemaSql = @"
IF OBJECT_ID('dbo.Users','U') IS NULL
CREATE TABLE dbo.Users (
    UserID             INT IDENTITY(1,1) PRIMARY KEY,
    FullName           NVARCHAR(100) NOT NULL,
    Username           NVARCHAR(50)  NOT NULL,
    PasswordHash       NVARCHAR(100) NOT NULL,
    Role               NVARCHAR(10)  NOT NULL CHECK (Role IN ('Admin','Teacher','Student')),
    MustChangePassword BIT NOT NULL DEFAULT 0,
    IsActive           BIT NOT NULL DEFAULT 1,
    CreatedAt          DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT UQ_Users_Username UNIQUE (Username)
);

IF OBJECT_ID('dbo.Courses','U') IS NULL
CREATE TABLE dbo.Courses (
    CourseID    INT IDENTITY(1,1) PRIMARY KEY,
    CourseName  NVARCHAR(100) NOT NULL,
    Description NVARCHAR(300) NULL,
    TeacherID   INT NULL REFERENCES dbo.Users(UserID)
);

IF OBJECT_ID('dbo.Enrollments','U') IS NULL
CREATE TABLE dbo.Enrollments (
    EnrollmentID INT IDENTITY(1,1) PRIMARY KEY,
    CourseID     INT NOT NULL REFERENCES dbo.Courses(CourseID) ON DELETE CASCADE,
    StudentID    INT NOT NULL REFERENCES dbo.Users(UserID) ON DELETE CASCADE,
    CONSTRAINT UQ_Enrollment UNIQUE (CourseID, StudentID)
);

IF OBJECT_ID('dbo.Exams','U') IS NULL
CREATE TABLE dbo.Exams (
    ExamID           INT IDENTITY(1,1) PRIMARY KEY,
    CourseID         INT NOT NULL REFERENCES dbo.Courses(CourseID) ON DELETE CASCADE,
    Title            NVARCHAR(150) NOT NULL,
    DurationMinutes  INT NOT NULL CHECK (DurationMinutes > 0),
    PassPercent      INT NOT NULL DEFAULT 50 CHECK (PassPercent BETWEEN 1 AND 100),
    ShuffleQuestions BIT NOT NULL DEFAULT 0,
    IsPublished      BIT NOT NULL DEFAULT 0
);

IF OBJECT_ID('dbo.Questions','U') IS NULL
CREATE TABLE dbo.Questions (
    QuestionID   INT IDENTITY(1,1) PRIMARY KEY,
    ExamID       INT NOT NULL REFERENCES dbo.Exams(ExamID) ON DELETE CASCADE,
    QuestionText NVARCHAR(1000) NOT NULL,
    QuestionType NVARCHAR(10) NOT NULL CHECK (QuestionType IN ('MCQ','Essay')),
    Marks        INT NOT NULL CHECK (Marks > 0),
    OrderNo      INT NOT NULL DEFAULT 0
);

IF OBJECT_ID('dbo.Options','U') IS NULL
CREATE TABLE dbo.Options (
    OptionID   INT IDENTITY(1,1) PRIMARY KEY,
    QuestionID INT NOT NULL REFERENCES dbo.Questions(QuestionID) ON DELETE CASCADE,
    OptionText NVARCHAR(300) NOT NULL,
    IsCorrect  BIT NOT NULL DEFAULT 0
);

IF OBJECT_ID('dbo.ExamSessions','U') IS NULL
CREATE TABLE dbo.ExamSessions (
    SessionID  INT IDENTITY(1,1) PRIMARY KEY,
    ExamID     INT NOT NULL REFERENCES dbo.Exams(ExamID) ON DELETE CASCADE,
    StudentID  INT NOT NULL REFERENCES dbo.Users(UserID) ON DELETE CASCADE,
    StartTime  DATETIME NOT NULL DEFAULT GETDATE(),
    EndTime    DATETIME NULL,
    Status     NVARCHAR(12) NOT NULL DEFAULT 'InProgress' CHECK (Status IN ('InProgress','Submitted','Graded')),
    Score      DECIMAL(8,2) NOT NULL DEFAULT 0,
    TotalMarks DECIMAL(8,2) NOT NULL DEFAULT 0
);

IF OBJECT_ID('dbo.Answers','U') IS NULL
CREATE TABLE dbo.Answers (
    AnswerID         INT IDENTITY(1,1) PRIMARY KEY,
    SessionID        INT NOT NULL REFERENCES dbo.ExamSessions(SessionID) ON DELETE CASCADE,
    QuestionID       INT NOT NULL REFERENCES dbo.Questions(QuestionID),
    SelectedOptionID INT NULL REFERENCES dbo.Options(OptionID),
    AnswerText       NVARCHAR(MAX) NULL,
    MarksAwarded     DECIMAL(8,2) NULL,
    Feedback         NVARCHAR(500) NULL,
    CONSTRAINT UQ_Answer UNIQUE (SessionID, QuestionID)
);";
    }

    public static class DataRowExtensions
    {
        /// <summary>Reads a column and converts DBNull to default(T). Works with int?, decimal? etc.</summary>
        public static T Val<T>(this DataRow row, string column)
        {
            object v = row[column];
            if (v == null || v == DBNull.Value) return default(T);
            Type t = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            return (T)Convert.ChangeType(v, t);
        }
    }
}
