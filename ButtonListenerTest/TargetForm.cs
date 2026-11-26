using System;
using System.Drawing;
using System.Windows.Forms;

namespace ButtonListenerTest
{
    internal sealed class TargetForm : Form
    {
        internal const string WindowTitle = "NGMemory Button Listener Test Target";
        internal const string StandardText = "&Standard";
        internal const string SystemText = "S&ystem";
        internal const string CustomText = "Custom";
        internal const string DisabledText = "Disabled";
        internal const string WorkText = "&Work";

        private readonly TextBox counters = new TextBox();
        private readonly ListView entries = new ListView();
        private readonly Timer workTimer = new Timer();
        private int standardClicks;
        private int systemClicks;
        private int customClicks;
        private int disabledClicks;

        internal TargetForm()
        {
            Text = WindowTitle;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(80, 80);
            ClientSize = new Size(560, 300);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            TopMost = true;

            var standard = new Button { Text = StandardText, Bounds = new Rectangle(12, 12, 120, 32) };
            var system = new Button { Text = SystemText, Bounds = new Rectangle(144, 12, 120, 32), FlatStyle = FlatStyle.System };
            var custom = new CustomButton { Text = CustomText, Bounds = new Rectangle(276, 12, 120, 32) };
            var disabled = new Button { Text = DisabledText, Bounds = new Rectangle(408, 12, 120, 32), Enabled = false };
            var work = new Button { Text = WorkText, Bounds = new Rectangle(12, 56, 120, 32) };

            standard.Click += (sender, args) => Count(ref standardClicks);
            system.Click += (sender, args) => Count(ref systemClicks);
            custom.Click += (sender, args) => Count(ref customClicks);
            disabled.Click += (sender, args) => Count(ref disabledClicks);
            work.Click += (sender, args) => workTimer.Start();

            counters.ReadOnly = true;
            counters.TabStop = false;
            counters.Bounds = new Rectangle(12, 100, 536, 24);

            entries.View = View.Details;
            entries.Bounds = new Rectangle(12, 136, 536, 152);
            entries.Columns.Add("Entry", 240);
            entries.Columns.Add("Created", 240);

            workTimer.Interval = 400;
            workTimer.Tick += (sender, args) => FinishWork();

            Controls.AddRange(new Control[] { standard, system, custom, disabled, work, counters, entries });
            ShowCounters();
        }

        private void Count(ref int counter)
        {
            counter++;
            ShowCounters();
        }

        private void ShowCounters()
        {
            counters.Text = "Standard=" + standardClicks
                + ";System=" + systemClicks
                + ";Custom=" + customClicks
                + ";Disabled=" + disabledClicks;
        }

        private void FinishWork()
        {
            workTimer.Stop();
            entries.Items.Add(new ListViewItem(new[] { "Entry " + (entries.Items.Count + 1), DateTime.Now.ToString("HH:mm:ss.fff") }));
        }

        private sealed class CustomButton : Control
        {
            internal CustomButton()
            {
                SetStyle(ControlStyles.Selectable, false);
                BackColor = Color.SteelBlue;
                ForeColor = Color.White;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }
}
