using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using LiveWall.Core.Models;

namespace LiveWall.App.Dialogs
{
    public partial class ImportSummaryDialog : ChromeWindow
    {
        private ImportSummaryDialog(ImportResult result)
        {
            InitializeComponent();
            int imported = result.ImportedCount;
            int duplicates = result.DuplicateCount;
            int failures = result.FailureCount;

            string title;
            string summary;
            if (imported > 0)
            {
                title = failures > 0 ? "部分文件未导入" : "导入完成";
                summary = "成功导入 " + imported + " 张壁纸。";
                if (duplicates > 0) summary += "跳过 " + duplicates + " 个重复文件。";
                if (failures > 0) summary += failures + " 个文件未导入。";
            }
            else if (failures > 0)
            {
                title = duplicates > 0 ? "没有新增壁纸，部分文件未导入" : "导入失败";
                summary = "没有导入新的壁纸。";
                if (duplicates > 0) summary += duplicates + " 个文件已在素材库中。";
                if (failures > 0) summary += failures + " 个文件未导入。";
            }
            else if (duplicates > 0)
            {
                title = "没有新增壁纸";
                summary = "所选的 " + duplicates + " 个文件已经在素材库中，无需重复导入。";
            }
            else
            {
                title = "没有选择文件";
                summary = "没有可导入的文件。";
            }
            Title = title;
            HeadingText.Text = title;
            SummaryText.Text = summary;

            if (imported > 0)
            {
                AddSection("已加入素材库", "TextBrush", result.Imported.Select(i => i.Title).ToList());
            }
            if (duplicates > 0)
            {
                AddSection("已跳过重复文件", "Text2Brush", result.Duplicates.ToList());
            }
            if (failures > 0)
            {
                AddSection("未导入", "DangerBrush", result.Failures.Select(f => f.FileName + "：" + f.Reason).ToList());
            }
            DetailsBorder.Visibility = DetailsPanel.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AddSection(string heading, string colorKey, IList<string> lines)
        {
            var title = new TextBlock
            {
                Text = heading + "（" + lines.Count + "）",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, DetailsPanel.Children.Count == 0 ? 0 : 12, 0, 5)
            };
            title.SetResourceReference(TextElement.ForegroundProperty, colorKey == "DangerBrush" ? "DangerBrush" : "Text2Brush");
            DetailsPanel.Children.Add(title);

            int shown = 0;
            foreach (string line in lines)
            {
                if (shown >= 20) break;
                var text = new TextBlock
                {
                    Text = "· " + line,
                    FontSize = 12,
                    LineHeight = 19,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 0, 0, 2)
                };
                text.SetResourceReference(TextElement.ForegroundProperty, colorKey);
                DetailsPanel.Children.Add(text);
                shown++;
            }
            if (lines.Count > shown)
            {
                var more = new TextBlock
                {
                    Text = "…以及另外 " + (lines.Count - shown) + " 项",
                    FontSize = 11.5,
                    Margin = new Thickness(2, 2, 0, 0)
                };
                more.SetResourceReference(TextElement.ForegroundProperty, "Text3Brush");
                DetailsPanel.Children.Add(more);
            }
        }

        public static void Show(Window owner, ImportResult result)
        {
            var dialog = new ImportSummaryDialog(result) { Owner = owner };
            dialog.ShowDialog();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
