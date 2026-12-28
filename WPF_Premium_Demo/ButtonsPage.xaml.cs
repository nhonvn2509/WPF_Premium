using System.Windows.Controls;

namespace WPF_Premium_Demo;

public partial class ButtonsPage : UserControl
{
    public ButtonsPage()
    {
        InitializeComponent();
        ButtonsSegmented.ItemsSource = new[] { "Tất cả", "Truy vấn", "Tệp tin", "Phân tích" };
    }
}
