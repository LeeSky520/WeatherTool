using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace WeatherTool
{
    public static class Tests
    {
        static int passed;
        static void Check(bool ok, string name) { if (!ok) throw new Exception("FAILED: " + name); Console.WriteLine("PASS: " + name); passed++; }
        [STAThread] public static void Main(string[] args)
        {
            try {
                Directory.CreateDirectory("tests"); Directory.CreateDirectory("examples");
                var city = new City { Name = "沈阳市", Adcode = "210100", Country = "中国", CountryCode = "CN", Timezone = "Asia/Shanghai", CoordinatesKnown = true, Latitude = 41.677576, Longitude = 123.464675 };
                string json = "{\"city\":\"沈阳市\",\"adcode\":\"210100\",\"temperature\":20.5,\"weather\":\"晴\",\"weather_icon\":\"100\",\"wind_direction\":\"东南风\",\"wind_power\":\"3级\",\"humidity\":0,\"report_time\":\"9 分钟前发布\",\"visibility\":30,\"pressure\":1012,\"forecast\":[{\"date\":\"2026-10-09\",\"temp_max\":27,\"temp_min\":9,\"weather_day\":\"晴\",\"weather_night\":\"多云\",\"precip\":0,\"sunrise\":\"05:52\",\"sunset\":\"17:16\"}],\"hourly_forecast\":[{\"time\":\"2026-10-09 09:55:08\",\"temperature\":20.5,\"weather\":\"晴\",\"wind_speed\":18}],\"life_indices\":{\"clothing\":{\"advice\":\"<建议>穿外套 & 保暖\"}},\"alerts\":[],\"minutely_precip\":{\"data\":[{\"time\":\"2026-10-09T09:55:00+08:00\",\"precip\":0}]}}";
                var r = WeatherApi.Parse(city,json,DateTime.UtcNow);
                Check(r.Source == "UAPI" && r.Current.Get("temperature_2m") == 20.5,"UAPI decimal temperature preserved");
                Check(r.Current.Time == "9 分钟前发布", "relative report_time preserved verbatim");
                Check(r.Current.Get("relative_humidity_2m") == 0 && r.Current.Get("apparent_temperature") == null,"zero versus missing distinguished");
                Check(r.Current.Get("wind_speed_10m") == null && Fmt.Wind(r.Current).Contains("3级"),"wind scale not converted into fabricated speed");
                Check(Fmt.Weather(r.Current) == "晴" && !r.Current.Get("weather_code").HasValue,"UAPI icon not treated as WMO code");
                Check(r.Hourly[0].UtcTime == "2026-10-09T01:55:08Z", "CN naive hourly time converted to UTC correctly");
                Check(r.Current.Get("visibility") == 30 && Fields.Current.Single(m => m.Key == "visibility").Unit == "km","visibility retains km units");
                bool rejected = false; try { WeatherApi.Parse(new City { Adcode = "110000" },json,DateTime.UtcNow); } catch (InvalidOperationException) { rejected = true; }
                Check(rejected,"mismatched adcode rejected");
                var overseas = new City { Name = "Tokyo", CountryCode = "JP", Timezone = "Asia/Tokyo" };
                string intl = "{\"city\":\"Tokyo\",\"temperature\":22,\"weather\":\"阴\",\"report_time\":\"2026-10-09 10:00\",\"hourly_forecast\":[{\"time\":\"2026-10-09T17:00:00+0900\",\"temperature\":23}]}";
                var tokyo = WeatherApi.Parse(overseas,intl,DateTime.UtcNow);
                Check(tokyo.Hourly[0].UtcTime == "2026-10-09T08:00:00Z" && tokyo.UtcOffsetSeconds == 32400,"explicit overseas offset respected");
                var unknown = WeatherApi.Parse(overseas,intl.Replace("+0900",""),DateTime.UtcNow);
                Check(!unknown.OffsetKnown && unknown.Hourly[0].UtcTime == "" && Charts.UtcSeries(unknown).Count == 0,"unknown UTC offsets not invented");
                var text = Exporter.Text(new List<Report> {r},null,null); var html = Exporter.Html(new List<Report> {r},null,null);
                Check(!text.Contains("Open-Meteo") && !text.Contains("48 小时") && text.Contains("life_indices.clothing.advice"),"TXT current source and supplementary fields");
                Check(html.Contains("&lt;建议&gt;") && html.Contains("UAPI") && !html.Contains("Open-Meteo"),"HTML escaped and source-consistent");
                Xlsx.Save("tests/fixture.xlsx",new List<Report> {r},null,null);
                var restored = Json.Serializer().Deserialize<Report>(Json.Serializer().Serialize(r));
                Check(restored.Source == "UAPI" && restored.Current.WeatherText == "晴" && restored.Details.Count > 0,"cache roundtrip preserves UAPI text and details");
                var sheets = Xlsx.Build(new List<Report> {r},null,null);
                Check(sheets.All(sh => sh.Rows.All(row => row.Length == sh.Rows[0].Length)) && sheets.Any(sh => sh.Name == "UAPI完整详情"),"XLSX row widths and details sheet");
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                RenderForm(r,1450,880,"tests/layout-uapi.png"); RenderForm(r,1150,740,"tests/layout-uapi-min.png");
                RenderForm(r,1150,740,"tests/layout-api-large-font.png",1F,14F);
                CheckSplitters();
                Check(WeatherApi.NormalizeSearchName("大板", "JP") == "大阪", "JP explicit Osaka typo correction");
                Check(WeatherApi.NormalizeSearchName(" 大板市 ", "jp") == "大阪市", "JP typo correction trims and ignores country case");
                Check(WeatherApi.NormalizeSearchName("大板", "CN") == "大板" && WeatherApi.NormalizeSearchName("大板", "") == "大板", "other-country names not silently corrected");
                if (args.Contains("--live")) Live();
                if (args.Contains("--jp")) LiveJapan();
                Console.WriteLine("ALL PASSED: " + passed);
            } catch (Exception e) { Console.Error.WriteLine(e.ToString()); Environment.ExitCode = 1; }
        }
        static Control Find(Control c, string name)
        { if (c.Name == name) return c; foreach (Control child in c.Controls) { var found = Find(child,name); if (found != null) return found; } return null; }
        static void RenderForm(Report r, int width, int height, string path, float scale = 1F, float headerFontSize = 0F)
        {
            using (var form = new AppForm()) {
                form.StartPosition = FormStartPosition.Manual; form.Location = new System.Drawing.Point(-20000,-20000); form.ShowInTaskbar = false; form.Opacity = 0; form.Size = new Size(width,height);
                var binding = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(AppForm).GetField("entries",binding).SetValue(form,new List<CityEntry> { new CityEntry {City=r.City,Report=r,Checked=true} });
                typeof(AppForm).GetMethod("RefreshCityGrid",binding).Invoke(form,null);
                typeof(AppForm).GetMethod("ShowReport",binding).Invoke(form,new object[] {r});
                if (headerFontSize > 0F) {
                    Find(form,"sourceLabel").Font = new Font("Microsoft YaHei UI",headerFontSize);
                    Find(form,"apiSettingsButton").Font = new Font("Microsoft YaHei UI",headerFontSize,FontStyle.Bold);
                }
                form.Show(); Application.DoEvents(); if (scale != 1F) form.Scale(new SizeF(scale,scale)); form.PerformLayout(); Application.DoEvents();
                var source = Find(form,"sourceLabel");
                var needed = TextRenderer.MeasureText(source.Text,source.Font,new Size(source.Width,0),TextFormatFlags.WordBreak);
                Check(source.Height >= needed.Height + source.Padding.Vertical && form.ClientRectangle.Contains(form.RectangleToClient(source.RectangleToScreen(source.ClientRectangle))),"header text fits in client area at " + width + "x" + height);
                var button = Find(form,"apiSettingsButton");
                var buttonText = TextRenderer.MeasureText(button.Text,button.Font,Size.Empty,TextFormatFlags.SingleLine);
                Check(button.ClientSize.Width >= buttonText.Width + button.Padding.Horizontal + 8 && button.ClientSize.Height >= buttonText.Height + button.Padding.Vertical + 8 && form.ClientRectangle.Contains(form.RectangleToClient(button.RectangleToScreen(button.ClientRectangle))),"API settings text fits completely at " + width + "x" + height + " font=" + button.Font.Size);
                using (var bitmap = new Bitmap(form.Width,form.Height)) { form.DrawToBitmap(bitmap,new Rectangle(0,0,form.Width,form.Height)); bitmap.Save(path,System.Drawing.Imaging.ImageFormat.Png); }
                form.Close();
            }
        }
        static Control FindByText(Control c, string prefix)
        { var l = c as Label; if (l != null && l.Text != null && l.Text.StartsWith(prefix)) return l; foreach (Control x in c.Controls) { var f = FindByText(x,prefix); if (f != null) return f; } return null; }
        // 每个区域都必须可以拖动调节，并且有最小尺寸兜底。
        static void CheckSplitters()
        {
            using (var form = new AppForm()) {
                form.StartPosition = FormStartPosition.Manual; form.Location = new System.Drawing.Point(-20000,-20000);
                form.ShowInTaskbar = false; form.Opacity = 0; form.Size = new Size(1450,880);
                form.Show(); Application.DoEvents(); form.PerformLayout(); Application.DoEvents();
                var sidebar = Find(form,"sidebarSplit") as SplitContainer;
                var workspace = Find(form,"workspaceSplit") as SplitContainer;
                var toolbar = Find(form,"toolbarSplit") as SplitContainer;
                Check(sidebar != null && workspace != null && toolbar != null,"three named splitters exist: sidebar / workspace / toolbar");
                Check(sidebar.Orientation == Orientation.Vertical,"sidebar splitter separates left and right");
                Check(workspace.Orientation == Orientation.Horizontal && toolbar.Orientation == Orientation.Horizontal,"workspace and toolbar splitters separate top and bottom");
                foreach (var sc in new[] { sidebar, workspace, toolbar })
                    Check(!sc.IsSplitterFixed && sc.Panel1MinSize > 0 && sc.Panel2MinSize > 0,"splitter " + sc.Name + " is draggable and keeps minimum sizes");
                Check(workspace.Panel1.Height > 224,"city workspace starts taller than the old fixed 224px, actual " + workspace.Panel1.Height);
                int before = workspace.Panel1.Height;
                workspace.SplitterDistance = Math.Min(workspace.SplitterDistance + 120, workspace.Height - workspace.Panel2MinSize - workspace.SplitterWidth);
                form.PerformLayout(); Application.DoEvents();
                Check(workspace.Panel1.Height > before,"dragging the workspace splitter enlarges the city workspace, " + before + " -> " + workspace.Panel1.Height);
                Check(Guarded(delegate { workspace.SplitterDistance = 1; }, delegate { return workspace.Panel1.Height; }, workspace.Panel1MinSize),"city workspace cannot be dragged below its minimum height");
                Check(Guarded(delegate { sidebar.SplitterDistance = 1; }, delegate { return sidebar.Panel1.Width; }, sidebar.Panel1MinSize),"city search panel cannot be dragged below its minimum width");
                var hint = FindByText(form,"提示：输入北京");
                if (hint != null) { var need = TextRenderer.MeasureText(hint.Text,hint.Font,new Size(hint.Width,0),TextFormatFlags.WordBreak); Check(hint.Height >= need.Height + hint.Padding.Vertical,"sidebar hint text is not clipped"); }
                form.Close();
            }
        }
        static bool Guarded(Action attempt, Func<int> actual, int minimum)
        { try { attempt(); } catch (Exception) { return true; } return actual() >= minimum; }
        static void LiveJapan()
        {
            using (var api = new WeatherApi()) {
                var cities = api.Search("大板","JP",CancellationToken.None).GetAwaiter().GetResult();
                var city = cities.Single(c => c.Name == "Osaka" && c.CountryCode == "JP");
                Check(city.Timezone == "Asia/Tokyo", "LIVE JP typo lookup finds Osaka in Japan");
                var r = api.Forecast(city,CancellationToken.None).GetAwaiter().GetResult();
                Check(r.Source == "UAPI" && r.Current.Get("temperature_2m").HasValue, "LIVE Osaka authenticated weather query");
                Console.WriteLine("LIVE JP: country=" + city.CountryCode + " city=" + city.Name + " API-city=" + r.ApiCity + " temperature=" + Fmt.Num(r.Current.Get("temperature_2m")) + " updated=" + r.Current.Time + " hourly=" + r.Hourly.Count);
                Exporter.SaveText("examples/UAPI_Osaka.txt",new List<Report> {r},null,null);
                Exporter.SaveHtml("examples/UAPI_Osaka.html",new List<Report> {r},null,null);
                Xlsx.Save("examples/UAPI_Osaka.xlsx",new List<Report> {r},null,null);
            }
        }
        static void Live()
        {
            var results = new List<Report>();
            using (var api = new WeatherApi()) {
                foreach (string name in new[] {"北京","沈阳"}) {
                    var cities = api.Search(name,"CN",CancellationToken.None).GetAwaiter().GetResult();
                    string wanted = name == "北京" ? "110000" : "210100"; var city = cities.Single(c => c.Adcode == wanted);
                    Check(city.CoordinatesKnown,"LIVE district lookup " + wanted);
                    var r = api.Forecast(city,CancellationToken.None).GetAwaiter().GetResult(); results.Add(r);
                    Check(r.Source == "UAPI" && r.Current.Get("temperature_2m").HasValue,"LIVE authenticated weather " + wanted);
                    Console.WriteLine("LIVE: " + city.Name + " temperature=" + Fmt.Num(r.Current.Get("temperature_2m")) + " updated=" + r.Current.Time + " forecast=" + r.Daily.Count + " hourly=" + r.Hourly.Count);
                }
            }
            Exporter.SaveText("examples/UAPI_北京沈阳.txt",results,results[0],results[1]);
            Exporter.SaveHtml("examples/UAPI_北京沈阳.html",results,results[0],results[1]);
            Xlsx.Save("examples/UAPI_北京沈阳.xlsx",results,results[0],results[1]);
            Check(!File.ReadAllText("examples/UAPI_北京沈阳.txt").Contains(ApiKeyStore.Load()),"API Key not present in exported reports");
        }
    }
}
