namespace ExamPlatform.Models
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Teacher = "Teacher";
        public const string Student = "Student";
        public static readonly string[] All = { Admin, Teacher, Student };
    }

    public class User
    {
        public int UserID { get; set; }
        public string FullName { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; }
        public bool MustChangePassword { get; set; }
        public bool IsActive { get; set; }

        public override string ToString()
        {
            return FullName + " (" + Username + ")";
        }
    }
}
