// Services/Interfaces/IFileUploadService.cs
using ChatApi.Models.DTOs;
using Microsoft.AspNetCore.Http;

namespace ChatApi.Services.Interfaces
{
    public interface IFileUploadService
    {
        Task<FileUploadResultDto> UploadFileAsync(IFormFile file, int userId, FileType fileType);
        Task<FileUploadResultDto> UploadAvatarAsync(IFormFile file, int userId);
        Task<FileUploadResultDto> UploadMessageAttachmentAsync(IFormFile file, int userId, int messageId);
        Task<bool> DeleteFileAsync(string fileUrl, int userId);
        Task<bool> ValidateFileAsync(IFormFile file, FileType fileType);
        Task<string> GetFileUrlAsync(string filePath);
        Task<FileMetadataDto> GetFileMetadataAsync(string fileUrl);
        Task<List<FileMetadataDto>> GetUserFilesAsync(int userId, int page = 1, int pageSize = 20);
        Task<bool> RevokeFileAccessAsync(string fileUrl, int userId);
    }
    
    public enum FileType
    {
        Image,
        Video,
        Audio,
        Document,
        Other
    }
}