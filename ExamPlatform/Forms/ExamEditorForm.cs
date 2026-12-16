using System.Collections.Generic;
using System.Windows.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Forms
{
    public class ExamEditorForm : DialogBase
    {
        private readonly Exam _existing;
        private readonly ComboBox cmbCourse = UI.Combo();
        private readonly TextBox txtTitle = UI.Txt();
        private readonly NumericUpDown numMinutes = new NumericUpDown { Minimum = 1, Maximum = 600, Value = 30, Width = 100 };
        private readonly NumericUpDown numPass = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 50, Width = 100 };
        private readonly CheckBox chkShuffle = new CheckBox { Text = "Shuffle question order for each student", AutoSize = true };
        private readonly CheckBox chkPublished = new CheckBox { Text = "Published (visible to enrolled students)", AutoSize = true };

        public Exam Result { get; private set; }

        public ExamEditorForm(Exam existing, List<Course> courses)
            : base(existing == null ? "Add Exam" : "Edit Exam", 520, 380)
        {
            _existing = existing;
            cmbCourse.DataSource = courses;
            cmbCourse.DisplayMember = "CourseName";
            cmbCourse.ValueMember = "CourseID";

            AddField("Course", cmbCourse);
            AddField("Title", txtTitle);
            AddField("Duration (minutes)", numMinutes);
            AddField("Pass mark (%)", numPass);
            AddField("", chkShuffle);
            AddField("", chkPublished);

            if (existing != null)
            {
                cmbCourse.SelectedValue = existing.CourseID;
                txtTitle.Text = existing.Title;
                numMinutes.Value = existing.DurationMinutes;
                numPass.Value = existing.PassPercent;
                chkShuffle.Checked = existing.ShuffleQuestions;
                chkPublished.Checked = existing.IsPublished;
            }
        }

        protected override bool OnSave()
        {
            if (!(cmbCourse.SelectedValue is int)) { UI.Warn("Choose a course."); return false; }
            string title = txtTitle.Text.Trim();
            if (title.Length == 0) { UI.Warn("Enter the exam title."); return false; }

            Result = new Exam
            {
                ExamID = _existing == null ? 0 : _existing.ExamID,
                CourseID = (int)cmbCourse.SelectedValue,
                Title = title,
                DurationMinutes = (int)numMinutes.Value,
                PassPercent = (int)numPass.Value,
                ShuffleQuestions = chkShuffle.Checked,
                IsPublished = chkPublished.Checked
            };
            return true;
        }
    }
}
