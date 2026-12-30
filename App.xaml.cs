using System;
using System.Windows;
using System.Windows.Threading;

namespace ChaosBoostTweaker
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
            LocalizationManager.Initialize();
            base.OnStartup(e);
        }

        private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            AppLogger.Error("Unhandled UI exception.", e.Exception);
            MessageBox.Show(
                LocalizationManager.Format("Dialog_UnhandledError_Body", e.Exception.Message, AppLogger.ActiveLogPath),
                LocalizationManager.Get("Dialog_UnhandledError_Title"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        private static void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
                AppLogger.Error($"Unhandled application exception (Terminating={e.IsTerminating}).", ex);
            else
                AppLogger.Error($"Unhandled application exception (Terminating={e.IsTerminating}): {e.ExceptionObject}");
        }
    }
}
