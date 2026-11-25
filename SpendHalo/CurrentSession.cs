
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace SpendHalo
{
    public static class CurrentSession
    {
        public static string? Username { get; set; }

        public static string GetCurrencyCode()
        {
            if (string.IsNullOrWhiteSpace(Username))
                return "";

            string path = Path.Combine(
                StoragePaths.DataDirectory, StoragePaths.UsersFileName);

            if (!File.Exists(path))
                return "";

            XDocument doc = XDocument.Load(path);

            XElement? user = doc.Descendants("User")
                .FirstOrDefault(u =>
                    string.Equals(
                        ReadField(u, "Username"),
                        Username,
                        StringComparison.OrdinalIgnoreCase));

            return ReadField(user, "Currency")
                ?.Trim()
                .ToUpperInvariant() ?? "";
        }

        private static string? ReadField(
            XElement? element, string field)
        {
            if (element == null)
                return null;

            return element.Elements()
                .FirstOrDefault(e =>
                    e.Name.LocalName.Equals(
                        field,
                        StringComparison.OrdinalIgnoreCase))
                ?.Value
                ??
                element.Attributes()
                .FirstOrDefault(a =>
                    a.Name.LocalName.Equals(
                        field,
                        StringComparison.OrdinalIgnoreCase))
                ?.Value;
        }
    }
}

