namespace MiniSheets.Platform;

public static class FileService
{
    public static void Save(string path, string text)
    {
        string tempPath = path + ".tmp";
        try
        {
            File.WriteAllText(tempPath, text);
            if (File.Exists(path))
                File.Replace(tempPath, path, null);
            else
                File.Move(tempPath, path);
        }
        catch (Exception e)
        {
            try
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
            catch (Exception)
            {
                // The temp file is not needed, so it is ignored
            }

            throw new IOException(e.Message, e) { HResult = e.HResult }; // added this to preserve the original OS error code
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
            throw new IOException(e.Message, e) { HResult = e.HResult }; // added this to preserve the original OS error code
        }
    }
}
