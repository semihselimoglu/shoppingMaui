namespace ShoppingMaui.Helpers;

internal static class UiThread
{
    public static void Invoke(Action action)
    {
        if (MainThread.IsMainThread)
            action();
        else
            MainThread.BeginInvokeOnMainThread(action);
    }
}
