namespace MiniSheets.Platform;

public static class FileService
{
    public static void Save(string path, string text)
    {
        try
        {
            File.WriteAllText(path, text); // This function can call wayyy too many exceptions.
        }
        catch (Exception e) 
        {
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
