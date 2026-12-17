using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ShoeStoreApp.Pages
{
    /// <summary>
    /// Логика взаимодействия для LoginPage.xaml
    /// </summary>
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Выполняет проверку введенных логина и пароля по базе данных и авторизует пользователя в системе.
        /// </summary>
        /// <param name="sender">Кнопка «Войти», инициировавшая событие.</param>
        /// <param name="e">Аргументы события нажатия кнопки.</param>
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Пожалуйста, введите логин и пароль для входа в систему.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var users = Core.Context.Users.ToList();
                var user = users.FirstOrDefault(u =>
                    u.Login != null && u.Login.Trim() == login &&
                    u.Password != null && u.Password.Trim() == password);

                if (user == null)
                {
                    MessageBox.Show("Неверный логин или пароль. Проверьте правильность введенных данных и повторите попытку.",
                        "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Core.CurrentUser = user;
                NavigationService.Navigate(new ProductsPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при обращении к базе данных:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
