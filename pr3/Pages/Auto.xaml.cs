using pr3.Model;      // user_account, MebelCenterEntities, LoginHistory
using pr3.Services;   // CaptchaGenerator
using SecurityLib;    // PasswordHasher
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace pr3.Pages
{
    public partial class Auto : Page
    {
        // Длительность блокировки: 30 -> 60 -> 180 сек (доп. задание, вариант Б).
        private static readonly int[] LockoutDurations = { 30, 60, 180 };

        private int _failedAttempts;   // неудачные попытки подряд
        private int _lockoutLevel;     // номер текущей ступени блокировки
        private int _secondsLeft;
        private DispatcherTimer _lockoutTimer;
        private readonly PasswordHasher _hasher = new PasswordHasher();

        public Auto()
        {
            InitializeComponent();
            _failedAttempts = 0;
            _lockoutLevel = 0;
        }

        private void btnEnterGuests_Click(object sender, RoutedEventArgs e)
        {
            // Гость не снимает блокировку: экземпляр страницы живёт в журнале переходов,
            // поэтому DispatcherTimer продолжает идти и после возврата на эту страницу.
            NavigationService.Navigate(new Client(null, "Гость"));
        }

        private void GenerateCaptcha()
        {
            string captchaText = CaptchaGenerator.GenerateCaptchaText(6);
            txtBlockCaptcha.Text = captchaText;
            txtBlockCaptcha.TextDecorations = TextDecorations.Strikethrough;
            txtboxCaptcha.Text = string.Empty;

            txtBlockCaptcha.Visibility = Visibility.Visible;
            txtboxCaptcha.Visibility = Visibility.Visible;
            btnRefreshCaptcha.Visibility = Visibility.Visible;
        }

        private void btnRefreshCaptcha_Click(object sender, RoutedEventArgs e)
        {
            GenerateCaptcha();
        }

        private void chbShowPassword_Changed(object sender, RoutedEventArgs e)
        {
            if (chbShowPassword.IsChecked == true)
            {
                txbVisiblePassword.Text = pswbPassword.Password;
                pswbPassword.Clear();
                pswbPassword.Visibility = Visibility.Collapsed;
                txbVisiblePassword.Visibility = Visibility.Visible;
            }
            else
            {
                pswbPassword.Password = txbVisiblePassword.Text;
                txbVisiblePassword.Clear();
                txbVisiblePassword.Visibility = Visibility.Collapsed;
                pswbPassword.Visibility = Visibility.Visible;
            }
        }

        private string GetPassword()
        {
            return chbShowPassword.IsChecked == true
                ? txbVisiblePassword.Text
                : pswbPassword.Password;
        }

        private void ClearPasswordFields()
        {
            pswbPassword.Clear();
            txbVisiblePassword.Clear();
        }

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            if (_lockoutTimer != null) return; // во время блокировки вход недоступен

            string login = txbLogin.Text.Trim();
            string password = GetPassword().Trim();
            string failReason = null;
            bool success = false;
            user_account account = null;
            string role = null;

            // Капча обязательна начиная со второй попытки (после первой ошибки она появляется).
            if (_failedAttempts > 0 &&
                !string.Equals(txtboxCaptcha.Text.Trim(), txtBlockCaptcha.Text,
                               StringComparison.OrdinalIgnoreCase))
            {
                failReason = "Неверная капча";
            }
            else
            {
                using (var db = new MebelCenterEntities())
                {
                    string hash = _hasher.HashPassword(password);
                    account = db.user_account
                        .FirstOrDefault(x => x.login == login && x.password_hash == hash);

                    if (account == null)
                    {
                        failReason = "Неверный логин или пароль";
                    }
                    else
                    {
                        success = true;
                        role = GetRole(db, account.user_id);
                    }
                }
            }

            // Аудит каждой попытки входа.
            WriteLoginAttempt(login, success, failReason);

            if (success)
            {
                ClearPasswordFields();
                MessageBox.Show("Вы вошли под: " + role);
                LoadPage(role, account);
                return;
            }

            _failedAttempts++;
            ClearPasswordFields();

            if (_failedAttempts >= 3)
            {
                StartLockout();
                return;
            }

            GenerateCaptcha(); // 2-я ошибка — автоматическое обновление капчи
            txtBlockMessage.Text = "Осталось попыток: " + (3 - _failedAttempts);
            txtBlockMessage.Visibility = Visibility.Visible;
            MessageBox.Show(failReason == "Неверная капча"
                ? "Неверная капча!"
                : "Вы ввели логин или пароль неверно!");
        }

        private void WriteLoginAttempt(string login, bool success, string failReason)
        {
            try
            {
                using (var db = new MebelCenterEntities())
                {
                    db.LoginHistory.Add(new LoginHistory
                    {
                        UserLogin = login,
                        AttemptTime = DateTime.Now,
                        IsSuccess = success,
                        FailReason = success ? null : failReason
                    });
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                // Отсутствие таблицы аудита не должно блокировать сам вход.
                System.Diagnostics.Debug.WriteLine("LoginHistory: " + ex.Message);
            }
        }

        private void StartLockout()
        {
            int duration = LockoutDurations[Math.Min(_lockoutLevel, LockoutDurations.Length - 1)];
            _lockoutLevel++; // следующая серия ошибок даст более долгую блокировку

            _secondsLeft = duration;
            SetControlsLocked(true);
            ShowTimer();

            _lockoutTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _lockoutTimer.Tick += LockoutTimer_Tick;
            _lockoutTimer.Start();
        }

        private void ShowTimer()
        {
            txtBlockTimer.Text = "Превышено число попыток. Повторный ввод доступен через: " +
                                 _secondsLeft + " сек.";
            txtBlockTimer.Visibility = Visibility.Visible;
        }

        private void LockoutTimer_Tick(object sender, EventArgs e)
        {
            _secondsLeft--;

            if (_secondsLeft <= 0)
            {
                _lockoutTimer.Stop();
                _lockoutTimer = null;

                txtBlockTimer.Visibility = Visibility.Collapsed;
                txtBlockTimer.Text = string.Empty;
                txtBlockMessage.Visibility = Visibility.Collapsed;
                txtBlockMessage.Text = string.Empty;

                txtBlockCaptcha.Visibility = Visibility.Collapsed;
                txtboxCaptcha.Visibility = Visibility.Collapsed;
                btnRefreshCaptcha.Visibility = Visibility.Collapsed;
                txtboxCaptcha.Text = string.Empty;
                ClearPasswordFields();

                _failedAttempts = 0;
                SetControlsLocked(false);
                return;
            }

            ShowTimer();
        }

        private void SetControlsLocked(bool locked)
        {
            txbLogin.IsEnabled = !locked;
            pswbPassword.IsEnabled = !locked;
            txbVisiblePassword.IsEnabled = !locked;
            chbShowPassword.IsEnabled = !locked;
            txtboxCaptcha.IsEnabled = !locked;
            btnRefreshCaptcha.IsEnabled = !locked;
            btnEnter.IsEnabled = !locked;
            btnToReg.IsEnabled = !locked;

            // Кнопка гостя остаётся доступной и не обходит блокировку.
            btnEnterGuests.IsEnabled = true;
        }

        private string GetRole(MebelCenterEntities db, int userId)
        {
            if (db.employee.Any(x => x.user_id == userId)) return "Сотрудник";
            if (db.client.Any(x => x.user_id == userId)) return "Клиент";
            return "Гость";
        }

        private void LoadPage(string role, user_account user)
        {
            _failedAttempts = 0;
            txtBlockMessage.Visibility = Visibility.Collapsed;
            txtBlockMessage.Text = string.Empty;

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
