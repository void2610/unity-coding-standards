using UnityEngine; using UnityEngine.UI; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using Cysharp.Threading.Tasks; using System.Collections.Generic; using System.Linq; using Void2610.Noema;
var dir = "__DIR__"; System.IO.Directory.CreateDirectory(dir); UnityEditor.SessionState.SetString("film", "撮影中"); UnityEditor.SessionState.SetString("filmError", "");
var log = new System.Text.StringBuilder(); var frame = 0; var pointer = new Vector2(-100f, -100f); var caption = ""; var pressed = false; var done = false; Mouse mouse = null; var tracked = new List<Component>();
string SpriteName(Component c) { var sprite = c is Image image ? image.sprite : c is SpriteRenderer renderer ? renderer.sprite : null; return sprite ? sprite.name : ""; }
// 追いかける対象。オブジェクト名か絵の名前の頭がどれかに一致する、画面に出ている絵と文字
void Track(params string[] prefixes) { tracked = Object.FindObjectsByType<Component>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c is Graphic or SpriteRenderer).Where(c => prefixes.Any(p => c.name.StartsWith(p) || SpriteName(c).StartsWith(p))).OrderBy(c => c.GetInstanceID()).ToList(); }
Vector2 At(string id) => UiQuery.FindById(id).ScreenBounds.center;
string State(Component c)
{
    if (!c) return "-";
    var canvas = c.GetComponentInParent<Canvas>(); var camera = canvas ? canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera : Camera.main;
    var p = RectTransformUtility.WorldToScreenPoint(camera, c.transform.position); var alpha = c is Graphic g ? g.color.a : ((SpriteRenderer)c).color.a; foreach (var group in c.GetComponentsInParent<CanvasGroup>()) alpha *= group.alpha;
    return $"{p.x:F1},{p.y:F1},{c.transform.lossyScale.x / (canvas ? canvas.rootCanvas.transform.lossyScale.x : 1f):F3},{alpha:F2}";
}
async UniTaskVoid Film()
{
    while (!done)
    {
        await UniTask.WaitForEndOfFrame(); if (done) break;
        var shot = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes($"{dir}/{frame++:D4}.jpg", ImageConversion.EncodeToJPG(shot, 95)); Object.Destroy(shot);
        log.AppendLine(string.Join("\t", new[] { $"{pointer.x:F0}", $"{pointer.y:F0}", pressed ? "1" : "0", caption }.Concat(tracked.Select(State))));
    }
}
void Send() => InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(MouseButton.Left, pressed));
async UniTask Wait(float seconds) { for (var t = 0f; t < seconds; t += Time.deltaTime) await UniTask.Yield(); }
async UniTask MoveTo(Vector2 to, float seconds, bool press = false)
{
    if (mouse == null) { pointer = to; await UiWorldPointer.Driver.MoveAsync(pointer, default); mouse = Mouse.current; }
    var from = pointer; pressed = press;
    for (var t = 0f; t < seconds; t += Time.deltaTime) { pointer = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)); Send(); await UniTask.Yield(); }
    pointer = to; Send(); await UniTask.Yield();
}
async UniTask Drag(Vector2 from, Vector2 to, float seconds = 0.55f, float after = 0.7f) { await MoveTo(from, 0.4f); await MoveTo(from, 0.05f, true); await MoveTo(to, seconds, true); await Wait(0.12f); pressed = false; Send(); await UniTask.Yield(); await Wait(after); }
async UniTask Go(string direction, int times = 1) { caption = direction switch { "Left" => "←", "Right" => "→", "Up" => "↑", _ => "↓" }; for (var i = 0; i < times; i++) { await UiNavigation.NavigateAsync(direction, 1); await Wait(0.18f); } caption = ""; await Wait(0.12f); }
async UniTask Press(string button = "South", float after = 0.5f) { caption = button switch { "South" => "A", "East" => "B", "West" => "X", "North" => "Y", _ => button }; await UiNavigation.PressAsync(button, 1); await Wait(0.12f); caption = ""; await Wait(after); }
async UniTaskVoid Act()
{
    try
    {
        // 機械の速さに関わらず 1 コマを 1/60 秒にそろえ、変更の前後で同じコマどうしを比べられるようにする
        Time.captureDeltaTime = 1f / 60f; Track(__TRACK__); Film().Forget(); await Wait(0.3f);
        __ACT__
    }
    catch (System.Exception e) { UnityEditor.SessionState.SetString("filmError", e.ToString()); }
    await Wait(0.2f); done = true; Time.captureDeltaTime = 0f; await UniTask.Yield(); if (mouse != null) UiWorldPointer.Driver.Leave();
    System.IO.File.WriteAllText(dir + "/log.tsv", log.ToString()); UnityEditor.SessionState.SetString("film", "済んだ");
}
Act().Forget(); return "撮影を始めた";
