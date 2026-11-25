

using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Security.Cryptography;

namespace SpendHalo
{
    public static class XmlStorage
    {
        private static readonly string filePath =
            Path.Combine(
                StoragePaths.DataDirectory,
                StoragePaths.UsersFileName);

        public static void CreateUsersFile()
        {
            if (!File.Exists(filePath))
            {
                XDocument document = new XDocument(
                    new XElement("Users")
                );

                document.Save(filePath);
            }
        }

        public static bool RegisterUser(
            string fullName,
            string username,
            string password,
            string currency)
        {
            CreateUsersFile();

            fullName = fullName.Trim();
            username = username.Trim();
            currency = currency.Trim();

            XDocument document = XDocument.Load(filePath);

            XElement users = document.Root!;

            bool alreadyExists = users.Elements("User")
                .Any(user => string.Equals(
                    (string?)user.Element("Username"),
                    username,
                    StringComparison.OrdinalIgnoreCase));

            if (alreadyExists)
            {
                return false;
            }

            byte[] salt = RandomNumberGenerator.GetBytes(16);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                600000,
                HashAlgorithmName.SHA256,
                32);

            XElement newUser = new XElement("User",
                new XElement("Id", Guid.NewGuid()),
                new XElement("FullName", fullName),
                new XElement("Username", username),
                new XElement("Currency", currency),
                new XElement("PasswordSalt",
                    Convert.ToBase64String(salt)),
                new XElement("PasswordHash",
                    Convert.ToBase64String(hash))
            );

            users.Add(newUser);

            document.Save(filePath);

            return true;
        }

        public static bool VerifyLogin(
            string username,
            string password)
        {
            CreateUsersFile();

            XDocument document = XDocument.Load(filePath);

            var user = document.Root?
                .Elements("User")
                .FirstOrDefault(u =>
                    string.Equals(
                        (string?)u.Element("Username"),
                        username.Trim(),
                        StringComparison.OrdinalIgnoreCase));

            if (user == null)
            {
                return false;
            }

            try
            {
                string saltText =
                    (string?)user.Element("PasswordSalt") ?? "";

                string hashText =
                    (string?)user.Element("PasswordHash") ?? "";

                byte[] salt =
                    Convert.FromBase64String(saltText);

                byte[] savedHash =
                    Convert.FromBase64String(hashText);

                byte[] enteredHash =
                    Rfc2898DeriveBytes.Pbkdf2(
                        password,
                        salt,
                        600000,
                        HashAlgorithmName.SHA256,
                        32);

                return CryptographicOperations.FixedTimeEquals(
                    savedHash,
                    enteredHash);
            }
            catch (FormatException)
            {
                return false;
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

    }
}

