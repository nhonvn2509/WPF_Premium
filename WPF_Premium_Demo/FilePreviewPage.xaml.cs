using System.IO;
using System.Windows;
using System.Windows.Controls;
using Windows.Media.SpeechSynthesis;
using WPF_Premium.Subtitles;

namespace WPF_Premium_Demo;

public partial class FilePreviewPage : UserControl
{
    public FilePreviewPage()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateOfflineModelStatus();
    }

    private void UpdateOfflineModelStatus()
    {
        var modelPath = OfflineAudioSubtitleService.ResolveDefaultModelPath();
        OfflineModelStatusText.Text = modelPath is not null
            ? $"Model phụ đề offline sẵn sàng: {Path.GetFileName(modelPath)} (hỗ trợ Tiếng Anh, Tiếng Trung & tự động nhận diện)"
            : "Chưa tìm thấy tệp model Whisper (.bin) trong thư mục Models.";
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        FilePreview.Browse();
    }

    private async void DemoEnglishAudioButton_Click(object sender, RoutedEventArgs e)
    {
        DemoEnglishAudioButton.IsEnabled = false;
        try
        {
            var samplePath = Path.Combine(Path.GetTempPath(), "wpf_premium_demo_en.wav");
            if (!File.Exists(samplePath))
            {
                using var synth = new SpeechSynthesizer();
                using var stream = await synth.SynthesizeTextToStreamAsync(
                    "Welcome to WPF Premium offline audio subtitles. " +
                    "This feature works completely offline without any internet connection, supporting both English and Chinese.");
                await using var input = stream.AsStreamForRead();
                await using var output = File.Create(samplePath);
                await input.CopyToAsync(output);
            }

            FilePreview.LoadFile(samplePath);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tạo tệp âm thanh mẫu: {ex.Message}", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            DemoEnglishAudioButton.IsEnabled = true;
        }
    }

    public void LoadFile(string path) => FilePreview.LoadFile(path);
}
