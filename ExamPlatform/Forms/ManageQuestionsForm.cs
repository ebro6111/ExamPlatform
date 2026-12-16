using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Forms
{
    /// <summary>Add / edit / delete the questions of one exam. Locked once students have started the exam.</summary>
    public class ManageQuestionsForm : Form
    {
        private readonly Exam _exam;
        private readonly bool _locked;
        private List<Question> _questions = new List<Question>();
        private Question _selected;
        private bool _clearing;

        private readonly DataGridView grid = UI.Grid();
        private readonly Panel editor = new Panel { Dock = DockStyle.Bottom, Height = 340 };
        private readonly ComboBox cmbType = UI.Combo(120);
        private readonly NumericUpDown numMarks = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 1, Width = 80 };
        private readonly TextBox txtQuestion = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical };
        private readonly TextBox[] txtOpt = new TextBox[4];
        private readonly RadioButton[] rbCorrect = new RadioButton[4];
        private readonly Label lblOptions = UI.Lbl("Options (tick the correct one; leave unused options empty)");

        public ManageQuestionsForm(Exam exam)
        {
            _exam = exam;
            _locked = ExamRepository.HasSessions(exam.ExamID);

            Text = "Questions - " + exam.Title;
            ClientSize = new Size(1000, 700);
            MinimumSize = new Size(900, 640);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10F);

            var info = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(10, 10, 0, 0),
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Text = "Exam: " + exam.Title + "   (" + exam.CourseName + ")" +
                       (_locked ? "   -   LOCKED: students have already taken this exam" : "")
            };
            info.ForeColor = _locked ? UI.Danger : UI.Primary;

            BuildEditor();
            Controls.Add(grid);      // Fill first, then edge-docked controls
            Controls.Add(editor);
            Controls.Add(info);

            grid.SelectionChanged += (s, e) => OnGridSelection();
            ReloadAll();
        }

        private void BuildEditor()
        {
            cmbType.Items.AddRange(new object[] { QuestionTypes.MultipleChoice, QuestionTypes.Essay });
            cmbType.SelectedIndex = 0;
            cmbType.SelectedIndexChanged += (s, e) => UpdateOptionVisibility();

            Label l1 = UI.Lbl("Type"); l1.Location = new Point(12, 14);
            cmbType.Location = new Point(60, 10);
            Label l2 = UI.Lbl("Marks"); l2.Location = new Point(210, 14);
            numMarks.Location = new Point(270, 10);
            Label l3 = UI.Lbl("Question text"); l3.Location = new Point(12, 48);
            txtQuestion.Location = new Point(12, 72);
            txtQuestion.Size = new Size(960, 62);
            txtQuestion.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            lblOptions.Location = new Point(12, 142);
            editor.Controls.AddRange(new Control[] { l1, cmbType, l2, numMarks, l3, txtQuestion, lblOptions });

            for (int i = 0; i < 4; i++)
            {
                int y = 168 + i * 32;
                rbCorrect[i] = new RadioButton { Text = "Option " + (char)('A' + i), Location = new Point(12, y), Width = 90 };
                txtOpt[i] = new TextBox
                {
                    Location = new Point(110, y - 2),
                    Width = 860,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                editor.Controls.Add(rbCorrect[i]);
                editor.Controls.Add(txtOpt[i]);
            }

            int by = 300;
            Button add = UI.Btn("Add", (s, e) => AddQuestion(), UI.Primary, 110);
            Button upd = UI.Btn("Update", (s, e) => UpdateQuestion(), UI.Primary, 110);
            Button del = UI.Btn("Delete", (s, e) => DeleteQuestion(), UI.Danger, 110);
            Button clr = UI.Btn("Clear", (s, e) => ClearEditor(), UI.Neutral, 110);
            Button close = UI.Btn("Close", (s, e) => Close(), UI.Neutral, 110);
            add.Location = new Point(12, by);
            upd.Location = new Point(132, by);
            del.Location = new Point(252, by);
            clr.Location = new Point(372, by);
            close.Location = new Point(862, by);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            editor.Controls.AddRange(new Control[] { add, upd, del, clr, close });

            if (_locked)
            {
                foreach (Control c in editor.Controls)
                    if (!(c is Button && ((Button)c).Text == "Close")) c.Enabled = false;
            }
        }

        private void UpdateOptionVisibility()
        {
            bool mcq = (string)cmbType.SelectedItem == QuestionTypes.MultipleChoice;
            lblOptions.Visible = mcq;
            for (int i = 0; i < 4; i++)
            {
                txtOpt[i].Visible = mcq;
                rbCorrect[i].Visible = mcq;
            }
        }

        private void ReloadAll()
        {
            _questions = QuestionRepository.GetByExam(_exam.ExamID);
            var table = new DataTable();
            table.Columns.Add("QuestionID", typeof(int));
            table.Columns.Add("No", typeof(int));
            table.Columns.Add("Type", typeof(string));
            table.Columns.Add("Question", typeof(string));
            table.Columns.Add("Marks", typeof(int));
            int n = 1;
            foreach (Question q in _questions)
                table.Rows.Add(q.QuestionID, n++, q.QuestionType, q.QuestionText, q.Marks);

            grid.DataSource = table;
            UI.HideCols(grid, "QuestionID");
            if (grid.Columns.Contains("No")) grid.Columns["No"].FillWeight = 20;
            if (grid.Columns.Contains("Type")) grid.Columns["Type"].FillWeight = 30;
            if (grid.Columns.Contains("Marks")) grid.Columns["Marks"].FillWeight = 25;
            if (grid.Columns.Contains("Question")) grid.Columns["Question"].FillWeight = 300;
            ClearEditor();
        }

        private void OnGridSelection()
        {
            if (_clearing || grid.SelectedRows.Count == 0) return;
            object cell = grid.SelectedRows[0].Cells["QuestionID"].Value;
            int id = (cell == null || cell == DBNull.Value) ? 0 : Convert.ToInt32(cell);
            _selected = _questions.FirstOrDefault(q => q.QuestionID == id);
            if (_selected == null) return;

            cmbType.SelectedItem = _selected.QuestionType;
            numMarks.Value = Math.Max(numMarks.Minimum, Math.Min(numMarks.Maximum, _selected.Marks));
            txtQuestion.Text = _selected.QuestionText;
            for (int i = 0; i < 4; i++)
            {
                if (i < _selected.Options.Count)
                {
                    txtOpt[i].Text = _selected.Options[i].OptionText;
                    rbCorrect[i].Checked = _selected.Options[i].IsCorrect;
                }
                else
                {
                    txtOpt[i].Text = "";
                    rbCorrect[i].Checked = false;
                }
            }
            UpdateOptionVisibility();
        }

        private void ClearEditor()
        {
            _clearing = true;
            _selected = null;
            grid.ClearSelection();
            _clearing = false;
            cmbType.SelectedIndex = 0;
            numMarks.Value = 1;
            txtQuestion.Clear();
            for (int i = 0; i < 4; i++)
            {
                txtOpt[i].Clear();
                rbCorrect[i].Checked = false;
            }
            UpdateOptionVisibility();
        }

        /// <summary>Reads the editor into a Question, or returns null after showing a validation message.</summary>
        private Question Build(int questionId)
        {
            string text = txtQuestion.Text.Trim();
            if (text.Length == 0) { UI.Warn("Enter the question text."); return null; }

            var q = new Question
            {
                QuestionID = questionId,
                ExamID = _exam.ExamID,
                QuestionText = text,
                QuestionType = (string)cmbType.SelectedItem,
                Marks = (int)numMarks.Value
            };

            if (q.QuestionType == QuestionTypes.MultipleChoice)
            {
                for (int i = 0; i < 4; i++)
                {
                    string t = txtOpt[i].Text.Trim();
                    if (t.Length == 0) continue;
                    q.Options.Add(new Option { OptionText = t, IsCorrect = rbCorrect[i].Checked });
                }
                if (q.Options.Count < 2) { UI.Warn("A multiple-choice question needs at least two options."); return null; }
                if (!q.Options.Any(o => o.IsCorrect)) { UI.Warn("Tick the correct option (it must not be empty)."); return null; }
            }
            return q;
        }

        private void AddQuestion()
        {
            Question q = Build(0);
            if (q == null) return;
            try { QuestionRepository.Add(q); ReloadAll(); }
            catch (Exception ex) { UI.DbError(ex); }
        }

        private void UpdateQuestion()
        {
            if (_selected == null) { UI.Warn("Select a question in the list first."); return; }
            Question q = Build(_selected.QuestionID);
            if (q == null) return;
            try { QuestionRepository.Update(q); ReloadAll(); }
            catch (Exception ex) { UI.DbError(ex); }
        }

        private void DeleteQuestion()
        {
            if (_selected == null) { UI.Warn("Select a question in the list first."); return; }
            if (!UI.Confirm("Delete this question?")) return;
            try { QuestionRepository.Delete(_selected.QuestionID); ReloadAll(); }
            catch (Exception ex) { UI.DbError(ex); }
        }
    }
}
