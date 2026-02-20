using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace CrashedCraftLauncher;

public class PatchFile
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public long Size { get; set; }
}

public class Updater
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl = "https://raw.githubusercontent.com/Nopenotme69/Classlesspvp/main/";
    private readonly string _patchlistUrl = "https://raw.githubusercontent.com/Nopenotme69/Classlesspvp/main/patchlist.json";
    private readonly string _wowPath;

    public Updater(string wowPath)
    {
        _wowPath = wowPath;
        _httpClient = new HttpClient();
    }

    public async Task<List<PatchFile>?> GetPatchlistAsync()
    {
        try
        {
            var response = await _httpClient.GetStringAsync(_patchlistUrl);
            return JsonSerializer.Deserialize<List<PatchFile>>(response) ?? new List<PatchFile>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching patchlist: {ex.Message}");
            return null;
        }
    }

    public List<PatchFile> CheckFiles(List<PatchFile> remoteFiles)
    {
        var filesToDownload = new List<PatchFile>();

        foreach (var remoteFile in remoteFiles)
        {
            var relativePath = remoteFile.Path.Replace("/", "\\");
            var localFilePath = System.IO.Path.Combine(_wowPath, relativePath);

            if (!File.Exists(localFilePath))
            {
                filesToDownload.Add(remoteFile);
                continue;
            }

            var localHash = FileHasher.CalculateMD5(localFilePath);
            if (localHash != remoteFile.Hash)
            {
                filesToDownload.Add(remoteFile);
            }
        }

        return filesToDownload;
    }

    public async Task DownloadFilesAsync(List<PatchFile> files, IProgress<int> progress, Action<string> statusCallback)
    {
        long totalBytes = 0;
        foreach (var file in files) totalBytes += file.Size;

        long downloadedBytes = 0;

        foreach (var file in files)
        {
            statusCallback($"Downloading {file.Name}...");
            
            var fileUrl = _baseUrl + file.Path.Replace(" ", "%20");
            
            var relativePath = file.Path.Replace("/", "\\");
            var localPath = System.IO.Path.Combine(_wowPath, relativePath); 
            
            var directory = System.IO.Path.GetDirectoryName(localPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using (var response = await _httpClient.GetAsync(fileUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();
                using (var streamToReadFrom = await response.Content.ReadAsStreamAsync())
                {
                    using (var streamToWriteTo = File.Open(localPath, FileMode.Create))
                    {
                        var buffer = new byte[8192];
                        int bytesRead;
                        while ((bytesRead = await streamToReadFrom.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            await streamToWriteTo.WriteAsync(buffer, 0, bytesRead);
                            downloadedBytes += bytesRead;
                            
                            if (totalBytes > 0)
                            {
                                int percentage = (int)((downloadedBytes * 100) / totalBytes);
                                progress.Report(percentage);
                            }
                        }
                    }
                }
            }
        }
        
        statusCallback("Ready to Play");
    }
}
