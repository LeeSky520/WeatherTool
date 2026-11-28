using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace WeatherTool
{
    public sealed class Metric
    {
        public string Key, Name, Unit;
        public Metric(string key, string name, string unit) { Key = key; Name = name; Unit = unit; }
    }
    public static class Fields
    {
        public static readonly Metric[] Current = {
            new Metric("temperature_2m", "温度", "°C"), new Metric("apparent_temperature", "体感温度", "°C"),
            new Metric("relative_humidity_2m", "相对湿度", "%"), new Metric("precipitation", "降水量（接口口径）", "mm"),
            new Metric("cloud_cover", "云量", "%"), new Metric("pressure", "气压（接口未细分口径）", "hPa"),
            new Metric("visibility", "能见度", "km"), new Metric("uv_index", "紫外线指数", ""),
            new Metric("wind_speed_10m", "风速（如接口提供）", "km/h"), new Metric("aqi", "空气质量指数", ""),
            new Metric("aqi_level", "AQI 等级", ""), new Metric("pm25", "PM2.5", "μg/m³"),
            new Metric("pm10", "PM10", "μg/m³"), new Metric("o3", "臭氧 O3", "μg/m³"),
            new Metric("no2", "二氧化氮 NO2", "μg/m³"), new Metric("so2", "二氧化硫 SO2", "μg/m³"), new Metric("co", "一氧化碳 CO", "mg/m³")
        };
        public static readonly Metric[] Daily = {
            new Metric("temperature_2m_max", "最高温度", "°C"), new Metric("temperature_2m_min", "最低温度", "°C"),
            new Metric("wind_speed_day", "白天风速", "km/h"), new Metric("relative_humidity_2m", "相对湿度", "%"),
            new Metric("precipitation_sum", "降水量", "mm"), new Metric("visibility", "能见度", "km"), new Metric("uv_index_max", "紫外线指数", "")
        };
        public static readonly Metric[] Hourly = {
            new Metric("temperature_2m", "温度", "°C"), new Metric("apparent_temperature", "体感温度", "°C"),
            new Metric("relative_humidity_2m", "相对湿度", "%"), new Metric("precipitation_probability", "降水概率", "%"),
            new Metric("precipitation", "降水量", "mm"), new Metric("visibility", "能见度", "km"),
            new Metric("wind_speed_10m", "风速", "km/h"), new Metric("uv_index", "紫外线指数", "")
        };
        public static string Label(Metric m) { return m.Name + (m.Unit.Length == 0 ? "" : " (" + m.Unit + ")"); }
    }
    public sealed class City
    {
        public string Id { get; set; }
        public string Adcode { get; set; }
        public bool CoordinatesKnown { get; set; }
        public string Name { get; set; }
        public string Country { get; set; }
        public string CountryCode { get; set; }
        public string Region { get; set; }
        public string District { get; set; }
        public string Timezone { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public long Population { get; set; }
        public City() { Adcode = ""; Id = Name = Country = CountryCode = Region = District = Timezone = ""; }
        public string Label { get { return Name + " · " + string.Join(" / ", new[] { Country, Region, District }.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()); } }
        public override string ToString() { return Label; }
    }
    public sealed class Point
    {
        public string Time { get; set; }
        public string UtcTime { get; set; }
        public string WeatherText { get; set; }
        public Dictionary<string, string> Texts { get; set; }
        public string Sunrise { get; set; }
        public string Sunset { get; set; }
        public Dictionary<string, double?> Values { get; set; }
        public Point() { UtcTime = WeatherText = ""; Texts = new Dictionary<string, string>(); Time = Sunrise = Sunset = ""; Values = new Dictionary<string, double?>(); }
        public Point(string time) : this() { Time = time; }
        public string Text(string key) { string v; return Texts != null && Texts.TryGetValue(key, out v) ? v : ""; }
        public double? Get(string key) { double? v; return Values.TryGetValue(key, out v) ? v : null; }
    }
    public sealed class Report
    {
        public string Source { get; set; }
        public bool OffsetKnown { get; set; }
        public List<DetailRow> Details { get; set; }
        public string ApiCity { get; set; }
        public string ApiDistrict { get; set; }
        public string Notice { get; set; }
        public City City { get; set; }
        public string Timezone { get; set; }
        public int UtcOffsetSeconds { get; set; }
        public DateTime RetrievedUtc { get; set; }
        public Point Current { get; set; }
        public List<Point> Daily { get; set; }
        public List<Point> Hourly { get; set; }
        public bool Cached { get; set; }
        public int CurrentInterval { get; set; }
        public Report() { Source = "Open-Meteo（旧版缓存）"; ApiCity = ApiDistrict = Notice = ""; Details = new List<DetailRow>(); City = new City(); Timezone = ""; Current = new Point(); Daily = new List<Point>(); Hourly = new List<Point>(); }
        public string Freshness { get { return Cached ? "历史缓存（非实时）" : "本次联网查询"; } }
        public string RetrievedText { get { return RetrievedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz"); } }
    }
    public sealed class CityEntry
    {
        public City City { get; set; }
        public Report Report { get; set; }
        public string Error { get; set; }
        public bool Checked { get; set; }
        public CityEntry() { City = new City(); Error = ""; }
    }
    public sealed class DetailRow
    {
        public string Group { get; set; } public string Name { get; set; } public string Value { get; set; }
        public DetailRow() { Group = Name = Value = ""; }
        public DetailRow(string group, string name, string value) { Group = group; Name = name; Value = value; }
    }
    public static class Fmt
    {
        public static string Num(double? value) { return value.HasValue ? value.Value.ToString("0.##", CultureInfo.InvariantCulture) : "—"; }
        public static string Value(double? value, string unit) { return Num(value) + (value.HasValue && unit.Length > 0 ? " " + unit : ""); }
        public static string Weather(Point p) { return !string.IsNullOrEmpty(p.WeatherText) ? p.WeatherText : Weather(p.Get("weather_code")); }
        public static string Wind(Point p) { return !string.IsNullOrEmpty(p.Text("wind_direction")) ? p.Text("wind_direction") + " " + p.Text("wind_power") : Direction(p.Get("wind_direction_10m")); }
        public static string UtcPoint(Report r, Point p) { return p.UtcTime ?? ""; }
        public static string Coordinates(City c) { return c.CoordinatesKnown ? c.Latitude.ToString("0.00000", CultureInfo.InvariantCulture) + ", " + c.Longitude.ToString("0.00000", CultureInfo.InvariantCulture) : "未提供"; }
        public static string Weather(double? code)
        {
            if (!code.HasValue) return "暂无数据";
            switch ((int)code.Value) {
                case 0: return "晴"; case 1: return "大部晴朗"; case 2: return "局部多云"; case 3: return "阴";
                case 45: return "雾"; case 48: return "雾凇"; case 51: return "轻毛毛雨"; case 53: return "中毛毛雨"; case 55: return "强毛毛雨";
                case 56: case 57: return "冻毛毛雨"; case 61: return "小雨"; case 63: return "中雨"; case 65: return "大雨";
                case 66: case 67: return "冻雨"; case 71: return "小雪"; case 73: return "中雪"; case 75: return "大雪"; case 77: return "雪粒";
                case 80: return "小阵雨"; case 81: return "中阵雨"; case 82: return "强阵雨"; case 85: return "小阵雪"; case 86: return "强阵雪";
                case 95: return "雷雨"; case 96: case 99: return "雷雨伴冰雹"; default: return "未知天气 (" + Num(code) + ")";
            }
        }
        public static string Direction(double? angle)
        {
            if (!angle.HasValue) return "—";
            string[] names = { "北", "东北", "东", "东南", "南", "西南", "西", "西北" };
            return names[((int)Math.Round(((angle.Value % 360 + 360) % 360) / 45)) % 8] + "风 / " + Num(angle) + "°";
        }
        public static string DateLabel(string s) { DateTime d; return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d.ToString("MM-dd HH:mm") : s; }
        public static DateTime ParseLocal(string s) { return DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.None); }
        public static string Advice(Report r)
        {
            var bits = new List<string>(); var t = r.Current.Get("apparent_temperature");
            if (t.HasValue && t < 5) bits.Add("体感偏冷，注意保暖"); else if (t.HasValue && t > 32) bits.Add("体感偏热，注意补水防暑");
            Point d = r.Daily.FirstOrDefault();
            if (d != null) { if (d.Get("precipitation_probability_max") >= 50) bits.Add("今日降水概率较高，建议带伞"); if (d.Get("uv_index_max") >= 6) bits.Add("紫外线较强，注意防晒"); }
            if (r.Current.Get("wind_speed_10m") >= 35) bits.Add("风速较高，注意户外安全");
            return bits.Count > 0 ? string.Join("；", bits) : "请结合当地官方预警安排出行。";
        }
    }
}

