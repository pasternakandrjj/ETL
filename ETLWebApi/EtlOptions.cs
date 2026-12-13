namespace ETLWebApi
{
    public class EtlOptions
    {
        public const string SectionName = "Etl";

        /// <summary>Source CSV. Relative paths are resolved against the application folder.</summary>
        public string SourceFile { get; set; } = "sample-cab-data.csv";

        /// <summary>Where removed duplicates are written. Relative paths are resolved against the application folder.</summary>
        public string DuplicatesFile { get; set; } = "duplicates.csv";

        public int BatchSize { get; set; } = 1000;
    }
}
