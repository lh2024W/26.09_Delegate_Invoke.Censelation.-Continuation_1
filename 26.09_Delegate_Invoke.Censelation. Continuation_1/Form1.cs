using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace _26._09_Delegate_Invoke.Censelation.Continuation_1
{
    public partial class Form1 : Form
    {
        private CancellationTokenSource _cts;
        private readonly List<ProgressBar> _bars = new List<ProgressBar>();

        public Form1()
        {
            InitializeComponent();
        }

        private async void btnStart_Click(object sender, EventArgs e)
        {
            if (_cts != null) return; // уже запущено

            _cts = new CancellationTokenSource();
            btnStart.Enabled = false;
            btnStop.Enabled = true;

            flpBars.Controls.Clear();
            _bars.Clear();

            int n = (int)nudCount.Value;

            // создаём прогресс-бары
            for (int i = 0; i < n; i++)
            {
                var pb = new ProgressBar
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = 0,
                    Width = flpBars.ClientSize.Width - 30,
                    Height = 24,
                    Style = ProgressBarStyle.Continuous,
                    Margin = new Padding(8)
                };
                flpBars.Controls.Add(pb);
                _bars.Add(pb);
            }

            // запускаем по задаче на каждый бар
            var token = _cts.Token;
            var tasks = _bars.Select(pb => Task.Run(() => FillBar(pb, token))).ToArray();

            try
            {
                await Task.WhenAll(tasks); // дождаться всех (continuation)
            }
            catch (OperationCanceledException)
            {
                // тихо выходим — нажали Стоп
            }
            finally
            {
                btnStart.Enabled = true;
                btnStop.Enabled = false;
                _cts.Dispose();
                _cts = null;
            }
        }


        private void btnStop_Click(object sender, EventArgs e)
        {
            _cts?.Cancel();
        }

        private void FillBar(ProgressBar pb, CancellationToken token)
        {
            // свой Random на поток, чтобы шаги были «разные»
            var r = new Random(Environment.TickCount ^ Thread.CurrentThread.ManagedThreadId);

            while (true)
            {
                token.ThrowIfCancellationRequested();

                int step = r.Next(1, 6);     // +1..+5
                int delay = r.Next(20, 121); // 20..120 мс

                // обновляем UI из фонового потока
                if (pb.IsHandleCreated)
                {
                    pb.BeginInvoke((Action)(() =>
                    {
                        pb.Value = Math.Min(pb.Value + step, pb.Maximum);
                    }));
                }

                if (pb.Value >= pb.Maximum)
                    break;

                Thread.Sleep(delay);
            }
        }

    }
}
