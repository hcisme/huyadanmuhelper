# DanmuHelper 下次会话交接文档

## 1. 项目目标

做一个虎牙弹幕桌面助手：

- 程序启动后不显示普通主窗口。
- 收到弹幕、礼物、进房等消息后，从屏幕右侧向左滑入一个浮层。
- 浮层固定显示 5 行消息，新消息从下方进入，旧消息向上移出。
- 浮层自动隐藏，避免长期遮挡屏幕。
- 同一个 Windows 会话中只能运行一个实例。

## 2. 当前已经完成

### 协议和客户端

- `Protocol/` 已从 C# 控制台项目复制进来。
- 命名空间已统一：
  - `DanmuHelper.Protocol.Huya`
  - `DanmuHelper.Protocol.Jce`
  - `DanmuHelper.Protocol.Taf`
- `HuyaDanmuClient` 和消息模型在 `Protocol/` 目录下：
  - `Protocol/HuyaDanmuClient.cs`
  - `Protocol/HuyaDanmuMessages.cs`
- 客户端已支持：
  - 弹幕：`ChatReceived`
  - 礼物：`GiftReceived`
  - 用户进房：`UserEnterReceived`
  - 贵族榜：`NobleRankReceived`
  - 贵族/守护通知：`NobleGuardNoticeReceived`
  - 错误和日志：`ErrorReceived`、`LogReceived`

### 单实例

- `Program.cs` 已加入命名 `Mutex`：
  - 优先使用 `Global\DanmuHelper.SingleInstance`
  - 没权限时回退到 `Local\DanmuHelper.SingleInstance`
- 第二个实例会直接退出，不会创建窗口。

### 托盘

- 使用 WinForms `NotifyIcon`，没有使用 Avalonia 自带的 `TrayIcon`。
- `Services/TrayService.cs` 负责创建/释放托盘图标，右键时调用 `GetCursorPos` 并回调菜单位置。
- `Views/TrayMenuWindow.axaml` 是托盘悬浮菜单，目前只有“退出”。
- 托盘小图标来自 exe 内嵌的应用图标：
  - `DanmuHelper.csproj` 中配置 `<ApplicationIcon>Assets\app.ico</ApplicationIcon>`。
  - `TrayService` 用 `Icon.ExtractAssociatedIcon(Environment.ProcessPath)` 从当前 exe 提取图标。
- 项目已开启 `UseWindowsForms`，目标框架改为 `net10.0-windows`。

### Git

当前已经有三次提交：

```text
0082159 feat: 添加单实例 Mutex 锁
84ce4bf feat: 添加虎牙 Protocol 协议层
a3c4289 chore: 初始化 Avalonia 项目
```

### 验证命令

```powershell
cd D:\code\CSharp\DanmuHelper
dotnet build .\DanmuHelper.sln -v minimal
```

当前构建结果：0 警告、0 错误。

Rider 请打开 `DanmuHelper.sln`（不要用 `.slnx`）。Rider 2026.3 处理 `.slnx` 时会调用
VS BuildTools 的 MSBuild，可能导致 `/t:` 为空或找不到 `Microsoft.NET.Sdk`。
如果 Rider 仍使用 VS BuildTools，请在 `设置 -> 构建、执行、部署 -> Toolset and Build`
把 `MSBuild version` 改为 `.NET SDK`。

普通构建已通过：`Directory.Build.targets` 覆盖了只做构建期遥测的 `AvaloniaStats` Target，
避免在受限环境下写 `%LocalAppData%\AvaloniaUI\BuildServices\buildtasks.log` 失败。

## 3. 当前 UI 状态

目前是“隐藏主窗口 + 托盘菜单”的状态：

- `App.axaml.cs` 不再创建/挂载 `MainWindow`，使用 `ShutdownMode = OnExplicitShutdown` 保持进程驻留。
- `MainWindow.axaml` 仍然保留，但不会显示；后续可作为设置窗口复用，或等独立浮层完成后删除。
- 已有托盘图标和右键菜单，菜单中“退出”会释放托盘并关闭应用。
- 还没有真正的弹幕浮层、消息队列和动画。

## 4. 建议的下一步实现顺序

### 第一步：启动后不显示主窗口

修改 `App.axaml.cs`：

- 不要把 `MainWindow` 设置为普通可见窗口。
- 建议使用 `ShutdownMode = OnExplicitShutdown`，否则没有窗口时应用可能直接退出。
- 可以先创建一个隐藏的 `MainWindow` 作为生命周期载体，也可以创建独立的 `OverlayWindow` 但先不显示。
- 需要提供退出方式：托盘图标、全局快捷键或右键菜单，至少要有一种。

### 第二步：创建右侧浮层窗口

建议新建 `OverlayWindow.axaml` 和 `OverlayWindow.axaml.cs`，窗口属性大致需要：

```xml
SystemDecorations="None"
ShowInTaskbar="False"
Topmost="True"
CanResize="False"
Background="Transparent"
TransparencyLevelHint="Transparent"
```

定位到主屏幕右侧工作区：

```csharp
var screen = Screens.Primary;
var area = screen.WorkingArea;
```

窗口宽度建议先设为 420 左右，高度按 5 行计算，例如每行 44 像素，总高约 220-260。

浮层必须支持鼠标穿透：弹幕只负责显示，不能拦截鼠标，点击要落到浮层下方的内容上。

### 第三步：实现消息队列和 5 行限制

客户端事件可能来自后台线程，不能直接改 UI。推荐：

```csharp
client.ChatReceived += message =>
{
    Dispatcher.UIThread.Post(() => AddMessage(message));
};
```

浮层里维护一个固定容量的消息集合：

- 最多 5 条。
- 新消息追加到底部。
- 超过 5 条时移除最旧的一条。
- 可以用 `ObservableCollection<DanmuLine>` 配合 `ItemsControl`。

### 第四步：滑入和自动隐藏动画

推荐用窗口的 `TranslateTransform` 控制 X 坐标：

- 初始 X：屏幕右侧之外，例如 `area.Right + windowWidth`。
- 目标 X：屏幕右侧可见区域，例如 `area.Right - windowWidth - 16`。
- 收到消息时执行滑入。
- 一段时间没有新消息后自动滑出并隐藏。

动画时间建议：

- 滑入：200-300ms。
- 停留：6-10 秒，可配置。
- 滑出：200-300ms。

### 第五步：设计 5 行弹幕样式

每条消息建议至少区分：

- 昵称：高亮颜色。
- 弹幕内容：白色或浅色正文。
- 礼物：礼物名、数量、总价。
- 进房：可以弱化显示，避免刷屏。

如果礼物和进房消息太多，建议做消息优先级：

- 普通弹幕正常显示。
- 礼物使用不同颜色或图标。
- 进房消息可以限制频率，例如每 2 秒最多显示一条。

### 第六步：接入 HuyaDanmuClient

客户端命名空间：

```csharp
using DanmuHelper;
using DanmuHelper.Protocol;
```

启动示例：

```csharp
var client = new HuyaDanmuClient(new HuyaDanmuOptions
{
    RoomId = "353322"
});

client.ChatReceived += message =>
{
    // 这里要切回 UI 线程
};

client.GiftReceived += message => { };
client.UserEnterReceived += message => { };
client.ErrorReceived += error => { };

await client.StartAsync();
```

退出时调用：

```csharp
await client.DisposeAsync();
```

### 第七步：配置和持久化

后续可以增加：

- 房间号配置。
- 浮层宽度、行数、停留时间。
- 是否显示礼物、进房消息。
- 是否开机启动。
- 配置文件建议放在 `%LocalAppData%\DanmuHelper\settings.json`。

## 5. 需要注意的问题

- Avalonia UI 控件只能在 UI 线程操作，客户端事件必须通过 `Dispatcher.UIThread.Post` 切回 UI 线程。
- 单实例目前只是第二个进程直接退出；如果以后希望“第二次启动时让已有实例滑出浮层”，需要再加一个命名 `EventWaitHandle` 或管道通知。
- `Global\` 互斥量在部分环境没有权限，现在已经自动回退到 `Local\`。
- 浮层置顶、透明、无边框在 Windows 上通常没问题，但多显示器场景要使用目标屏幕的 `WorkingArea`，不要直接使用主屏幕尺寸。
- 浮层必须支持鼠标穿透（原文档未写）：只设置 `Background=Transparent` 或 `IsHitTestVisible=False` 不一定等于系统级穿透。Windows 下建议对 `OverlayWindow` 的 HWND 追加 `WS_EX_TRANSPARENT | WS_EX_LAYERED`（通过 `TryGetPlatformHandle()` + `SetWindowLongPtr`），并在实现后实际验证点击会穿透到下方窗口。
- 需要提供可靠的退出方式，否则“没有主窗口”会让用户不知道怎么关闭程序。

## 6. 推荐先做的 MVP

为了尽快看到效果，第一版只做：

1. 启动后创建隐藏主窗口，保持应用运行。
2. 新建右侧透明置顶浮层。
3. 只接入 `ChatReceived`。
4. 固定显示 5 行。
5. 收到弹幕时滑入，8 秒无消息后滑出。
6. 增加一个托盘退出入口。

这版跑通后，再接礼物、进房、贵族/守护消息和配置界面。
