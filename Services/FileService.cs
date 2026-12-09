

using SurveyLens.Enums;

namespace SurveyLens.Services
{

    public class FileService
    {
        private readonly string _root = FileSystem.Current.AppDataDirectory;

        private string GetPath(DataDirectory directory)
        {
            string folderName = directory switch
            {
                DataDirectory.Raw       => "RawData",
                DataDirectory.Processed => "ProcessedData",
                DataDirectory.Cleaned   => "CleanedData",
                _ => throw new ArgumentOutOfRangeException(nameof(directory), directory, null)
            };

            string folder = Path.Combine(_root, folderName);
            Directory.CreateDirectory(folder); // does nothing if the folder already exists
            return folder;
        }

        public async Task<string> SaveAsync(Stream data, string Filename, DataDirectory directory)
        {
            string path = Path.Combine(GetPath(directory), Filename);

            if (data.CanSeek) data.Position = 0;
            await using var file = File.Create(path);
            await data.CopyToAsync(file);

            return path;
        }

        public async Task<string> SaveAsync(byte[] data, string Filename, DataDirectory directory)
        {
            string path = Path.Combine(GetPath(directory), Filename);

            await File.WriteAllBytesAsync(path, data);

            return path;
        }

        public Task<string> SaveRawDataAsync(Stream data, string fileName)       => SaveAsync(data, fileName, DataDirectory.Raw);
        public Task<string> SaveProcessedDataAsync(Stream data, string fileName) => SaveAsync(data, fileName, DataDirectory.Processed);
        public Task<string> SaveCleanedDataAsync(Stream data, string fileName)   => SaveAsync(data, fileName, DataDirectory.Cleaned);

        public Stream OpenRead(string fileName, DataDirectory directory) =>
            File.OpenRead(Path.Combine(GetPath(directory), fileName));

        public string[] ListFiles(DataDirectory directory) =>
            Directory.GetFiles(GetPath(directory));
    }
}