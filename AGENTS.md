- 이 파일의 역할: BrainWavesWPF의 구조, 화면과 창 크기 정책, 디자인 시스템과 자동 업데이트가 연결된 자리, 이 저장소의 브랜치 전략입니다.
- 위치만 참조하는 것: 빌드와 릴리스 명령은 `.claude/build_and_release.md`에, 릴리스 내역 작성 기준은 `.agents/skills/release-notes/SKILL.md`에, 색과 글꼴 값은 `BrainWaves/BrainWaves/Resources/Theme/Palette.xaml`에, 재사용할 기술 레퍼런스는 `docs/`에 있습니다.
- 담지 않는 것: 커밋 규칙과 푸시 정책처럼 모든 저장소에 공통인 규칙, Siakun.AutoUpdate와 Velopack의 내부 동작입니다.

# BrainWavesWPF
BrainWaves는 바이노럴 비트를 생성하는 WPF 데스크톱 애플리케이션입니다.

STACK: .NET 8, WPF, MVVM

View/          : XAML UI (프레임 네비게이션)
ViewModel/     : 화면 로직과 상태
Model/         : 프리셋, 뇌파 대역, 사용자 설정
Services/      : 소리 상태, 설정 저장, 업데이트 연결
Audio/         : 사인파 생성과 출력 장치, 소리 값의 스무딩
Localization/  : 화면 문자열과 언어 전환
Behaviors/     : 첨부 속성으로 붙이는 UI 동작
Resources/     : 색, 글꼴, 컨트롤 스타일, 앱 아이콘



양쪽 귀에 약간 다른 주파수의 오디오를 재생하여 뇌파 패턴에 영향을 줄 수 있는 비트를 생성합니다.
.NET 8.0으로 빌드되었으며 MVVM 아키텍처를 따라야합니다.

## 네비게이션 아키텍처
앱은 MainViewModel이 제어하는 프레임 기반 네비게이션을 사용합니다. 네비게이션 명령은 메인 윈도우의 네비게이션 바를 유지하면서 세 페이지 간을 전환합니다. 각 페이지는 중앙 프레임 요소에 로드됩니다.

페이지와 그 ViewModel은 탭을 옮길 때마다 새로 만들어집니다. 그래서 화면을 오가도 남아야 하는 상태는 페이지 ViewModel에 두지 않고 앱 수명 동안 하나뿐인 객체에 둡니다. 소리 값은 `AudioService`, 업데이트 상태는 `UpdatesViewModel`, 저장하는 설정은 `SettingsStore`가 원본이고, 페이지 ViewModel은 그 객체를 노출해 화면이 바로 바인딩하게 합니다. 상태의 사본을 여러 곳에 두고 메시지로 맞추지 않습니다. 원인과 판단 근거는 `docs/wpf-page-state-lost-on-frame-navigation.md`에 있습니다.

화면은 하단 탭으로만 고릅니다. Frame의 방문 기록은 남기지 않아, Alt+←, Backspace, 마우스의 뒤로 가기 버튼으로 탭과 다른 화면이 뜨지 않게 합니다.

### Project Features
- 좌우 채널을 색으로 구분하는 어두운 테마 UI
- 13가지 사전 설정된 뇌파 상태 (집중, 수면, 명상 등)
- 실시간 주파수 조절 및 볼륨 컨트롤. 전체 음량은 다음 실행에도 유지
- 뇌파 대역을 그리스 문자(δ, θ, α, β, γ)로 표시하고 프리셋을 대역별로 묶음
- 별표한 프리셋을 목록 맨 위 Favorites에 모아 표시
- 손잡이를 끌어 Favorites와 각 대역 묶음 안에서 프리셋 순서를 바꾸고 다음 실행에도 유지. 묶음끼리의 순서는 고정
- 창을 닫으면 앱을 끝내지 않고 알림 영역(트레이)으로 숨겨 소리를 이어 재생. 기본값은 켜짐이고 설정에서 끔
- 화면 언어(시스템 설정 따름, English, 한국어)를 설정에서 고르면 다시 시작하지 않고 바로 바뀜
- GitHub 릴리스를 통한 자동 업데이트와 버전 선택

## Project Architecture
애플리케이션은 세 가지 주요 레이어로 구성된 MVVM 패턴을 따릅니다:

## Project Library Dependencies
버전은 `BrainWaves/BrainWaves/BrainWaves.csproj`가 원본입니다.
- **CommunityToolkit.Mvvm** - 소스 생성기 기반 MVVM 프레임워크. ObservableObject와 RelayCommand를 씁니다
- **MaterialDesignThemes**, **MaterialDesignColors** - 아이콘(PackIcon)과 기본 컨트롤 스타일
- **NAudio** - 좌우 채널 사인파의 실시간 재생
- **H.NotifyIcon.Wpf** - 알림 영역(트레이) 아이콘과 그 메뉴. 버전을 고정한 이유는 프로젝트 파일의 주석에 있습니다
- **Siakun.AutoUpdate** - GitHub 릴리스 조회, 업데이트 다운로드, 버전 전환. Velopack은 이 패키지의 의존성으로 들어오므로 앱에서 따로 참조하지 않습니다


### 진입점
- `Program.cs` - Velopack 초기화를 WPF보다 먼저 실행한 뒤 App을 띄웁니다. 프로젝트 파일의 `StartupObject`가 이 클래스를 진입점으로 지정하고, `App.xaml`은 XAML 디자이너가 앱 리소스를 읽도록 ApplicationDefinition으로 둡니다.
- `AppInfo.cs` - 저장소 주소, 개발 빌드 버전, 설정 폴더처럼 여러 곳이 함께 쓰는 고정 정보

### Services (`/Services/`)
- `AudioService.cs` - 좌우 주파수, 채널 음량, 전체 음량, 재생 여부의 원본을 앱 전체에 하나 둡니다. 값을 바꾸면 재생 중인 소리에 바로 반영하고, 전체 음량은 설정 파일에 저장합니다. 주파수와 음량의 허용 범위도 여기서 정하고 화면의 슬라이더가 같은 값을 씁니다.
- `SettingsStore.cs` - 사용자 설정을 `%AppData%\BrainWaves\settings.json`에 읽고 저장합니다. 설정 값의 원본은 여기 하나입니다.
- `AppUpdates.cs` - Siakun.AutoUpdate의 `UpdateService`에 이 앱의 저장소 주소와 설정 저장을 연결합니다.

### Audio (`/Audio/`)
소리에 닿는 값(주파수, 채널 음량, 전체 음량, 재생과 정지)은 모두 `SmoothedValue`를 거쳐 샘플마다 조금씩 옮겨 갑니다. 값을 한 번에 바꾸면 파형이 계단처럼 꺾여 "틱" 소리가 나기 때문입니다. 소리 제어를 새로 더할 때도 목표값만 넘기고 이 경로로 반영합니다. 원인과 판단 근거는 `docs/audio-zipper-noise-and-stop-click.md`에 있습니다.
- `SmoothedValue.cs` - 목표값을 향해 정해진 시간에 걸쳐 샘플마다 일정한 폭으로 옮겨 가는 값
- `BinauralBeatProvider.cs` - NAudio의 `ISampleProvider`. 좌우 채널에 서로 다른 주파수의 사인파를 만듭니다. 값은 목표값으로만 받고, 소리를 끝까지 줄이면 스트림을 끝냅니다.
- `BinauralPlayer.cs` - Windows 기본 출력(`WaveOutEvent`)과 장치 ID로 선택한 출력(`WasapiOut` 공유 모드)의 수명. 재생은 소리를 키우며 시작하고, 정지는 소리를 줄인 뒤 장치가 스스로 멈추면 닫습니다. 앱을 끝낼 때는 소리가 다 줄어들 때까지 잠깐 기다립니다.

### Model (`/Model/`)
- `PresetData.cs` - 좌우 주파수와 그 차이(비트)로 정해지는 프리셋. 즐겨찾기를 저장하고 이름을 문자열 리소스(`Preset.<Id>`)에서 찾을 때 바꾸지 않는 `Id`를 씁니다.
- `PresetCatalog.cs` - 앱에 들어 있는 프리셋 목록
- `BrainwaveBand.cs` - 비트가 속하는 뇌파 대역의 경계와 기호. 대역 판정은 이 표 한 곳에서만 합니다. 이름, 설명, 범위 문구는 문자열 리소스(`Band.<Id>.*`)에 있습니다.
- `AppSettings.cs` - 자동 업데이트, 베타 수신, 즐겨찾기와 그 순서, 대역 묶음 안의 프리셋 순서, 전체 음량, 출력 장치 ID, 창을 닫을 때 트레이로 숨길지, 화면 언어 같은 사용자 설정. 이 버전이 모르는 항목도 저장할 때 지우지 않습니다.

### View (`/View/`)
- `MainWindow.xaml` - 프레임, 업데이트 알림 막대, 하단 탭, 트레이 아이콘과 그 메뉴. 트레이로 숨기는 설정이 켜져 있으면 닫을 때 창을 숨기고, 앱 전체를 끝낼 때(트레이 메뉴의 종료, 업데이트 재시작)는 그대로 닫힙니다.
- `Waves.xaml` - 지금 들리는 비트와 재생 버튼, 전체 음량, 좌우 채널 조절
- `ChannelCard.xaml` - 한 채널의 주파수와 음량 카드. Waves가 좌우에 하나씩 놓습니다.
- `Presets.xaml` - 사전 구성된 주파수 조합을 뇌파 대역별로 묶은 목록. 별표한 프리셋은 맨 위 Favorites에 한 번 더 보입니다. 줄 왼쪽 손잡이를 끌면 그 줄이 속한 묶음 안에서 순서가 바뀝니다.
- `Settings.xaml` - 언어와 출력 장치 선택, 트레이로 숨기기 옵션, 업데이트 설정과 버전 선택, 앱 소개, 오픈소스 라이브러리, GitHub 링크

### ViewModel (`/ViewModel/`)
- `MainViewModel.cs` - 하단 탭이 고른 페이지, 업데이트 알림 막대가 보는 상태, 트레이 아이콘의 표시 여부와 트레이 메뉴의 재생 전환
- `WavesViewModel.cs` - 주파수를 0.01 Hz씩 옮기는 버튼과 재생 버튼. 소리 값은 들고 있지 않고 `Audio`(AudioService)를 노출합니다.
- `PresetsViewModel.cs` - 프리셋 목록 관리 및 선택 시 재생 토글 기능. PresetDataViewModel로 UI 상태 확장. 재생 표시는 `AudioService`의 지금 소리에서, 즐겨찾기 상태와 묶음 안의 순서는 `SettingsStore`에 저장된 값에서 매번 다시 계산합니다. 끌어서 옮긴 순서는 먼저 저장한 뒤 저장된 값으로 화면을 맞춥니다.
- `SettingsViewModel.cs` - 설정 화면의 언어, 출력 장치, 트레이 옵션, 링크와 오픈소스 목록. 옵션의 원본은 `SettingsStore`이고 이 화면은 읽고 쓰기만 합니다.
- `UpdatesViewModel.cs` - 업데이트 상태와 조작. 앱 전체에 하나만 두고 메인 창의 알림 막대와 설정 화면이 함께 봅니다. 상태 문장은 `LocalizedText`로 둡니다.

### Localization (`/Localization/`)
화면에 보이는 문자열은 XAML이나 코드에 직접 적지 않고 `Strings.resx`에 키로 넣습니다. 영어가 기본이고, 언어별 파일(`Strings.ko.resx`)에 없는 키는 영어로 보입니다. 새 문자열은 먼저 `Strings.resx`에 넣고, 번역이 다른 언어 파일에 같은 키로 넣습니다. 앱 이름(BrainWaves), 숫자와 단위, 그리스 문자는 번역하지 않습니다.
- `Localizer.cs` - 지금 언어와 문자열 조회. 언어 설정의 원본은 `SettingsStore`이고, 이 객체가 저장소의 변경을 받아 언어를 바꿉니다. 고를 수 있는 언어 목록도 여기 있습니다.
- `TextExtension.cs` - XAML의 `{loc:Text 키}`. 지금 언어에 묶인 바인딩이라 언어를 바꾸면 화면 문자열이 바로 다시 계산됩니다. `Arg`로 {0} 자리에 값을 넣고, `Source`와 `KeyFormat`으로 Id에서 키를 만들며(`Preset.{0}`), `Source`가 `LocalizedText`면 그 문장을 만듭니다.
- `LocalizedText.cs` - ViewModel이 들고 있는 "키와 인자". 완성된 문자열로 들고 있으면 언어를 바꿔도 옛 언어로 남으므로, 상태를 알리는 문장은 이 형태로 둡니다.
- `Strings.resx`, `Strings.ko.resx` - 영어와 한국어 문자열

### Behaviors (`/Behaviors/`)
- `WindowAutoFit.cs` - 창의 최소 크기와 시작 크기를 콘텐츠가 요구하는 크기에서 도출한다. 창에 `WindowAutoFit.IsEnabled`를 붙이면 페이지를 띄울 때마다 다시 측정한다. 목록처럼 항목 수만큼 길어지는 페이지는 `WindowAutoFit.FitsContent="False"`로 선언해 창이 그 길이를 따라가지 않게 한다. 측정은 창 크기를 바꾸지 않고 하며, 최대화나 최소화한 동안에는 맞추지 않고 보통 상태로 돌아올 때 맞춘다. `SizeToContent`를 바꿔 재지 않는 이유는 `docs/wpf-window-flicker-from-sizetocontent-measure.md`에 있다.
- `TitleBar.cs` - Windows가 그리는 제목 표시줄의 색을 앱 색에 맞춘다. 제목 표시줄을 직접 그리지 않으므로 창 이동과 스냅 동작은 Windows 기본 그대로다.
- `SlidingTabIndicator.cs` - 고른 탭을 가리키는 막대 하나를 그 탭의 자리와 폭으로 옮깁니다. 탭이 바뀌면 그 탭이 띄우는 페이지가 뜬 뒤 미끄러지듯 옮겨 가고, Windows 애니메이션 효과 설정과 무관하게 움직입니다. 출발을 늦춘 이유는 `docs/wpf-animation-skipped-while-ui-thread-busy.md`에 있습니다.
- `DragReorder.cs` - 목록 항목을 손잡이로 끌어 같은 목록 안에서 순서를 바꿉니다. ItemsControl에 `DragReorder.MoveCommand`를, 항목 템플릿의 손잡이에 `DragReorder.IsHandle`을 붙입니다. 끄는 항목은 포인터를 따라오고 다른 항목은 비켜서며, 목록 끝을 넘지 못하므로 다른 목록으로는 옮겨지지 않습니다. 놓으면 명령에 `ReorderMove`를 넘기고, 컬렉션의 순서는 명령을 받은 ViewModel이 바꿉니다. 설계 선택과 함정은 `docs/wpf-drag-reorder-within-list.md`에 있습니다.
- `FocusCue.cs` - 키보드 포커스 테두리를 마지막 조작에 맞춰 보이거나 숨깁니다. 창에 `FocusCue.IsEnabled`를 붙이면 키보드로 조작할 때만 테두리가 보이고 마우스로 누른 뒤에는 숨습니다. 원인과 판단 기준은 `docs/wpf-focus-visual-after-mouse-click.md`에 있습니다.

## 창 크기 정책
창 크기를 사람이 고른 값으로 두면 폰트, DPI 배율, 요소 추가로 콘텐츠 요구 높이가 바뀔 때 조용히 어긋나 스크롤바가 생긴다. 그래서 `MainWindow`는 높이를 지정하지 않고 `WindowAutoFit`이 측정한 값을 쓴다. 각 페이지의 ScrollViewer는 지우지 않고 안전망으로 남긴다. 콘텐츠 요구가 화면 작업 영역을 넘어 창을 더 키울 수 없을 때 요소가 잘리지 않게 받아내는 역할이다.

새 페이지를 추가할 때는 선언 없이 두면 콘텐츠가 모두 보이도록 창이 맞춰진다. 항목 수에 따라 길어지는 페이지만 `FitsContent="False"`를 붙인다.

## 자동 업데이트
배포는 Velopack 설치 패키지로 하고, 업데이트 확인과 다운로드, 버전 전환, 종료 시 적용은 Siakun.AutoUpdate가 맡습니다. 앱은 다음만 연결합니다.

- `Program.Main`이 가장 먼저 `VelopackApp`을 실행합니다. 시작할 때 자동 적용은 끕니다.
- `App.OnStartup`이 창을 그린 뒤 백그라운드 확인을 시작하고, 라이브러리의 재시작 요청을 받으면 정상 종료합니다.
- `App.OnExit`이 소리를 멈추고 아직 저장하지 않은 전체 음량을 저장한 뒤 받아 둔 업데이트의 적용을 예약합니다.
- 설정 화면과 알림 막대는 `UpdatesViewModel`의 상태만 봅니다. 설정 값은 `SettingsStore`가 원본이므로 화면이 값을 따로 들고 있다가 덮어쓰지 않게 합니다.

릴리스에 올리는 파일 구성은 라이브러리가 기대하는 형태를 따라야 합니다. 절차와 이유는 `.claude/build_and_release.md`와 `.github/workflows/release.yml`의 주석에 있습니다.

## External Instructions
@.claude/build_and_release.md

## 릴리스 내역
릴리스마다 `docs/releases/<버전>.md`를 [release-notes 스킬](.agents/skills/release-notes/SKILL.md)의 작성 기준에 따라 작성합니다. 배포 워크플로는 이 파일이 없으면 게시하지 않고, GitHub 릴리스 본문과 설치 패키지에 같은 파일을 씁니다.

## 기술 레퍼런스
이 저장소에서 원인을 확인한 재사용할 WPF 지식은 `docs/`에 있습니다. 화면 스타일이나 화면 검증에서 비슷한 증상을 조사하기 전에 먼저 봅니다.

### 디자인 시스템
색, 글꼴, 컨트롤 스타일은 `Resources/`의 사전에만 정의하고 화면은 그 키를 참조합니다. 색 값을 XAML에 직접 적지 않습니다.
- 색은 역할로 나눕니다. 채도가 있는 색은 좌우 채널을 표시하는 두 가지(`ChannelLeft`, `ChannelRight`)뿐이고, 화면 어디에서든 같은 채널을 뜻합니다.
- 뇌파 대역은 색이 아니라 `BrainwaveBand`의 그리스 문자로 구분합니다.
- 주 동작(재생)은 채널 색이 아니라 가장 밝은 글자 색으로 칠합니다.
- 숫자와 제목은 `Font.Display`(Bahnschrift), 설명과 목록은 `Font.Body`(Segoe UI)를 씁니다.
- 아이콘은 Material Design 아이콘(PackIcon)을 사용합니다. 예외는 그 묶음에 없는 모양뿐이며, 지금은 프리셋 줄의 끌기 손잡이(⋮⋮)를 `Presets.xaml`이 PackIcon과 같은 24 단위 격자에 직접 그립니다.
- 누르는 컨트롤의 `FocusVisualStyle`은 `ButtonStyles.xaml`의 `FocusVisual`이나 `FocusVisual.Pill`로 지정합니다. 이 두 스타일만 `FocusCue`를 따르므로, WPF 기본 점선 테두리를 쓰는 컨트롤은 마우스로 누른 뒤에도 테두리가 남을 수 있습니다.

## GitHub 리포지토리

https://github.com/siakun/BrainWavesWPF

## 브랜치 전략: GitHub Flow

이 저장소는 GitHub Flow를 씁니다. main은 항상 배포 가능한 상태로 두고, 모든 작업은 main에서 딴 작업 브랜치에서 합니다.

전역 규칙의 develop 브랜치 운용은 이 저장소에 적용하지 않습니다. 이 절이 우선합니다. "기본 브랜치 직접 커밋 금지"는 그대로 지키되, 커밋할 곳은 develop이 아니라 그 작업의 브랜치입니다.

작업마다 main에서 브랜치를 따고, 끝나면 PR로 main에 합친 뒤 브랜치를 지웁니다. 오래 사는 브랜치를 두지 않습니다.

커밋 메시지 컨벤션, 작성자 표기, 푸시 정책은 전역 규칙을 그대로 따릅니다. push는 사용자가 직접 합니다.

## Project Tree
BrainWavesWPF
├─ .agents
│  └─ skills
│     └─ release-notes
│        └─ SKILL.md
├─ .claude
│  ├─ build_and_release.md
│  ├─ compact_summary.md
│  └─ settings.local.json
├─ .config
│  └─ dotnet-tools.json
├─ .github
│  └─ workflows
│     └─ release.yml
├─ AGENTS.md
├─ BrainWaves
│  ├─ BrainWaves
│  │  ├─ App.xaml
│  │  ├─ App.xaml.cs
│  │  ├─ AppInfo.cs
│  │  ├─ AssemblyInfo.cs
│  │  ├─ Audio
│  │  │  ├─ BinauralBeatProvider.cs
│  │  │  ├─ BinauralPlayer.cs
│  │  │  └─ SmoothedValue.cs
│  │  ├─ Behaviors
│  │  │  ├─ DragReorder.cs
│  │  │  ├─ FocusCue.cs
│  │  │  ├─ SlidingTabIndicator.cs
│  │  │  ├─ TitleBar.cs
│  │  │  └─ WindowAutoFit.cs
│  │  ├─ BrainWaves.csproj
│  │  ├─ Localization
│  │  │  ├─ LocalizedText.cs
│  │  │  ├─ Localizer.cs
│  │  │  ├─ Strings.ko.resx
│  │  │  ├─ Strings.resx
│  │  │  └─ TextExtension.cs
│  │  ├─ Model
│  │  │  ├─ AppSettings.cs
│  │  │  ├─ BrainwaveBand.cs
│  │  │  ├─ PresetCatalog.cs
│  │  │  └─ PresetData.cs
│  │  ├─ Program.cs
│  │  ├─ Resources
│  │  │  ├─ Animations
│  │  │  │  └─ Storyboards.xaml
│  │  │  ├─ BrainWaves.ico
│  │  │  ├─ Styles
│  │  │  │  ├─ ButtonStyles.xaml
│  │  │  │  ├─ CardStyles.xaml
│  │  │  │  ├─ ComboBoxStyles.xaml
│  │  │  │  ├─ SliderStyles.xaml
│  │  │  │  └─ TextStyles.xaml
│  │  │  └─ Theme
│  │  │     └─ Palette.xaml
│  │  ├─ Services
│  │  │  ├─ AppUpdates.cs
│  │  │  ├─ AudioService.cs
│  │  │  └─ SettingsStore.cs
│  │  ├─ View
│  │  │  ├─ ChannelCard.xaml
│  │  │  ├─ ChannelCard.xaml.cs
│  │  │  ├─ MainWindow.xaml
│  │  │  ├─ MainWindow.xaml.cs
│  │  │  ├─ Presets.xaml
│  │  │  ├─ Presets.xaml.cs
│  │  │  ├─ Settings.xaml
│  │  │  ├─ Settings.xaml.cs
│  │  │  ├─ Waves.xaml
│  │  │  └─ Waves.xaml.cs
│  │  └─ ViewModel
│  │     ├─ MainViewModel.cs
│  │     ├─ PresetsViewModel.cs
│  │     ├─ SettingsViewModel.cs
│  │     ├─ UpdatesViewModel.cs
│  │     └─ WavesViewModel.cs
│  └─ BrainWaves.sln
├─ build.bat
├─ docs
│  ├─ releases
│  │  └─ <버전>.md
│  ├─ audio-zipper-noise-and-stop-click.md
│  ├─ wpf-animation-skipped-while-ui-thread-busy.md
│  ├─ wpf-drag-reorder-within-list.md
│  ├─ wpf-focus-visual-after-mouse-click.md
│  ├─ wpf-implicit-style-inside-control-template.md
│  ├─ wpf-page-state-lost-on-frame-navigation.md
│  ├─ wpf-ui-state-verification-without-backend.md
│  └─ wpf-window-flicker-from-sizetocontent-measure.md
├─ Images
│  ├─ program_presets.png
│  ├─ program_settings.png
│  └─ program_waves.png
├─ LICENSE
└─ README.md
