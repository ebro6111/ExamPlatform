using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Forms
{
    /// <summary>Read-only review of one finished exam session: every question, the answer given and the marks.</summary>
    public class ExamReviewForm : Form
    {
        private readonly RichTextBox _rtb = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.White,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 11F)
        };

        public ExamReviewForm(int sessionId)
        {
            Text = "Exam Review";
            ClientSize = new Size(900, 700);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10F);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(12, 10, 0, 0) };
            bar.Controls.Add(UI.Btn("Close", (s, e) => Close(), UI.Neutral, 100));
            Controls.Add(_rtb);     // Fill first, then the docked bar
            Controls.Add(bar);

            Render(sessionId);
        }

        private void Append(string text, bool bold = false, Color? color = null)
        {
            _rtb.SelectionStart = _rtb.TextLength;
            _rtb.SelectionLength = 0;
            _rtb.SelectionFont = new Font(_rtb.Font, bold ? FontStyle.Bold : FontStyle.Regular);
            _rtb.SelectionColor = color ?? Color.Black;
            _rtb.AppendText(text);
        }

        private void Render(int sessionId)
        {
            ExamSession session = ExamSessionRepository.GetById(sessionId);
            if (session == null) { Append("Session not found."); return; }

            Exam exam = ExamRepository.GetById(session.ExamID);
            User student = UserRepository.GetById(session.StudentID);
            List<Question> questions = QuestionRepository.GetByExam(session.ExamID);
            Dictionary<int, Answer> answers = AnswerRepository.GetBySession(sessionId)
                .ToDictionary(a => a.QuestionID);

            double percent = session.TotalMarks == 0 ? 0 : (double)(session.Score * 100 / session.TotalMarks);
            Append((exam != null ? exam.Title : "Exam") + "\n", true, UI.Primary);
            Append("Student: " + (student != null ? student.FullName : "?") + "\n");
            Append("Score: " + session.Score.ToString("0.##") + " / " + session.TotalMarks.ToString("0.##") +
                   "  (" + percent.ToString("0.0") + "%)   Status: " + session.Status + "\n\n", true);

            int number = 1;
            foreach (Question q in questions)
            {
                Answer a;
                answers.TryGetValue(q.QuestionID, out a);

                Append("Q" + number + ".  " + q.QuestionText + "   [" + q.Marks + " mark(s)]\n", true);

                if (q.QuestionType == QuestionTypes.MultipleChoice)
                {
                    foreach (Option o in q.Options)
                    {
                        bool chosen = a != null && a.SelectedOptionID.HasValue && a.SelectedOptionID.Value == o.OptionID;
                        string marker = (o.IsCorrect ? "[correct] " : "") + (chosen ? "<< your answer" : "");
                        Color color = o.IsCorrect ? UI.Success : (chosen ? UI.Danger : Color.Black);
                        Append("      " + o.OptionText + "   " + marker + "\n", o.IsCorrect || chosen, color);
                    }
                    if (a == null || !a.SelectedOptionID.HasValue)
                        Append("      (not answered)\n", false, UI.Neutral);
                }
                else
                {
                    bool blank = a == null || string.IsNullOrWhiteSpace(a.AnswerText);
                    Append("      Answer: " + (blank ? "(not answered)" : a.AnswerText) + "\n",
                        false, blank ? UI.Neutral : Color.Black);
                    if (a != null && !string.IsNullOrWhiteSpace(a.Feedback))
                        Append("      Teacher feedback: " + a.Feedback + "\n", false, UI.Primary);
                }

                string awarded = a == null ? "0" : (a.MarksAwarded.HasValue ? a.MarksAwarded.Value.ToString("0.##") : "pending");
                Append("      Marks: " + awarded + " / " + q.Marks + "\n\n", true);
                number++;
            }
            _rtb.SelectionStart = 0;
            _rtb.ScrollToCaret();
        }
    }
}
