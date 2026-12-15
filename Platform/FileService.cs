namespace MiniSheets.Platform;

public static class FileService
{
    public static void Save(string path, string text)
    {
        var tempPath = path + ".tmp";
        try
        {
            var directoryPath = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directoryPath))
                Directory.CreateDirectory(directoryPath);

            File.WriteAllText(tempPath, text); // This function can call wayyy too many exceptions.

            // Old file stays if writing fails
            File.Move(tempPath, path, true);
        }
        catch (Exception e) 
        {
            File.Delete(tempPath);
            throw new IOException(e.Message, e);
        }
    }

    public static string Load(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception e)
        {
            throw new IOException(e.Message, e);
        }
    }
}
