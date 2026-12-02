using MiniSheets.Core.Model;

namespace MiniSheets.IO;

public class FileService
{
    private readonly WorkbookSerializer _serializer = new();

    public void Save(Workbook workbook, string path)
    {
        File.WriteAllText(path, _serializer.Serialize(workbook));
    }

    public Workbook Open(string path)
    {
        return _serializer.Deserialize(File.ReadAllText(path));
    }
}
