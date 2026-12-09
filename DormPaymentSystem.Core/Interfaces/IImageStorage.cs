using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DormPaymentSystem.Core.Interfaces
{
    public interface IImageStorage
    {


        Task<string> SaveAsync(Stream content, string extension, string folder);

        void Delete(string relativePath);

    }
}