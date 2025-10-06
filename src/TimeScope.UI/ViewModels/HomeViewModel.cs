using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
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
            _ = LoadRootsAsync();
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
                        VssEnabled = r.VssEnabled,
                        StatusText = "就绪"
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
            try
            {
                var picker = new FolderPicker();
                var hwnd = WindowNative.GetWindowHandle(App.MainWindow);
                InitializeWithWindow.Initialize(picker, hwnd);
                picker.FileTypeFilter.Add("*");

                var folder = await picker.PickSingleFolderAsync();
                if (folder != null)
                {
                    await App.GrpcClient.AddRootAsync(folder.Path, vssEnabled: true);
                    await LoadRootsAsync();
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"添加失败: {ex.Message}";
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
                await Task.Delay(2000);
                root.StatusText = "就绪";
            }
            catch (Exception ex)
            {
                root.StatusText = $"失败: {ex.Message}";
            }
        }
    }
}

