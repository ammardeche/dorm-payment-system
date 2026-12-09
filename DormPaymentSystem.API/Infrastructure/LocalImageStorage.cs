using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Interfaces;

namespace DormPaymentSystem.API.Infrastructure
{
    public class LocalImageStorage : IImageStorage
    {

        private readonly string _root;

        public LocalImageStorage(string root)
        {
            _root = Path.GetFullPath(root);
        }
        public void Delete(string relativePath)
        {
            var fullPath = Path.GetFullPath(relativePath);


            // safety: delete only inside our uploads folder
            if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar)) return;

            if (File.Exists(fullPath)) File.Delete(fullPath);
        }

        public async Task<string> SaveAsync(Stream content, string extension, string folder)
        {
            var dir = Path.Combine(_root, folder);
            Directory.CreateDirectory(dir);


            var fileName = Guid.NewGuid().ToString("N") + extension;
            var fullpath = Path.Combine(dir, fileName);


            try
            {
                await using var file = File.Create(fullpath);
                await content.CopyToAsync(file);
            }
            catch
            {
                // * 
                if (File.Exists(fullpath)) File.Delete(fullpath);
                throw;


            }
            return $"{folder}/{fileName}";
        }
    }
}