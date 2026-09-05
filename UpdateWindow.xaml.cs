
using System.Windows;

namespace Finland_Client
{
    public partial class UpdateWindow : Window
    {
        public bool UpdateNow { get; private set; }

        public UpdateWindow(
            string currentVersion,
            string newVersion)
        {
            InitializeComponent();

            VersionText.Text =
                $"Version {currentVersion} → {newVersion}";
        }

        private void UpdateButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            UpdateNow = true;
            DialogResult = true;
        }

        private void LaterButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            UpdateNow = false;
            DialogResult = false;
        }
    }
}
