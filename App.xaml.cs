namespace OcenkaPO;

// Класс приложения создаётся WPF перед открытием главного окна.
public partial class App : System.Windows.Application
{
    // Последняя защита интерфейса: ошибка ввода показывается пользователю, но не закрывает окно.
    private void App_DispatcherUnhandledException(object sender,
        System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        System.Windows.MessageBox.Show(
            $"Не удалось обработать введённое значение:\n{e.Exception.Message}",
            "Ошибка ввода",
            System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Warning);
        e.Handled = true;
    }
}
