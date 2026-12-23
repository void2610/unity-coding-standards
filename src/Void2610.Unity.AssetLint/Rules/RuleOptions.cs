namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 調べているファイルに対する、ルール 1 つ分の設定。プロジェクトの .editorconfig に「dotnet_code_quality.ID.名前 = 値, 値」と書く
    /// </summary>
    public sealed class RuleOptions
    {
        private readonly IReadOnlyDictionary<string, string> _values;
        private readonly string _prefix;

        public RuleOptions(string ruleId, IReadOnlyDictionary<string, string> values)
        {
            // Roslyn は名前の側だけを小文字にして持つ
            _prefix = $"dotnet_code_quality.{ruleId}.".ToLowerInvariant();
            _values = values;
        }

        /// <summary>カンマ区切りで並べた名前。書かれていなければ空</summary>
        public IReadOnlyList<string> GetNames(string optionName) => _values.TryGetValue(_prefix + optionName, out var names) ? names.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
    }
}
