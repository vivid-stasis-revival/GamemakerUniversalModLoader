using System.Text.Json;
using UndertaleModLib;

namespace GamemakerUniversalModLoader;

// 对 data.Strings 做“子串”查找替换，补足 StringReplacer 只能整串精确匹配的空缺。
// 配置文件 findreplace.json 为一个数组，每项包含 Find 与 Replace 两个字段。
// 按 README 的“先字符串、后代码”约定，本修补器排在 StringReplacer 之后、CodePatcher 之前执行。
public class FindReplacer(UndertaleData data, string modDir)
{
    private readonly string _findReplacePath = Path.Combine(modDir, "findreplace.json");
    private readonly List<FindReplacePair> _pairs = [];

    public bool Exist()
    {
        return File.Exists(_findReplacePath);
    }

    public void Execute()
    {
        if (!Exist()) return;

        LoadPairs();
        if (_pairs.Count == 0)
        {
            ConsoleOutput.PrintWarning(
                "findreplace.json 中没有可用的替换规则。",
                "No usable replacement rules were found in findreplace.json.");
            return;
        }

        var changedCount = 0;
        foreach (var str in data.Strings)
        {
            if (str.Content is null) continue;

            var replaced = ApplyReplacements(str.Content);
            if (!string.Equals(replaced, str.Content, StringComparison.Ordinal))
            {
                str.Content = replaced;
                changedCount++;
            }
        }

        ConsoleOutput.PrintInfo(
            $"已对 {changedCount} 个字符串应用子串替换。",
            $"Applied substring replacement to {changedCount} strings.");
    }

    // 根据 _pairs 中的所有规则，对单个字符串内容做子串替换并返回结果。
    private string ApplyReplacements(string original)
    {
        var result = original;
        foreach (var pair in _pairs)
        {
            // 空 Find 直接跳过：string.Replace 以空串为 oldValue 会抛 ArgumentException。
            if (string.IsNullOrEmpty(pair.Find)) continue;

            // 链式替换：每条规则作用在上一条的结果上；Replace 默认按 ordinal 严格匹配大小写。
            result = result.Replace(pair.Find, pair.Replace);
        }

        return result;
    }

    // 读取 findreplace.json，把每一项解析为一条 Find/Replace 规则。
    private void LoadPairs()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(_findReplacePath));
        if (document.RootElement.ValueKind != JsonValueKind.Array) return;

        foreach (var element in document.RootElement.EnumerateArray())
        {
            _pairs.Add(new FindReplacePair
            {
                Find = ReadString(element, "Find"),
                Replace = ReadString(element, "Replace"),
            });
        }
    }

    private static string ReadString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
    }
}

public class FindReplacePair
{
    public string Find { get; set; } = string.Empty;
    public string Replace { get; set; } = string.Empty;
}
