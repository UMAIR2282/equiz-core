using EQuiz.Controllers;
using EQuiz.Objects;

namespace EQuiz.Utility
{
    public class AudioFilesProcessor
    {
        private string projectRootFolder;
        private readonly ILogger<AudioFilesProcessor> _logger;
        public AudioFilesProcessor(Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, ILogger<AudioFilesProcessor> logger)
        {
            projectRootFolder = hostingEnvironment.ContentRootPath;
            _logger = logger;
        }

        public void ProccessQuestions(List<Question> questions, string testID)
        {
            try
            {
                foreach (var item in questions)
                {
                    if (item.wordItem != null && !string.IsNullOrWhiteSpace(item.wordItem.audioClip))
                    {
                        ConvertBase64ToFile(testID, item.Id.ToString(), item.wordItem.fileName, item.wordItem.audioClip);
                    }
                    if (item.wordItems != null && !string.IsNullOrWhiteSpace(item.wordItems.audioClip))
                    {
                        ConvertBase64ToFile(testID, item.Id.ToString(), item.wordItems.fileName, item.wordItems.audioClip);
                    }

                    if (item.pairs != null && item.pairs.Count > 0)
                    {
                        foreach (var pairItem in item.pairs)
                        {
                            if (!string.IsNullOrWhiteSpace(pairItem.firstAudioClip))
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), pairItem.firstFileName, pairItem.firstAudioClip);
                            }
                            if (!string.IsNullOrWhiteSpace(pairItem.secondAudioClip))
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), pairItem.secondFileName, pairItem.secondAudioClip);
                            }
                        }
                    }

                    if (item.sourceItem != null && !string.IsNullOrWhiteSpace(item.sourceItem.audioClip))
                    {
                        ConvertBase64ToFile(testID, item.Id.ToString(), item.sourceItem.fileName, item.sourceItem.audioClip);
                    }

                    if (item.targetItems != null && item.targetItems.Count > 0)
                    {
                        foreach (var targetItem in item.targetItems)
                        {
                            if (!string.IsNullOrWhiteSpace(targetItem.audioClip))
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), targetItem.fileName, targetItem.audioClip);
                            }
                        }
                    }

                    if (item.firstHeader != null && !string.IsNullOrWhiteSpace(item.firstHeader.audioClip))
                    {
                        ConvertBase64ToFile(testID, item.Id.ToString(), item.firstHeader.fileName, item.firstHeader.audioClip);
                    }

                    if (item.secondHeader != null && !string.IsNullOrWhiteSpace(item.secondHeader.audioClip))
                    {
                        ConvertBase64ToFile(testID, item.Id.ToString(), item.secondHeader.fileName, item.secondHeader.audioClip);
                    }

                    if (item.thirdHeader != null && !string.IsNullOrWhiteSpace(item.thirdHeader.audioClip))
                    {
                        ConvertBase64ToFile(testID, item.Id.ToString(), item.thirdHeader.fileName, item.thirdHeader.audioClip);
                    }

                    if (item.fourthHeader != null && !string.IsNullOrWhiteSpace(item.fourthHeader.audioClip))
                    {
                        ConvertBase64ToFile(testID, item.Id.ToString(), item.fourthHeader.fileName, item.fourthHeader.audioClip);
                    }

                    if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                    {
                        foreach (var firstHeaderItem in item.firstHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(firstHeaderItem.audioClip))
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), firstHeaderItem.fileName, firstHeaderItem.audioClip);
                            }
                        }
                    }

                    if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                    {
                        foreach (var secondHeaderItem in item.secondHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(secondHeaderItem.audioClip))
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), secondHeaderItem.fileName, secondHeaderItem.audioClip);
                            }
                        }
                    }

                    if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                    {
                        foreach (var thirdHeaderItem in item.thirdHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(thirdHeaderItem.audioClip))
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), thirdHeaderItem.fileName, thirdHeaderItem.audioClip);
                            }
                        }
                    }

                    if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                    {
                        foreach (var fourthHeaderItem in item.fourthHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(fourthHeaderItem.audioClip))
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), fourthHeaderItem.fileName, fourthHeaderItem.audioClip);
                            }
                        }
                    }

                    if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                    {
                        foreach (var incorrectHeaderItem in item.incorrectHeaderItems)
                        {
                            if (!string.IsNullOrWhiteSpace(incorrectHeaderItem.audioClip))
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), incorrectHeaderItem.fileName, incorrectHeaderItem.audioClip);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
            }
        }

        public void ConvertBase64ToFile(string testID, string guidPath, string fileName, string audioClip)
        {
            try
            {
                if (audioClip.Contains(",") && audioClip.Split(",").Length > 0)
                {
                    audioClip = audioClip.Split(",")[1].ToString();
                }

                byte[] filebytes = Convert.FromBase64String(audioClip);

                string folderPath = Path.Combine(projectRootFolder.ToString(), ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder, testID, guidPath);
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }
                string resourcesPath = Path.Combine(folderPath, fileName);

                File.WriteAllBytes(resourcesPath, filebytes);
            }
            catch (Exception ex)
            {
                _logger.LogInformation("Base64ToFile Exception:: TestID:: " + testID + "QuestionID:: " + guidPath + " ::FileName:: " + fileName + " ::Error Message:: " + ex.Message);
            }

        }

        public void DeleteDirectory(string folderPath)
        {
            DirectoryInfo di = new DirectoryInfo(folderPath);
            if (di.Exists)
            {
                foreach (FileInfo file in di.GetFiles())
                {
                    file.Delete();
                }
                foreach (DirectoryInfo dir in di.GetDirectories())
                {
                    dir.Delete(true);
                }

                Directory.Delete(folderPath);
            }
        }
    }
}
