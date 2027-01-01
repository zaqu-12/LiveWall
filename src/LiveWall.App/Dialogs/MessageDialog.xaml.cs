using System;
using System.Windows;
using System.Windows.Media;

namespace LiveWall.App.Dialogs
{
    public partial class MessageDialog : ChromeWindow
    {
        private bool _destructive;

        internal MessageDialog(string title, string message, string primaryText, string cancelText, bool error, bool destructive)
        {
            InitializeComponent();
            Title = title;
            HeadingText.Text = title;
            MessageText.Text = message ?? string.Empty;
            PrimaryButton.Content = primaryText ?? "知道了";
            PrimaryButton.IsDefault = !destructive;
            CancelButton.Content = cancelText ?? "取消";
            CancelButton.Visibility = cancelText == null ? Visibility.Collapsed : Visibility.Visible;
            _destructive = destructive;

            if (error || destructive)
            {
                IconGlyph.Text = error ? "\uE783" : "\uE7BA";
                IconGlyph.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "DangerBrush");
                IconBorder.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "DangerSoftBrush");
            }
            else
            {
                IconGlyph.Text = "\uE946";
                IconGlyph.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "AccentTextBrush");
                IconBorder.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "AccentSoftBrush");
            }

            if (destructive)
            {
                PrimaryButton.SetResourceReference(StyleProperty, "DangerButton");
            }
        }

        public static void ShowError(Window owner, string title, string message)
        {
            var dialog = new MessageDialog(title, message, "知道了", null, true, false) { Owner = owner };
            dialog.ShowDialog();
        }

        public static void ShowInfo(Window owner, string title, string message)
        {
            var dialog = new MessageDialog(title, message, "知道了", null, false, false) { Owner = owner };
            dialog.ShowDialog();
        }

        public static bool ShowConfirm(
            Window owner,
            string title,
            string message,
            string confirmText,
            string cancelText = "取消",
            bool destructive = false)
        {
            var dialog = new MessageDialog(title, message, confirmText, cancelText, false, destructive) { Owner = owner };
            return dialog.ShowDialog() == true;
        }

        private void Dialog_Loaded(object sender, RoutedEventArgs e)
        {
            if (_destructive && CancelButton.Visibility == Visibility.Visible) CancelButton.Focus();
            else PrimaryButton.Focus();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Primary_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
