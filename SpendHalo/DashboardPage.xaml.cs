


using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace SpendHalo
{
    public partial class DashboardPage : ContentPage
    {
        private bool _loggingOut = false;

        public DashboardPage()
        {
            InitializeComponent();
        }

        // Load Dashboard whenever it opens
        protected override async void OnAppearing()
        {
            base.OnAppearing();

            try
            {
                // Prevent access without login
                if (string.IsNullOrWhiteSpace(
                    CurrentSession.Username))
                {
                    LoadDashboard();

                    await Shell.Current.GoToAsync("..");

                    return;
                }

                LoadDashboard();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                await DisplayAlertAsync(
                    "Error",
                    "Unable to load Dashboard.",
                    "OK");
            }
        }

        // Load all Dashboard information
        private void LoadDashboard()
        {
            HistoryLayout.Children.Clear();

            BalanceLabel.Text = "0.00";
            IncomeLabel.Text = "0.00";
            ExpenseLabel.Text = "0.00";

            BalanceStatusLabel.Text =
                "Your remaining money";

            string? username = CurrentSession.Username;

            if (string.IsNullOrWhiteSpace(username))
                return;

            WelcomeLabel.Text = $"Welcome, {username}!";

            var transactions =
                TransactionStorage.GetForUser(username);

            // Calculate total income
            decimal income = transactions
                .Where(t => t.Type == "Income")
                .Sum(t => t.Amount);

            // Calculate total expenses
            decimal expense = transactions
                .Where(t => t.Type == "Expense")
                .Sum(t => t.Amount);

            // Calculate remaining balance
            decimal balance = income - expense;

            // Get user's preferred currency
            string currency =
                CurrentSession.GetCurrencyCode();

            string prefix =
                string.IsNullOrWhiteSpace(currency)
                    ? ""
                    : currency + " ";

            IncomeLabel.Text = prefix +
                income.ToString(
                    "N2", CultureInfo.InvariantCulture);

            ExpenseLabel.Text = prefix +
                expense.ToString(
                    "N2", CultureInfo.InvariantCulture);

            BalanceLabel.Text = prefix +
                balance.ToString(
                    "N2", CultureInfo.InvariantCulture);

            BalanceStatusLabel.Text =
                balance < 0
                    ? "Please correct earlier transactions."
                    : "Your remaining money";

            // Show message if no transactions exist
            if (transactions.Count == 0)
            {
                HistoryLayout.Children.Add(
                    new Label
                    {
                        Text = "No transactions recorded yet.",
                        TextColor = Color.FromArgb("#64748B"),
                        FontSize = 14
                    });

                return;
            }

            // Show transaction history
            foreach (var transaction in transactions
                .AsEnumerable()
                .Reverse()
                .OrderByDescending(t => t.Date))
            {
                CreateTransactionCard(
                    transaction, prefix);
            }
        }

        // Create a transaction card
        private void CreateTransactionCard(
            MoneyTransaction transaction,
            string currency)
        {
            bool isIncome =
                transaction.Type == "Income";

            string sign = isIncome ? "+" : "-";

            // Category
            var categoryLabel = new Label
            {
                Text = transaction.Category,
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#172033")
            };

            // Amount
            var amountLabel = new Label
            {
                Text = sign + currency +
                    transaction.Amount.ToString(
                        "N2",
                        CultureInfo.InvariantCulture),

                FontSize = 20,
                FontAttributes = FontAttributes.Bold,

                TextColor = isIncome
                    ? Color.FromArgb("#15803D")
                    : Color.FromArgb("#DC2626")
            };

            // Transaction details
            var detailsLabel = new Label
            {
                Text = transaction.Type + " | " +
                    transaction.Date.ToString(
                        "dd MMM yyyy"),

                FontSize = 13,
                TextColor = Color.FromArgb("#64748B")
            };

            // Edit button
            var editButton = new Button
            {
                Text = "Edit",
                BackgroundColor =
                    Color.FromArgb("#2563EB"),

                TextColor = Colors.White,
                CornerRadius = 8,

                IsEnabled = !string.IsNullOrEmpty(
                    transaction.Id)
            };

            editButton.Clicked += async (sender, e) =>
            {
                editButton.IsEnabled = false;

                try
                {
                    await EditTransaction(transaction.Id);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(ex);

                    await DisplayAlertAsync(
                        "Error",
                        "Unable to open transaction.",
                        "OK");
                }
                finally
                {
                    editButton.IsEnabled = true;
                }
            };

            // Delete button
            var deleteButton = new Button
            {
                Text = "Delete",
                BackgroundColor =
                    Color.FromArgb("#DC2626"),

                TextColor = Colors.White,
                CornerRadius = 8,

                IsEnabled = !string.IsNullOrEmpty(
                    transaction.Id)
            };

            deleteButton.Clicked += async (sender, e) =>
            {
                deleteButton.IsEnabled = false;

                try
                {
                    await DeleteTransaction(transaction);
                }
                finally
                {
                    deleteButton.IsEnabled = true;
                }
            };

            // Place buttons horizontally
            var buttonLayout = new HorizontalStackLayout
            {
                Spacing = 10
            };

            buttonLayout.Children.Add(editButton);
            buttonLayout.Children.Add(deleteButton);

            // Transaction card design
            var cardLayout = new VerticalStackLayout
            {
                Padding = 15,
                Spacing = 8,
                BackgroundColor = Colors.White
            };

            cardLayout.Children.Add(categoryLabel);
            cardLayout.Children.Add(amountLabel);
            cardLayout.Children.Add(detailsLabel);

            // Show description if available
            if (!string.IsNullOrWhiteSpace(
                transaction.Description))
            {
                cardLayout.Children.Add(
                    new Label
                    {
                        Text = transaction.Description,

                        TextColor =
                            Color.FromArgb("#475569")
                    });
            }

            cardLayout.Children.Add(buttonLayout);

            HistoryLayout.Children.Add(cardLayout);
        }

        // Edit existing transaction
        private async Task EditTransaction(string id)
        {
            if (string.IsNullOrWhiteSpace(
                CurrentSession.Username))
                return;

            await Shell.Current.GoToAsync(
                "AddTransactionPage?id=" +
                Uri.EscapeDataString(id));
        }

        // Delete existing transaction
        private async Task DeleteTransaction(
            MoneyTransaction transaction)
        {
            string? username =
                CurrentSession.Username;

            if (string.IsNullOrWhiteSpace(username))
                return;

            bool confirmed = await DisplayAlertAsync(
                "Delete Transaction",

                "Are you sure you want to delete " +
                "this transaction?",

                "Delete",
                "Cancel");

            if (!confirmed ||
                !string.Equals(
                    username,
                    CurrentSession.Username,
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                bool deleted =
                    TransactionStorage.TryDelete(
                        username,
                        transaction.Id,
                        out decimal balance);

                if (!deleted)
                {
                    await DisplayAlertAsync(
                        "Cannot Delete",

                        "Deleting this transaction would " +
                        "create or worsen a negative balance.",

                        "OK");

                    return;
                }

                LoadDashboard();

                await DisplayAlertAsync(
                    "Success",
                    "Transaction deleted successfully!",
                    "OK");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                await DisplayAlertAsync(
                    "Error",
                    "Unable to delete transaction.",
                    "OK");
            }
        }

        // Add Income button
        private async void OnAddIncomeClicked(
            object? sender, EventArgs e)
        {
            if (_loggingOut ||
                string.IsNullOrWhiteSpace(
                    CurrentSession.Username))
                return;

            await Shell.Current.GoToAsync(
                "AddTransactionPage?type=Income");
        }

        // Add Expense button
        private async void OnAddExpenseClicked(
            object? sender, EventArgs e)
        {
            if (_loggingOut ||
                string.IsNullOrWhiteSpace(
                    CurrentSession.Username))
                return;

            await Shell.Current.GoToAsync(
                "AddTransactionPage?type=Expense");
        }

        // Logout button
        private async void OnLogoutClicked(
            object? sender, EventArgs e)
        {
            if (_loggingOut)
                return;

            _loggingOut = true;

            try
            {
                bool confirmed =
                    await DisplayAlertAsync(
                        "Logout",

                        "Are you sure you want to logout?",

                        "Logout",
                        "Cancel");

                if (!confirmed)
                    return;

                // Clear login session
                CurrentSession.Username = null;

                // Clear displayed financial data
                LoadDashboard();

                // Return to Login Page
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                await DisplayAlertAsync(
                    "Logout Error",
                    "Unable to return to Login Page.",
                    "OK");
            }
            finally
            {
                _loggingOut = false;
            }
        }
    }
}

