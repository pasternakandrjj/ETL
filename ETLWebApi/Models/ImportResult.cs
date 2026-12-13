namespace ETLWebApi.Models
{
    public record ImportResult(
        int RowsRead,
        int RowsSkipped,
        int DuplicatesRemoved,
        int RowsImported,
        string DuplicatesFile);
}
