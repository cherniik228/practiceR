using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace практикаР
{
    /// <summary>Модель ячейки друга во втором окне.</summary>
    public class FriendCell
    {
        public string Name { get; set; } = "";
        public string IdText { get; set; } = "";
        public string CrimesLine { get; set; } = "";
        public ImageSource? Photo { get; set; }
    }

    /// <summary>
    /// Окно 2 — тёмно-синее, текст белый.
    /// Анимация: очки -> шкала -> исчезновение -> фото Нетаньяху + список друзей (ячейки поднимаются вверх).
    /// </summary>
    public partial class FriendWindow : Window
    {
        private const int MaxPoints = 200; // максимум возможных очков для шкалы
        private readonly FriendRecord _me;

        public FriendWindow(FriendRecord me)
        {
            InitializeComponent();
            _me = me;
            Loaded += FriendWindow_Loaded;
        }

        private void FriendWindow_Loaded(object sender, RoutedEventArgs e)
        {
            int rank = Database.GetRank(_me.Id, _me.Points);

            // --- Фаза 1: оценка и заполнение шкалы ---
            RankText.Text = $"Ваше место: {rank}-е!";
            PointsBigText.Text = $"Заработано очков: {_me.Points}";

            double barFullWidth = 520 - 6; // ширина шкалы минус поля
            double target = Math.Clamp((double)_me.Points / MaxPoints, 0, 1) * barFullWidth;

            var widthAnim = new DoubleAnimation(target, TimeSpan.FromSeconds(1.8))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                BeginTime = TimeSpan.FromMilliseconds(400)
            };
            ScoreBar.BeginAnimation(WidthProperty, widthAnim);

            // Фанфары: чем ближе к первому месту, тем сильнее
            Fanfare.Play(rank);

            // Через 3 секунды — исчезновение текста и шкалы, затем фаза 2
            var fadeTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3.0)
            };
            fadeTimer.Tick += (s, args) =>
            {
                fadeTimer.Stop();
                FadeOutRating();
            };
            fadeTimer.Start();
        }

        /// <summary>Анимация исчезновения текста оценки и шкалы (увеличение + растворение).</summary>
        private void FadeOutRating()
        {
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(700));
            fade.Completed += (s2, e2) =>
            {
                RatingPanel.Visibility = Visibility.Collapsed;
                ShowFriends();
            };

            var st = new ScaleTransform(1, 1);
            RatingPanel.RenderTransform = st;
            RatingPanel.RenderTransformOrigin = new Point(0.5, 0.5);

            var scale = new DoubleAnimation(1, 1.4, TimeSpan.FromMilliseconds(700))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            RatingPanel.BeginAnimation(OpacityProperty, fade);
            st.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
        }

        /// <summary>Фаза 2: фото Нетаньяху сверху по центру + список друзей.</summary>
        private void ShowFriends()
        {
            NetanyahuImage.Source = LoadImage("netanyahu.jpg");
            FriendsPanel.Visibility = Visibility.Visible;
            FriendsPanel.Opacity = 0;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(600));
            FriendsPanel.BeginAnimation(OpacityProperty, fadeIn);

            var friends = Database.GetAllFriendsSortedByPoints();
            var cells = friends.Select(f => new FriendCell
            {
                Name = f.FullName,
                IdText = $"ID: {f.Id}",
                CrimesLine = "Статьи: " + string.Join(" • ", f.Crimes),
                Photo = LoadImageFromPath(f.PhotoPath) ?? CreatePlaceholder(f.FullName),
            }).ToList();

            FriendsList.ItemsSource = null;
            FriendsList.ItemsSource = cells;

            // Анимация: каждая ячейка поднимается вверх (снизу вверх, с задержкой)
            FriendsList.UpdateLayout();
            AnimateCells();
        }

        private void AnimateCells()
        {
            bool allCreated = true;
            int i = 0;
            foreach (var item in FriendsList.Items)
            {
                if (FriendsList.ItemContainerGenerator.ContainerFromIndex(i) is Border cell)
                    AnimateOneCell(cell, i);
                else
                    allCreated = false; // контейнеры ещё не созданы — отложим повтор
                i++;
            }
            if (!allCreated)
                Dispatcher.BeginInvoke(new Action(AnimateCellsInternal),
                    System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void AnimateCellsInternal()
        {
            int i = 0;
            foreach (var item in FriendsList.Items)
            {
                if (FriendsList.ItemContainerGenerator.ContainerFromIndex(i) is Border cell)
                    AnimateOneCell(cell, i);
                i++;
            }
        }

        /// <summary>Ячейка появляется снизу и поднимается вверх.</summary>
        private static void AnimateOneCell(Border cell, int index)
        {
            // защита от повторного запуска анимации для уже анимированной ячейки
            if (cell.Tag is string tag && tag == "animated") return;
            cell.Tag = "animated";

            cell.RenderTransformOrigin = new Point(0.5, 0.5);
            var move = new TranslateTransform(0, 300);
            cell.RenderTransform = move;
            cell.Opacity = 0;

            var begin = TimeSpan.FromMilliseconds(index * 250);

            var rise = new DoubleAnimation(300, 0, TimeSpan.FromMilliseconds(700))
            {
                BeginTime = begin,
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 }
            };
            var appear = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(500))
            {
                BeginTime = begin
            };

            move.BeginAnimation(TranslateTransform.YProperty, rise);
            cell.BeginAnimation(OpacityProperty, appear);
        }

        // ---------- вспомогательное для изображений ----------

        /// <summary>Загрузить изображение из папки ресурсов рядом с exe.</summary>
        private static ImageSource? LoadImage(string fileName)
        {
            var path = Path.Combine(AppContext.BaseDirectory, fileName);
            return File.Exists(path) ? LoadImageFromPath(path) : null;
        }

        private static ImageSource? LoadImageFromPath(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Круглая заглушка с инициалами, если фото нет.</summary>
        private static DrawingImage CreatePlaceholder(string fullName)
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string initials = parts.Length >= 2 ? $"{parts[0][0]}{parts[1][0]}" :
                              parts.Length == 1 ? parts[0][..Math.Min(2, parts[0].Length)] : "?";

            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0x2A, 0x40, 0x8C)), null,
                    new Point(40, 40), 40, 40);
                var typeface = new Typeface(new FontFamily("Segoe UI"),
                    FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
                var ft = new FormattedText(initials.ToUpper(),
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight, typeface, 26, Brushes.White, 1.0);
                dc.DrawText(ft, new Point(40 - ft.Width / 2, 40 - ft.Height / 2));
            }

            var rtb = new RenderTargetBitmap(80, 80, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();

            var dg = new DrawingGroup();
            dg.Children.Add(new ImageDrawing(rtb, new Rect(0, 0, 80, 80)));
            return new DrawingImage(dg);
        }
    }
}
