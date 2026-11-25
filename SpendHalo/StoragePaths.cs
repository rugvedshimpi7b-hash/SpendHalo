namespace SpendHalo;

public static class StoragePaths
{
#if ANDROID
    public const string UsersFileName = "android-users.xml";
    public const string TransactionsFileName = "android-transactions.xml";
#else
    public const string UsersFileName = "users.xml";
    public const string TransactionsFileName = "transactions.xml";
#endif

    private static readonly Lazy<string> DataDirectoryLazy =
        new(CreateDataDirectory);

    public static string DataDirectory =>
        DataDirectoryLazy.Value;

    private static string CreateDataDirectory()
    {
        string directory;

#if WINDOWS
        // Keep the XML files inside the SpendHalo project folder.
        directory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "..", "Data"));
#elif ANDROID
        // Android cannot see the PC project folder, so use the
        // app's own external files folder (visible in Device Explorer).
        directory =
            Microsoft.Maui.ApplicationModel.Platform.AppContext
                .GetExternalFilesDir("Data")?.AbsolutePath
            ?? FileSystem.AppDataDirectory;
#else
        directory = FileSystem.AppDataDirectory;
#endif

        try
        {
            Directory.CreateDirectory(directory);
        }
        catch
        {
            directory = FileSystem.AppDataDirectory;
            Directory.CreateDirectory(directory);
        }

        MigrateLegacyFiles(directory);

        return directory;
    }

    // Copy XML files created by older builds so no data is lost.
    private static void MigrateLegacyFiles(string directory)
    {
        CopyLegacyFile(directory, "users.xml", UsersFileName);
        CopyLegacyFile(
            directory, "transactions.xml", TransactionsFileName);
    }

    private static void CopyLegacyFile(
        string directory, string legacyName, string targetName)
    {
        string target =
            Path.Combine(directory, targetName);

        if (File.Exists(target))
            return;

        // Older build wrote the old file name in this same folder.
        string sameFolder =
            Path.Combine(directory, legacyName);

        if (File.Exists(sameFolder))
        {
            File.Copy(sameFolder, target);
            return;
        }

        string appDataLegacy =
            Path.Combine(
                FileSystem.AppDataDirectory, legacyName);

        if (File.Exists(appDataLegacy))
        {
            File.Copy(appDataLegacy, target);
        }
    }
}
