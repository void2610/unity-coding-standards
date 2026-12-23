using System.Threading.Tasks;
using Xunit;

namespace Void2610.Unity.Analyzers.Tests
{
    public class GuaranteedReferenceNullCheckAnalyzerTests
    {
        [Fact]
        public Task 探した結果の確認を検出()
        {
            return RuleTest.AnalyzeAsync<GuaranteedReferenceNullCheckAnalyzer>(@"
public class RestPresenter
{
    private readonly RestView _view;
    public RestPresenter() { _view = Object.FindFirstObjectByType<RestView>(); }
    void Run()
    {
        if ({|VUA1017:_view|} == null) return;
        if ({|VUA1017:_view|}) return;
        var title = Object.FindAnyObjectByType<TitleView>();
        var name = {|VUA1017:title|}?.Name;
    }
}");
        }

        [Fact]
        public Task 無いことに意味がある参照は対象外()
        {
            return RuleTest.AnalyzeAsync<GuaranteedReferenceNullCheckAnalyzer>(@"
public class Service
{
    private RestView _lazy;
    private RestView _cleared;
    private readonly RestView _injected;
    public Service(RestView injected) { _injected = injected; _cleared = Object.FindFirstObjectByType<RestView>(); }
    RestView View => _lazy != null ? _lazy : (_lazy = Object.FindFirstObjectByType<RestView>());
    void Clear() { _cleared = null; }
    void Run()
    {
        if (_cleared == null) return;
        _injected?.Show();
    }
}");
        }

        [Fact]
        public Task 生成した後で探す参照は対象外()
        {
            return RuleTest.AnalyzeAsync<GuaranteedReferenceNullCheckAnalyzer>(@"
public class BattlePresenter
{
    private BattleInput _input;
    private BattleView _view;
    void Awake() { _view = Object.FindFirstObjectByType<BattleView>(); }
    void StartBattle() { _input = Object.FindFirstObjectByType<BattleInput>(); }
    void Run()
    {
        if (_input == null) return;
        if ({|VUA1017:_view|} == null) return;
    }
}");
        }

        [Fact]
        public Task 破棄済みかの確認は対象外()
        {
            return RuleTest.AnalyzeAsync<GuaranteedReferenceNullCheckAnalyzer>(@"
public class Service
{
    private RestView _view;
    public Service() { _view = Object.FindFirstObjectByType<RestView>(); }
    void Dispose() { if (_view) Object.Destroy(_view.gameObject); }
    async Task Run()
    {
        try { await _view.PlayAsync(); }
        finally { if (_view) _view.Hide(); }
    }
}");
        }

        [Fact]
        public Task Disposeの疑問符を外す()
        {
            return RuleTest.FixAsync<GuaranteedReferenceNullCheckAnalyzer, GuaranteedReferenceNullCheckCodeFixProvider>(@"
public class Service
{
    private readonly CompositeDisposable _disposables = new();
    void Dispose()
    {
        {|VUA1017:_disposables|}?.Dispose();
    }
}", @"
public class Service
{
    private readonly CompositeDisposable _disposables = new();
    void Dispose()
    {
        _disposables.Dispose();
    }
}");
        }
    }
}
