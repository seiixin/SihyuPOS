using System.Windows;

namespace SihyuPOSPayroll.Views.Dialogs
{
    public partial class VoidReceiptDialog : Window
    {
        public string Reason => ReasonBox.Text.Trim();

        public VoidReceiptDialog()
        {
            InitializeComponent();
            Loaded += (_, _) => { ReasonBox.Focus(); };
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            if (Reason.Length < 3)
            {
                MessageBox.Show("Please enter a reason for the void/refund.", "Reason required",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                ReasonBox.Focus();
                return;
            }
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
