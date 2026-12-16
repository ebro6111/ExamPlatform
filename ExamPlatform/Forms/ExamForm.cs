using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;
using ExamPlatform.Models;
using ExamPlatform.Services;

namespace ExamPlatform.Forms
{
    /// <summary>
    /// The exam-taking screen. Resumable (answers are auto-saved), time is measured from the
    /// session start stored in the database, and the keyboard lockdown is active while it is open.
    /// </summary>
    public class ExamForm : Form
    {
        private readonly Exam _exam;
        private readonly ExamSession _session;
        private readonly List<Question> _questions;
        private readonly Dictionary<int, int?> _selected = new Dictionary<int, int?>();
        private readonly Dictionary<int, string> _text = new Dictionary<int, string>();
        private readonly HashSet<int> _dirty = new HashSet<int>();
        private readonly DateTime _deadline;
        private readonly bool _useLockdown = AppConfig.EnableLockdown;
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 1000 };

        private readonly Label lblTitle = new Label();
        private readonly Label lblTimer = new Label();
        private readonly Label lblProgress = new Label();
        private readonly Label lblQuestion = new Label();
        private readonly Panel answerPanel = new Panel();
        private readonly FlowLayoutPanel navPanel = new FlowLayoutPanel();
        private readonly Button btnPrev;
        private readonly Button btnNext;
        private readonly Button btnSubmit;
        private Button[] _navButtons;
        private TextBox _essay;

        private LockdownService _lockdown;
        private int _index;
        private int _ticks;
        private bool _finished;
        private bool _loading;

        public ExamForm(Exam exam, User student)
        {
            _exam = exam;
            _questions = QuestionRepository.GetByExam(exam.ExamID);
            if (_questions.Count == 0)
                throw new InvalidOperationException("This exam has no questions yet.");

            _session = ExamSessionRepository.Start(exam.ExamID, student.UserID);
            if (exam.ShuffleQuestions)
            {
                var rnd = new Random(_session.SessionID);   // same order when the student resumes
                _questions = _questions.OrderBy(q => rnd.Next()).ToList();
            }

            foreach (Answer a in AnswerRepository.GetBySession(_session.SessionID))
            {
                if (a.SelectedOptionID.HasValue) _selected[a.QuestionID] = a.SelectedOptionID;
                if (!string.IsNullOrEmpty(a.AnswerText)) _text[a.QuestionID] = a.AnswerText;
            }
            _deadline = _session.StartTime.AddMinutes(exam.DurationMinutes);

            // ---------- window ----------
            Text = exam.Title;
            Font = new Font("Segoe UI", 12F);
            if (_useLockdown)
            {
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                TopMost = true;
                ShowInTaskbar = false;
                ControlBox = false;
            }
            else
            {
                StartPosition = FormStartPosition.CenterScreen;
                Size = new Size(1100, 720);
            }

            // ---------- header ----------
            var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = UI.Primary };
            lblTitle.AutoSize = true;
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblTitle.Location = new Point(16, 16);
            lblTitle.Text = exam.Title + "  -  " + exam.CourseName;
            lblTimer.AutoSize = false;
            lblTimer.ForeColor = Color.White;
            lblTimer.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            lblTimer.TextAlign = ContentAlignment.MiddleRight;
            lblTimer.Size = new Size(200, 40);
            lblTimer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblTimer);
            header.Resize += (s, e) => lblTimer.Location = new Point(header.Width - lblTimer.Width - 16, 12);

            // ---------- footer ----------
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 70 };
            btnPrev = UI.Btn("< Previous", (s, e) => GoTo(_index - 1), UI.Neutral, 130);
            btnNext = UI.Btn("Next >", (s, e) => GoTo(_index + 1), UI.Primary, 130);
            btnSubmit = UI.Btn("Submit Exam", (s, e) => Submit(), UI.Success, 160);
            btnPrev.Location = new Point(16, 18);
            btnNext.Location = new Point(156, 18);
            btnSubmit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            footer.Controls.AddRange(new Control[] { btnPrev, btnNext, btnSubmit });
            footer.Resize += (s, e) => btnSubmit.Location = new Point(footer.Width - btnSubmit.Width - 16, 18);

            // ---------- question navigator ----------
            var navHolder = new Panel { Dock = DockStyle.Left, Width = 200, Padding = new Padding(8) };
            navPanel.Dock = DockStyle.Fill;
            navPanel.AutoScroll = true;
            navHolder.Controls.Add(navPanel);

            // ---------- centre ----------
            var centre = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
            lblProgress.Dock = DockStyle.Top;
            lblProgress.Height = 34;
            lblProgress.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblProgress.ForeColor = UI.Neutral;
            lblQuestion.Dock = DockStyle.Top;
            lblQuestion.Height = 130;
            lblQuestion.Font = new Font("Segoe UI", 14F);
            lblQuestion.UseMnemonic = false;
            answerPanel.Dock = DockStyle.Fill;
            answerPanel.AutoScroll = true;
            centre.Controls.Add(answerPanel);   // Fill first
            centre.Controls.Add(lblQuestion);
            centre.Controls.Add(lblProgress);

            Controls.Add(centre);               // Fill first, then edges (last added docks first)
            Controls.Add(navHolder);
            Controls.Add(footer);
            Controls.Add(header);

            BuildNavigator();

            _timer.Tick += OnTick;
            Shown += OnShown;
            FormClosing += OnClosing;
            FormClosed += (s, e) =>
            {
                _timer.Stop();
                _timer.Dispose();
                if (_lockdown != null) _lockdown.Dispose();
            };

            ShowQuestion(0);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (_useLockdown)
            {
                _lockdown = new LockdownService();
                _lockdown.Start();
            }
        }

        private void OnShown(object sender, EventArgs e)
        {
            if (DateTime.Now >= _deadline)
            {
                UI.Info("The time for this exam has already run out. It will be submitted now.");
                Finish(true);
                return;
            }
            UpdateTimerLabel();
            _timer.Start();
        }

        // ------------------------------------------------------------------
        // Navigation
        // ------------------------------------------------------------------
        private void BuildNavigator()
        {
            _navButtons = new Button[_questions.Count];
            for (int i = 0; i < _questions.Count; i++)
            {
                int target = i;
                var b = new Button
                {
                    Text = (i + 1).ToString(),
                    Width = 42,
                    Height = 36,
                    Margin = new Padding(3),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold)
                };
                b.Click += (s, e) => GoTo(target);
                _navButtons[i] = b;
                navPanel.Controls.Add(b);
            }
        }

        private void RefreshNavigator()
        {
            for (int i = 0; i < _navButtons.Length; i++)
            {
                Button b = _navButtons[i];
                if (i == _index) { b.BackColor = UI.Primary; b.ForeColor = Color.White; }
                else if (IsAnswered(_questions[i])) { b.BackColor = UI.Success; b.ForeColor = Color.White; }
                else { b.BackColor = Color.Gainsboro; b.ForeColor = Color.Black; }
            }
        }

        private void GoTo(int index)
        {
            if (index < 0 || index >= _questions.Count || _finished) return;
            try { Persist(_questions[_index]); } catch (Exception) { /* retried by the auto-save */ }
            ShowQuestion(index);
        }

        private void ShowQuestion(int index)
        {
            _loading = true;
            _index = index;
            Question q = _questions[index];

            lblProgress.Text = "Question " + (index + 1) + " of " + _questions.Count +
                               "   -   " + q.Marks + (q.Marks == 1 ? " mark" : " marks");
            lblQuestion.Text = q.QuestionText;
            answerPanel.Controls.Clear();
            _essay = null;

            if (q.QuestionType == QuestionTypes.MultipleChoice)
            {
                int? chosen;
                _selected.TryGetValue(q.QuestionID, out chosen);
                int y = 4;
                foreach (Option opt in q.Options)
                {
                    var rb = new RadioButton
                    {
                        Text = opt.OptionText,
                        Tag = opt.OptionID,
                        AutoSize = false,
                        UseMnemonic = false,
                        Height = 40,
                        Left = 8,
                        Top = y,
                        Width = Math.Max(300, answerPanel.ClientSize.Width - 30),
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                        Checked = chosen.HasValue && chosen.Value == opt.OptionID
                    };
                    rb.CheckedChanged += (s, e) =>
                    {
                        var r = (RadioButton)s;
                        if (_loading || !r.Checked) return;
                        _selected[q.QuestionID] = (int)r.Tag;
                        _dirty.Add(q.QuestionID);
                        RefreshNavigator();
                    };
                    answerPanel.Controls.Add(rb);
                    y += 46;
                }
            }
            else
            {
                string existing;
                _text.TryGetValue(q.QuestionID, out existing);
                _essay = new TextBox
                {
                    Multiline = true,
                    Dock = DockStyle.Fill,
                    ScrollBars = ScrollBars.Vertical,
                    Text = existing ?? ""
                };
                _essay.TextChanged += (s, e) =>
                {
                    if (_loading) return;
                    _text[q.QuestionID] = _essay.Text;
                    _dirty.Add(q.QuestionID);
                    RefreshNavigator();
                };
                answerPanel.Controls.Add(_essay);
            }

            btnPrev.Enabled = index > 0;
            btnNext.Enabled = index < _questions.Count - 1;
            RefreshNavigator();
            _loading = false;
        }

        // ------------------------------------------------------------------
        // Answers
        // ------------------------------------------------------------------
        private bool IsAnswered(Question q)
        {
            if (q.QuestionType == QuestionTypes.MultipleChoice)
            {
                int? v;
                return _selected.TryGetValue(q.QuestionID, out v) && v.HasValue;
            }
            string t;
            return _text.TryGetValue(q.QuestionID, out t) && !string.IsNullOrWhiteSpace(t);
        }

        private void Persist(Question q)
        {
            if (!_dirty.Contains(q.QuestionID)) return;

            int? option = null;
            string text = null;
            if (q.QuestionType == QuestionTypes.MultipleChoice)
            {
                int? v;
                _selected.TryGetValue(q.QuestionID, out v);
                option = v;
            }
            else
            {
                _text.TryGetValue(q.QuestionID, out text);
            }

            AnswerRepository.Save(_session.SessionID, q.QuestionID, option, text);
            _dirty.Remove(q.QuestionID);
        }

        private void PersistAll()
        {
            foreach (Question q in _questions) Persist(q);
        }

        // ------------------------------------------------------------------
        // Timer
        // ------------------------------------------------------------------
        private void OnTick(object sender, EventArgs e)
        {
            TimeSpan left = _deadline - DateTime.Now;
            if (left <= TimeSpan.Zero)
            {
                _timer.Stop();
                lblTimer.Text = "00:00:00";
                UI.Info("Time is up. Your exam will be submitted now.");
                Finish(true);
                return;
            }

            UpdateTimerLabel();
            if (++_ticks % 20 == 0)
            {
                try { PersistAll(); } catch (Exception) { /* network hiccup: try again next time */ }
            }
        }

        private void UpdateTimerLabel()
        {
            TimeSpan left = _deadline - DateTime.Now;
            if (left < TimeSpan.Zero) left = TimeSpan.Zero;
            lblTimer.Text = string.Format("{0:00}:{1:00}:{2:00}", (int)left.TotalHours, left.Minutes, left.Seconds);
            lblTimer.ForeColor = left.TotalMinutes <= 5 ? Color.Gold : Color.White;
        }

        // ------------------------------------------------------------------
        // Submit
        // ------------------------------------------------------------------
        private void Submit()
        {
            int unanswered = _questions.Count(q => !IsAnswered(q));
            string message = unanswered > 0
                ? "You have " + unanswered + " unanswered question(s). Submit anyway?"
                : "Submit your exam now? You cannot change your answers afterwards.";
            if (UI.Confirm(message)) Finish(false);
        }

        private void Finish(bool auto)
        {
            if (_finished) return;
            _timer.Stop();

            try
            {
                PersistAll();
                ExamSessionRepository.Submit(_session.SessionID);
            }
            catch (Exception ex)
            {
                UI.Error("The exam could not be submitted: " + ex.Message +
                         "\n\nPress 'Submit Exam' again to retry.");
                if (!auto) _timer.Start();
                return;
            }

            _finished = true;
            ExamSession result = ExamSessionRepository.GetById(_session.SessionID);
            double percent = result.TotalMarks == 0 ? 0 : (double)(result.Score * 100 / result.TotalMarks);

            if (result.Status == SessionStatus.Graded)
            {
                string verdict = percent >= _exam.PassPercent ? "PASSED" : "FAILED";
                UI.Info("Exam submitted.\n\nScore: " + result.Score.ToString("0.##") + " / " +
                        result.TotalMarks.ToString("0.##") + "  (" + percent.ToString("0.0") + "%)\n" + verdict);
            }
            else
            {
                UI.Info("Exam submitted.\n\nMultiple-choice score so far: " + result.Score.ToString("0.##") +
                        " / " + result.TotalMarks.ToString("0.##") +
                        "\nYour essay answers are waiting for your teacher to grade them.");
            }
            DialogResult = DialogResult.OK;
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (_finished || e.CloseReason != CloseReason.UserClosing) return;

            if (_useLockdown)
            {
                e.Cancel = true;     // the exam can only be left by submitting
                return;
            }

            if (!UI.Confirm("Leave the exam? Your answers are saved and you can resume until time runs out."))
            {
                e.Cancel = true;
                return;
            }
            try { PersistAll(); } catch (Exception) { }
            _finished = true;
        }
    }
}
