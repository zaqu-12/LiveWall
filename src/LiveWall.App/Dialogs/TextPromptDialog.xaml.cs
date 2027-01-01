using System;
using System.Windows;

namespace LiveWall.App.Dialogs
{
    public partial class TextPromptDialog : ChromeWindow
    {
        private readonly Func<string, string> _validator;

        internal TextPromptDialog(
            string title,
            string heading,
            string description,
            string initialText,
            string confirmText,
            Func<string, string> validator)
        {
            InitializeComponent();
            Title = title;
            HeadingText.Text = heading ?? title;
            DescriptionText.Text = description ?? string.Empty;
            DescriptionText.Visibility = string.IsNullOrWhiteSpace(description) ? Visibility.Collapsed : Visibility.Visible;
            InputBox.Text = initialText ?? string.Empty;
            ConfirmButton.Content = confirmText ?? "确定";
            _validator = validator;
        }

        public string Result { get; private set; }

        public static string Show(
            Window owner,
            string title,
            string heading,
            string description,
            string initialText,
            string confirmText,
            Func<string, string> validator)
        {
            var dialog = new TextPromptDialog(title, heading, description, initialText, confirmText, validator)
            {
                Owner = owner
            };
            return dialog.ShowDialog() == true ? dialog.Result : null;
        }

        private void Dialog_Loaded(object sender, RoutedEventArgs e)
        {
            InputBox.Focus();
            InputBox.SelectAll();
        }

        private void InputBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (ErrorText != null) ErrorText.Visibility = Visibility.Collapsed;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            string value = (InputBox.Text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                ShowError("名称不能为空。");
                return;
            }
            if (value.Length > 40)
            {
                ShowError("名称不能超过 40 个字符。");
                return;
            }
            if (_validator != null)
            {
                string error = _validator(value);
                if (!string.IsNullOrEmpty(error))
                {
                    ShowError(error);
                    return;
                }
            }
            Result = value;
            DialogResult = true;
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
            InputBox.Focus();
        }
    }
}
