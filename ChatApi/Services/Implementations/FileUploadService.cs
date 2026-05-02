// Services/Implementations/FileUploadService.cs
using ChatApi.Models.DTOs;
using ChatApi.Services.Interfaces;
using Microsoft.AspNetCore.Http;

namespace ChatApi.Services.Implementations
{
    public class FileUploadService : IFileUploadService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileUploadService> _logger;
        private readonly string _uploadPath;
        private readonly Dictionary<string, string[]> _allowedMimeTypes;
        private readonly long _maxFileSize;

        public FileUploadService(IWebHostEnvironment environment, ILogger<FileUploadService> logger)
        {
            _environment = environment;
            _logger = logger;
            _uploadPath = Path.Combine(environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "uploads");
            
            if (!Directory.Exists(_uploadPath))
                Directory.CreateDirectory(_uploadPath);

            _allowedMimeTypes = new Dictionary<string, string[]>
            {
                { "Image", new[] { "image/jpeg", "image/png", "image/gif", "image/webp" } },
                { "Video", new[] { "video/mp4", "video/webm", "video/quicktime" } },
                { "Audio", new[] { "audio/mpeg", "audio/wav", "audio/ogg" } },
                { "Document", new[] { "application/pdf", "text/plain", "application/msword", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" } }
            };
            
            _maxFileSize = 100 * 1024 * 1024; // 100 MB
        }

        public async Task<FileUploadResultDto> UploadFileAsync(IFormFile file, int userId, FileType fileType)
        {
            try
            {
                if (!ValidateFile(file, fileType, out string validationMessage))
                {
                    return new FileUploadResultDto
                    {
                        Success = false,
                        Message = validationMessage
                    };
                }

                var fileName = GenerateUniqueFileName(file.FileName);
                var userFolder = Path.Combine(_uploadPath, $"user_{userId}", fileType.ToString());
                Directory.CreateDirectory(userFolder);
                
                var filePath = Path.Combine(userFolder, fileName);
                var relativePath = Path.Combine("uploads", $"user_{userId}", fileType.ToString(), fileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var fileUrl = $"/{relativePath.Replace("\\", "/")}";

                _logger.LogInformation("File uploaded: {FileName} by user {UserId}", fileName, userId);

                return new FileUploadResultDto
                {
                    Success = true,
                    Message = "File uploaded successfully",
                    FileUrl = fileUrl,
                    FileName = fileName,
                    FileSize = file.Length,
                    ContentType = file.ContentType,
                    FileType = (Models.FileType)fileType
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file for user {UserId}", userId);
                return new FileUploadResultDto
                {
                    Success = false,
                    Message = "An error occurred while uploading the file"
                };
            }
        }

        public async Task<FileUploadResultDto> UploadAvatarAsync(IFormFile file, int userId)
        {
            var result = await UploadFileAsync(file, userId, FileType.Image);
            
            if (result.Success)
            {
                // Optionally resize/optimize avatar image
                await OptimizeImageAsync(Path.Combine(_uploadPath, $"user_{userId}", "Image", result.FileName));
            }
            
            return result;
        }

        public async Task<FileUploadResultDto> UploadMessageAttachmentAsync(IFormFile file, int userId, int messageId)
        {
            var fileType = DetermineFileType(file.ContentType);
            var result = await UploadFileAsync(file, userId, fileType);
            
            if (result.Success)
            {
                // Store message attachment reference in database
                // This would require a MessageAttachment table
                _logger.LogInformation("Attachment {FileName} linked to message {MessageId}", result.FileName, messageId);
            }
            
            return result;
        }

        public async Task<bool> DeleteFileAsync(string fileUrl, int userId)
        {
            try
            {
                var relativePath = fileUrl.TrimStart('/');
                var fullPath = Path.Combine(_environment.WebRootPath ?? Directory.GetCurrentDirectory(), relativePath);
                
                if (File.Exists(fullPath))
                {
                    // Check if user owns the file
                    if (fullPath.Contains($"user_{userId}"))
                    {
                        File.Delete(fullPath);
                        _logger.LogInformation("File deleted: {FilePath} by user {UserId}", fullPath, userId);
                        return true;
                    }
                }
                
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file {FileUrl}", fileUrl);
                return false;
            }
        }

        public Task<bool> ValidateFileAsync(IFormFile file, FileType fileType)
        {
            return Task.FromResult(ValidateFile(file, fileType, out _));
        }

        public Task<string> GetFileUrlAsync(string filePath)
        {
            var url = $"/{filePath.Replace("\\", "/")}";
            return Task.FromResult(url);
        }

        public async Task<FileMetadataDto> GetFileMetadataAsync(string fileUrl)
        {
            var relativePath = fileUrl.TrimStart('/');
            var fullPath = Path.Combine(_environment.WebRootPath ?? Directory.GetCurrentDirectory(), relativePath);
            
            if (!File.Exists(fullPath))
                return null;

            var fileInfo = new FileInfo(fullPath);
            
            return await Task.FromResult(new FileMetadataDto
            {
                FileName = fileInfo.Name,
                FileUrl = fileUrl,
                FileSize = fileInfo.Length,
                ContentType = GetContentType(fileInfo.Extension),
                FileType = (Models.FileType)DetermineFileType(GetContentType(fileInfo.Extension)),
                UploadedAt = fileInfo.CreationTimeUtc
            });
        }

        public async Task<List<FileMetadataDto>> GetUserFilesAsync(int userId, int page = 1, int pageSize = 20)
        {
            var userFolder = Path.Combine(_uploadPath, $"user_{userId}");
            var files = new List<FileMetadataDto>();
            
            if (!Directory.Exists(userFolder))
                return files;

            foreach (var fileTypeDir in Directory.GetDirectories(userFolder))
            {
                foreach (var filePath in Directory.GetFiles(fileTypeDir))
                {
                    var fileInfo = new FileInfo(filePath);
                    files.Add(new FileMetadataDto
                    {
                        FileName = fileInfo.Name,
                        FileUrl = $"/{Path.Combine("uploads", $"user_{userId}", Path.GetFileName(fileTypeDir), fileInfo.Name)}",
                        FileSize = fileInfo.Length,
                        ContentType = GetContentType(fileInfo.Extension),
                        FileType = (Models.FileType)Enum.Parse<FileType>(Path.GetFileName(fileTypeDir)),
                        UploadedAt = fileInfo.CreationTimeUtc
                    });
                }
            }

            return await Task.FromResult(files
                .OrderByDescending(f => f.UploadedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList());
        }

        public Task<bool> RevokeFileAccessAsync(string fileUrl, int userId)
        {
            // Implement file access revocation logic
            // This could involve removing the file or changing permissions
            return Task.FromResult(true);
        }

        private bool ValidateFile(IFormFile file, FileType fileType, out string message)
        {
            message = string.Empty;
            
            if (file == null || file.Length == 0)
            {
                message = "No file provided";
                return false;
            }

            if (file.Length > _maxFileSize)
            {
                message = $"File size exceeds limit of {_maxFileSize / (1024 * 1024)} MB";
                return false;
            }

            var fileTypeName = fileType.ToString();
            if (_allowedMimeTypes.ContainsKey(fileTypeName) && 
                !_allowedMimeTypes[fileTypeName].Contains(file.ContentType.ToLower()))
            {
                message = $"Invalid file type for {fileTypeName}";
                return false;
            }

            var extension = Path.GetExtension(file.FileName).ToLower();
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".mp4", ".mp3", ".pdf", ".txt", ".doc", ".docx" };
            
            if (!allowedExtensions.Contains(extension))
            {
                message = "File extension not allowed";
                return false;
            }

            return true;
        }

        private FileType DetermineFileType(string contentType)
        {
            if (contentType.StartsWith("image/")) return FileType.Image;
            if (contentType.StartsWith("video/")) return FileType.Video;
            if (contentType.StartsWith("audio/")) return FileType.Audio;
            if (contentType == "application/pdf" || contentType.Contains("document")) return FileType.Document;
            return FileType.Other;
        }

        private string GenerateUniqueFileName(string originalFileName)
        {
            var extension = Path.GetExtension(originalFileName);
            var timestamp = DateTime.Now.ToString("yyyyMMddHHmmssfff");
            var guid = Guid.NewGuid().ToString().Substring(0, 8);
            return $"{timestamp}_{guid}{extension}";
        }

        private async Task OptimizeImageAsync(string imagePath)
        {
            try
            {
                // This would require additional NuGet packages like SixLabors.ImageSharp
                // For now, just log that optimization would happen
                _logger.LogDebug("Image optimization would occur for {ImagePath}", imagePath);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to optimize image");
            }
        }

        private string GetContentType(string extension)
        {
            return extension.ToLower() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".mp4" => "video/mp4",
                ".mp3" => "audio/mpeg",
                ".pdf" => "application/pdf",
                ".txt" => "text/plain",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                _ => "application/octet-stream"
            };
        }
    }
}