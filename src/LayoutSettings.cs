using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace WeatherTool
{
    public sealed class LayoutSettings
    {
        public int WindowWidth { get; set; }
        public int WindowHeight { get; set; }
        public int SidebarDistance { get; set; }
        public int WorkspaceDistance { get; set; }
        public int ToolbarDistance { get; set; }

        public LayoutSettings()
        {
            WindowWidth = 1450;
            WindowHeight = 880;
            SidebarDistance = 350;
            WorkspaceDistance = 340;
            ToolbarDistance = 62;
        }

        static string FilePath { get { return Path.Combine(Store.Folder, "layout.json"); } }

        public static LayoutSettings Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return new LayoutSettings();
                var settings = Json.Serializer().Deserialize<LayoutSettings>(File.ReadAllText(FilePath, Encoding.UTF8));
                if (settings == null) return new LayoutSettings();

                // 验证并修正不合理的值
                if (settings.WindowWidth < 1150) settings.WindowWidth = 1450;
                if (settings.WindowHeight < 740) settings.WindowHeight = 880;
                if (settings.SidebarDistance < 250) settings.SidebarDistance = 350;
                if (settings.WorkspaceDistance < 225) settings.WorkspaceDistance = 340;
                if (settings.ToolbarDistance < 48) settings.ToolbarDistance = 62;

                return settings;
            }
            catch { return new LayoutSettings(); }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Store.Folder);
                Atomic.Write(FilePath, p => File.WriteAllText(p, Json.Serializer().Serialize(this), new UTF8Encoding(false)));
            }
            catch { }
        }
    }
}
