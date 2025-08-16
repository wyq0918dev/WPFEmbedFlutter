using System.Windows;

namespace WPFEmbedFlutter
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            string flutterPath = "C:\\Users\\81509\\Desktop\\feos\\freefeos_example.exe";
            HostContainer.Child = new ExeEmbedHost(flutterPath);
        }
    }
}