using System.Windows.Controls;

namespace BrainWaves.View
{
    public partial class Settings : Page
    {
        private void OnOutputsOpened(object sender, System.EventArgs e) =>
            ((ViewModel.SettingsViewModel)DataContext).RefreshOutputs();

        public Settings()
        {
            InitializeComponent();
        }
    }
}
