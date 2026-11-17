public interface IExportable
{
    string Export(ExportTarget target);
    string GetFileExtension();
}