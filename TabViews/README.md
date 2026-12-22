# TabViews

WinUI 3 `TabView`를 창의 제목 표시줄로 쓰면서 Chrome처럼 탭을 끌 수 있게 하는 라이브러리입니다. MarkdownViewer 1.0.12.0의 탭 끌기를 분리했습니다. 패키지 이름은 `Redrift16.TabViews`이고 네임스페이스는 `TabViews`입니다.

- 끄는 탭이 포인터를 따라 움직이고 이웃 탭이 비켜 줍니다.
- 탭 띠 위아래로 24px 넘게 벗어나면 새 창으로 분리되고, 창이 포인터를 따라옵니다.
- 다른 창의 탭 띠에 닿으면 합쳐집니다. 누른 채 다시 끌어낼 수 있습니다.
- 탭이 하나뿐이면 끌자마자 창이 따라옵니다. 끌기 시작할 때 뒤에 겹쳐 있던 탭 띠에는 한 번 벗어났다가 돌아와야 합쳐집니다.
- 탭이 넘치면 끝에 대고 있을 때 스크롤합니다. 창을 끌 자리(46px)는 항상 남깁니다.
- `Esc`를 누르면 그 자리에서 끝납니다.

## 사용법

`TabView`를 창 맨 위에 전체 너비로 둡니다.

```xml
<Window x:Class="MyApp.MainWindow" ...>
    <TabView x:Name="Tabs" VerticalAlignment="Stretch"
             AddTabButtonClick="AddClicked" TabCloseRequested="CloseRequested"/>
</Window>
```

창이 `ITabWindow`를 구현하고, `InitializeComponent` 다음에 `TabStrip`을 만듭니다. 탭은 `TabViewItem` 대신 `MovableTab`을 씁니다.

```csharp
public sealed partial class MainWindow : Window, ITabWindow
{
    public TabStrip Strip { get; }

    public MainWindow()
    {
        InitializeComponent();
        Strip = new TabStrip(this, Tabs);
    }

    // 끌어낸 탭이 들어갈 빈 창입니다. 여기서 보이거나 활성화하지 않습니다.
    public ITabWindow CreateWindow() => new MainWindow();

    private void AddTab(string name, UIElement page)
    {
        var tab = new MovableTab { Header = name, Content = page };
        Tabs.TabItems.Add(tab);
        Tabs.SelectedItem = tab;
    }

    private void CloseRequested(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        TabStrip.EndDrag();
        sender.TabItems.Remove(args.Tab);
        if (sender.TabItems.Count == 0) Close();
    }
}
```

전체 코드는 `TabViews.Sample`에 있습니다.

## 페이지를 TabView 밖에 둘 때

페이지를 `TabViewItem.Content`에 넣지 않는 앱은 나머지 메서드도 구현합니다.

| 메서드 | 할 일 |
|---|---|
| `ReceiveTab(tab, index)` | 페이지를 이 창으로 옮기고, 원래 창에서 뺀 탭의 `tab.Renew()`를 `index`에 넣어 선택한 뒤 새 탭을 돌려줍니다. |
| `ShowPage(tab)` | 탭이 떠나기 직전에, 다음에 보일 탭의 페이지를 미리 보여 줍니다. |
| `DragEnded()` | 끄는 동안 미뤄 둔 일을 합니다. WebView2처럼 창을 옮길 때 다시 만들어야 하는 내용은 여기서 만듭니다. |

탭 띠를 숨길 때는 `Strip.IsVisible = false`로 하고, 대신할 제목 줄을 `Window.SetTitleBar`에 지정합니다.

## 지켜야 할 점

- **탭은 창마다 새로 만듭니다.** `TabViewItem`은 처음 들어간 `TabView`를 계속 부모로 기억합니다. 그대로 옮기면 원래 창이 닫힌 뒤 화살표 키에서 앱이 강제 종료됩니다. `Renew()`가 이를 처리하지만 이벤트 처리기와 바인딩은 옮기지 않습니다.
- **모든 창은 같은 UI 스레드에 있어야 합니다.**
- **`TabItems`에 직접 넣습니다.** `TabItemsSource`와 `TabWidthMode="Equal"` 이외의 너비는 지원하지 않습니다.
- **앱 전체에 `Esc` 단축키(`KeyboardAccelerator`)가 있으면** 처리기에서 먼저 `TabStrip.EndDrag()`를 부르고, `true`면 끝냅니다.
- 창이나 탭을 코드로 바꾸기 전에도 `TabStrip.EndDrag()`를 부릅니다.
- `TabStrip`이 `CanDragTabs`, `CanTearOutTabs`, `CanReorderTabs`, `TabStripFooter`, `ExtendsContentIntoTitleBar`를 정합니다. 직접 만든 바닥글은 창을 끄는 영역 안에 그대로 들어갑니다.

## 한계

- Windows App SDK **2.7.0 이상**이 필요합니다.
- 터치로 끌기와 끄는 창의 화면 가장자리 스냅은 지원하지 않습니다.
- 배율이 다른 다중 모니터, 펜, 화면 읽기 프로그램은 확인하지 않았습니다.
- 다음은 문서화되지 않은 WinUI 동작에 기댑니다. Windows App SDK를 올릴 때 예제 앱으로 다시 확인합니다.
  - 누른 포인터가 움직일 때 `TabViewItem`이 흐려지는 처리를 막는 방법
  - 탭이 부모 `TabView`를 기억하는 동작
  - 목록의 `MinWidth`에 따라 `+` 단추가 밀리는 배치
  - `+` 단추(48px), 스크롤 단추(43px), 탭 최대 너비(240px)

## 패키지 만들기

`TabViews.csproj`의 `Version`을 올린 뒤 실행합니다. 같은 버전을 다시 만들면 NuGet 캐시 때문에 앱에 반영되지 않습니다. 패키지의 DLL에는 빌드에 쓴 소스가 들어 있습니다.

```powershell
dotnet pack TabViews\TabViews.csproj -c Release -o "C:\Projects\NuGet Packages"
```

앱에서는 `<PackageReference Include="Redrift16.TabViews" Version="[1.0.0]" />`로 참조합니다. nuget.org도 소스로 쓰는 PC에서 같은 이름의 다른 패키지가 끼어들지 않도록 버전을 고정합니다.
