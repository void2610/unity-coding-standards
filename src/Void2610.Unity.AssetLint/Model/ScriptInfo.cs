using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Void2610.Unity.AssetLint.Model
{
    /// <summary>
    /// 部品のスクリプト。継承元がプロジェクトの中にあれば、そこまで合わせて答える
    /// </summary>
    public sealed class ScriptInfo
    {
        // プロジェクトの外にある、部品の基底。WindowBase は arinn のもの
        private static readonly string[] ComponentBases = { "MonoBehaviour", "UIBehaviour", "WindowBase" };

        /// <summary>プロジェクトの根からのパス</summary>
        public string Path { get; }

        /// <summary>[SerializeField] の付いたフィールドの名前</summary>
        public IEnumerable<string> SerializedFields => Hierarchy.SelectMany(script => script._serializedFields);

        /// <summary>そのうち、[CanBeNull] で空でよいと示しているもの</summary>
        public IEnumerable<string> OptionalFields => Hierarchy.SelectMany(script => script._optionalFields);

        /// <summary>Instantiate で複製しているフィールドの名前</summary>
        public IEnumerable<string> InstantiatedFields => Hierarchy.SelectMany(script => script._instantiatedFields);

        /// <summary>SetActive で出し入れしているフィールドの名前</summary>
        public IEnumerable<string> ToggledFields => Hierarchy.SelectMany(script => script._toggledFields);

        /// <summary>出し入れするためのメソッドを公開しているか。中身を渡すだけの Show は、出ている部品の中身を差し替えるもので、Hide と組になっていなければ数えない</summary>
        public bool IsShownAndHidden => Hierarchy.Any(script => script._isShownAndHidden);

        /// <summary>GameObject に付けられる部品か。抽象クラスは、継承したものを付ける</summary>
        public bool IsAttachable => !_isAbstract && IsKindOf(ComponentBases);

        /// <summary>[CanBeNull] のフィールドと、それを宣言しているスクリプト</summary>
        internal IEnumerable<(ScriptInfo Script, string Field)> OwnedOptionalFields => Hierarchy.SelectMany(script => script._optionalFields.Select(name => (script, name)));

        private IEnumerable<ScriptInfo> Hierarchy => _baseTypeNames.Select(_project.FindScript).OfType<ScriptInfo>().SelectMany(script => script.Hierarchy).Prepend(this);

        private readonly UnityProject _project;
        private readonly bool _isAbstract;
        private readonly Dictionary<string, int> _fieldLines;
        private readonly HashSet<string> _baseTypeNames;
        private readonly Lazy<HashSet<string>> _kinds;
        private readonly bool _isShownAndHidden;
        private readonly HashSet<string> _usedNames;
        private readonly List<string> _serializedFields;
        private readonly List<string> _optionalFields;
        private readonly List<string> _instantiatedFields;
        private readonly List<string> _toggledFields;

        internal ScriptInfo(string path, string text, UnityProject project)
        {
            Path = path;
            _project = project;
            // Unity の部品は、クラス名とファイル名が同じ
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            var classes = CSharpSyntaxTree.ParseText(text).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().Where(type => type.Identifier.Text == name).ToList();
            _isAbstract = classes.Exists(type => type.Modifiers.Any(SyntaxKind.AbstractKeyword));
            _baseTypeNames = classes.SelectMany(type => type.BaseList?.Types ?? default).Select(type => NameOf(type.Type)).ToHashSet();
            _kinds = new Lazy<HashSet<string>>(() => Hierarchy.SelectMany(script => script._baseTypeNames).ToHashSet());
            _isShownAndHidden = classes.SelectMany(type => type.Members).OfType<MethodDeclarationSyntax>().Where(method => method.Modifiers.Any(SyntaxKind.PublicKeyword)).Any(ChangesVisibility);
            _usedNames = classes.SelectMany(type => type.DescendantNodes()).OfType<IdentifierNameSyntax>().Select(name => name.Identifier.Text).ToHashSet();
            var fields = classes.SelectMany(type => type.Members).OfType<FieldDeclarationSyntax>().Where(field => HasAttribute(field, "SerializeField")).ToList();
            _fieldLines = fields.SelectMany(field => field.Declaration.Variables).GroupBy(variable => variable.Identifier.Text).ToDictionary(group => group.Key, group => group.First().GetLocation().GetLineSpan().StartLinePosition.Line + 1);
            _serializedFields = GetNames(fields);
            _optionalFields = GetNames(fields.Where(field => HasAttribute(field, "CanBeNull")));
            var calls = classes.SelectMany(type => type.DescendantNodes()).OfType<InvocationExpressionSyntax>().ToList();
            _instantiatedFields = FindFields(calls.Where(call => GetMethodName(call) == "Instantiate").Select(call => call.ArgumentList.Arguments.FirstOrDefault()?.Expression));
            _toggledFields = FindFields(calls.Where(call => GetMethodName(call) == "SetActive").Select(call => (call.Expression as MemberAccessExpressionSyntax)?.Expression));
        }

        /// <summary>どれかを継承か実装しているか。Unity の型のように、プロジェクトの外のものも名前で見る</summary>
        public bool IsKindOf(params string[] typeNames) => _kinds.Value.Overlaps(typeNames);

        /// <summary>[SerializeField] のフィールドを宣言している行</summary>
        internal int LineOf(string field) => _fieldLines[field];

        /// <summary>フィールドを、宣言のほかの所で使っているか</summary>
        internal bool Uses(string field) => Hierarchy.Any(script => script._usedNames.Contains(field));

        // Hide か、値を渡さない Show か、見せるかどうかを渡す Show
        private static bool ChangesVisibility(MethodDeclarationSyntax method)
        {
            if (method.Identifier.Text is "Hide" or "HideAsync") return true;
            if (method.Identifier.Text is not ("Show" or "ShowAsync")) return false;

            var parameters = method.ParameterList.Parameters.Where(parameter => parameter.Type?.ToString() != "CancellationToken").ToList();
            return parameters.Count == 0 || parameters.Count == 1 && parameters[0].Type?.ToString() == "bool";
        }

        private static string NameOf(TypeSyntax type) => type switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
            SimpleNameSyntax simple => simple.Identifier.Text,
            _ => type.ToString(),
        };

        private static bool HasAttribute(FieldDeclarationSyntax field, string name) => field.AttributeLists.SelectMany(list => list.Attributes).Any(attribute => NameOf(attribute.Name) == name);

        private static List<string> GetNames(IEnumerable<FieldDeclarationSyntax> fields) => fields.SelectMany(field => field.Declaration.Variables).Select(variable => variable.Identifier.Text).ToList();

        private static string? GetMethodName(InvocationExpressionSyntax call) => (call.Expression is MemberAccessExpressionSyntax access ? access.Name : call.Expression as SimpleNameSyntax)?.Identifier.Text;

        // 「field」か「field.gameObject」と書かれているフィールド
        private List<string> FindFields(IEnumerable<ExpressionSyntax?> expressions)
        {
            var names = expressions.Select(expression => expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "gameObject" } access ? access.Expression : expression).OfType<IdentifierNameSyntax>().Select(name => name.Identifier.Text).ToHashSet();
            return _serializedFields.Where(names.Contains).ToList();
        }
    }
}
