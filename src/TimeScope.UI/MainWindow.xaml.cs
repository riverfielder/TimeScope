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
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(null);
            
            ContentFrame.Navigate(typeof(HomePage));
            NavView.SelectedItem = NavView.MenuItems[0];
        }

        private void NavView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
        {
            var tag = args.InvokedItemContainer?.Tag?.ToString();
            System.Type? pageType = tag switch
            {
                "home" => typeof(HomePage),
                "timeline" => typeof(TimelinePage),
                "diff" => typeof(DiffPage),
                "tasks" => typeof(TasksPage),
                _ => null
            };

            if (pageType != null && ContentFrame.CurrentSourcePageType != pageType)
            {
                ContentFrame.Navigate(pageType);
            }
        }
    }
}

