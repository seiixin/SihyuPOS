using SihyuPOSPayroll.ViewModels;
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Collections.Generic;
using System.Linq;

namespace SihyuPOSPayroll.Views.Admin.Payslip_Requests
{
    public partial class Payslip : UserControl
    {
        private AdminPayslipViewModel viewModel;

        public Payslip()
        {
            InitializeComponent();
            viewModel = new AdminPayslipViewModel();
            this.DataContext = viewModel;
            Loaded += Payslip_Loaded;
        }

        private void Payslip_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateFilterVisuals();
            var sortButton = FindVisualChildren<Button>(this).FirstOrDefault(b => b.Content?.ToString()?.Contains("SortLabel", StringComparison.Ordinal) == true);
            if (sortButton != null) sortButton.Content = $"↕  {viewModel.SortLabel}";
            viewModel.LoadPayslipRequestsFromDatabase();
        }

        private void StatusCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement card && card.Tag is string filter)
            {
                viewModel.SetStatusFilter(filter);
                UpdateFilterVisuals();
            }
        }

        private void FilterPill_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement pill && pill.Tag is string filter)
            {
                viewModel.SetStatusFilter(filter);
                UpdateFilterVisuals();
            }
        }

        private void SortDate_Click(object sender, RoutedEventArgs e)
        {
            viewModel.ToggleSort();
            if (sender is Button button) button.Content = $"↕  {viewModel.SortLabel}";
        }

        private void UpdateFilterVisuals()
        {
            var buttons = new[] { FilterAll, FilterPending, FilterApproved, FilterDenied, FilterDone };
            foreach (var button in buttons)
            {
                var active = Equals(button.Tag, viewModel.StatusFilter);
                button.Background = active ? Brushes.White : Brushes.Transparent;
                button.Foreground = active ? Brush("#047857") : Brush("#475569");
                button.BorderBrush = active ? Brush("#D1D5DB") : Brushes.Transparent;
                button.BorderThickness = active ? new Thickness(1) : new Thickness(0);
            }
        }

        private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root) where T : DependencyObject
        {
            if (root == null) yield break;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T match) yield return match;
                foreach (var descendant in FindVisualChildren<T>(child)) yield return descendant;
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (viewModel != null && sender is TextBox tb)
            {
                viewModel.FilterPayslipRequests(tb.Text);
            }
        }

        private void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Handle selection changes if needed
        }
    }

    // Simple converter for string to visibility
    public class StringToVisibilityConverter : IValueConverter
    {
        public static readonly StringToVisibilityConverter Instance = new StringToVisibilityConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str && !string.IsNullOrEmpty(str))
                return Visibility.Visible;
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
