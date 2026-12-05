using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class ImageService:IImageService
    {
        private readonly string _folder;

        public ImageService(string folder)
        {
            _folder = folder;
        }

        public string Save(IFormFile file)
        {
            // בדיקת סוג הקובץ
            var ext = Path.GetExtension(file.FileName).ToLower();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowed.Contains(ext))
                throw new ArgumentException($"הקובץ '{file.FileName}' אינו נתמך. מותר להעלות רק תמונות מסוג jpg, png או webp.");

            if (file.Length > 5 * 1024 * 1024)
                throw new ArgumentException($"הקובץ '{file.FileName}' גדול מדי. הגודל המרבי לתמונה הוא 5MB.");

            // שם חדש וייחודי, לא השם שהמשתמש נתן
            var fileName = Guid.NewGuid() + ext;

            using (var stream = File.Create(Path.Combine(_folder, fileName)))
            {
                file.CopyTo(stream);
            }

            return fileName;   // מחזירים רק את השם
        }

        public void Delete(string fileName)
        {
            var path = Path.Combine(_folder, Path.GetFileName(fileName));
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
