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
            base.OnStartup(e);
        }

        private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            AppLogger.Error("Yakalanmamış UI hatası.", e.Exception);
            MessageBox.Show(
                $"Beklenmeyen bir hata oluştu:\n{e.Exception.Message}\n\nAyrıntılar günlük dosyasına yazıldı:\n{AppLogger.ActiveLogPath}",
                "ChaosBoost Tweaker - Hata",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }

        private static void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
                AppLogger.Error($"Yakalanmamış uygulama hatası (Terminating={e.IsTerminating}).", ex);
            else
                AppLogger.Error($"Yakalanmamış uygulama hatası (Terminating={e.IsTerminating}): {e.ExceptionObject}");
        }
    }
}
