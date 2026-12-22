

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
                DataDirectory.Logs      => "Logs",
                _ => throw new ArgumentOutOfRangeException(nameof(directory), directory, null)
            };

            string folder = Path.Combine(_root, folderName);
            Directory.CreateDirectory(folder); // does nothing if the folder already exists
            return folder;
        }

        public async Task<string> SaveAsync(Stream data, string Filename, DataDirectory directory)
        {
            string path = GetFreePath(directory, Filename);

            if (data.CanSeek) data.Position = 0;
            await using var file = File.Create(path);
            await data.CopyToAsync(file);

            return path;
        }

        public async Task<string> SaveAsync(byte[] data, string Filename, DataDirectory directory)
        {
            string path = GetFreePath(directory, Filename);

            await File.WriteAllBytesAsync(path, data);

            return path;
        }

        // Never overwrite a saved file (that would lose raw data): "data.xlsx" becomes "data (2).xlsx" if it exists
        private string GetFreePath(DataDirectory directory, string fileName) => GetFreePath(GetPath(directory), fileName);

        private static string GetFreePath(string folder, string fileName)
        {
            string name = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);

            string path = Path.Combine(folder, fileName);
            for (int n = 2; File.Exists(path); n++)
                path = Path.Combine(folder, $"{name} ({n}){extension}");

            return path;
        }

        public Task<string> SaveRawDataAsync(Stream data, string fileName)       => SaveAsync(data, fileName, DataDirectory.Raw);
        public Task<string> SaveProcessedDataAsync(Stream data, string fileName) => SaveAsync(data, fileName, DataDirectory.Processed);
        public Task<string> SaveCleanedDataAsync(Stream data, string fileName)   => SaveAsync(data, fileName, DataDirectory.Cleaned);

        public Stream OpenRead(string fileName, DataDirectory directory) =>
            File.OpenRead(Path.Combine(GetPath(directory), fileName));

        public string[] ListFiles(DataDirectory directory) =>
            Directory.GetFiles(GetPath(directory));

        // The Excel files saved in a folder, newest first
        public List<FileInfo> ListExcelFiles(DataDirectory directory) => ListFiles(directory, "*.xlsx");

        // The files matching a pattern (e.g. "*.json") in a folder, newest first
        public List<FileInfo> ListFiles(DataDirectory directory, string pattern) =>
            new DirectoryInfo(GetPath(directory))
                .GetFiles(pattern)
                .OrderByDescending(f => f.LastWriteTime)
                .ToList();

        // Saves a new file in the user's Downloads folder (never overwriting a file there) and returns its path
        public string SaveToDownloads(byte[] data, string fileName)
        {
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            Directory.CreateDirectory(downloads);

            string target = GetFreePath(downloads, fileName);
            File.WriteAllBytes(target, data);
            return target;
        }

        // Deletes a saved file. Only files inside the app's own data folders can be deleted.
        public void Delete(string path)
        {
            string fullPath = Path.GetFullPath(path);
            string root = Path.GetFullPath(_root) + Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Only files saved by SurveyLens can be removed.");

            File.Delete(fullPath);
        }

        // Copies a saved file to the user's Downloads folder (never overwriting a file there) and returns the new path
        public string CopyToDownloads(string sourcePath)
        {
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            Directory.CreateDirectory(downloads);

            string target = GetFreePath(downloads, Path.GetFileName(sourcePath));
            File.Copy(sourcePath, target);
            return target;
        }
    }
}