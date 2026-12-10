namespace MiniSheets.IO;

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

// public class FileService
// {
//     private readonly WorkbookSerializer _serializer = new();
//
//     public void Save(Workbook workbook, string path)
//     {
//         workbook.ModifiedAt = DateTime.UtcNow;
//         File.WriteAllText(path, _serializer.Serialize(workbook));
//     }
//
//     public Workbook Open(string path)
//     {
//         return _serializer.Deserialize(File.ReadAllText(path));
//     }
// }
