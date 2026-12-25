using System;
using System.Windows.Forms;
using System.Drawing;

namespace ARMCaffeine
{
    public partial class SplashForm : Form
    {
        private System.Windows.Forms.Timer fadeTimer = null!;
        private int ticks = 0;

        public SplashForm()
        {
            InitializeComponent();
            fadeTimer = new System.Windows.Forms.Timer { Interval = 100 };
            fadeTimer.Tick += FadeOut;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            fadeTimer.Start();
        }

        private void FadeOut(object? sender, EventArgs e)
        {
            ticks++;
            if (ticks > 20) // ~2s
                this.Opacity -= 0.1;

            if (this.Opacity <= 0)
            {
                fadeTimer.Stop();
                this.Close();
            }
        }
    }
}

