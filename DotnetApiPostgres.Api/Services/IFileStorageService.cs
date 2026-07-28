// Services/IFileStorageService.cs
using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace DocumentosApi.Services
{
    public interface IFileStorageService
    {
        Task<string> SaveFile(IFormFile file, string containerName);
        Task DeleteFile(string fileRoute, string containerName);
    }
}