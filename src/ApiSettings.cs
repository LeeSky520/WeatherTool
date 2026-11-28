using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Drawing;

namespace WeatherTool
{
    public static class ApiKeyStore
    {
        static string KeyPath { get { return Path.Combine(Store.Folder, "uapi-key.bin"); } }
        public static string Load()
        {
            if (!File.Exists(KeyPath)) return "";
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(KeyPath), null, DataProtectionScope.CurrentUser)); }
            catch { throw new InvalidOperationException("无法读取本机 API Key，请点击右上角「API 设置」重新输入。"); }
        }
        public static void Save(string key)
        {
            key = key.Trim(); if (key.Length < 10 || key.IndexOfAny(new[] {'\r','\n'}) >= 0) throw new InvalidOperationException("请输入有效的 API Key。");
            Directory.CreateDirectory(Store.Folder); byte[] raw = Encoding.UTF8.GetBytes(key);
            try { byte[] blob = ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser); Atomic.Write(KeyPath, p => File.WriteAllBytes(p, blob)); }
            finally { Array.Clear(raw, 0, raw.Length); }
        }
    }
    public sealed class ApiSettings : Form
    {
        public ApiSettings()
        {
            Text = "UAPI · 本机 API 设置"; ClientSize = new Size(520, 240); FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; Font = new Font("Microsoft YaHei UI", 9F);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), RowCount = 4 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); Controls.Add(layout);
            layout.Controls.Add(new Label { Text = "API Key 只发送到 uapis.cn，使用 Windows 当前用户加密保存。", Dock = DockStyle.Fill },0,0);
            var box = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true }; layout.Controls.Add(box,0,1);
            layout.Controls.Add(new Label { Text = "已保存的密钥不会显示。留空可取消；复制到其他电脑后需重新配置。密钥不会进入 EXE、ZIP、日志或报告。", Dock = DockStyle.Fill, ForeColor = Color.DimGray },0,2);
            var save = new Button { Text = "保存 API Key", AutoSize = true, Dock = DockStyle.Right };
            save.Click += delegate { try { ApiKeyStore.Save(box.Text); DialogResult = DialogResult.OK; Close(); } catch (Exception e) { MessageBox.Show(e.Message, "设置失败"); } };
            layout.Controls.Add(save,0,3); AcceptButton = save;
        }
    }
}
