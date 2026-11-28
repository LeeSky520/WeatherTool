using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml;

namespace WeatherTool
{
    public static class Exporter
    {
        public const string SourceNote = "天气与行政区来源：UAPI (https://uapis.cn/)。额度、免费规则及服务条款以 UAPI 账户为准。更新时间保留接口原文；不同平台可能存在地区、站点、更新时间及统计口径差异。预报仅供参考，安全决策以当地官方预警为准。";
        public static string Text(List<Report> reports, Report a, Report b)
        {
            var sb = new StringBuilder();
            sb.AppendLine("WEATHER TOOL | 天气详细报告"); sb.AppendLine("报告生成：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
            sb.AppendLine(SourceNote); sb.AppendLine("缺失数据以 — 表示。天气时间、日出/日落均为城市当地时间；查询时间为本机时间并附偏移。");
            if (a != null && b != null) {
                sb.AppendLine(); sb.AppendLine("【双城市对比：" + a.City.Label + " VS " + b.City.Label + "】");
                sb.AppendLine("指标\t" + a.City.Name + "\t" + b.City.Name + "\t差值（第二城市－第一城市）");
                sb.AppendLine("天气\t" + Fmt.Weather(a.Current) + "\t" + Fmt.Weather(b.Current)); sb.AppendLine("风向 / 风力\t" + Fmt.Wind(a.Current) + "\t" + Fmt.Wind(b.Current));
                foreach (var m in Fields.Current.Where(m => m.Key != "weather_code" && m.Key != "is_day")) {
                    double? av = a.Current.Get(m.Key), bv = b.Current.Get(m.Key);
                    sb.AppendLine(Fields.Label(m) + "\t" + Fmt.Num(av) + "\t" + Fmt.Num(bv) + "\t" + (m.Key == "wind_direction_10m" ? "不适用（角度循环）" : Fmt.Num(av.HasValue && bv.HasValue ? bv - av : null)));
                }
                sb.AppendLine("注意：当前天气为各自接口更新时间，并非保证同一时刻。逐小时对比按 UTC 对齐。");
            }
            foreach (var r in reports) {
                sb.AppendLine(); sb.AppendLine(new string('=', 72)); sb.AppendLine(r.City.Label);
                sb.AppendLine("坐标：" + Fmt.Coordinates(r.City));
                sb.AppendLine("时区：" + r.Timezone + " / UTC 偏移 " + (r.OffsetKnown ? Offset(r.UtcOffsetSeconds) : "未提供，不推测"));
                sb.AppendLine("数据状态：" + r.Freshness + "；查询时间：" + r.RetrievedText);
                sb.AppendLine("天气更新时间（接口原文）：" + r.Current.Time + "（城市当地时间）");
                sb.AppendLine("数据来源：" + r.Source + "；接口地区：" + r.ApiCity + " " + r.ApiDistrict + "；行政区编码：" + r.City.Adcode); sb.AppendLine(r.Notice); sb.AppendLine(); sb.AppendLine("【当前天气】" + Fmt.Weather(r.Current));
                foreach (var m in Fields.Current) sb.AppendLine(Fields.Label(m) + "：" + Fmt.Num(r.Current.Get(m.Key)));
                sb.AppendLine("风向说明：" + Fmt.Wind(r.Current)); sb.AppendLine("空气质量等级：" + r.Current.Text("aqi_category") + "；首要污染物：" + r.Current.Text("aqi_primary"));
                sb.AppendLine("出行提示（简单阈值建议）：" + Fmt.Advice(r));
                sb.AppendLine(); sb.AppendLine("【7 天预报】");
                sb.AppendLine("日期\t天气\t" + string.Join("\t", Fields.Daily.Select(Fields.Label)) + "\t日出（当地）\t日落（当地）");
                foreach (var p in r.Daily) sb.AppendLine(p.Time + "\t" + Fmt.Weather(p) + "\t" + string.Join("\t", Fields.Daily.Select(m => Fmt.Num(p.Get(m.Key)))) + "\t" + p.Sunrise + "\t" + p.Sunset);
                sb.AppendLine(); sb.AppendLine("【最多 24 小时预报（按接口实际返回）】");
                sb.AppendLine("当地时间\t天气\t" + string.Join("\t", Fields.Hourly.Select(Fields.Label)));
                foreach (var p in r.Hourly) sb.AppendLine(p.Time + "\t" + Fmt.Weather(p) + "\t" + string.Join("\t", Fields.Hourly.Select(m => Fmt.Num(p.Get(m.Key)))));
            }
            foreach (var r in reports) {
                sb.AppendLine(); sb.AppendLine("【UAPI 全部附加详情：" + r.City.Label + "】"); sb.AppendLine("模块\t字段\t返回值");
                foreach (var row in r.Details ?? new List<DetailRow>()) sb.AppendLine(row.Group + "\t" + row.Name + "\t" + row.Value);
            }
            return sb.ToString();
        }
        public static void SaveText(string path, List<Report> reports, Report a, Report b) { Atomic.Write(path, p => File.WriteAllText(p, Text(reports, a, b), new UTF8Encoding(true))); }
        public static void SaveHtml(string path, List<Report> reports, Report a, Report b) { Atomic.Write(path, p => File.WriteAllText(p, Html(reports, a, b), new UTF8Encoding(false))); }
        public static string Offset(int seconds) { return (seconds >= 0 ? "+" : "-") + TimeSpan.FromSeconds(Math.Abs(seconds)).ToString(@"hh\:mm"); }
        static string E(string value) { return WebUtility.HtmlEncode(value ?? ""); }
        public static string Html(List<Report> reports, Report a, Report b)
        {
            var s = new StringBuilder();
            s.Append("<!doctype html><html lang='zh-CN'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>Weather Tool 天气报告</title><style>");
            s.Append("*{box-sizing:border-box}body{margin:0;background:#eef3f5;color:#182e39;font:15px/1.7 'Segoe UI','Microsoft YaHei',sans-serif}main{max-width:1280px;margin:auto;padding:30px 24px}header{background:#132d38;color:white;padding:34px;border-radius:20px}h1{font-size:32px;margin:0}h2{margin:0 0 5px;font-size:24px}h3{margin:25px 0 12px}p{margin:8px 0}.muted{color:#687e88;font-size:13px}.tag{display:inline-block;border-radius:20px;background:#e0f3ed;color:#187a60;padding:4px 12px;font-size:12px}.cache{background:#fff0d5;color:#9b640a}.card{background:white;border:1px solid #dfebef;border-radius:16px;padding:25px;margin:22px 0;box-shadow:0 5px 20px #132d3805}.hero{display:flex;align-items:center;gap:25px;flex-wrap:wrap}.temp{font-size:60px;font-weight:700;line-height:1.2;color:#137d75}.metrics{display:grid;grid-template-columns:repeat(auto-fit,minmax(160px,1fr));gap:10px;margin:20px 0}.metric{background:#f4f8f9;border-radius:10px;padding:14px}.metric b{display:block;font-size:20px}.scroll{overflow-x:auto}table{border-collapse:collapse;width:100%;white-space:nowrap;font-size:13px}th{background:#163c47;color:white;font-weight:600}td,th{padding:10px 12px;text-align:left;border-bottom:1px solid #e0e9ed}tbody tr:nth-child(even){background:#f4f8fa}.advice{padding:12px 16px;border-left:3px solid #e2b35b;background:#fff9ef}.chart{max-width:100%;height:auto}.legend{display:flex;gap:24px;flex-wrap:wrap;font-size:13px}summary{cursor:pointer;color:#177c74;padding:14px 0;font-weight:600}footer{padding:18px 0;font-size:12px;color:#667d86}a{color:#177c74}@media(max-width:600px){main{padding:15px}.card,header{padding:18px}.temp{font-size:48px}}@media print{body{background:white}main{max-width:none;padding:0}.card{box-shadow:none;break-inside:avoid}details{display:block}details>*{display:block}header,th{-webkit-print-color-adjust:exact;print-color-adjust:exact}.scroll{overflow:visible}table{font-size:8px;white-space:normal}td,th{padding:4px}.metrics{grid-template-columns:repeat(5,1fr)}}");
            s.Append("</style></head><body><main><header><div style='letter-spacing:3px;color:#9fded0;font-size:12px'>WEATHER TOOL / WEATHER INTELLIGENCE</div><h1>城市天气分析报告</h1><p>" + reports.Count + " 个城市 · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz") + " · 当前天气 / 最多 7 天 / 最多 24 小时</p></header>");
            s.Append("<p class='muted'>时间均以城市当地时区标注；本机查询时间附 UTC 偏移。— 表示无数据。缓存快照不代表当前天气。</p>");
            if (a != null && b != null) {
                s.Append("<section class='card'><span class='tag'>双城市对比</span><h2>" + E(a.City.Name) + " <span class='muted'>VS</span> " + E(b.City.Name) + "</h2>");
                s.Append("<p class='muted'>" + E(a.City.Label) + " / " + E(b.City.Label) + "</p>");
                s.Append("<p class='muted'>" + E(a.City.Name) + "：" + E(a.Current.Time) + " (" + E(a.Timezone) + ") · " + E(a.Freshness) + "<br>" + E(b.City.Name) + "：" + E(b.Current.Time) + " (" + E(b.Timezone) + ") · " + E(b.Freshness) + "。当前数据时刻可能不同。</p>");
                s.Append("<div class='scroll'><table><thead><tr><th>指标</th><th>" + E(a.City.Name) + "</th><th>" + E(b.City.Name) + "</th><th>第二城市－第一城市</th></tr></thead><tbody>");
                s.Append("<tr><td>风向 / 风力</td><td>" + E(Fmt.Wind(a.Current)) + "</td><td>" + E(Fmt.Wind(b.Current)) + "</td><td>—</td></tr>");
                s.Append("<tr><td>天气</td><td>" + E(Fmt.Weather(a.Current)) + "</td><td>" + E(Fmt.Weather(b.Current)) + "</td><td>—</td></tr>");
                foreach (var m in Fields.Current.Where(m => m.Key != "weather_code" && m.Key != "is_day")) {
                    double? av = a.Current.Get(m.Key), bv = b.Current.Get(m.Key);
                    s.Append("<tr><td>" + E(Fields.Label(m)) + "</td><td>" + Fmt.Num(av) + "</td><td>" + Fmt.Num(bv) + "</td><td>" + (m.Key == "wind_direction_10m" ? "角度不作算术差" : Fmt.Num(av.HasValue && bv.HasValue ? bv - av : null)) + "</td></tr>");
                }
                s.Append("</tbody></table></div><h3>24 小时温度走势对比（UTC 同时刻）</h3>");
                s.Append(Charts.HourlySvg(a, b));
                s.Append("<p class='muted'>横轴为 UTC 时间，仅比较双方共有时段；各城市当地时间 = UTC + 其偏移。7 天预报按各城市当地日历日分开呈现。</p></section>");
            }
            foreach (var r in reports) {
                s.Append("<section class='card'><span class='tag " + (r.Cached ? "cache" : "") + "'>" + E(r.Freshness) + "</span><h2>" + E(r.City.Label) + "</h2>");
                s.Append("<p class='muted'>坐标 " + E(Fmt.Coordinates(r.City)) + " · " + E(r.Timezone) + " (UTC" + (r.OffsetKnown ? Offset(r.UtcOffsetSeconds) : "未提供，不推测") + ")<br>天气更新时间（接口原文）：" + E(r.Current.Time) + "（当地） · 查询时间：" + E(r.RetrievedText) + "</p>");
                s.Append("<div class='hero'><div class='temp'>" + Fmt.Value(r.Current.Get("temperature_2m"), "°C") + "</div><div><h3 style='margin:0'>" + E(Fmt.Weather(r.Current)) + "</h3>体感 " + Fmt.Value(r.Current.Get("apparent_temperature"), "°C") + " · " + E(Fmt.Wind(r.Current)) + "</div></div>");
                s.Append("<div class='metrics'>");
                foreach (var m in Fields.Current.Where(m => m.Key != "weather_code" && m.Key != "is_day")) s.Append("<div class='metric'><span class='muted'>" + E(m.Name) + "</span><b>" + E(Fmt.Value(r.Current.Get(m.Key), m.Unit)) + "</b></div>");
                s.Append("</div><p class='muted'>数据来源：" + E(r.Source) + " · 接口地区：" + E(r.ApiCity + " " + r.ApiDistrict) + " · adcode：" + E(r.City.Adcode) + "<br>空气质量：" + E(r.Current.Text("aqi_category")) + " · 首要污染物：" + E(r.Current.Text("aqi_primary")) + "<br>" + E(r.Notice) + "</p><p class='advice'>出行提示（简单阈值建议）：" + E(Fmt.Advice(r)) + "</p><h3>7 天温度趋势（当地日期）</h3>");
                s.Append(Charts.DailySvg(r));
                s.Append("<h3>7 天预报 · 全部指标</h3>"); AddHtmlTable(s, r.Daily, Fields.Daily, true);
                s.Append("<details><summary>展开接口返回的 " + r.Hourly.Count + " 小时详细预报</summary>"); AddHtmlTable(s, r.Hourly, Fields.Hourly, false); s.Append("</details><details><summary>展开空气质量 / 预警 / 分钟降水 / 生活指数及完整返回字段</summary><div class='scroll'><table><thead><tr><th>模块</th><th>字段</th><th>接口返回值</th></tr></thead><tbody>");
                foreach (var row in r.Details ?? new List<DetailRow>()) s.Append("<tr><td>" + E(row.Group) + "</td><td>" + E(row.Name) + "</td><td>" + E(row.Value) + "</td></tr>");
                s.Append("</tbody></table></div></details></section>");
            }
            s.Append("<footer>" + E(SourceNote) + " 本报告为离线快照，不会自动刷新。</footer></main></body></html>");
            return s.ToString();
        }
        static void AddHtmlTable(StringBuilder s, List<Point> points, Metric[] fields, bool daily)
        {
            s.Append("<div class='scroll'><table><thead><tr><th>" + (daily ? "当地日期" : "当地时间") + "</th><th>天气</th>");
            foreach (var m in fields) s.Append("<th>" + E(Fields.Label(m)) + "</th>");
            if (daily) s.Append("<th>日出（当地）</th><th>日落（当地）</th>");
            s.Append("</tr></thead><tbody>");
            foreach (var p in points) {
                s.Append("<tr><td>" + E(p.Time) + "</td><td>" + E(Fmt.Weather(p)) + "</td>");
                foreach (var m in fields) s.Append("<td>" + Fmt.Num(p.Get(m.Key)) + "</td>");
                if (daily) s.Append("<td>" + E(p.Sunrise) + "</td><td>" + E(p.Sunset) + "</td>");
                s.Append("</tr>");
            }
            s.Append("</tbody></table></div>");
        }
    }
    public static class Charts
    {
        public static string DailySvg(Report r)
        {
            return Svg(r.Daily.Select(p => p.Time.Substring(5)).ToList(), new[] {
                r.Daily.Select(p => p.Get("temperature_2m_max")).ToList(), r.Daily.Select(p => p.Get("temperature_2m_min")).ToList()
            }, new[] { "最高温", "最低温" });
        }
        public static string HourlySvg(Report a, Report b)
        {
            var aa = UtcSeries(a); var bb = UtcSeries(b); var common = aa.Keys.Intersect(bb.Keys).OrderBy(x => x).ToList();
            return Svg(common.Select(x => x.ToString("MM-dd HH:mm")).ToList(), new[] { common.Select(x => aa[x]).ToList(), common.Select(x => bb[x]).ToList() }, new[] { a.City.Name, b.City.Name });
        }
        public static Dictionary<DateTime, double?> UtcSeries(Report r)
        {
            return r.Hourly.Where(p => !string.IsNullOrEmpty(p.UtcTime)).GroupBy(p => DateTimeOffset.Parse(p.UtcTime, CultureInfo.InvariantCulture).UtcDateTime).ToDictionary(g => g.Key, g => g.First().Get("temperature_2m"));
        }
        public static string Svg(List<string> labels, IList<double?>[] values, string[] names)
        {
            var all = values.SelectMany(x => x).Where(x => x.HasValue).Select(x => x.Value).ToList();
            if (labels.Count == 0 || all.Count == 0) return "<p class='muted'>暂无可绘制的数据</p>";
            double min = Math.Floor(all.Min() - 2), max = Math.Ceiling(all.Max() + 2);
            if (max - min < 5) max = min + 5;
            var s = new StringBuilder("<svg class='chart' xmlns='http://www.w3.org/2000/svg' viewBox='0 0 880 290' role='img' aria-label='温度趋势图'>");
            string[] colors = { "#148c82", "#dc9250" };
            for (int i = 0; i <= 4; i++) { double y = 30 + i * 46; s.Append("<line x1='65' y1='" + N(y) + "' x2='855' y2='" + N(y) + "' stroke='#e4ecee'/><text x='8' y='" + N(y + 5) + "' font-size='12' fill='#71838c'>" + N(max - i * (max - min) / 4) + "°C</text>"); }
            int step = Math.Max(1, (int)Math.Ceiling(labels.Count / 7.0));
            for (int i = 0; i < labels.Count; i += step) {
                double x = 65 + i * 790.0 / Math.Max(1, labels.Count - 1);
                s.Append("<text x='" + N(x) + "' y='242' text-anchor='middle' font-size='11' fill='#71838c'>" + WebUtility.HtmlEncode(labels[i]) + "</text>");
            }
            for (int series = 0; series < values.Length; series++) {
                var path = new StringBuilder(); bool inPath = false;
                for (int i = 0; i < Math.Min(labels.Count, values[series].Count); i++) {
                    double? v = values[series][i]; if (!v.HasValue) { inPath = false; continue; }
                    double x = 65 + i * 790.0 / Math.Max(1, labels.Count - 1), y = 30 + (max - v.Value) / (max - min) * 184;
                    path.Append((inPath ? " L " : " M ") + N(x) + " " + N(y)); inPath = true;
                    if (labels.Count <= 7) s.Append("<circle cx='" + N(x) + "' cy='" + N(y) + "' r='4' fill='" + colors[series % 2] + "'/>");
                }
                s.Append("<path d='" + path + "' fill='none' stroke='" + colors[series % 2] + "' stroke-width='2.8' stroke-linecap='round'/>");
                s.Append("<circle cx='" + (65 + series * 260) + "' cy='275' r='5' fill='" + colors[series % 2] + "'/><text x='" + (78 + series * 260) + "' y='279' font-size='13' fill='#263e48'>" + WebUtility.HtmlEncode(names[series]) + "</text>");
            }
            return s.Append("</svg>").ToString();
        }
        static string N(double n) { return n.ToString("0.##", CultureInfo.InvariantCulture); }
    }
    public sealed class SheetData
    {
        public string Name;
        public List<object[]> Rows = new List<object[]>();
        public SheetData(string name) { Name = name; }
    }
    public static class Xlsx
    {
        const string NS = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        public static void Save(string path, List<Report> reports, Report a, Report b)
        {
            Atomic.Write(path, tmp => {
                var sheets = Build(reports, a, b);
                using (var zip = new ZipArchive(File.Create(tmp), ZipArchiveMode.Create)) {
                    Write(zip, "[Content_Types].xml", w => {
                        w.WriteStartElement("Types", "http://schemas.openxmlformats.org/package/2006/content-types");
                        Element(w, "Default", "Extension", "rels", "ContentType", "application/vnd.openxmlformats-package.relationships+xml");
                        Element(w, "Default", "Extension", "xml", "ContentType", "application/xml");
                        Element(w, "Override", "PartName", "/xl/workbook.xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
                        Element(w, "Override", "PartName", "/xl/styles.xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
                        for (int i = 0; i < sheets.Count; i++) Element(w, "Override", "PartName", "/xl/worksheets/sheet" + (i + 1) + ".xml", "ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
                        w.WriteEndElement();
                    });
                    Write(zip, "_rels/.rels", w => { w.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships"); Relationship(w, "rId1", "officeDocument", "xl/workbook.xml"); w.WriteEndElement(); });
                    Write(zip, "xl/workbook.xml", w => {
                        w.WriteStartElement("workbook", NS); w.WriteAttributeString("xmlns", "r", null, "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
                        w.WriteStartElement("sheets", NS);
                        for (int i = 0; i < sheets.Count; i++) { w.WriteStartElement("sheet", NS); w.WriteAttributeString("name", sheets[i].Name); w.WriteAttributeString("sheetId", (i + 1).ToString()); w.WriteAttributeString("r", "id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships", "rId" + (i + 1)); w.WriteEndElement(); }
                        w.WriteEndElement(); w.WriteEndElement();
                    });
                    Write(zip, "xl/_rels/workbook.xml.rels", w => { w.WriteStartElement("Relationships", "http://schemas.openxmlformats.org/package/2006/relationships"); for (int i = 0; i < sheets.Count; i++) Relationship(w, "rId" + (i + 1), "worksheet", "worksheets/sheet" + (i + 1) + ".xml"); Relationship(w, "rId" + (sheets.Count + 1), "styles", "styles.xml"); w.WriteEndElement(); });
                    Write(zip, "xl/styles.xml", Styles);
                    for (int i = 0; i < sheets.Count; i++) { SheetData sheet = sheets[i]; Write(zip, "xl/worksheets/sheet" + (i + 1) + ".xml", w => Worksheet(w, sheet)); }
                }
            });
        }
        public static List<SheetData> Build(List<Report> reports, Report a, Report b)
        {
            var current = new SheetData("当前天气");
            current.Rows.Add(new object[] { "城市", "国家", "地区", "纬度", "经度", "城市时区", "UTC 偏移", "更新时间（接口原文）", "查询时间（本机含偏移）", "数据状态", "天气", "数据来源 / 接口地区 / adcode" }.Concat(Fields.Current.Select(m => (object)Fields.Label(m))).ToArray());
            foreach (var r in reports) current.Rows.Add(new object[] { r.City.Name, r.City.Country, r.City.Region + " / " + r.City.District, r.City.CoordinatesKnown ? (object)r.City.Latitude : null, r.City.CoordinatesKnown ? (object)r.City.Longitude : null, r.Timezone, (r.OffsetKnown ? Exporter.Offset(r.UtcOffsetSeconds) : "未提供，不推测"), r.Current.Time, r.RetrievedText, r.Freshness, Fmt.Weather(r.Current), r.Source + " / " + r.ApiCity + " " + r.ApiDistrict + " / " + r.City.Adcode }.Concat(Fields.Current.Select(m => (object)r.Current.Get(m.Key))).ToArray());
            var daily = new SheetData("7天预报");
            daily.Rows.Add(new object[] { "城市", "城市时区", "当地日期", "天气" }.Concat(Fields.Daily.Select(m => (object)Fields.Label(m))).Concat(new object[] { "日出（当地）", "日落（当地）", "数据状态" }).ToArray());
            foreach (var r in reports) foreach (var p in r.Daily) daily.Rows.Add(new object[] { r.City.Name, r.Timezone, p.Time, Fmt.Weather(p) }.Concat(Fields.Daily.Select(m => (object)p.Get(m.Key))).Concat(new object[] { p.Sunrise, p.Sunset, r.Freshness }).ToArray());
            var hourly = new SheetData("24小时预报");
            hourly.Rows.Add(new object[] { "城市", "城市时区", "当地时间", "UTC 时间", "天气" }.Concat(Fields.Hourly.Select(m => (object)Fields.Label(m))).Concat(new object[] { "数据状态" }).ToArray());
            foreach (var r in reports) foreach (var p in r.Hourly) hourly.Rows.Add(new object[] { r.City.Name, r.Timezone, p.Time, Fmt.UtcPoint(r, p), Fmt.Weather(p) }.Concat(Fields.Hourly.Select(m => (object)p.Get(m.Key))).Concat(new object[] { r.Freshness }).ToArray());
            var sheets = new List<SheetData> { current, daily, hourly };
            if (a != null && b != null) {
                var compare = new SheetData("双城市对比"); compare.Rows.Add(new object[] { "指标", a.City.Label, b.City.Label, "第二城市－第一城市" });
                compare.Rows.Add(new object[] { "更新时间（接口原文）", a.Current.Time + " / " + a.Timezone, b.Current.Time + " / " + b.Timezone, "时间可能不同" });
                compare.Rows.Add(new object[] { "数据状态", a.Freshness, b.Freshness, "" });
                compare.Rows.Add(new object[] { "天气", Fmt.Weather(a.Current), Fmt.Weather(b.Current), "" }); compare.Rows.Add(new object[] { "风向 / 风力", Fmt.Wind(a.Current), Fmt.Wind(b.Current), "不作数值差" });
                foreach (var m in Fields.Current.Where(m => m.Key != "weather_code" && m.Key != "is_day")) {
                    double? av = a.Current.Get(m.Key), bv = b.Current.Get(m.Key);
                    compare.Rows.Add(new object[] { Fields.Label(m), av, bv, m.Key == "wind_direction_10m" ? (object)"角度不作算术差" : (object)(av.HasValue && bv.HasValue ? bv - av : null) });
                }
                sheets.Add(compare);
                var aligned = new SheetData("UTC逐小时对比"); aligned.Rows.Add(new object[] { "UTC 时间", a.City.Label + " 温度 (°C)", b.City.Label + " 温度 (°C)", "温差（第二－第一） (°C)" });
                var aa = Charts.UtcSeries(a); var bb = Charts.UtcSeries(b);
                foreach (DateTime t in aa.Keys.Intersect(bb.Keys).OrderBy(x => x)) aligned.Rows.Add(new object[] { t.ToString("yyyy-MM-ddTHH:mm") + "Z", aa[t], bb[t], aa[t].HasValue && bb[t].HasValue ? bb[t] - aa[t] : null });
                sheets.Add(aligned);
            }
            var details = new SheetData("UAPI完整详情"); details.Rows.Add(new object[] { "城市", "模块 / 日期", "接口字段", "实际返回值", "数据来源" });
            foreach (var r in reports) foreach (var row in r.Details ?? new List<DetailRow>()) details.Rows.Add(new object[] { r.City.Label, row.Group, row.Name, row.Value, r.Source });
            sheets.Add(details);
            var notes = new SheetData("说明"); notes.Rows.Add(new object[] { "项目", "说明" });
            notes.Rows.Add(new object[] { "报告生成时间", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz") });
            notes.Rows.Add(new object[] { "来源与许可", Exporter.SourceNote });
            notes.Rows.Add(new object[] { "时间解释", "天气时间按城市当地时区；UTC 列供跨时区比较。查询时间为本机时间附偏移。" });
            notes.Rows.Add(new object[] { "当前天气", "UAPI 更新时间可能为相对时间，按接口原文保留。不同平台可能存在地区、站点、更新时间和统计口径差异。" });
            notes.Rows.Add(new object[] { "缺失值", "空白单元格代表接口未提供数据，不等于零。数值列为真实数值，可筛选计算。" });
            notes.Rows.Add(new object[] { "缓存", "历史缓存（非实时）须重新联网查询后才可用于当前天气判断。" });
            notes.Rows.Add(new object[] { "预报范围", "最多 7 个当地日期；最多 24 小时。缺失的预报或可选字段不会补造。" });
            notes.Rows.Add(new object[] { "指标解释", "保留 UAPI 字段口径；气压不擅自标为海平面/地表气压，能见度单位 km。风力等级不换算为风速，图标代码不当作 WMO 代码。" });
            sheets.Add(notes); return sheets;
        }
        static void Write(ZipArchive z, string name, Action<XmlWriter> fn) { using (var stream = z.CreateEntry(name).Open()) using (var w = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false })) { w.WriteStartDocument(true); fn(w); w.WriteEndDocument(); } }
        static void Element(XmlWriter w, string name, params string[] attrs) { w.WriteStartElement(name); for (int i = 0; i < attrs.Length; i += 2) w.WriteAttributeString(attrs[i], attrs[i + 1]); w.WriteEndElement(); }
        static void Relationship(XmlWriter w, string id, string type, string target) { Element(w, "Relationship", "Id", id, "Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/" + type, "Target", target); }
        static void Styles(XmlWriter w)
        {
            w.WriteStartElement("styleSheet", NS);
            w.WriteStartElement("fonts", NS); w.WriteAttributeString("count", "2");
            w.WriteStartElement("font", NS); Element(w, "sz", "val", "11"); Element(w, "color", "rgb", "FF203B46"); Element(w, "name", "val", "Microsoft YaHei"); w.WriteEndElement();
            w.WriteStartElement("font", NS); Element(w, "b"); Element(w, "sz", "val", "11"); Element(w, "color", "rgb", "FFFFFFFF"); Element(w, "name", "val", "Microsoft YaHei"); w.WriteEndElement(); w.WriteEndElement();
            w.WriteStartElement("fills", NS); w.WriteAttributeString("count", "3");
            w.WriteStartElement("fill", NS); Element(w, "patternFill", "patternType", "none"); w.WriteEndElement();
            w.WriteStartElement("fill", NS); Element(w, "patternFill", "patternType", "gray125"); w.WriteEndElement();
            w.WriteStartElement("fill", NS); w.WriteStartElement("patternFill", NS); w.WriteAttributeString("patternType", "solid"); Element(w, "fgColor", "rgb", "FF173E48"); Element(w, "bgColor", "indexed", "64"); w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
            w.WriteStartElement("borders", NS); w.WriteAttributeString("count", "1"); w.WriteStartElement("border", NS); Element(w, "left"); Element(w, "right"); Element(w, "top"); Element(w, "bottom"); Element(w, "diagonal"); w.WriteEndElement(); w.WriteEndElement();
            w.WriteStartElement("cellStyleXfs", NS); w.WriteAttributeString("count", "1"); Element(w, "xf", "numFmtId", "0", "fontId", "0", "fillId", "0", "borderId", "0"); w.WriteEndElement();
            w.WriteStartElement("cellXfs", NS); w.WriteAttributeString("count", "3");
            Element(w, "xf", "numFmtId", "0", "fontId", "0", "fillId", "0", "borderId", "0", "xfId", "0");
            w.WriteStartElement("xf", NS); w.WriteAttributeString("numFmtId", "0"); w.WriteAttributeString("fontId", "1"); w.WriteAttributeString("fillId", "2"); w.WriteAttributeString("borderId", "0"); w.WriteAttributeString("xfId", "0"); w.WriteAttributeString("applyFill", "1"); w.WriteAttributeString("applyFont", "1"); Element(w, "alignment", "vertical", "center", "wrapText", "1"); w.WriteEndElement();
            Element(w, "xf", "numFmtId", "0", "fontId", "0", "fillId", "0", "borderId", "0", "xfId", "0"); w.WriteEndElement();
            w.WriteStartElement("cellStyles", NS); w.WriteAttributeString("count", "1"); Element(w, "cellStyle", "name", "Normal", "xfId", "0", "builtinId", "0"); w.WriteEndElement(); w.WriteEndElement();
        }
        static void Worksheet(XmlWriter w, SheetData sheet)
        {
            int count = sheet.Rows.Max(r => r.Length);
            w.WriteStartElement("worksheet", NS); Element(w, "dimension", "ref", "A1:" + Col(count - 1) + sheet.Rows.Count);
            w.WriteStartElement("sheetViews", NS); w.WriteStartElement("sheetView", NS); w.WriteAttributeString("workbookViewId", "0"); Element(w, "pane", "ySplit", "1", "topLeftCell", "A2", "activePane", "bottomLeft", "state", "frozen"); w.WriteEndElement(); w.WriteEndElement();
            Element(w, "sheetFormatPr", "defaultRowHeight", "21");
            w.WriteStartElement("cols", NS); for (int j = 0; j < count; j++) Element(w, "col", "min", (j + 1).ToString(), "max", (j + 1).ToString(), "width", sheet.Name == "说明" && j == 1 ? "100" : j < 4 ? "24" : "22", "customWidth", "1"); w.WriteEndElement();
            w.WriteStartElement("sheetData", NS);
            for (int i = 0; i < sheet.Rows.Count; i++) {
                w.WriteStartElement("row", NS); w.WriteAttributeString("r", (i + 1).ToString()); if (i == 0) { w.WriteAttributeString("ht", "38"); w.WriteAttributeString("customHeight", "1"); }
                for (int j = 0; j < sheet.Rows[i].Length; j++) {
                    object v = sheet.Rows[i][j]; w.WriteStartElement("c", NS); w.WriteAttributeString("r", Col(j) + (i + 1)); w.WriteAttributeString("s", i == 0 ? "1" : "0");
                    if (v != null) {
                        bool number = v is double || v is float || v is decimal || v is int || v is long;
                        if (number) { w.WriteAttributeString("t", "n"); w.WriteElementString("v", NS, Convert.ToString(v, CultureInfo.InvariantCulture)); }
                        else { w.WriteAttributeString("t", "inlineStr"); w.WriteStartElement("is", NS); w.WriteStartElement("t", NS); w.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve"); w.WriteString(Convert.ToString(v, CultureInfo.InvariantCulture)); w.WriteEndElement(); w.WriteEndElement(); }
                    }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            w.WriteEndElement(); Element(w, "autoFilter", "ref", "A1:" + Col(count - 1) + sheet.Rows.Count);
            Element(w, "pageMargins", "left", "0.3", "right", "0.3", "top", "0.5", "bottom", "0.5", "header", "0.2", "footer", "0.2"); w.WriteEndElement();
        }
        static string Col(int n) { string result = ""; do { result = (char)('A' + n % 26) + result; n = n / 26 - 1; } while (n >= 0); return result; }
    }
}

