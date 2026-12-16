using System;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Controls
{
    /// <summary>Admin sees every course and assigns teachers; a teacher sees and manages only their own.</summary>
    public class ManageCoursesControl : UserControl, IRefreshable
    {
        private readonly User _user;
        private readonly DataGridView grid = UI.Grid();

        private bool IsAdmin { get { return _user.Role == Roles.Admin; } }
        private int? TeacherFilter { get { return IsAdmin ? (int?)null : _user.UserID; } }

        public ManageCoursesControl(User user)
        {
            _user = user;
            Dock = DockStyle.Fill;
            var bar = UI.Bar(
                UI.Btn("Add Course", (s, e) => AddCourse(), UI.Primary, 120),
                UI.Btn("Edit", (s, e) => EditCourse(), UI.Primary, 90),
                UI.Btn("Enroll Students", (s, e) => Enroll(), UI.Success, 150),
                UI.Btn("Delete", (s, e) => DeleteCourse(), UI.Danger, 90));
            Controls.Add(grid);
            Controls.Add(bar);
        }

        public void RefreshData()
        {
            grid.DataSource = CourseRepository.GetTable(TeacherFilter);
            UI.HideCols(grid, "CourseID");
        }

        private void AddCourse()
        {
            using (var f = new CourseEditorForm(null, IsAdmin))
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
                Course c = f.Result;
                if (!IsAdmin) c.TeacherID = _user.UserID;
                try { CourseRepository.Add(c); RefreshData(); }
                catch (Exception ex) { UI.DbError(ex); }
            }
        }

        private Course SelectedCourse()
        {
            int id = UI.SelectedId(grid, "CourseID");
            if (id == 0) { UI.Warn("Select a course first."); return null; }
            Course c = CourseRepository.GetById(id);
            if (c == null) RefreshData();
            return c;
        }

        private void EditCourse()
        {
            Course course = SelectedCourse();
            if (course == null) return;
            using (var f = new CourseEditorForm(course, IsAdmin))
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
                try { CourseRepository.Update(f.Result); RefreshData(); }
                catch (Exception ex) { UI.DbError(ex); }
            }
        }

        private void Enroll()
        {
            Course course = SelectedCourse();
            if (course == null) return;
            using (var f = new EnrollStudentsForm(course))
            {
                if (f.ShowDialog(FindForm()) == DialogResult.OK) RefreshData();
            }
        }

        private void DeleteCourse()
        {
            Course course = SelectedCourse();
            if (course == null) return;
            if (!UI.Confirm("Delete course '" + course.CourseName +
                            "'? Its exams, questions and results will also be deleted.")) return;
            try { CourseRepository.Delete(course.CourseID); RefreshData(); }
            catch (Exception ex) { UI.DbError(ex); }
        }
    }
}
