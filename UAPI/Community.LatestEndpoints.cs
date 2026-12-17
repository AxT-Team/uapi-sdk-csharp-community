using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Rox.Runtimes;
using UAPI.IException;
using static UAPI.Interface;
using static UAPI.Type;

namespace UAPI
{
    public partial class Type
    {
        /// <summary>
        /// 通用 JSON 响应对象（保留基类 Headers / Error 字段与所有扩展属性）
        /// </summary>
        public class DynamicJsonResult : TypeInterface
        {
            /// <summary>
            /// 响应体中的所有 JSON 字段
            /// </summary>
            [JsonExtensionData]
            public IDictionary<string, JToken> Data { get; set; } = new Dictionary<string, JToken>();
        }
    }

    internal static class CommunityQueryHelper
    {
        internal static string BuildUrl(string relativePath, params (string Key, string Value)[] query)
        {
            var sb = new StringBuilder();
            sb.Append(_UAPI_Request_Url);
            sb.Append(relativePath.TrimStart('/'));
            var first = true;
            foreach (var (key, value) in query)
            {
                if (string.IsNullOrWhiteSpace(value))
                    continue;
                sb.Append(first ? '?' : '&');
                first = false;
                sb.Append(Uri.EscapeDataString(key));
                sb.Append('=');
                sb.Append(Uri.EscapeDataString(value));
            }
            return sb.ToString();
        }

        internal static async Task<DynamicJsonResult> GetJsonAsync(string url, string opName, string authentication = "")
        {
            var (result, statusCode) = await GetResult<DynamicJsonResult>(
                url, SendRequestType.GET, "", "application/json", authentication);
            var list = IsGetSuccessful(result, "", statusCode, new General.UAPIUnknowException(), opName);
            if (!list.IsRequestSuccessfully)
                LogLibraries.WriteLog.Error($"请求失败, 请重试!\n\t返回值: {list.StatusCode}\n\t错误信息: {list.FailedReason}");
            return list.FailedException != null ? throw list.FailedException : result;
        }

        internal static async Task<DynamicJsonResult> PostJsonAsync(string url, object payload, string opName, string authentication = "")
        {
            var (result, statusCode) = await GetResult<DynamicJsonResult>(
                url, SendRequestType.POST, JsonConvert.SerializeObject(payload), "application/json", authentication);
            var list = IsGetSuccessful(result, "", statusCode, new General.UAPIUnknowException(), opName);
            if (!list.IsRequestSuccessfully)
                LogLibraries.WriteLog.Error($"请求失败, 请重试!\n\t返回值: {list.StatusCode}\n\t错误信息: {list.FailedReason}");
            return list.FailedException != null ? throw list.FailedException : result;
        }
    }

    /// <summary>AI 与模型目录接口</summary>
    public partial class AI
    {
        /// <summary>获取 AI 模型列表 (GET /ai/models)</summary>
        public static Task<DynamicJsonResult> GetModels(string provider = "", string capability = "",
            string search = "", string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("ai/models",
                    ("provider", provider), ("capability", capability), ("search", search)),
                "AI.GetModels", Authentication);
    }

    /// <summary>代码执行接口</summary>
    public partial class Execution
    {
        /// <summary>在线沙箱执行代码 (POST /execution/run)</summary>
        public static Task<DynamicJsonResult> Run(string language, string code, string stdin = "",
            int? timeoutMs = null, string Authentication = "")
        {
            var payload = new Dictionary<string, object>
            {
                ["language"] = language,
                ["code"] = code
            };
            if (!string.IsNullOrEmpty(stdin)) payload["stdin"] = stdin;
            if (timeoutMs.HasValue) payload["timeout_ms"] = timeoutMs.Value;
            return CommunityQueryHelper.PostJsonAsync($"{_UAPI_Request_Url}execution/run", payload, "Execution.Run", Authentication);
        }
    }

    /// <summary>美食与食材接口</summary>
    public partial class Food
    {
        /// <summary>搜索食材列表 (GET /food/ingredient)</summary>
        public static Task<DynamicJsonResult> SearchIngredients(string keyword = "", int? page = null,
            int? pageSize = null, string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("food/ingredient",
                    ("keyword", keyword),
                    ("page", page?.ToString() ?? ""),
                    ("page_size", pageSize?.ToString() ?? "")),
                "Food.SearchIngredients", Authentication);

        /// <summary>获取食材详情 (GET /food/ingredient/detail)</summary>
        public static Task<DynamicJsonResult> GetIngredientDetail(string id = "", string name = "",
            string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("food/ingredient/detail", ("id", id), ("name", name)),
                "Food.GetIngredientDetail", Authentication);

        /// <summary>搜索菜谱列表 (GET /food/recipe)</summary>
        public static Task<DynamicJsonResult> SearchRecipes(string keyword = "", int? page = null,
            int? pageSize = null, string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("food/recipe",
                    ("keyword", keyword),
                    ("page", page?.ToString() ?? ""),
                    ("page_size", pageSize?.ToString() ?? "")),
                "Food.SearchRecipes", Authentication);

        /// <summary>获取菜谱详情 (GET /food/recipe/detail)</summary>
        public static Task<DynamicJsonResult> GetRecipeDetail(string id = "", string name = "",
            string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("food/recipe/detail", ("id", id), ("name", name)),
                "Food.GetRecipeDetail", Authentication);
    }

    /// <summary>词典接口</summary>
    public partial class Dictionary
    {
        /// <summary>词典查词 (GET /dictionary/lookup，支持 engine 参数)</summary>
        public static Task<DynamicJsonResult> Lookup(string word, string engine = "", string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("dictionary/lookup", ("word", word), ("engine", engine)),
                "Dictionary.Lookup", Authentication);

        /// <summary>词典自动补全联想 (GET /dictionary/suggest)</summary>
        public static Task<DynamicJsonResult> Suggest(string q, int? limit = null, string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("dictionary/suggest", ("q", q), ("limit", limit?.ToString() ?? "")),
                "Dictionary.Suggest", Authentication);

        /// <summary>获取词典发音音频 (GET /dictionary/audio)</summary>
        public static async Task<byte[]> GetAudio(string word, string accent = "", string Authentication = "")
        {
            var url = CommunityQueryHelper.BuildUrl("dictionary/audio", ("word", word), ("accent", accent));
            var (result, statusCode) = await GetResult<BodyResult<byte[]>>(
                url, SendRequestType.GET, "", "application/json", Authentication);
            var list = IsGetBytesSuccessful(result, "word", statusCode, new General.UAPIUnknowException(), "Dictionary.GetAudio");
            if (!list.IsRequestSuccessfully)
                LogLibraries.WriteLog.Error($"请求失败, 请重试!\n\t返回值: {list.StatusCode}\n\t错误信息: {list.FailedReason}");
            return list.FailedException != null ? throw list.FailedException : result.Result;
        }
    }

    public partial class Minecraft
    {
        /// <summary>查询 Minecraft 基岩版服务器状态 (GET /game/minecraft/bedrockstatus)</summary>
        public static Task<DynamicJsonResult> GetBedrockServerStatus(string server, string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("game/minecraft/bedrockstatus", ("server", server)),
                "Minecraft.GetBedrockServerStatus", Authentication);
    }

    public partial class Image
    {
        /// <summary>智能人像/主体抠图 (POST /image/matting)</summary>
        public static Task<DynamicJsonResult> Matting(object payload, string Authentication = "")
            => CommunityQueryHelper.PostJsonAsync($"{_UAPI_Request_Url}image/matting", payload, "Image.Matting", Authentication);
    }

    /// <summary>计费与余额接口</summary>
    public partial class Billing
    {
        /// <summary>查询当前 API Key 账户余额 (GET /billing/balance)</summary>
        public static Task<DynamicJsonResult> GetBalance(string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync($"{_UAPI_Request_Url}billing/balance", "Billing.GetBalance", Authentication);
    }

    /// <summary>服务状态接口</summary>
    public partial class Status
    {
        /// <summary>获取服务基础运行信息 (GET /status/info)</summary>
        public static Task<DynamicJsonResult> GetInfo(string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync($"{_UAPI_Request_Url}status/info", "Status.GetInfo", Authentication);

        /// <summary>获取服务总体状态概览 (GET /status/overview)</summary>
        public static Task<DynamicJsonResult> GetOverview(string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync($"{_UAPI_Request_Url}status/overview", "Status.GetOverview", Authentication);
    }

    public partial class Saying
    {
        /// <summary>获取多模式随机语录 (GET /saying/random)</summary>
        public static Task<DynamicJsonResult> GetRandom(string mode = "", string scene = "", string source = "",
            string category = "", string tag = "", string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("saying/random",
                    ("mode", mode), ("scene", scene), ("source", source), ("category", category), ("tag", tag)),
                "Saying.GetRandom", Authentication);

        /// <summary>获取每日语录 (GET /saying/daily)</summary>
        public static Task<DynamicJsonResult> GetDaily(string date = "", string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("saying/daily", ("date", date)), "Saying.GetDaily", Authentication);

        /// <summary>分页浏览语录库 (GET /saying/list)</summary>
        public static Task<DynamicJsonResult> List(string category = "", string tag = "", string source = "",
            int? page = null, int? pageSize = null, string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("saying/list",
                    ("category", category), ("tag", tag), ("source", source),
                    ("page", page?.ToString() ?? ""), ("page_size", pageSize?.ToString() ?? "")),
                "Saying.List", Authentication);

        /// <summary>按场景推荐语录 (GET /saying/recommend)</summary>
        public static Task<DynamicJsonResult> Recommend(string scene = "", string tag = "", int? limit = null,
            string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("saying/recommend",
                    ("scene", scene), ("tag", tag), ("limit", limit?.ToString() ?? "")),
                "Saying.Recommend", Authentication);

        /// <summary>按当前时刻推荐语录 (GET /saying/moment)</summary>
        public static Task<DynamicJsonResult> GetMoment(string timezone = "", string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("saying/moment", ("timezone", timezone)),
                "Saying.GetMoment", Authentication);

        /// <summary>根据文本匹配最契合语录 (POST /saying/match)</summary>
        public static Task<DynamicJsonResult> Match(string text, int? limit = null, string Authentication = "")
        {
            var payload = new Dictionary<string, object> { ["text"] = text };
            if (limit.HasValue) payload["limit"] = limit.Value;
            return CommunityQueryHelper.PostJsonAsync($"{_UAPI_Request_Url}saying/match", payload, "Saying.Match", Authentication);
        }
    }

    /// <summary>通用热榜查询（支持后端全部平台，包括 fanqie-finish / jjwxc-finish / nodeseek-hot / qidian-finish 等）</summary>
    public partial class Hotboard
    {
        /// <summary>按平台标识查询实时热榜或历史热榜 (GET /misc/hotboard)</summary>
        public static Task<DynamicJsonResult> GetHotboard(string type, string time = "", string keyword = "",
            string timeStart = "", string timeEnd = "", int? limit = null, string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("misc/hotboard",
                    ("type", type), ("time", time), ("keyword", keyword),
                    ("time_start", timeStart), ("time_end", timeEnd), ("limit", limit?.ToString() ?? "")),
                "Hotboard.GetHotboard", Authentication);
    }

    /// <summary>水印与 AIGC 标识接口</summary>
    public partial class Watermark
    {
        /// <summary>嵌入隐形水印 (POST /watermark/embed)</summary>
        public static Task<DynamicJsonResult> Embed(object payload, string Authentication = "")
            => CommunityQueryHelper.PostJsonAsync($"{_UAPI_Request_Url}watermark/embed", payload, "Watermark.Embed", Authentication);

        /// <summary>提取隐形水印 (POST /watermark/decode)</summary>
        public static Task<DynamicJsonResult> Decode(object payload, string Authentication = "")
            => CommunityQueryHelper.PostJsonAsync($"{_UAPI_Request_Url}watermark/decode", payload, "Watermark.Decode", Authentication);

        /// <summary>生成 AIGC 显式/隐式标识 (POST /watermark/label)</summary>
        public static Task<DynamicJsonResult> Label(object payload, string Authentication = "")
            => CommunityQueryHelper.PostJsonAsync($"{_UAPI_Request_Url}watermark/label", payload, "Watermark.Label", Authentication);

        /// <summary>生成内容制作者编码 (POST /watermark/producer-code)</summary>
        public static Task<DynamicJsonResult> GetProducerCode(object payload, string Authentication = "")
            => CommunityQueryHelper.PostJsonAsync($"{_UAPI_Request_Url}watermark/producer-code", payload, "Watermark.GetProducerCode", Authentication);
    }

    public partial class Misc
    {
        /// <summary>获取电影票房榜 (GET /misc/movie-box-office)</summary>
        public static Task<DynamicJsonResult> GetMovieBoxOffice(string type = "", string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("misc/movie-box-office", ("type", type)),
                "Misc.GetMovieBoxOffice", Authentication);

        /// <summary>获取电影评分榜 (GET /misc/movie-rating-rank)</summary>
        public static Task<DynamicJsonResult> GetMovieRatingRank(string type = "", string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("misc/movie-rating-rank", ("type", type)),
                "Misc.GetMovieRatingRank", Authentication);

        /// <summary>查询历史天气 (GET /misc/weather/history)</summary>
        public static Task<DynamicJsonResult> GetWeatherHistory(string city = "", string adcode = "",
            string date = "", string Authentication = "")
            => CommunityQueryHelper.GetJsonAsync(
                CommunityQueryHelper.BuildUrl("misc/weather/history",
                    ("city", city), ("adcode", adcode), ("date", date)),
                "Misc.GetWeatherHistory", Authentication);
    }
}
