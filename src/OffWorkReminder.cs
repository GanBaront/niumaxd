using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NiuMa
{
    internal sealed class OffWorkReminder
    {
        static DateTime lastShown = DateTime.MinValue;
        static Window popup;

        internal string Due(AppSettings settings, DateTime now)
        {
            if (!settings.OffWorkNotify) return null;
            DateTime minute = now.Date.AddHours(now.Hour).AddMinutes(now.Minute);
            if (minute == lastShown) return null;

            TimeSpan end, noon, start;
            if (!AppSettings.TryParseTime(settings.EndTime, out end)) return null;
            bool evening = minute.TimeOfDay == end;
            if (!evening && (!AppSettings.TryParseTime(settings.LunchStart, out noon)
                || minute.TimeOfDay != noon || noon >= end
                || !AppSettings.TryParseTime(settings.StartTime, out start) || noon <= start))
                return null;
            if (!Engine.IsWorkDay(settings, now)) return null;

            lastShown = minute;
            return evening ? "晚上" : "中午";
        }

        // 所有进程共用一个时间戳，独占打开以防同时读到旧值。
        static bool ClaimMinute(DateTime minute)
        {
            try
            {
                Directory.CreateDirectory(AppSettings.Dir);
                string path = Path.Combine(AppSettings.Dir, "last-reminder");
                using (var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                {
                    byte[] bytes = new byte[sizeof(long)];
                    if (file.Read(bytes, 0, bytes.Length) == bytes.Length &&
                        BitConverter.ToInt64(bytes, 0) == minute.Ticks) return false;
                    file.Position = 0;
                    file.Write(BitConverter.GetBytes(minute.Ticks), 0, bytes.Length);
                    return true;
                }
            }
            catch (IOException ex)
            {
                // 其他进程正在处理。其他磁盘故障仍保留进程内提醒。
                return (ex.HResult & 0xffff) != 32;
            }
            catch (UnauthorizedAccessException) { return true; }
        }

        internal void Check(AppSettings settings, DateTime now)
        {
            string period = Due(settings, now);
            if (period == null || !ClaimMinute(lastShown)) return;
            if (popup != null) popup.Close();
            popup = CreateWindow(period, now);
            popup.Closed += (s, e) => popup = null;
            popup.Show();
        }

        static Window CreateWindow(string period, DateTime now)
        {
            var window = new Window
            {
                Title = period + "下班时间到",
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize, WindowStyle = WindowStyle.None,
                AllowsTransparency = true, Background = Brushes.Transparent,
                Topmost = true, ShowInTaskbar = false, UseLayoutRounding = true
            };
            var body = new StackPanel { Margin = new Thickness(32, 24, 32, 24) };
            var time = Ui.T(period + "   ·   " + now.ToString("HH:mm"), 16, Ui.Blue, FontWeights.Bold);
            var title = Ui.T("下班时间到！", 28, Ui.Ink, FontWeights.Bold);
            title.Margin = new Thickness(0, 8, 0, 6);
            var message = Ui.T(period == "中午" ? "先去吃饭吧，午休愉快。" : "今天辛苦了，早点回家休息吧。", 14, Ui.Sub);
            foreach (var line in new[] { time, title, message })
            {
                line.TextAlignment = TextAlignment.Center;
                body.Children.Add(line);
            }
            var close = new Button
            {
                Content = Ui.T("知道了", 15, Ui.Blue, FontWeights.Bold),
                Template = Ui.FlatTemplate(), Background = Ui.B("#B9DFFF"),
                Width = 154, Height = 38, Margin = new Thickness(0, 22, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            close.Click += (s, e) => window.Close();
            window.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) window.Close(); };
            body.Children.Add(close);
            window.Content = new Border
            {
                Child = body, MinWidth = 332, CornerRadius = new CornerRadius(18),
                Background = new LinearGradientBrush(Ui.B("#CBEAFF").Color, Colors.White, 90),
                BorderBrush = Ui.B("#8AC8F5"), BorderThickness = new Thickness(1),
                Margin = new Thickness(14),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                { BlurRadius = 14, ShadowDepth = 3, Color = Ui.B("#235685").Color, Opacity = 0.25 }
            };
            return window;
        }
    }
}
