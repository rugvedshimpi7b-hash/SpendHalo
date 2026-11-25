
namespace SpendHalo
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(
                nameof(RegistrationPage),
                typeof(RegistrationPage));

            Routing.RegisterRoute(
                nameof(DashboardPage),
                typeof(DashboardPage));

            Routing.RegisterRoute(
                nameof(AddTransactionPage),
                typeof(AddTransactionPage));
        }
    }
}

