# TimeScope WinUI 3 UI 完整实现指南

## 项目结构

```
src/TimeScope.UI/
├── TimeScope.UI.csproj          # ✅ 已创建
├── App.xaml                     # 应用入口
├── App.xaml.cs
├── MainWindow.xaml              # 主窗口
├── MainWindow.xaml.cs
├── Package.appxmanifest         # MSIX 清单
├── Services/
│   └── GrpcClientService.cs     # gRPC 客户端封装
├── ViewModels/
│   ├── HomeViewModel.cs         # 首页 VM
│   ├── TimelineViewModel.cs     # 时间轴 VM
│   ├── DiffViewModel.cs         # 差异视图 VM
│   └── TasksViewModel.cs        # 任务中心 VM
├── Views/
│   ├── HomePage.xaml            # 首页
│   ├── TimelinePage.xaml        # 时间轴页
│   ├── DiffPage.xaml            # 差异视图
│   └── TasksPage.xaml           # 任务中心
├── Models/
│   └── ViewModels.cs            # UI 模型
└── Assets/                      # 图标与资源
```

## 关键文件实现

### 1. App.xaml
```xml
<Application
    x:Class="TimeScope.UI.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <XamlControlsResources xmlns="using:Microsoft.UI.Xaml.Controls" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

### 2. App.xaml.cs
```csharp
using Microsoft.UI.Xaml;
using TimeScope.UI.Services;

namespace TimeScope.UI
{
    public partial class App : Application
    {
        public static GrpcClientService GrpcClient { get; private set; } = null!;
        private Window? m_window;

        public App()
        {
            this.InitializeComponent();
            GrpcClient = new GrpcClientService("http://localhost:5151");
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            m_window = new MainWindow();
            m_window.Activate();
        }
    }
}
```

### 3. MainWindow.xaml
```xml
<Window
    x:Class="TimeScope.UI.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:local="using:TimeScope.UI"
    xmlns:views="using:TimeScope.UI.Views"
    Title="TimeScope - 时间显微镜">

    <Grid>
        <NavigationView x:Name="NavView" 
                       IsBackButtonVisible="Collapsed"
                       ItemInvoked="NavView_ItemInvoked">
            <NavigationView.MenuItems>
                <NavigationViewItem Content="首页" Tag="home" Icon="Home"/>
                <NavigationViewItem Content="时间轴" Tag="timeline" Icon="Calendar"/>
                <NavigationViewItem Content="差异对比" Tag="diff" Icon="Document"/>
                <NavigationViewItem Content="任务中心" Tag="tasks" Icon="AllApps"/>
            </NavigationView.MenuItems>

            <Frame x:Name="ContentFrame"/>
        </NavigationView>
    </Grid>
</Window>
```

### 4. MainWindow.xaml.cs
```csharp
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TimeScope.UI.Views;

namespace TimeScope.UI
{
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            this.InitializeComponent();
            Title = "TimeScope - 时间显微镜";
            ContentFrame.Navigate(typeof(HomePage));
        }

        private void NavView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
        {
            var tag = args.InvokedItemContainer?.Tag?.ToString();
            Type? pageType = tag switch
            {
                "home" => typeof(HomePage),
                "timeline" => typeof(TimelinePage),
                "diff" => typeof(DiffPage),
                "tasks" => typeof(TasksPage),
                _ => null
            };

            if (pageType != null)
                ContentFrame.Navigate(pageType);
        }
    }
}
```

### 5. Services/GrpcClientService.cs
```csharp
using Grpc.Net.Client;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TimeScope.UI.Services
{
    public class GrpcClientService
    {
        private readonly GrpcChannel channel;
        private readonly timescope.Roots.RootsClient rootsClient;
        private readonly timescope.Snapshots.SnapshotsClient snapshotsClient;
        private readonly timescope.Restore.RestoreClient restoreClient;

        public GrpcClientService(string serverUrl)
        {
            channel = GrpcChannel.ForAddress(serverUrl);
            rootsClient = new timescope.Roots.RootsClient(channel);
            snapshotsClient = new timescope.Snapshots.SnapshotsClient(channel);
            restoreClient = new timescope.Restore.RestoreClient(channel);
        }

        public async Task<timescope.AddRootReply> AddRootAsync(string path, bool vssEnabled)
        {
            return await rootsClient.AddRootAsync(new timescope.AddRootRequest
            {
                Path = path,
                VssEnabled = vssEnabled
            });
        }

        public async Task<timescope.ListRootsReply> ListRootsAsync()
        {
            return await rootsClient.ListRootsAsync(new timescope.ListRootsRequest());
        }

        public async Task<timescope.SnapshotInfo> CreateSnapshotAsync(long rootId, string note)
        {
            return await snapshotsClient.CreateSnapshotAsync(new timescope.CreateSnapshotRequest
            {
                RootId = rootId,
                Note = note
            });
        }

        public async Task<timescope.ListSnapshotsReply> ListSnapshotsAsync(long rootId)
        {
            return await snapshotsClient.ListSnapshotsAsync(new timescope.ListSnapshotsRequest
            {
                RootId = rootId
            });
        }

        public async Task<List<timescope.DiffEvent>> GetDiffAsync(long rootId, long aSnapId, long bSnapId)
        {
            var call = snapshotsClient.Diff(new timescope.DiffRequest
            {
                RootId = rootId,
                ASnapId = aSnapId,
                BSnapId = bSnapId
            });

            var results = new List<timescope.DiffEvent>();
            await foreach (var item in call.ResponseStream.ReadAllAsync())
            {
                results.Add(item);
            }
            return results;
        }

        public async Task<timescope.ExportReply> ExportAsync(long rootId, long snapId, IEnumerable<string> paths, string dest)
        {
            var request = new timescope.ExportRequest
            {
                RootId = rootId,
                TargetSnapId = snapId,
                Dest = dest,
                PreserveMeta = true
            };
            request.RelPaths.AddRange(paths);
            return await restoreClient.ExportAsync(request);
        }

        public async Task<timescope.OperationReply> RestoreInPlaceAsync(long rootId, long snapId, IEnumerable<string> paths, bool createBackup)
        {
            var request = new timescope.RestoreRequest
            {
                RootId = rootId,
                TargetSnapId = snapId,
                CreateBackup = createBackup
            };
            request.RelPaths.AddRange(paths);
            return await restoreClient.RestoreInPlaceAsync(request);
        }
    }
}
```

### 6. ViewModels/HomeViewModel.cs
```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace TimeScope.UI.ViewModels
{
    public partial class RootItemViewModel : ObservableObject
    {
        [ObservableProperty] private long rootId;
        [ObservableProperty] private string path = string.Empty;
        [ObservableProperty] private string createdAt = string.Empty;
        [ObservableProperty] private bool vssEnabled;
        [ObservableProperty] private string statusText = "就绪";
    }

    public partial class HomeViewModel : ObservableObject
    {
        [ObservableProperty] private ObservableCollection<RootItemViewModel> roots = new();
        [ObservableProperty] private bool isLoading;
        [ObservableProperty] private string? errorMessage;

        public HomeViewModel()
        {
            LoadRootsAsync().ConfigureAwait(false);
        }

        [RelayCommand]
        private async Task LoadRootsAsync()
        {
            IsLoading = true;
            ErrorMessage = null;
            try
            {
                var reply = await App.GrpcClient.ListRootsAsync();
                Roots.Clear();
                foreach (var r in reply.Roots)
                {
                    Roots.Add(new RootItemViewModel
                    {
                        RootId = r.RootId,
                        Path = r.Path,
                        CreatedAt = r.CreatedAt,
                        VssEnabled = r.VssEnabled
                    });
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"加载失败: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task AddRootAsync()
        {
            var picker = new FolderPicker();
            var hwnd = WindowNative.GetWindowHandle(App.Current.MainWindow);
            InitializeWithWindow.Initialize(picker, hwnd);
            picker.FileTypeFilter.Add("*");

            var folder = await picker.PickSingleFolderAsync();
            if (folder != null)
            {
                try
                {
                    await App.GrpcClient.AddRootAsync(folder.Path, vssEnabled: true);
                    await LoadRootsAsync();
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"添加失败: {ex.Message}";
                }
            }
        }

        [RelayCommand]
        private async Task CreateSnapshotAsync(RootItemViewModel root)
        {
            try
            {
                root.StatusText = "创建快照中...";
                await App.GrpcClient.CreateSnapshotAsync(root.RootId, "手动快照");
                root.StatusText = "快照已创建";
            }
            catch (Exception ex)
            {
                root.StatusText = $"失败: {ex.Message}";
            }
        }
    }
}
```

### 7. Views/HomePage.xaml
```xml
<Page
    x:Class="TimeScope.UI.Views.HomePage"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:vm="using:TimeScope.UI.ViewModels">

    <Page.DataContext>
        <vm:HomeViewModel/>
    </Page.DataContext>

    <Grid Padding="24">
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
        </Grid.RowDefinitions>

        <StackPanel Orientation="Horizontal" Spacing="12">
            <TextBlock Text="根目录管理" Style="{StaticResource TitleTextBlockStyle}"/>
            <Button Content="添加目录" Command="{Binding AddRootCommand}"/>
            <Button Content="刷新" Command="{Binding LoadRootsCommand}"/>
        </StackPanel>

        <ScrollViewer Grid.Row="1" Margin="0,12,0,0">
            <StackPanel Spacing="8">
                <InfoBar IsOpen="{Binding ErrorMessage, Converter={StaticResource NullToFalseConverter}}"
                         Severity="Error" Message="{Binding ErrorMessage}"/>
                
                <ProgressRing IsActive="{Binding IsLoading}"/>

                <ItemsRepeater ItemsSource="{Binding Roots}">
                    <ItemsRepeater.ItemTemplate>
                        <DataTemplate x:DataType="vm:RootItemViewModel">
                            <Border BorderBrush="{ThemeResource CardStrokeColorDefaultBrush}"
                                   BorderThickness="1" CornerRadius="8" Padding="16" Margin="0,0,0,8">
                                <Grid>
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width="*"/>
                                        <ColumnDefinition Width="Auto"/>
                                    </Grid.ColumnDefinitions>

                                    <StackPanel>
                                        <TextBlock Text="{x:Bind Path}" FontWeight="SemiBold"/>
                                        <TextBlock Text="{x:Bind CreatedAt}" Opacity="0.6" FontSize="12"/>
                                        <TextBlock Text="{x:Bind StatusText}" FontSize="12" Foreground="{ThemeResource AccentTextFillColorPrimaryBrush}"/>
                                    </StackPanel>

                                    <StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="8">
                                        <Button Content="创建快照" 
                                               Command="{Binding DataContext.CreateSnapshotCommand, ElementName=Page}"
                                               CommandParameter="{x:Bind}"/>
                                        <Button Content="查看快照"/>
                                    </StackPanel>
                                </Grid>
                            </Border>
                        </DataTemplate>
                    </ItemsRepeater.ItemTemplate>
                </ItemsRepeater>
            </StackPanel>
        </ScrollViewer>
    </Grid>
</Page>
```

### 8. Views/TimelinePage.xaml（简化版）
```xml
<Page x:Class="TimeScope.UI.Views.TimelinePage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Grid Padding="24">
        <TextBlock Text="时间轴视图 - 待实现完整功能" 
                   Style="{StaticResource TitleTextBlockStyle}"/>
        <!-- 完整实现：快照列表、时间轴控件、状态筛选 -->
    </Grid>
</Page>
```

### 9. Views/DiffPage.xaml（简化版）
```xml
<Page x:Class="TimeScope.UI.Views.DiffPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Grid Padding="24">
        <TextBlock Text="差异对比视图 - 待实现完整功能" 
                   Style="{StaticResource TitleTextBlockStyle}"/>
        <!-- 完整实现：A/B 快照选择、差异列表、文件预览 -->
    </Grid>
</Page>
```

### 10. Views/TasksPage.xaml（简化版）
```xml
<Page x:Class="TimeScope.UI.Views.TasksPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Grid Padding="24">
        <TextBlock Text="任务中心 - 待实现完整功能" 
                   Style="{StaticResource TitleTextBlockStyle}"/>
        <!-- 完整实现：任务列表、进度显示、日志查看 -->
    </Grid>
</Page>
```

## MSIX 打包配置

### Package.appxmanifest
```xml
<?xml version="1.0" encoding="utf-8"?>
<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
         xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
         xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
         IgnorableNamespaces="uap rescap">
  
  <Identity Name="TimeScope" Publisher="CN=YourName" Version="1.0.0.0" />
  
  <Properties>
    <DisplayName>TimeScope</DisplayName>
    <PublisherDisplayName>Your Name</PublisherDisplayName>
    <Logo>Assets\StoreLogo.png</Logo>
  </Properties>
  
  <Dependencies>
    <TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.17763.0" MaxVersionTested="10.0.19041.0" />
  </Dependencies>
  
  <Resources>
    <Resource Language="zh-CN"/>
  </Resources>
  
  <Applications>
    <Application Id="TimeScope" Executable="$targetnametoken$.exe" EntryPoint="$targetentrypoint$">
      <uap:VisualElements DisplayName="TimeScope"
                         Description="本地时光机，文件版本管理与恢复"
                         BackgroundColor="transparent"
                         Square150x150Logo="Assets\Square150x150Logo.png"
                         Square44x44Logo="Assets\Square44x44Logo.png">
        <uap:DefaultTile Wide310x150Logo="Assets\Wide310x150Logo.png"/>
        <uap:SplashScreen Image="Assets\SplashScreen.png"/>
      </uap:VisualElements>
    </Application>
  </Applications>
</Package>
```

## 构建与打包

### 1. 构建项目
```powershell
cd src/TimeScope.UI
dotnet build -c Release
```

### 2. 创建 MSIX 包
```powershell
# 使用 Visual Studio Package Project 或
cd src/TimeScope.UI
dotnet publish -c Release -r win10-x64 --self-contained false
# 然后使用 makeappx 工具打包
```

## MSI 安装器（Service）

### installers/Product.wxs
```xml
<?xml version="1.0" encoding="UTF-8"?>
<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">
  <Package Name="TimeScope Service" 
           Manufacturer="Your Name" 
           Version="1.0.0.0" 
           UpgradeCode="PUT-YOUR-GUID-HERE">
    
    <MajorUpgrade DowngradeErrorMessage="新版本已安装" />
    
    <MediaTemplate EmbedCab="yes" />
    
    <Feature Id="ServiceFeature" Title="TimeScope Service" Level="1">
      <ComponentGroupRef Id="ServiceComponents" />
    </Feature>
    
    <StandardDirectory Id="ProgramFiles64Folder">
      <Directory Id="INSTALLFOLDER" Name="TimeScope">
        <Component Id="ServiceExecutable">
          <File Source="$(var.TimeScope.Service.TargetPath)" />
          <ServiceInstall Id="TimeScopeService"
                         Type="ownProcess"
                         Name="TimeScope"
                         DisplayName="TimeScope Service"
                         Description="TimeScope 后台服务"
                         Start="auto"
                         Account="LocalSystem"
                         ErrorControl="normal" />
          <ServiceControl Id="StartService"
                         Start="install"
                         Stop="both"
                         Remove="uninstall"
                         Name="TimeScope"
                         Wait="yes" />
        </Component>
      </Directory>
    </StandardDirectory>
  </Package>
</Wix>
```

### 构建 MSI
```powershell
# 安装 Wix v4
dotnet tool install --global wix

# 构建 Service
cd src/TimeScope.Service
dotnet publish -c Release -r win-x64 --self-contained false

# 构建 MSI
cd installers
wix build Product.wxs -out TimeScope.Service.msi
```

## 快速开始

### 1. 构建所有项目
```powershell
dotnet build TimeScope.sln -c Release
```

### 2. 运行 UI（开发模式）
```powershell
# 确保 Service 正在运行
cd src/TimeScope.Service
dotnet run

# 新终端运行 UI
cd src/TimeScope.UI
dotnet run
```

### 3. 打包分发
- MSIX（UI）：通过 Visual Studio 发布或 makeappx
- MSI（Service）：wix build 生成安装包

## 注意事项

1. **gRPC 连接**：确保 Service 在 `http://localhost:5151` 运行
2. **权限**：MSIX 无管理员权限，需单独安装 MSI（Service）
3. **依赖**：需要 .NET 8 Runtime 和 Windows App SDK Runtime
4. **资源**：需要准备图标文件（44x44, 150x150, 310x150, SplashScreen）

## 后续完善

- ✅ 基础框架已就绪
- ⏳ 完善 TimelinePage、DiffPage、TasksPage
- ⏳ 添加文件预览功能
- ⏳ 实现实时进度更新
- ⏳ 添加搜索与筛选
- ⏳ 错误处理与用户反馈优化

