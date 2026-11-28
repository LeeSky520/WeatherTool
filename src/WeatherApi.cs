using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace WeatherTool
{
    public sealed class WeatherApi : IDisposable
    {
        readonly HttpClient client;
        public WeatherApi()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            client = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.None, AllowAutoRedirect = false });
            client.Timeout = TimeSpan.FromSeconds(45);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("WeatherTool/1.0 (+desktop-personal-use)" );
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Encoding", "identity");
        }
        public async Task<string> GetJson(string url, CancellationToken token)
        {
            var uri = new Uri(url);
            if (uri.Scheme != "https" || uri.Host != "uapis.cn") throw new InvalidOperationException("请求目标不是已授权的 UAPI 服务。");
            string key = ApiKeyStore.Load();
            if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("尚未配置 UAPI Key，请点击右上角「API 设置」。");
            for (int attempt = 0; ; attempt++) {
                try {
                    using (var request = new HttpRequestMessage(HttpMethod.Get, uri)) {
                        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
                        using (var response = await client.SendAsync(request, token).ConfigureAwait(false)) {
                            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                            int status = (int)response.StatusCode;
                            if (status >= 500 && attempt < 2) { await Task.Delay(1200 * (attempt + 1), token).ConfigureAwait(false); continue; }
                            if (!response.IsSuccessStatusCode) {
                                if (status == 401 || status == 403) throw new InvalidOperationException("UAPI 认证失败或权限不足，请检查 API Key 和账户额度。");
                                if (status == 429) throw new InvalidOperationException("UAPI 请求限额或频率限制，请稍后重试并检查账户额度。");
                                string reason = ""; try { reason = Json.Str(Json.Object(body), "message"); } catch { }
                                if (reason.Contains(key)) reason = "";
                                throw new InvalidOperationException("UAPI 返回 HTTP " + status + "。" + reason);
                            }
                            if (string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith("{")) throw new InvalidOperationException("UAPI 返回了非 JSON 数据，请检查网络代理或稍后重试。");
                            return body;
                        }
                    }
                } catch (HttpRequestException) {
                    if (attempt < 2) { System.Threading.Thread.Sleep(800 * (attempt + 1)); continue; }
                    throw new InvalidOperationException("无法连接 UAPI，请检查网络、代理或防火墙后重试。");
                } catch (TaskCanceledException) {
                    token.ThrowIfCancellationRequested(); if (attempt < 2) continue;
                    throw new InvalidOperationException("UAPI 连接超时，请稍后重试。");
                }
            }
        }
        public static string NormalizeSearchName(string name, string countryCode)
        {
            name = (name ?? "").Trim();
            // Only correct this explicit Japanese typo when Japan is selected.
            // Chinese locations such as 大板 must retain their own name outside JP.
            if (string.Equals((countryCode ?? "").Trim(), "JP", StringComparison.OrdinalIgnoreCase)) {
                if (name == "大板") return "大阪";
                if (name == "大板市") return "大阪市";
            }
            return name;
        }
        public async Task<List<City>> Search(string name, string countryCode, CancellationToken token)
        {
            countryCode = (countryCode ?? "").Trim().ToUpperInvariant();
            name = NormalizeSearchName(name, countryCode); if (name.Length < 2) throw new InvalidOperationException("请输入至少两个字符的城市名或行政区名称。");
            string url = "https://uapis.cn/api/v1/misc/district?keywords=" + Uri.EscapeDataString(name) + "&limit=20";
            if (!string.IsNullOrEmpty(countryCode)) url += "&country=" + Uri.EscapeDataString(countryCode);
            var root = Json.Object(await GetJson(url, token).ConfigureAwait(false)); var list = new List<City>();
            foreach (object item in Json.Array(root, "results")) {
                var g = item as Dictionary<string, object>; if (g == null) continue;
                var center = Json.Child(g, "center"); double? lat = Json.Number(center, "lat"), lon = Json.Number(center, "lng");
                string adcode = Json.Str(g, "adcode"), cc = Json.Str(g, "country_code"), level = Json.Str(g, "level");
                // Street results share a district adcode; suppress them so labels cannot imply street-level weather.
                if (level == "street") continue;
                string cityName = Json.Str(g, "name");
                list.Add(new City { Id = "uapi:" + cc + ":" + (adcode.Length > 0 ? adcode : cityName + ":" + Json.Str(g,"province")),
                    Adcode = adcode, Name = cityName, Country = Json.Str(g,"country"), CountryCode = cc, Region = Json.Str(g,"province"), District = Json.Str(g,"district"),
                    Timezone = cc == "CN" ? "Asia/Shanghai" : Json.Str(g,"timezone"), CoordinatesKnown = lat.HasValue && lon.HasValue,
                    Latitude = lat ?? 0, Longitude = lon ?? 0, Population = (long)(Json.Number(g,"population") ?? 0) });
            }
            return list.GroupBy(c => c.Id).Select(g => g.First()).OrderByDescending(c => c.Population).ToList();
        }
        public async Task<Report> Forecast(City city, CancellationToken token)
        {
            // Migrate an old GeoNames city by verifying its country/region, rather than silently querying its name.
            if (city.CountryCode == "CN" && string.IsNullOrEmpty(city.Adcode)) {
                var candidates = await Search(city.Name, "CN", token).ConfigureAwait(false);
                string normalizedRegion = NormalizeName(city.Region);
                var match = candidates.Where(c => NormalizeName(c.Name) == NormalizeName(city.Name) &&
                    (normalizedRegion.Length == 0 || NormalizeName(c.Region) == normalizedRegion)).ToList();
                if (match.Count != 1) throw new InvalidOperationException("旧城市无法唯一匹配 UAPI 行政区，请重新检索并添加该城市。");
                city.Adcode = match[0].Adcode; city.CoordinatesKnown = match[0].CoordinatesKnown; city.Latitude = match[0].Latitude; city.Longitude = match[0].Longitude;
            }
            string location = !string.IsNullOrEmpty(city.Adcode) ? "adcode=" + Uri.EscapeDataString(city.Adcode) : "city=" + Uri.EscapeDataString(city.Name);
            string url = "https://uapis.cn/api/v1/misc/weather?" + location + "&extended=true&forecast=true&hourly=true&minutely=true&indices=true&lang=zh";
            return Parse(city, await GetJson(url, token).ConfigureAwait(false), DateTime.UtcNow);
        }
        static string NormalizeName(string n) { return (n ?? "").Replace("省", "").Replace("市", "").Trim(); }
        public static Report Parse(City city, string json, DateTime retrievedUtc)
        {
            var root = Json.Object(json);
            if (!Json.Number(root,"temperature").HasValue || string.IsNullOrEmpty(Json.Str(root,"city"))) throw new InvalidOperationException("UAPI 未返回有效的城市温度数据。");
            string returnedCode = Json.Str(root,"adcode");
            if (!string.IsNullOrEmpty(city.Adcode) && returnedCode != city.Adcode) throw new InvalidOperationException("UAPI 返回的行政区编码与所选城市不匹配，已拒绝显示该数据。");
            bool cn = city.CountryCode == "CN";
            var r = new Report { City = city, Source = "UAPI", Timezone = cn ? "Asia/Shanghai" : (string.IsNullOrEmpty(city.Timezone) ? "接口未提供时区" : city.Timezone),
                OffsetKnown = cn, UtcOffsetSeconds = cn ? 28800 : 0, RetrievedUtc = DateTime.SpecifyKind(retrievedUtc, DateTimeKind.Utc),
                ApiCity = Json.Str(root,"city"), ApiDistrict = Json.Str(root,"district"),
                Notice = "更新时间为接口原文；不把查询时刻当作观测时刻。不保证与中央气象台同站点、同时间、同统计口径。" };
            r.Current.Time = Json.Str(root,"report_time"); if (r.Current.Time.Length == 0) r.Current.Time = "接口未提供更新时间";
            Fill(r.Current, root, new[] {"temperature_2m:temperature", "apparent_temperature:feels_like", "relative_humidity_2m:humidity", "precipitation:precipitation", "cloud_cover:cloud", "pressure:pressure", "visibility:visibility", "uv_index:uv", "wind_speed_10m:wind_speed", "aqi:aqi", "aqi_level:aqi_level"});
            r.Current.WeatherText = Json.Str(root,"weather");
            foreach (var key in new[] {"wind_direction","wind_power","weather_icon","aqi_category","aqi_primary"}) r.Current.Texts[key] = Json.Str(root,key);
            foreach (var key in new[] {"pm25","pm10","o3","no2","so2","co"}) r.Current.Values[key] = Json.Number(Json.Child(root,"air_pollutants"),key);
            foreach (object item in Json.Array(root,"forecast").Take(7)) {
                var g = item as Dictionary<string,object>; if (g == null || Json.Str(g,"date").Length == 0) continue;
                var p = new Point { Time = Json.Str(g,"date"), Sunrise = Json.Str(g,"sunrise"), Sunset = Json.Str(g,"sunset"), WeatherText = Json.Str(g,"weather_day") + " / 夜间 " + Json.Str(g,"weather_night") };
                Fill(p,g,new[] {"temperature_2m_max:temp_max","temperature_2m_min:temp_min","wind_speed_day:wind_speed_day","relative_humidity_2m:humidity","precipitation_sum:precip","visibility:visibility","uv_index_max:uv_index"});
                foreach (var key in new[] {"wind_dir_day","wind_dir_night","wind_scale_day","wind_scale_night","weather_day","weather_night"}) p.Texts[key] = Json.Str(g,key);
                r.Daily.Add(p);
                foreach (var kv in g) r.Details.Add(new DetailRow("逐日预报 " + p.Time, kv.Key, Render(kv.Value)));
            }
            foreach (object item in Json.Array(root,"hourly_forecast").Take(24)) {
                var g = item as Dictionary<string,object>; if (g == null) continue; string raw = Json.Str(g,"time");
                var p = new Point { WeatherText = Json.Str(g,"weather"), Time = raw };
                DateTimeOffset zoned; DateTime naive;
                if (System.Text.RegularExpressions.Regex.IsMatch(raw,@"(Z|[+-]\d{2}:?\d{2})$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) {
                    string fixedTime = System.Text.RegularExpressions.Regex.Replace(raw,@"([+-]\d{2})(\d{2})$", "$1:$2");
                    if (DateTimeOffset.TryParse(fixedTime,CultureInfo.InvariantCulture,DateTimeStyles.None,out zoned)) {
                        p.Time = zoned.DateTime.ToString("yyyy-MM-ddTHH:mm:ss"); p.UtcTime = zoned.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss") + "Z";
                        if (!r.OffsetKnown) { r.OffsetKnown = true; r.UtcOffsetSeconds = (int)zoned.Offset.TotalSeconds; }
                    }
                } else if (DateTime.TryParse(raw,CultureInfo.InvariantCulture,DateTimeStyles.None,out naive)) {
                    p.Time = naive.ToString("yyyy-MM-ddTHH:mm:ss");
                    if (cn) p.UtcTime = naive.AddHours(-8).ToString("yyyy-MM-ddTHH:mm:ss") + "Z";
                }
                Fill(p,g,new[] {"temperature_2m:temperature","apparent_temperature:feels_like","relative_humidity_2m:humidity","precipitation_probability:pop","precipitation:precip","visibility:visibility","wind_speed_10m:wind_speed","uv_index:uv_index"});
                p.Texts["wind_direction"] = Json.Str(g,"wind_direction"); p.Texts["wind_power"] = Json.Str(g,"wind_scale"); r.Hourly.Add(p);
                foreach (var kv in g) r.Details.Add(new DetailRow("逐小时 " + raw, kv.Key, Render(kv.Value)));
            }
            foreach (var kv in root.Where(kv => kv.Key != "forecast" && kv.Key != "hourly_forecast")) Flatten(r.Details,"UAPI 附加详情",kv.Key,kv.Value);
            return r;
        }
        static void Fill(Point p, Dictionary<string,object> obj, string[] mapping)
        { foreach (string entry in mapping) { var pair = entry.Split(':'); p.Values[pair[0]] = Json.Number(obj,pair[1]); } }
        static string Render(object o) { return o == null ? "—" : o is string ? (string)o : Convert.ToString(o,CultureInfo.InvariantCulture); }
        static void Flatten(List<DetailRow> rows, string group, string name, object value)
        {
            var obj = value as Dictionary<string,object>;
            if (obj != null) { foreach (var kv in obj) Flatten(rows,group,name + "." + kv.Key,kv.Value); return; }
            var array = value as IEnumerable;
            if (array != null && !(value is string)) { int i=0; foreach (var item in array) Flatten(rows,group,name + "[" + (i++) + "]",item); if (i==0) rows.Add(new DetailRow(group,name,"接口未提供项目")); return; }
            rows.Add(new DetailRow(group,name,Render(value)));
        }
        public void Dispose() { client.Dispose(); }
    }
    public static class Json
    {
        public static JavaScriptSerializer Serializer() { return new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024, RecursionLimit = 80 }; }
        public static Dictionary<string, object> Object(string text) { return Serializer().Deserialize<Dictionary<string, object>>(text); }
        public static Dictionary<string, object> Child(Dictionary<string, object> obj, string key) { object v; return obj.TryGetValue(key, out v) ? v as Dictionary<string, object> ?? new Dictionary<string, object>() : new Dictionary<string, object>(); }
        public static string Str(Dictionary<string, object> obj, string key) { object v; return obj.TryGetValue(key, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : ""; }
        public static double? Number(Dictionary<string, object> obj, string key) { object v; if (!obj.TryGetValue(key, out v) || v == null) return null; double n; return double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out n) && !double.IsNaN(n) && !double.IsInfinity(n) ? (double?)n : null; }
        public static object[] Array(Dictionary<string, object> obj, string key) { object v; if (!obj.TryGetValue(key, out v) || v == null) return new object[0]; var list = v as IEnumerable; return list == null ? new object[0] : list.Cast<object>().ToArray(); }
        public static double? AtNumber(Dictionary<string, object> obj, string key, int i) { var a = Array(obj, key); if (i >= a.Length || a[i] == null) return null; double n; return double.TryParse(Convert.ToString(a[i], CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out n) ? (double?)n : null; }
        public static string AtText(Dictionary<string, object> obj, string key, int i) { var a = Array(obj, key); return i < a.Length && a[i] != null ? Convert.ToString(a[i], CultureInfo.InvariantCulture) : ""; }
    }
    public static class Store
    {
        public static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WeatherTool"); } }
        public static List<CityEntry> Load()
        {
            try {
                string path = Path.Combine(Folder, "state.json"); if (!File.Exists(path)) return new List<CityEntry>();
                var entries = Json.Serializer().Deserialize<List<CityEntry>>(File.ReadAllText(path, Encoding.UTF8)) ?? new List<CityEntry>();
                entries = entries.Where(e => e != null && e.City != null && !string.IsNullOrEmpty(e.City.Name) && e.City.Latitude >= -90 && e.City.Latitude <= 90 && e.City.Longitude >= -180 && e.City.Longitude <= 180).Take(100).ToList();
                foreach (var e in entries) { if (e.Report != null && (e.Report.Current == null || e.Report.Hourly == null || e.Report.Daily == null)) e.Report = null; if (e.Report != null && e.Report.Source != "UAPI") { e.Report = null; e.Error = "已切换 UAPI，请重新查询（旧数据不会混用）"; } if (e.Report != null) e.Report.Cached = true; }
                return entries;
            } catch { return new List<CityEntry>(); }
        }
        public static void Save(List<CityEntry> entries)
        {
            Directory.CreateDirectory(Folder);
            Atomic.Write(Path.Combine(Folder, "state.json"), p => File.WriteAllText(p, Json.Serializer().Serialize(entries), new UTF8Encoding(false)));
        }
    }
    public static class Atomic
    {
        public static void Write(string path, Action<string> writer)
        {
            path = Path.GetFullPath(path); string temp = Path.Combine(Path.GetDirectoryName(path), ".weathertool-" + Guid.NewGuid().ToString("N") + ".tmp");
            try { writer(temp); if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path); }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}



