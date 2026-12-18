using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace практикаР
{
    /// <summary>Элемент списка преступлений.</summary>
    public class CrimeItem : INotifyPropertyChanged
    {
        public string Name { get; set; } = "";
        public int Points { get; set; }
        public string PointsText => $"+{Points} очк.";

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string n) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }

    /// <summary>
    /// Окно 1 — основное: белое, текст чёрный.
    /// </summary>
    public partial class MainWindow : Window
    {
        // Все доступные "преступления" и очки за каждое
        public static readonly (string Name, int Points)[] AllCrimes =
        {
            ("Нападение на суверенное государство", 50),
            ("Бомбардировка гражданских объектов", 40),
            ("Блокада гуманитарной помощи", 35),
            ("Применение запрещённого оружия", 45),
            ("Плен и пытки военнопленных", 30),
            ("Разрушение культурного наследия", 25),
            ("Атаки на медицинский персонал", 30),
            ("Использование детского труда", 20),
            ("Кибератака на критическую инфраструктуру", 15),
            ("Пропаганда войны", 10),
        };

        public string PhotoPath { get; private set; } = "";

        public MainWindow()
        {
            InitializeComponent();

            var items = AllCrimes
                .Select(c => new CrimeItem { Name = c.Name, Points = c.Points })
                .ToList();
            CrimesList.ItemsSource = items;

            FirstNameBox.TextChanged += (s, e) => UpdateButtonState();
            LastNameBox.TextChanged += (s, e) => UpdateButtonState();
        }

        /// <summary>Клик по окну фото — выбрать своё фото.</summary>
        private void PhotoBox_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Выберите своё фото",
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Все файлы|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(dlg.FileName);
                    bmp.EndInit();
                    PhotoImage.Source = bmp;
                    PhotoHint.Visibility = Visibility.Collapsed;
                    PhotoPath = dlg.FileName;
                }
                catch
                {
                    MessageBox.Show("Не удалось загрузить изображение.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            UpdateButtonState();
        }

        /// <summary>Отметили/сняли отметку преступления — пересчитать очки.</summary>
        private void Crime_Changed(object sender, RoutedEventArgs e) => UpdateButtonState();

        private List<CrimeItem> Selected =>
            ((List<CrimeItem>)CrimesList.ItemsSource).Where(c => c.IsSelected).ToList();

        private int TotalPoints => Selected.Sum(c => c.Points);

        private void UpdateButtonState()
        {
            PointsText.Text = $"Очков: {TotalPoints}";

            bool hasNames = !string.IsNullOrWhiteSpace(FirstNameBox.Text) &&
                            !string.IsNullOrWhiteSpace(LastNameBox.Text);
            int count = Selected.Count;

            // Нажать кнопку можно только если есть минимум 3 преступления, имя и фамилия
            BecomeFriendButton.IsEnabled = hasNames && count >= 3;

            if (!BecomeFriendButton.IsEnabled)
            {
                var missing = new List<string>();
                if (!hasNames) missing.Add("имя и фамилия");
                if (count < 3) missing.Add($"ещё {3 - count} преступл.");
                HintText.Text = "Нельзя стать другом: не хватает — " + string.Join(", ", missing) + ".";
                HintText.Foreground = System.Windows.Media.Brushes.DarkRed;
            }
            else
            {
                HintText.Text = "Всё готово! Можно становиться другом.";
                HintText.Foreground = System.Windows.Media.Brushes.DarkGreen;
            }
        }

        /// <summary>Кнопка "Стать другом": выдаём уникальный ID, сохраняем в DB и открываем окно 2.</summary>
        private void BecomeFriendButton_Click(object sender, RoutedEventArgs e)
        {
            var record = new FriendRecord
            {
                Id = Guid.NewGuid().ToString("N")[..8].ToUpper(),   // уникальный ID
                FullName = $"{LastNameBox.Text.Trim()} {FirstNameBox.Text.Trim()}",
                Crimes = Selected.Select(c => c.Name).ToList(),
                PhotoPath = PhotoPath,
                Points = TotalPoints,
                CreatedAt = DateTime.Now,
            };

            Database.AddFriend(record);

            var win2 = new FriendWindow(record) { Owner = this };
            win2.Show();
            Close();
        }
    }
}
