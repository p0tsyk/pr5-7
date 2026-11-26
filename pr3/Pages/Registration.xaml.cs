using pr3.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using SecurityLib;
using System.Linq.Expressions;

namespace pr3.Pages
{
    /// <summary>
    /// Логика взаимодействия для Registration.xaml
    /// </summary>
    public partial class Registration : Page
    {
        public Registration()
        {
            InitializeComponent();
        }
        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbLastName.Text) ||
                string.IsNullOrWhiteSpace(TbFirstName.Text) ||
                string.IsNullOrWhiteSpace(TbLogin.Text) ||
                string.IsNullOrWhiteSpace(PbPassword.Password))
            {
                MessageBox.Show("Заполните обязательные поля!");
                return;
            }
            try
            {
                PasswordHasher hasher = new PasswordHasher();
                string hash = hasher.HashPassword(PbPassword.Password);

                using (var db = new MebelCenterEntities())
                {
                    var newUser = new user_account
                        {
                        login = TbLogin.Text.Trim(),
                        password_hash = hash,
                        created_at = DateTime.Now
                        };
     
                db.user_account.Add(newUser);
                db.SaveChanges();

                var firstPos = db.position.FirstOrDefault();

                var newEmp = new employee
                {
                    last_name = TbLastName.Text.Trim(),
                    first_name = TbFirstName.Text.Trim(),
                    middle_name = TbMiddleName.Text.Trim(),
                    position_id = firstPos != null ? firstPos.position_id : 1,
                    hire_date = DateTime.Now,
                    user_id = newUser.user_id
                };
                db.employee.Add(newEmp);
                db.SaveChanges();
            }
            MessageBox.Show("Учетная запись и сотрудники добавлены!");
            NavigationService?.GoBack();
        }
         catch (Exception ex)
            {
            MessageBox.Show("Ошибка: " + ex.Message);
            }
}
}
}









