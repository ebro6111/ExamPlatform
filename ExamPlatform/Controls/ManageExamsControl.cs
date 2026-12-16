using System;
using System.Collections.Generic;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Controls
{
    /// <summary>Create exams, edit their questions and publish them. Teachers only see their own courses' exams.</summary>
    public class ManageExamsControl : UserControl, IRefreshable
    {
        private readonly User _user;
        private readonly DataGridView grid = UI.Grid();

        private int? TeacherFilter { get { return _user.Role == Roles.Admin ? (int?)null : _user.UserID; } }

        public ManageExamsControl(User user)
        {
            _user = user;
            Dock = DockStyle.Fill;
            var bar = UI.Bar(
                UI.Btn("Add Exam", (s, e) => AddExam(), UI.Primary, 110),
                UI.Btn("Edit", (s, e) => EditExam(), UI.Primary, 90),
                UI.Btn("Questions", (s, e) => OpenQuestions(), UI.Success, 110),
                UI.Btn("Publish / Unpublish", (s, e) => TogglePublish(), UI.Neutral, 170),
                UI.Btn("Delete", (s, e) => DeleteExam(), UI.Danger, 90));
            Controls.Add(grid);
            Controls.Add(bar);
        }

        public void RefreshData()
        {
            grid.DataSource = ExamRepository.GetTable(TeacherFilter);
            UI.HideCols(grid, "ExamID");
        }

        private Exam SelectedExam()
        {
            int id = UI.SelectedId(grid, "ExamID");
            if (id == 0) { UI.Warn("Select an exam first."); return null; }
            Exam exam = ExamRepository.GetById(id);
            if (exam == null) RefreshData();
            return exam;
        }

        private void AddExam()
        {
            List<Course> courses = CourseRepository.GetList(TeacherFilter);
            if (courses.Count == 0) { UI.Warn("Create a course first."); return; }
            using (var f = new ExamEditorForm(null, courses))
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
                try
                {
                    Exam e = f.Result;
                    e.IsPublished = false;      // publish only after questions exist
                    ExamRepository.Add(e);
                    RefreshData();
                    UI.Info("Exam created. Use 'Questions' to add questions, then 'Publish'.");
                }
                catch (Exception ex) { UI.DbError(ex); }
            }
        }

        private void EditExam()
        {
            Exam exam = SelectedExam();
            if (exam == null) return;
            List<Course> courses = CourseRepository.GetList(TeacherFilter);
            using (var f = new ExamEditorForm(exam, courses))
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
                try
                {
                    if (f.Result.IsPublished && exam.TotalMarks == 0)
                    {
                        UI.Warn("Add questions before publishing the exam.");
                        f.Result.IsPublished = false;
                    }
                    ExamRepository.Update(f.Result);
                    RefreshData();
                }
                catch (Exception ex) { UI.DbError(ex); }
            }
        }

        private void OpenQuestions()
        {
            Exam exam = SelectedExam();
            if (exam == null) return;
            using (var f = new ManageQuestionsForm(exam))
                f.ShowDialog(FindForm());
            RefreshData();
        }

        private void TogglePublish()
        {
            Exam exam = SelectedExam();
            if (exam == null) return;
            bool publish = !exam.IsPublished;
            if (publish && exam.TotalMarks == 0)
            {
                UI.Warn("This exam has no questions yet.");
                return;
            }
            try
            {
                ExamRepository.SetPublished(exam.ExamID, publish);
                RefreshData();
            }
            catch (Exception ex) { UI.DbError(ex); }
        }

        private void DeleteExam()
        {
            Exam exam = SelectedExam();
            if (exam == null) return;
            string warning = ExamRepository.HasSessions(exam.ExamID)
                ? "Students have already taken this exam. Deleting it ALSO deletes all their results. Continue?"
                : "Delete exam '" + exam.Title + "' and its questions?";
            if (!UI.Confirm(warning)) return;
            try { ExamRepository.Delete(exam.ExamID); RefreshData(); }
            catch (Exception ex) { UI.DbError(ex); }
        }
    }
}
