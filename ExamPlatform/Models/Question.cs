using System.Collections.Generic;

namespace ExamPlatform.Models
{
    public static class QuestionTypes
    {
        public const string MultipleChoice = "MCQ";
        public const string Essay = "Essay";
    }

    public class Question
    {
        public int QuestionID { get; set; }
        public int ExamID { get; set; }
        public string QuestionText { get; set; }
        public string QuestionType { get; set; }
        public int Marks { get; set; }
        public int OrderNo { get; set; }
        public List<Option> Options { get; set; } = new List<Option>();
    }
}
