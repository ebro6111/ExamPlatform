using System.Collections.Generic;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Forms
{
    public class CourseEditorForm : DialogBase
    {
        private readonly Course _existing;
        private readonly bool _adminMode;
        private readonly TextBox txtName = UI.Txt();
        private readonly TextBox txtDescription = new TextBox { Width = 260, Height = 70, Multiline = true };
        private readonly ComboBox cmbTeacher = UI.Combo();

        public Course Result { get; private set; }

        /// <param name="adminMode">Admins choose the teacher; teachers always own their courses.</param>
        public CourseEditorForm(Course existing, bool adminMode)
            : base(existing == null ? "Add Course" : "Edit Course", 500, adminMode ? 330 : 270)
        {
            _existing = existing;
            _adminMode = adminMode;

            AddField("Course name", txtName);
            AddField("Description", txtDescription);

            if (adminMode)
            {
                var teachers = new List<User> { new User { UserID = 0, FullName = "(unassigned)", Username = "-" } };
                teachers.AddRange(UserRepository.GetByRole(Roles.Teacher, true));
                cmbTeacher.DataSource = teachers;
                cmbTeacher.DisplayMember = "FullName";
                cmbTeacher.ValueMember = "UserID";
                AddField("Teacher", cmbTeacher);
            }

            if (existing != null)
            {
                txtName.Text = existing.CourseName;
                txtDescription.Text = existing.Description;
                if (adminMode && existing.TeacherID.HasValue) cmbTeacher.SelectedValue = existing.TeacherID.Value;
            }
        }

        protected override bool OnSave()
        {
            string name = txtName.Text.Trim();
            if (name.Length == 0) { UI.Warn("Enter the course name."); return false; }

            int? teacherId = _existing == null ? null : _existing.TeacherID;
            if (_adminMode)
            {
                int selected = cmbTeacher.SelectedValue is int ? (int)cmbTeacher.SelectedValue : 0;
                teacherId = selected == 0 ? (int?)null : selected;
            }

            Result = new Course
            {
                CourseID = _existing == null ? 0 : _existing.CourseID,
                CourseName = name,
                Description = txtDescription.Text.Trim(),
                TeacherID = teacherId
            };
            return true;
        }
    }
}
