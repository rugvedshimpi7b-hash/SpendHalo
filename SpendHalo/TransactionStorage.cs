


using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Maui.Storage;

namespace SpendHalo
{
    public class MoneyTransaction
    {
        public string Id { get; set; } = "";
        public string Username { get; set; } = "";
        public string Type { get; set; } = "";
        public decimal Amount { get; set; }
        public string Category { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime Date { get; set; }
    }

    public static class TransactionStorage
    {
        private static readonly object FileLock = new();

        private static readonly string FilePath =
            Path.Combine(
                StoragePaths.DataDirectory,
                StoragePaths.TransactionsFileName);

        // Load XML file
        private static XDocument LoadFile()
        {
            XDocument doc = File.Exists(FilePath)
                ? XDocument.Load(FilePath)
                : new XDocument(
                    new XElement("Transactions"));

            if (doc.Root?.Name != "Transactions")
            {
                throw new InvalidDataException(
                    "Invalid transactions XML file.");
            }

            return doc;
        }

        // Save XML using a temporary file
        private static void SaveFile(XDocument doc)
        {
            string tempPath = FilePath + ".tmp";

            doc.Save(tempPath);

            File.Move(tempPath, FilePath, true);
        }

        // Read transactions for one user
        private static List<MoneyTransaction> ReadTransactions(
            XDocument doc, string username)
        {
            return doc.Descendants("Transaction")
                .Where(x => string.Equals(
                    (string?)x.Element("Username"),
                    username,
                    StringComparison.OrdinalIgnoreCase))
                .Select(x => new MoneyTransaction
                {
                    Id =
                        (string?)x.Element("Id") ?? "",

                    Username =
                        (string?)x.Element("Username") ?? "",

                    Type =
                        (string?)x.Element("Type") ?? "",

                    Amount = decimal.Parse(
                        (string?)x.Element("Amount") ?? "0",
                        CultureInfo.InvariantCulture),

                    Category =
                        (string?)x.Element("Category") ?? "",

                    Description =
                        (string?)x.Element("Description") ?? "",

                    Date = DateTime.ParseExact(
                        (string?)x.Element("Date") ?? "",
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture)
                })
                .ToList();
        }

        // Get all transactions
        public static List<MoneyTransaction> GetForUser(
            string username)
        {
            lock (FileLock)
            {
                return ReadTransactions(
                    LoadFile(), username);
            }
        }

        // Calculate balance
        private static decimal CalculateBalance(
            List<MoneyTransaction> transactions)
        {
            decimal income = transactions
                .Where(t => t.Type == "Income")
                .Sum(t => t.Amount);

            decimal expense = transactions
                .Where(t => t.Type == "Expense")
                .Sum(t => t.Amount);

            return income - expense;
        }

        public static decimal GetBalance(string username)
        {
            return CalculateBalance(
                GetForUser(username));
        }

        // Convert transaction into XML
        private static XElement CreateElement(
            MoneyTransaction transaction)
        {
            return new XElement("Transaction",

                new XElement("Id", transaction.Id),

                new XElement(
                    "Username", transaction.Username),

                new XElement(
                    "Type", transaction.Type),

                new XElement(
                    "Amount",
                    transaction.Amount.ToString(
                        CultureInfo.InvariantCulture)),

                new XElement(
                    "Category", transaction.Category),

                new XElement(
                    "Description", transaction.Description),

                new XElement(
                    "Date",
                    transaction.Date.ToString(
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture))
            );
        }

        // Find a transaction belonging to this user
        private static XElement FindTransaction(
            XDocument doc,
            string username,
            string id)
        {
            return doc.Descendants("Transaction")
                .FirstOrDefault(x =>
                    (string?)x.Element("Id") == id &&
                    string.Equals(
                        (string?)x.Element("Username"),
                        username,
                        StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException(
                    "Transaction not found.");
        }

        // Validate transaction details
        private static void Validate(
            MoneyTransaction transaction)
        {
            if (string.IsNullOrWhiteSpace(
                transaction.Username))
            {
                throw new InvalidOperationException(
                    "Login required.");
            }

            if (transaction.Type != "Income" &&
                transaction.Type != "Expense")
            {
                throw new InvalidOperationException(
                    "Invalid transaction type.");
            }

            if (transaction.Amount <= 0)
            {
                throw new InvalidOperationException(
                    "Amount must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(
                transaction.Category))
            {
                throw new InvalidOperationException(
                    "Category required.");
            }
        }

        // Check whether a correction is allowed
        private static bool IsBalanceAllowed(
            decimal oldBalance,
            decimal newBalance)
        {
            // Normal transactions must not
            // produce a negative balance.
            if (newBalance >= 0)
                return true;

            // Allow correction of old invalid records
            // if the negative balance improves.
            return oldBalance < 0 &&
                   newBalance > oldBalance;
        }

        // Add or edit transaction
        public static bool TrySave(
            MoneyTransaction transaction,
            out decimal availableBalance)
        {
            Validate(transaction);

            lock (FileLock)
            {
                XDocument doc = LoadFile();

                var transactions = ReadTransactions(
                    doc, transaction.Username);

                availableBalance =
                    CalculateBalance(transactions);

                decimal newValue =
                    transaction.Type == "Income"
                        ? transaction.Amount
                        : -transaction.Amount;

                // New transaction
                if (string.IsNullOrEmpty(transaction.Id))
                {
                    if (transaction.Type == "Expense" &&
                        transaction.Amount > availableBalance)
                    {
                        return false;
                    }

                    transaction.Id =
                        Guid.NewGuid().ToString();

                    doc.Root!.Add(
                        CreateElement(transaction));
                }
                else
                {
                    // Edit existing transaction
                    MoneyTransaction oldTransaction =
                        transactions.FirstOrDefault(t =>
                            t.Id == transaction.Id)
                        ?? throw new InvalidOperationException(
                            "Transaction not found.");

                    if (oldTransaction.Type != transaction.Type)
                    {
                        throw new InvalidOperationException(
                            "Transaction type cannot be changed.");
                    }

                    decimal oldValue =
                        oldTransaction.Type == "Income"
                            ? oldTransaction.Amount
                            : -oldTransaction.Amount;

                    decimal newBalance =
                        availableBalance - oldValue + newValue;

                    if (!IsBalanceAllowed(
                        availableBalance, newBalance))
                    {
                        return false;
                    }

                    XElement oldElement = FindTransaction(
                        doc,
                        transaction.Username,
                        transaction.Id);

                    oldElement.ReplaceWith(
                        CreateElement(transaction));
                }

                SaveFile(doc);

                return true;
            }
        }

        // Keep compatibility with earlier code
        public static void Save(
            MoneyTransaction transaction)
        {
            if (!TrySave(
                transaction,
                out decimal availableBalance))
            {
                throw new InvalidOperationException(
                    $"Insufficient balance: {availableBalance:N2}");
            }
        }

        // Delete transaction
        public static bool TryDelete(
            string username,
            string id,
            out decimal availableBalance)
        {
            lock (FileLock)
            {
                XDocument doc = LoadFile();

                var transactions =
                    ReadTransactions(doc, username);

                availableBalance =
                    CalculateBalance(transactions);

                MoneyTransaction transaction =
                    transactions.FirstOrDefault(t =>
                        t.Id == id)
                    ?? throw new InvalidOperationException(
                        "Transaction not found.");

                decimal newBalance =
                    transaction.Type == "Income"
                        ? availableBalance - transaction.Amount
                        : availableBalance + transaction.Amount;

                if (!IsBalanceAllowed(
                    availableBalance, newBalance))
                {
                    return false;
                }

                XElement element =
                    FindTransaction(doc, username, id);

                element.Remove();

                SaveFile(doc);

                return true;
            }
        }
    }
}

