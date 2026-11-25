
using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace SpendHalo
{
    public partial class LoginPage : ContentPage
    {
        private bool _isLoggingIn = false;

        public LoginPage()
        {
            InitializeComponent();
        }

        // Clear session whenever Login Page opens
        protected override void OnAppearing()
        {
            base.OnAppearing();

            CurrentSession.Username = null;

            PasswordEntry.Text = string.Empty;
        }

        // Login button
        private async void OnLoginClicked(
            object? sender, EventArgs e)
        {
            // Prevent multiple login attempts
            if (_isLoggingIn)
                return;

            string username =
                UsernameEntry.Text?.Trim() ?? "";

            string password =
                PasswordEntry.Text ?? "";

            // Validate username
            if (string.IsNullOrWhiteSpace(username))
            {
                await DisplayAlertAsync(
                    "Username Required",
                    "Please enter your username.",
                    "OK");

                return;
            }

            // Validate password
            if (string.IsNullOrWhiteSpace(password))
            {
                await DisplayAlertAsync(
                    "Password Required",
                    "Please enter your password.",
                    "OK");

                return;
            }

            _isLoggingIn = true;

            Button? loginButton = sender as Button;

            if (loginButton != null)
                loginButton.IsEnabled = false;

            try
            {
                // Verify registered user
                bool valid = await Task.Run(() =>
                    XmlStorage.VerifyLogin(
                        username, password));

                if (valid)
                {
                    // Create login session
                    CurrentSession.Username = username;

                    // Clear password from input
                    PasswordEntry.Text = string.Empty;

                    // Open Dashboard
                    await Shell.Current.GoToAsync(
                        nameof(DashboardPage));
                }
                else
                {
                    CurrentSession.Username = null;

                    await DisplayAlertAsync(
                        "Login Failed",

                        "Incorrect username or password.",

                        "OK");
                }
            }
            catch (Exception ex)
            {
                CurrentSession.Username = null;

                System.Diagnostics.Debug.WriteLine(
                    ex.ToString());

                await DisplayAlertAsync(
                    "Login Error",

                    "Something went wrong during login. " +
                    "Please try again.",

                    "OK");
            }
            finally
            {
                _isLoggingIn = false;

                if (loginButton != null)
                    loginButton.IsEnabled = true;
            }
        }

        // Create New Account button
            private async void OnRegisterClicked(
            object? sender, EventArgs e)
        {
            if (_isLoggingIn)
                return;

            try
            {
                await Shell.Current.GoToAsync(
                    nameof(RegistrationPage));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                await DisplayAlertAsync(
                    "Error",
                    "Unable to open Registration Page.",
                    "OK");
            }
        }

    }
}
