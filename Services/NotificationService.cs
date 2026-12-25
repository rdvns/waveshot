using System.Windows;
using WaveShot.Views;

namespace WaveShot.Services;

public static class NotificationService
{
    private static ToastWindow? _activeToast;

    public static void Show(string title, string? subtitle = null, string? filePathToOpen = null)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_activeToast != null)
            {
                try { _activeToast.Close(); } catch { }
                _activeToast = null;
            }

            var toast = new ToastWindow(title, subtitle, filePathToOpen);
            toast.Closed += (_, _) =>
            {
                if (ReferenceEquals(_activeToast, toast))
                    _activeToast = null;
            };
            _activeToast = toast;
            toast.Show();
        });
    }
}
