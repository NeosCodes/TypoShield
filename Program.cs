using System;
using System.Windows.Forms;

namespace TypoShieldV2
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using var mutex = new System.Threading.Mutex(true, "TypoShieldV2_SingleInstance", out bool isNew);
            if (!isNew)
            {
                MessageBox.Show("TypoShield läuft bereits im Hintergrund.", "TypoShield",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.Run(new TrayApplicationContext());
        }
    }
}