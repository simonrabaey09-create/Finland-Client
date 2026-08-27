using System.Windows;

namespace Finland_Client
{
    public partial class ProfileNameWindow : Window
    {
        public string ProfileName { get; private set; } = string.Empty;


    public ProfileNameWindow()
        {
            InitializeComponent();

            Loaded += ProfileNameWindow_Loaded;
        }

        private void ProfileNameWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            ProfileNameTextBox.Focus();

            ProfileNameTextBox.CaretIndex =
                ProfileNameTextBox.Text.Length;
        }

        private void CreateButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string name =
                ProfileNameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(
                    "Please enter a profile name.",
                    "Create Profile",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ProfileNameTextBox.Focus();

                return;
            }

            ProfileName = name;

            DialogResult = true;
        }

        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }


}
