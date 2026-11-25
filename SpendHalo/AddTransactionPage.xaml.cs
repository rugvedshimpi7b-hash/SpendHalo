
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Maui.Controls;

namespace SpendHalo
{
    public partial class AddTransactionPage :
        ContentPage, IQueryAttributable
    {
        private string _transactionType = "";
        private string _editId = "";
        private bool _saving = false;

        public AddTransactionPage()
        {
            InitializeComponent();
        }

        // Receive navigation information
        public void ApplyQueryAttributes(
            IDictionary<string, object> query)
        {
            _transactionType = "";
            _editId = "";

            SaveButton.IsEnabled = false;

            // Edit mode
            if (query.TryGetValue(
                "id", out object? idValue))
            {
                string? id = idValue?.ToString();

                if (!string.IsNullOrEmpty(id))
                    LoadExistingTransaction(id);

                return;
            }

            // Add mode
            if (query.TryGetValue(
                "type", out object? typeValue))
            {
                string? type = typeValue?.ToString();

                if (type == "Income" || type == "Expense")
                {
                    _transactionType = type;

                    Title = "Add " + type;

                    TransactionTypeLabel.Text =
                        "Add " + type;

                    SaveButton.Text = "Save Transaction";

                    LoadCategories();

                    SaveButton.IsEnabled = true;
                }
            }
        }

        // Load categories
        private void LoadCategories()
        {
            CategoryPicker.Items.Clear();

            if (_transactionType == "Income")
            {
                CategoryPicker.Items.Add("Salary");
                CategoryPicker.Items.Add("Pocket Money");
                CategoryPicker.Items.Add("Freelancing");
                CategoryPicker.Items.Add("Business");
                CategoryPicker.Items.Add("Gifts");
                CategoryPicker.Items.Add("Asset Sale");
                CategoryPicker.Items.Add("Other");
            }
            else if (_transactionType == "Expense")
            {
                CategoryPicker.Items.Add("Food");
                CategoryPicker.Items.Add("Shopping");
                CategoryPicker.Items.Add("Travel");
                CategoryPicker.Items.Add("Bills");
                CategoryPicker.Items.Add("Education");
                CategoryPicker.Items.Add("Medical");
                CategoryPicker.Items.Add("Rent");
                CategoryPicker.Items.Add("Other");
            }

            CategoryPicker.SelectedIndex = -1;
        }

        // Load old details for editing
        private void LoadExistingTransaction(string id)
        {
            string? username = CurrentSession.Username;

            if (string.IsNullOrWhiteSpace(username))
                return;

            try
            {
                var transaction =
                    TransactionStorage.GetForUser(username)
                        .FirstOrDefault(t => t.Id == id);

                if (transaction == null)
                {
                    TransactionTypeLabel.Text =
                        "Transaction not found";

                    return;
                }

                _editId = transaction.Id;
                _transactionType = transaction.Type;

                Title = "Edit " + _transactionType;

                TransactionTypeLabel.Text =
                    "Edit " + _transactionType;

                LoadCategories();

                AmountEntry.Text =
                    transaction.Amount.ToString(
                        CultureInfo.CurrentCulture);

                // Preserve older saved categories
                if (!CategoryPicker.Items.Contains(
                    transaction.Category))
                {
                    CategoryPicker.Items.Add(
                        transaction.Category);
                }

                CategoryPicker.SelectedItem =
                    transaction.Category;

                DescriptionEntry.Text =
                    transaction.Description;

                TransactionDatePicker.Date =
                    transaction.Date;

                SaveButton.Text = "Update Transaction";

                SaveButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                TransactionTypeLabel.Text =
                    "Unable to load transaction";
            }
        }

        // Save or update transaction
        private async void OnSaveClicked(
            object? sender, EventArgs e)
        {
            if (_saving)
                return;

            string? username = CurrentSession.Username;

            if (string.IsNullOrWhiteSpace(username))
            {
                await DisplayAlertAsync(
                    "Login Required",
                    "Please login again.",
                    "OK");

                return;
            }

            if (_transactionType != "Income" &&
                _transactionType != "Expense")
            {
                await DisplayAlertAsync(
                    "Error",
                    "Invalid transaction type.",
                    "OK");

                return;
            }

            // Validate amount
            bool validAmount = decimal.TryParse(
                AmountEntry.Text,
                NumberStyles.AllowDecimalPoint |
                NumberStyles.AllowLeadingWhite |
                NumberStyles.AllowTrailingWhite,
                CultureInfo.CurrentCulture,
                out decimal amount);

            if (!validAmount || amount <= 0)
            {
                await DisplayAlertAsync(
                    "Invalid Amount",
                    "Enter a positive amount without commas.",
                    "OK");

                return;
            }

            string? category =
                CategoryPicker.SelectedItem?.ToString();

            if (string.IsNullOrWhiteSpace(category))
            {
                await DisplayAlertAsync(
                    "Category Required",
                    "Please select a category.",
                    "OK");

                return;
            }

            DateTime? date = TransactionDatePicker.Date;

            if (!date.HasValue)
            {
                await DisplayAlertAsync(
                    "Date Required",
                    "Please select a date.",
                    "OK");

                return;
            }

            bool isEditing =
                !string.IsNullOrEmpty(_editId);

            var transaction = new MoneyTransaction
            {
                Id = _editId,

                Username = username,

                Type = _transactionType,

                Amount = amount,

                Category = category,

                Description =
                    DescriptionEntry.Text?.Trim() ?? "",

                Date = date.Value
            };

            _saving = true;
            SaveButton.IsEnabled = false;

            bool saved = false;

            try
            {
                saved = TransactionStorage.TrySave(
                    transaction,
                    out decimal availableBalance);

                if (!saved)
                {
                    await DisplayAlertAsync(
                        "Insufficient Balance",

                        $"Current balance: " +
                        $"{availableBalance:N2}\n\n" +

                        "This transaction would create or " +
                        "worsen a negative balance.",

                        "OK");

                    return;
                }

                await DisplayAlertAsync(
                    "Success",

                    isEditing
                        ? "Transaction updated successfully!"
                        : "Transaction saved successfully!",

                    "OK");

                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);

                await DisplayAlertAsync(
                    "Error",

                    saved
                        ? "Transaction saved. Please return to Dashboard."
                        : "Unable to save the transaction.",

                    "OK");
            }
            finally
            {
                // Prevent saving the same record twice
                if (!saved)
                {
                    _saving = false;
                    SaveButton.IsEnabled = true;
                }
            }
        }
    }
}
