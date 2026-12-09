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
            // this path is used to get the absolute path /pathroot/reports/img.jpg
            _root = Path.GetFullPath(root);
        }
        public void Delete(string relativePath)
        {
            // var fullPath = Path.GetFullPath(relativePath);
            var fullPath = Path.GetFullPath(Path.Combine(_root, relativePath));



            // safety: delete only inside our uploads folder
            // i'm not sure but i think this to keep the folder safe and remove just what we are looking for
            if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar)) return;

            if (File.Exists(fullPath)) File.Delete(fullPath);
        }

        public async Task<string> SaveAsync(Stream content, string extension, string folder)
        {
            // construct a path _ root + folder (uploads/images/img.png)
            var dir = Path.Combine(_root, folder);

            // create the directory btw its an idempotency if the directory already exsist it will produce the same result 
            Directory.CreateDirectory(dir);

            // file name is a guid (??) still need to clarify but from my 
            // from my opinuion this means each time we need to generate a new id for the image (klsda-sdsd8sd-asd-s)
            var fileName = Guid.NewGuid().ToString("N") + extension;

            // construct the path for the file so the file became root/folder/filename
            var fullpath = Path.Combine(dir, fileName);


            try
            {
                // what i know here that the we create a file and we pass the fullpath 
                // using it means when the file created call the IDispos to clean the memory or i m not sure 
                await using var file = File.Create(fullpath);

                // what this mean ? 
                await content.CopyToAsync(file);
            }
            catch
            {
                // here still i need u to clarify what does this mean 
                // from my opinion this is if the file exist delete the old one i guess ?? 
                if (File.Exists(fullpath)) File.Delete(fullpath);
                throw;


            }
            return $"{folder}/{fileName}";
        }
    }
}