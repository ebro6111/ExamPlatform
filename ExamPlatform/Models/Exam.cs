namespace ExamPlatform.Models
{
    public class Exam
    {
        public int ExamID { get; set; }
        public int CourseID { get; set; }
        public string CourseName { get; set; }
        public string Title { get; set; }
        public int DurationMinutes { get; set; }
        public int PassPercent { get; set; }
        public bool ShuffleQuestions { get; set; }
        public bool IsPublished { get; set; }
        public int TotalMarks { get; set; }

        public override string ToString()
        {
            return Title;
        }
    }
}
