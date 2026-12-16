using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Forms
{
    /// <summary>Tick the students who belong to a course and save.</summary>
    public class EnrollStudentsForm : Form
    {
        private readonly Course _course;
        private readonly CheckedListBox list = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true };
        private readonly List<User> _students;

        public EnrollStudentsForm(Course course)
        {
            _course = course;
            Text = "Enroll Students - " + course.CourseName;
            ClientSize = new Size(480, 520);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 10F);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(12, 10, 0, 0) };
            bar.Controls.Add(UI.Btn("Select all", (s, e) => SetAll(true), UI.Neutral, 100));
            bar.Controls.Add(UI.Btn("Clear all", (s, e) => SetAll(false), UI.Neutral, 100));
            bar.Controls.Add(UI.Btn("Save", (s, e) => Save(), UI.Primary, 90));
            bar.Controls.Add(UI.Btn("Cancel", (s, e) => { DialogResult = DialogResult.Cancel; }, UI.Neutral, 90));

            Controls.Add(list);      // Fill first, then the docked bar
            Controls.Add(bar);

            _students = UserRepository.GetByRole(Roles.Student, true);
            List<int> enrolled = CourseRepository.GetEnrolledStudentIds(course.CourseID);
            foreach (User u in _students)
                list.Items.Add(u, enrolled.Contains(u.UserID));
        }

        private void SetAll(bool value)
        {
            for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, value);
        }

        private void Save()
        {
            var ids = new List<int>();
            foreach (object item in list.CheckedItems) ids.Add(((User)item).UserID);
            try
            {
                CourseRepository.SetEnrollments(_course.CourseID, ids);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                UI.DbError(ex);
            }
        }
    }
}
