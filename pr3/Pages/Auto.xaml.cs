using pr3.Model;      // user_account, MebelCenterEntities
using pr3.Services;   // CaptchaGenerator
using SecurityLib;    // PasswordHasher  (смотри using'и из Registration.xaml.cs!)
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace pr3.Pages
{
    public partial class Auto : Page
    {
        int click;   // <-- это поле было забыто, из-за него краснел click = 0

        public Auto()
        {
            InitializeComponent();
            click = 0;
        }

        private void btnEnterGuests_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Client(null, "Гость"));
        }

        private void GenerateCaptcha()
        {
            txtboxCaptcha.Visibility = Visibility.Visible;
            txtBlockCaptcha.Visibility = Visibility.Visible;

            string captchaText = CaptchaGenerator.GenerateCaptchaText(6);
            txtBlockCaptcha.Text = captchaText;
            txtBlockCaptcha.TextDecorations = TextDecorations.Strikethrough;
        }

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            click += 1;
            string login = txbLogin.Text.Trim();
            string password = pswbPassword.Password.Trim(); // PasswordBox!

            using (var db = new MebelCenterEntities())
            {
                // сравниваем ХЕШ, т.к. регистрация сохраняет password_hash
                var hasher = new PasswordHasher();
                string hash = hasher.HashPassword(password);

                var ua = db.user_account
                    .Where(x => x.login == login && x.password_hash == hash)
                    .FirstOrDefault();

                if (click == 1)
                {
                    if (ua != null)
                    {
                        string role = GetRole(db, ua.user_id);
                        MessageBox.Show("Вы вошли под: " + role);
                        LoadPage(role, ua);
                    }
                    else
                    {
                        MessageBox.Show("Вы ввели логин или пароль неверно!");
                        GenerateCaptcha();
                        pswbPassword.Clear();
                    }
                }
                else if (click > 1)
                {
                    if (ua != null && txtboxCaptcha.Text == txtBlockCaptcha.Text)
                    {
                        string role = GetRole(db, ua.user_id);
                        MessageBox.Show("Вы вошли под: " + role);
                        LoadPage(role, ua);
                    }
                    else
                    {
                        MessageBox.Show("Введите данные заново!");
                    }
                }
            }
        }

        // роль берём из того, в какой таблице есть запись с этим user_id
        private string GetRole(MebelCenterEntities db, int userId)
        {
            if (db.employee.Any(x => x.user_id == userId)) return "Сотрудник";
            if (db.client.Any(x => x.user_id == userId)) return "Клиент";
            return "Гость";
        }

        private void LoadPage(string role, user_account user)
        {
            click = 0;
            switch (role)
            {
                case "Клиент":
                case "Сотрудник":
                    NavigationService.Navigate(new Client(user, role));
                    break;
            }
        }

        private void BtnToReg_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Registration());
        }
    }
}