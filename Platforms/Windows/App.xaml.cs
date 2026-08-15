using Microsoft.UI.Xaml;

namespace ShoppingMaui.WinUI
{
    public partial class App : MauiWinUIApplication
    {
        public App()
        {
            this.InitializeComponent();
            UnhandledException += OnUnhandledException;
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        private static void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "crash.log");
            File.WriteAllText(path, $"{e.Message}\n{e.Exception}");
            e.Handled = true;
        }
    }
}
