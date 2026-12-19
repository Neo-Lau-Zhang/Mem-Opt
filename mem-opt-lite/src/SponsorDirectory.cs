// 爱发电公开赞助者名单读取：联网查询公开接口，并合并 exe 同目录的本地鸣谢名单。
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace MemOptLite
{
    internal sealed class SponsorFetchResult
    {
        public List<string> Names = new List<string>();
        public bool NetworkOk;
        public bool LocalFileFound;
        public int LocalCount;
        public string Error = "";
    }

    internal static class SponsorDirectory
    {
        public const string SponsorPage = "https://www.afdian.com/a/Neo_L_Z";
        public const string LocalListFileName = "鸣谢名单.txt";
        private const string Slug = "Neo_L_Z";
        // 公开主页解析失败时使用的页面 user_id；仅用于拼接爱发电公开接口地址。
        private const string FallbackUserId = "d3cbf984793911f18fb252540025c377";
        private const int TimeoutMs = 6500;

        public static SponsorFetchResult Fetch(string localFile)
        {
            SponsorFetchResult result = new SponsorFetchResult();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(localFile) && File.Exists(localFile))
            {
                result.LocalFileFound = true;
                try
                {
                    string[] lines = ReadAllLinesSmart(localFile);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = CleanName(lines[i]);
                        if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                        if (seen.Add(line))
                        {
                            result.Names.Add(line);
                            result.LocalCount++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    result.Error = ex.Message;
                }
            }

            try
            {
                // .NET Framework 4.x 默认可能没有启用 TLS 1.2。
                ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | (SecurityProtocolType)3072;
            }
            catch { }

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = 4 * 1024 * 1024;
                DateTime? createdMonth;
                string userId = ResolveUserId(serializer, out createdMonth);
                bool anyOk = false;
                bool pageHasMore = false;

                anyOk |= Collect(serializer,
                    "https://afdian.com/api/creator/get-top-sponsors?user_id=" + Uri.EscapeDataString(userId),
                    seen, result, out pageHasMore);
                anyOk |= Collect(serializer,
                    "https://afdian.com/api/creator/get-sponsors?user_id=" + Uri.EscapeDataString(userId) + "&type=new&page=1",
                    seen, result, out pageHasMore);

                // 感谢榜单按月公开：从账号创建月份读到现在，并支持分页。
                DateTime now = DateTime.Now;
                DateTime newest = new DateTime(now.Year, now.Month, 1);
                DateTime oldest = createdMonth.HasValue && createdMonth.Value <= newest
                    ? createdMonth.Value : newest.AddMonths(-11);
                int monthGuard = 0;
                for (DateTime month = newest; month >= oldest && monthGuard < 240; month = month.AddMonths(-1), monthGuard++)
                {
                    for (int page = 1; page <= 20; page++)
                    {
                        string url = "https://afdian.com/api/creator/get-thank-sponsors?user_id=" +
                                     Uri.EscapeDataString(userId) + "&year=" + month.Year +
                                     "&month=" + month.Month + "&page=" + page;
                        bool hasMore;
                        bool ok = Collect(serializer, url, seen, result, out hasMore);
                        anyOk |= ok;
                        if (!ok || !hasMore) break;
                    }
                }
                result.NetworkOk = anyOk;
                if (!anyOk) result.Error = "无法连接爱发电";
            }
            catch (Exception ex)
            {
                result.NetworkOk = false;
                result.Error = ex.Message;
            }
            return result;
        }

        private static string ResolveUserId(JavaScriptSerializer serializer, out DateTime? createdMonth)
        {
            createdMonth = null;
            try
            {
                string json = HttpGet("https://afdian.com/api/user/get-profile-by-slug?url_slug=" + Uri.EscapeDataString(Slug));
                Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(json);
                object dataObj;
                if (root != null && root.TryGetValue("data", out dataObj))
                {
                    Dictionary<string, object> data = dataObj as Dictionary<string, object>;
                    object userObj;
                    if (data != null && data.TryGetValue("user", out userObj))
                    {
                        Dictionary<string, object> user = userObj as Dictionary<string, object>;
                        object creatorObj;
                        if (user != null && user.TryGetValue("creator", out creatorObj))
                        {
                            Dictionary<string, object> creator = creatorObj as Dictionary<string, object>;
                            object tsObj;
                            if (creator != null && creator.TryGetValue("create_time", out tsObj))
                            {
                                try
                                {
                                    long ts = Convert.ToInt64(tsObj);
                                    DateTime t = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(ts).ToLocalTime();
                                    if (ts > 0 && t.Year >= 2000 && t.Year <= 2100)
                                        createdMonth = new DateTime(t.Year, t.Month, 1);
                                }
                                catch { }
                            }
                        }
                        string id = GetString(user, "user_id");
                        if (id.Length > 0) return id;
                    }
                }
            }
            catch { }
            return FallbackUserId;
        }

        private static bool Collect(JavaScriptSerializer serializer, string url, HashSet<string> seen, SponsorFetchResult result, out bool hasMore)
        {
            hasMore = false;
            try
            {
                string json = HttpGet(url);
                Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(json);
                if (root == null) return false;
                object ecObj;
                if (!root.TryGetValue("ec", out ecObj)) return false;
                int ec;
                try { ec = Convert.ToInt32(ecObj); } catch { return false; }
                if (ec != 200) return false;

                object dataObj;
                if (!root.TryGetValue("data", out dataObj)) return true;
                Dictionary<string, object> data = dataObj as Dictionary<string, object>;
                if (data == null) return true;
                object hasMoreObj;
                if (data.TryGetValue("has_more", out hasMoreObj))
                {
                    try { hasMore = Convert.ToInt32(hasMoreObj) != 0; } catch { hasMore = false; }
                }
                string[] listKeys = new string[] { "list", "sponsor_list", "sponsor_rank_list" };
                for (int k = 0; k < listKeys.Length; k++)
                {
                    object listObj;
                    if (!data.TryGetValue(listKeys[k], out listObj)) continue;
                    AddNamesFromList(listObj, seen, result);
                }
                return true;
            }
            catch (Exception ex)
            {
                if (string.IsNullOrEmpty(result.Error)) result.Error = ex.Message;
                return false;
            }
        }

        private static void AddNamesFromList(object listObj, HashSet<string> seen, SponsorFetchResult result)
        {
            IList list = listObj as IList;
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                Dictionary<string, object> item = list[i] as Dictionary<string, object>;
                if (item == null) continue;
                AddNameIfPresent(item, seen, result);
                object nestedObj;
                if (item.TryGetValue("user", out nestedObj))
                {
                    Dictionary<string, object> nested = nestedObj as Dictionary<string, object>;
                    if (nested != null) AddNameIfPresent(nested, seen, result);
                }
                if (item.TryGetValue("user_info", out nestedObj))
                {
                    Dictionary<string, object> nested = nestedObj as Dictionary<string, object>;
                    if (nested != null) AddNameIfPresent(nested, seen, result);
                }
            }
        }

        private static void AddNameIfPresent(Dictionary<string, object> dict, HashSet<string> seen, SponsorFetchResult result)
        {
            if (dict == null) return;
            string[] keys = new string[] { "name", "user_name", "nickname", "nick_name" };
            for (int i = 0; i < keys.Length; i++)
            {
                object v;
                if (!dict.TryGetValue(keys[i], out v)) continue;
                string name = CleanName(v as string);
                if (name.Length == 0) continue;
                if (seen.Add(name)) result.Names.Add(name);
                return;
            }
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return "";
            object v;
            if (dict.TryGetValue(key, out v)) return v as string ?? "";
            return "";
        }

        private static string HttpGet(string url)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120 Safari/537.36";
            request.Referer = SponsorPage;
            request.Accept = "application/json, text/plain, */*";
            request.Timeout = TimeoutMs;
            request.ReadWriteTimeout = TimeoutMs;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static string[] ReadAllLinesSmart(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string text;
            try
            {
                text = new UTF8Encoding(false, true).GetString(bytes);
            }
            catch
            {
                text = Encoding.Default.GetString(bytes);
            }
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        private static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            StringBuilder sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '\r' || c == '\n' || c == '\t') sb.Append(' ');
                else if (!char.IsControl(c)) sb.Append(c);
            }
            string value = sb.ToString().Trim();
            if (value.Length > 60) value = value.Substring(0, 60);
            return value;
        }
    }
}
