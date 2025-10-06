using Microsoft.UI.Xaml;
using TimeScope.UI.Services;

namespace TimeScope.UI
{
    public partial class App : Application
    {
        public static GrpcClientService GrpcClient { get; private set; } = null!;
        public static Window? MainWindow { get; private set; }

        public App()
        {
            this.InitializeComponent();
            GrpcClient = new GrpcClientService("http://localhost:5151");
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            MainWindow = new MainWindow();
            MainWindow.Activate();
        }
    }
}

