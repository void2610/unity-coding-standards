using Void2610.Unity.AssetLint.Model;

namespace Void2610.Unity.AssetLint.Rules
{
    /// <summary>
    /// 空でよいと示したフィールド ([CanBeNull]) を、どこでも空のまま残さない。使わない欄がインスペクターに出ていると、配線の漏れと見分けがつかない
    /// </summary>
    public sealed class UnusedOptionalFieldRule : ProjectRule
    {
        public override string Id => "VUA6036";

        public override IEnumerable<LintResult> Check(UnityProject project)
        {
            var isUsed = new Dictionary<(ScriptInfo Script, string Field), bool>();
            foreach (var component in project.AssetPaths.Select(project.Load).SelectMany(asset => asset.FindComponents()))
            {
                foreach (var field in component.Script?.OwnedOptionalFields ?? Enumerable.Empty<(ScriptInfo, string)>())
                    isUsed[field] = isUsed.GetValueOrDefault(field) || component.GetReference(field.Field) != null || component.GetFloat(field.Field + ".Array.size") > 0f;
            }
            foreach (var (script, field) in isUsed.Where(pair => !pair.Value).Select(pair => pair.Key))
                yield return Report(script.Path, script.LineOf(field), field, $"[CanBeNull] の '{field}' は、置いた所すべてで空です。使わないなら外してください");
        }
    }
}
