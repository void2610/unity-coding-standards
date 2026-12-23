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
        /// <summary>プロジェクトの根からのパス</summary>
        public string Path { get; }

        /// <summary>[SerializeField] の付いたフィールドの名前</summary>
        public IEnumerable<string> SerializedFields => Hierarchy.SelectMany(script => script._serializedFields);

        /// <summary>そのうち、[CanBeNull] で空でよいと示しているもの</summary>
        public IEnumerable<string> OptionalFields => Hierarchy.SelectMany(script => script._optionalFields);

        /// <summary>Instantiate で複製しているフィールドの名前</summary>
        public IEnumerable<string> InstantiatedFields => Hierarchy.SelectMany(script => script._instantiatedFields);

        private IEnumerable<ScriptInfo> Hierarchy => _baseTypeNames.Select(_project.FindScript).OfType<ScriptInfo>().SelectMany(script => script.Hierarchy).Prepend(this);

        private readonly UnityProject _project;
        private readonly HashSet<string> _baseTypeNames;
        private readonly HashSet<string> _publicMethods;
        private readonly List<string> _serializedFields;
        private readonly List<string> _optionalFields;
        private readonly List<string> _instantiatedFields;

        internal ScriptInfo(string path, string text, UnityProject project)
        {
            Path = path;
            _project = project;
            // Unity の部品は、クラス名とファイル名が同じ
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            var classes = CSharpSyntaxTree.ParseText(text).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>().Where(type => type.Identifier.Text == name).ToList();
            _baseTypeNames = classes.SelectMany(type => type.BaseList?.Types ?? default).Select(type => NameOf(type.Type)).ToHashSet();
            _publicMethods = classes.SelectMany(type => type.Members).OfType<MethodDeclarationSyntax>().Where(method => method.Modifiers.Any(SyntaxKind.PublicKeyword)).Select(method => method.Identifier.Text).ToHashSet();
            var fields = classes.SelectMany(type => type.Members).OfType<FieldDeclarationSyntax>().Where(field => HasAttribute(field, "SerializeField")).ToList();
            _serializedFields = GetNames(fields);
            _optionalFields = GetNames(fields.Where(field => HasAttribute(field, "CanBeNull")));
            var instantiated = classes.SelectMany(type => type.DescendantNodes()).OfType<InvocationExpressionSyntax>().Where(IsInstantiate).Select(call => call.ArgumentList.Arguments[0].Expression).OfType<IdentifierNameSyntax>().Select(argument => argument.Identifier.Text).ToHashSet();
            _instantiatedFields = _serializedFields.Where(instantiated.Contains).ToList();
        }

        /// <summary>どれかを実装しているか。Unity のインターフェースのように、プロジェクトの外の型も名前で見る</summary>
        public bool Implements(params string[] interfaceNames) => Hierarchy.Any(script => script._baseTypeNames.Overlaps(interfaceNames));

        public bool HasPublicMethod(params string[] methodNames) => Hierarchy.Any(script => script._publicMethods.Overlaps(methodNames));

        private static string NameOf(TypeSyntax type) => type switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
            SimpleNameSyntax simple => simple.Identifier.Text,
            _ => type.ToString(),
        };

        private static bool HasAttribute(FieldDeclarationSyntax field, string name) => field.AttributeLists.SelectMany(list => list.Attributes).Any(attribute => NameOf(attribute.Name) == name);

        private static List<string> GetNames(IEnumerable<FieldDeclarationSyntax> fields) => fields.SelectMany(field => field.Declaration.Variables).Select(variable => variable.Identifier.Text).ToList();

        private static bool IsInstantiate(InvocationExpressionSyntax call)
        {
            var name = call.Expression is MemberAccessExpressionSyntax access ? access.Name : call.Expression as SimpleNameSyntax;
            return name?.Identifier.Text == "Instantiate" && call.ArgumentList.Arguments.Count > 0;
        }
    }
}
