using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SihyuPOSPayroll.Models;
using SihyuPOSPayroll.Services;

namespace SihyuPOSPayroll.Views.Layouts
{
    /// <summary>
    /// Interaction logic for MainLayout.xaml
    /// </summary>
    public partial class MainLayout : UserControl
    {
        // Tracks the sidebar visibility state
        private bool isSidebarVisible = true;
        private readonly OwnerNotificationService _notificationService = new();
        private readonly DispatcherTimer _notificationTimer;

        /// <summary>
        /// Initializes the MainLayout component.
        /// </summary>
        public MainLayout()
        {
            InitializeComponent();
            _notificationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _notificationTimer.Tick += (_, _) => RefreshNotifications();
            Loaded += MainLayout_Loaded;
            Unloaded += MainLayout_Unloaded;
        }

        private void MainLayout_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshNotifications();
            _notificationTimer.Start();
        }

        private void MainLayout_Unloaded(object sender, RoutedEventArgs e) => _notificationTimer.Stop();

        private void NotificationButton_Click(object sender, RoutedEventArgs e)
        {
            RefreshNotifications();
            NotificationPopup.IsOpen = true;
        }

        private void RefreshNotifications_Click(object sender, RoutedEventArgs e) => RefreshNotifications();

        private void RefreshNotifications()
        {
            var notifications = _notificationService.GetNotifications();
            NotificationList.Items.Clear();
            foreach (var notification in notifications)
                NotificationList.Items.Add(CreateNotificationRow(notification));

            var urgentCount = notifications.Count(n => n.Severity != OwnerNotificationSeverity.Info);
            NotificationBadge.Visibility = urgentCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            NotificationBadgeText.Text = urgentCount > 9 ? "9+" : urgentCount.ToString();
        }

        private static FrameworkElement CreateNotificationRow(OwnerNotification notification)
        {
            var color = notification.Severity switch
            {
                OwnerNotificationSeverity.Critical => "#DC2626",
                OwnerNotificationSeverity.Warning => "#D97706",
                _ => "#15803D"
            };

            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var title = new TextBlock
            {
                Text = notification.Title,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color))
            };
            var message = new TextBlock
            {
                Text = notification.Message,
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(55, 65, 81)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0)
            };
            panel.Children.Add(title);
            panel.Children.Add(message);
            return new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(229, 231, 235)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(2, 10, 2, 10),
                Child = panel
            };
        }

        /// <summary>
        /// Handles the sidebar toggle button click.
        /// Shows or hides the sidebar and adjusts the column width.
        /// </summary>
        private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
        {
            isSidebarVisible = !isSidebarVisible;

            if (SidebarControl != null && SidebarColumn != null)
            {
                SidebarControl.Visibility = isSidebarVisible ? Visibility.Visible : Visibility.Collapsed;
                SidebarColumn.Width = isSidebarVisible ? new GridLength(250) : new GridLength(0);
            }

            // Flip the arrow icon: ← when open, → when collapsed
            if (ToggleIcon != null)
                ToggleIcon.Text = isSidebarVisible ? "‹" : "›";

            if (SidebarToggleBtn != null)
                SidebarToggleBtn.ToolTip = isSidebarVisible ? "Collapse sidebar" : "Expand sidebar";
        }
    }
}
