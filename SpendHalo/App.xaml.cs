using Microsoft.Extensions.DependencyInjection;

namespace SpendHalo
{
    public partial class App : Application
    {

        public App()
        {
            InitializeComponent();

            XmlStorage.CreateUsersFile();
        }


        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}