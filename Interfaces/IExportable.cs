public interface IExportable
{
    string Export(ExportTarget target, string outputPath);
    string GetFileExtension(ExportTarget target);
}
