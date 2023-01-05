namespace EQuiz.Utility
{
    public class AudioFilesProcessor
    {
        private string projectRootFolder;
        public AudioFilesProcessor(Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment)
        {
            projectRootFolder = hostingEnvironment.ContentRootPath;
        }
        public void ConvertBase64ToFile(string guidPath, string fileName, string audioClip)
        {
            try
            {
                byte[] filebytes = Convert.FromBase64String(audioClip);

                string folderPath = Path.Combine(projectRootFolder.ToString(), "Resources", guidPath);
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }
                string resourcesPath = Path.Combine(folderPath, fileName);

                System.IO.File.WriteAllBytes(resourcesPath, filebytes);
            }
            catch (Exception ex)
            {

            }
            
        }
    }
}
