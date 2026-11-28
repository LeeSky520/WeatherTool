using System;
using System.Windows.Forms;
namespace WeatherTool
{
    static class Program
    {
        [STAThread] static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { MessageBox.Show("程序发生异常：" + e.Exception.Message, "Weather Tool", MessageBoxButtons.OK, MessageBoxIcon.Error); }; Application.Run(new AppForm());
        }
    }
}
