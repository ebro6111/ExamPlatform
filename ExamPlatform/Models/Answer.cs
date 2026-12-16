namespace ExamPlatform.Models
{
    public class Answer
    {
        public int AnswerID { get; set; }
        public int SessionID { get; set; }
        public int QuestionID { get; set; }
        public int? SelectedOptionID { get; set; }
        public string AnswerText { get; set; }
        public decimal? MarksAwarded { get; set; }
        public string Feedback { get; set; }
    }
}
