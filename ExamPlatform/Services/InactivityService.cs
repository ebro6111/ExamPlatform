using System;
using System.Windows.Forms;

namespace ExamPlatform.Services
{
    /// <summary>
    /// Raises TimedOut when the user has not touched the mouse or keyboard for the given time.
    /// Uses a WinForms Timer (UI thread) plus an application message filter to see input.
    /// </summary>
    public sealed class InactivityService : IMessageFilter, IDisposable
    {
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_MOUSEWHEEL = 0x020A;

        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 5000 };
        private readonly TimeSpan _timeout;
        private DateTime _lastActivity = DateTime.Now;
        private bool _running;

        public event EventHandler TimedOut;

        public InactivityService(TimeSpan timeout)
        {
            _timeout = timeout;
            _timer.Tick += OnTick;
        }

        public void Start()
        {
            if (_running) return;
            _running = true;
            _lastActivity = DateTime.Now;
            Application.AddMessageFilter(this);
            _timer.Start();
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            _timer.Stop();
            Application.RemoveMessageFilter(this);
        }

        public void Reset()
        {
            _lastActivity = DateTime.Now;
        }

        public bool PreFilterMessage(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_KEYDOWN:
                case WM_KEYUP:
                case WM_MOUSEMOVE:
                case WM_LBUTTONDOWN:
                case WM_RBUTTONDOWN:
                case WM_MOUSEWHEEL:
                    _lastActivity = DateTime.Now;
                    break;
            }
            return false;   // never swallow the message
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (DateTime.Now - _lastActivity < _timeout) return;
            Stop();
            EventHandler handler = TimedOut;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            Stop();
            _timer.Dispose();
        }
    }
}
