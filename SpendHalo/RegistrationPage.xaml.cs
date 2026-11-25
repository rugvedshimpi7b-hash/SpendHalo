namespace SpendHalo;

public partial class RegistrationPage : ContentPage
{
    public RegistrationPage()
    {
        InitializeComponent();
    }

    private async void OnRegisterClicked(object? sender, EventArgs e)
    {
        string name = FullNameEntry.Text?.Trim() ?? "";
        string username = UsernameEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";
        string confirm = ConfirmPasswordEntry.Text ?? "";

        string currency =
            CurrencyPicker.SelectedItem?.ToString() ?? "";

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(confirm) ||
            string.IsNullOrWhiteSpace(currency))
        {
            await DisplayAlertAsync(
                "Error", "Please fill all fields.", "OK");
            return;
        }

        if (password.Length < 8)
        {
            await DisplayAlertAsync(
                "Error", "Password must be at least 8 characters.", "OK");
            return;
        }

        if (password != confirm)
        {
            await DisplayAlertAsync(
                "Error", "Passwords do not match.", "OK");
            return;
        }

        try
        {
            bool success = await Task.Run(() =>
                XmlStorage.RegisterUser(
                    name, username, password, currency));

            if (!success)
            {
                await DisplayAlertAsync(
                    "Error", "Username already exists.", "OK");
                return;
            }

            await DisplayAlertAsync(
                "Success", "Account created successfully!", "OK");

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);

            await DisplayAlertAsync(
                "Error", "Registration failed.", "OK");
        }
    }
  private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
