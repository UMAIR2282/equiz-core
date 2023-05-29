using DocumentFormat.OpenXml.Spreadsheet;
using EQuiz.BAL.Services;
using EQuiz.Controllers;
using EQuiz.Objects;
using Microsoft.AspNetCore.Mvc;

namespace EQuiz.Utility
{
    public class AudioFilesProcessor
    {
        private string projectRootFolder;
        private readonly ILogger<AudioFilesProcessor> _logger;
        private readonly AudioFilesService _audioFilesService;
        public AudioFilesProcessor(Microsoft.AspNetCore.Hosting.IHostingEnvironment hostingEnvironment, ILogger<AudioFilesProcessor> logger, AudioFilesService audioFilesService)
        {
            projectRootFolder = hostingEnvironment.ContentRootPath;
            _logger = logger;
            _audioFilesService = audioFilesService;
        }

        public async void ProccessQuestions(List<Question> questions, string testID)
        {
            try
            {
                foreach (var item in questions)
                {
                    var audioFiles = await _audioFilesService.GetAsyncByQuestion(item.Id);

                    if (item.interfaceTag == InterfaceTags.Selector)
                    {
                        if (item.wordItem != null && !string.IsNullOrWhiteSpace(item.wordItem.audioClipId))
                        {
                            var audio = audioFiles.Where(x => x.Id == item.wordItem.audioClipId).FirstOrDefault();
                            if (audio != null)
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), item.wordItem.fileName, audio.audioClip);
                            }
                        }
                    }
                    else if (item.interfaceTag == InterfaceTags.Gamification)
                    {
                        if (item.wordItems != null && !string.IsNullOrWhiteSpace(item.wordItems.audioClipId))
                        {
                            var audio = audioFiles.Where(x => x.Id == item.wordItems.audioClipId).FirstOrDefault();
                            if (audio != null)
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), item.wordItems.fileName, audio.audioClip);
                            }
                        }
                    }
                    else if (item.interfaceTag == InterfaceTags.Rhymification)
                    {
                        if (item.pairs != null && item.pairs.Count > 0)
                        {
                            foreach (var pairItem in item.pairs)
                            {
                                if (!string.IsNullOrWhiteSpace(pairItem.firstAudioClipId))
                                {
                                    var audio = audioFiles.Where(x => x.Id == pairItem.firstAudioClipId).FirstOrDefault();
                                    if (audio != null)
                                    {
                                        ConvertBase64ToFile(testID, item.Id.ToString(), pairItem.firstFileName, audio.audioClip);
                                    }
                                }
                                if (!string.IsNullOrWhiteSpace(pairItem.secondAudioClipId))
                                {
                                    var audio = audioFiles.Where(x => x.Id == pairItem.secondAudioClipId).FirstOrDefault();
                                    if (audio != null)
                                    {
                                        ConvertBase64ToFile(testID, item.Id.ToString(), pairItem.secondFileName, audio.audioClip);
                                    }
                                }
                            }
                        }
                    }
                    else if (item.interfaceTag == InterfaceTags.Doppler)
                    {
                        if (item.sourceItem != null && !string.IsNullOrWhiteSpace(item.sourceItem.audioClipId))
                        {
                            var audio = audioFiles.Where(x => x.Id == item.sourceItem.audioClipId).FirstOrDefault();
                            if (audio != null)
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), item.sourceItem.fileName, audio.audioClip);
                            }
                        }

                        if (item.targetItems != null && item.targetItems.Count > 0)
                        {
                            foreach (var targetItem in item.targetItems)
                            {
                                if (!string.IsNullOrWhiteSpace(targetItem.audioClipId))
                                {
                                    var audio = audioFiles.Where(x => x.Id == targetItem.audioClipId).FirstOrDefault();
                                    if (audio != null)
                                    {
                                        ConvertBase64ToFile(testID, item.Id.ToString(), targetItem.fileName, audio.audioClip);
                                    }
                                }
                            }
                        }
                    }
                    else if (item.interfaceTag == InterfaceTags.Buckets)
                    {
                        if (item.firstHeader != null && !string.IsNullOrWhiteSpace(item.firstHeader.audioClipId))
                        {
                            var audio = audioFiles.Where(x => x.Id == item.firstHeader.audioClipId).FirstOrDefault();
                            if (audio != null)
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), item.firstHeader.fileName, audio.audioClip);
                            }
                        }

                        if (item.secondHeader != null && !string.IsNullOrWhiteSpace(item.secondHeader.audioClipId))
                        {
                            var audio = audioFiles.Where(x => x.Id == item.secondHeader.audioClipId).FirstOrDefault();
                            if (audio != null)
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), item.secondHeader.fileName, audio.audioClip);
                            }
                        }

                        if (item.thirdHeader != null && !string.IsNullOrWhiteSpace(item.thirdHeader.audioClipId))
                        {
                            var audio = audioFiles.Where(x => x.Id == item.thirdHeader.audioClipId).FirstOrDefault();
                            if (audio != null)
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), item.thirdHeader.fileName, audio.audioClip);
                            }
                        }

                        if (item.fourthHeader != null && !string.IsNullOrWhiteSpace(item.fourthHeader.audioClipId))
                        {
                            var audio = audioFiles.Where(x => x.Id == item.fourthHeader.audioClipId).FirstOrDefault();
                            if (audio != null)
                            {
                                ConvertBase64ToFile(testID, item.Id.ToString(), item.fourthHeader.fileName, audio.audioClip);
                            }
                        }

                        if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                        {
                            foreach (var firstHeaderItem in item.firstHeaderItems)
                            {
                                if (!string.IsNullOrWhiteSpace(firstHeaderItem.audioClipId))
                                {
                                    var audio = audioFiles.Where(x => x.Id == firstHeaderItem.audioClipId).FirstOrDefault();
                                    if (audio != null)
                                    {
                                        ConvertBase64ToFile(testID, item.Id.ToString(), firstHeaderItem.fileName, audio.audioClip);
                                    }
                                }
                            }
                        }

                        if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                        {
                            foreach (var secondHeaderItem in item.secondHeaderItems)
                            {
                                if (!string.IsNullOrWhiteSpace(secondHeaderItem.audioClipId))
                                {
                                    var audio = audioFiles.Where(x => x.Id == secondHeaderItem.audioClipId).FirstOrDefault();
                                    if (audio != null)
                                    {
                                        ConvertBase64ToFile(testID, item.Id.ToString(), secondHeaderItem.fileName, audio.audioClip);
                                    }
                                }
                            }
                        }

                        if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                        {
                            foreach (var thirdHeaderItem in item.thirdHeaderItems)
                            {
                                if (!string.IsNullOrWhiteSpace(thirdHeaderItem.audioClipId))
                                {
                                    var audio = audioFiles.Where(x => x.Id == thirdHeaderItem.audioClipId).FirstOrDefault();
                                    if (audio != null)
                                    {
                                        ConvertBase64ToFile(testID, item.Id.ToString(), thirdHeaderItem.fileName, audio.audioClip);
                                    }
                                }
                            }
                        }

                        if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                        {
                            foreach (var fourthHeaderItem in item.fourthHeaderItems)
                            {
                                if (!string.IsNullOrWhiteSpace(fourthHeaderItem.audioClipId))
                                {
                                    var audio = audioFiles.Where(x => x.Id == fourthHeaderItem.audioClipId).FirstOrDefault();
                                    if (audio != null)
                                    {
                                        ConvertBase64ToFile(testID, item.Id.ToString(), fourthHeaderItem.fileName, audio.audioClip);
                                    }
                                }
                            }
                        }

                        if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                        {
                            foreach (var incorrectHeaderItem in item.incorrectHeaderItems)
                            {
                                if (!string.IsNullOrWhiteSpace(incorrectHeaderItem.audioClipId))
                                {
                                    var audio = audioFiles.Where(x => x.Id == incorrectHeaderItem.audioClipId).FirstOrDefault();
                                    if (audio != null)
                                    {
                                        ConvertBase64ToFile(testID, item.Id.ToString(), incorrectHeaderItem.fileName, audio.audioClip);
                                    }
                                }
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

        public async Task<List<Question>> AudioFilesToDBAsync(List<Question> questions)
        {
            foreach (var item in questions)
            {
                if (item.interfaceTag == InterfaceTags.Selector)
                {
                    if (item.wordItem != null && item.wordItem.audioClip != null)
                    {
                        var audioFileID = await InsertAudioFile(item.wordItem.audioClip, item.Id, item.wordItem.name, "wordItem");
                        item.wordItem.audioClipId = audioFileID.ToString();
                        item.wordItem.audioClip = string.Empty;
                    }
                }
                else if (item.interfaceTag == InterfaceTags.Gamification)
                {
                    if (item.wordItems != null && item.wordItems.audioClip != null)
                    {
                        var audioFileID = await InsertAudioFile(item.wordItems.audioClip, item.Id, item.wordItems.name, "wordItems");
                        item.wordItems.audioClipId = audioFileID.ToString();
                        item.wordItems.audioClip = string.Empty;
                    }
                }
                else if (item.interfaceTag == InterfaceTags.Rhymification)
                {
                    if (item.pairs != null && item.pairs.Count > 0)
                    {
                        foreach (var pair in item.pairs)
                        {
                            if (pair != null)
                            {
                                if (pair.firstAudioClip != null)
                                {
                                    var audioFileID = await InsertAudioFile(pair.firstAudioClip, item.Id, pair.firstName, "pairFirstAudioClip");
                                    pair.firstAudioClipId = audioFileID.ToString();
                                    pair.firstAudioClip = string.Empty;
                                }
                                if (pair.secondAudioClip != null)
                                {
                                    var audioFileID = await InsertAudioFile(pair.secondAudioClip, item.Id, pair.secondName, "pairSecondAudioClip");
                                    pair.secondAudioClipId = audioFileID.ToString();
                                    pair.secondAudioClip = string.Empty;
                                }
                            }
                        }
                    }
                }
                else if (item.interfaceTag == InterfaceTags.Doppler)
                {
                    if (item.sourceItem != null && item.sourceItem.audioClip != null)
                    {
                        var audioFileID = await InsertAudioFile(item.sourceItem.audioClip, item.Id, item.sourceItem.name, "sourceItem");
                        item.sourceItem.audioClipId = audioFileID.ToString();
                        item.sourceItem.audioClip = string.Empty;
                    }
                    if (item.targetItems != null && item.targetItems.Count > 0)
                    {
                        foreach (var targetItem in item.targetItems)
                        {
                            var audioFileID = await InsertAudioFile(targetItem.audioClip, item.Id, targetItem.name, "targetItems");
                            targetItem.audioClipId = audioFileID.ToString();
                            targetItem.audioClip = string.Empty;
                        }
                    }
                }
                else if (item.interfaceTag == InterfaceTags.Buckets)
                {
                    if (item.firstHeader != null && item.firstHeader.audioClip != null)
                    {

                        var audioFileID = await InsertAudioFile(item.firstHeader.audioClip, item.Id, item.firstHeader.name, "firstHeader");
                        item.firstHeader.audioClipId = audioFileID.ToString();
                        item.firstHeader.audioClip = string.Empty;
                    }
                    if (item.secondHeader != null && item.secondHeader.audioClip != null)
                    {
                        var audioFileID = await InsertAudioFile(item.secondHeader.audioClip, item.Id, item.secondHeader.name, "secondHeader");
                        item.secondHeader.audioClipId = audioFileID.ToString();
                        item.secondHeader.audioClip = string.Empty;
                    }
                    if (item.thirdHeader != null && item.thirdHeader.audioClip != null)
                    {
                        var audioFileID = await InsertAudioFile(item.thirdHeader.audioClip, item.Id, item.thirdHeader.name, "thirdHeader");
                        item.thirdHeader.audioClipId = audioFileID.ToString();
                        item.thirdHeader.audioClip = string.Empty;
                    }
                    if (item.fourthHeader != null && item.fourthHeader.audioClip != null)
                    {
                        var audioFileID = await InsertAudioFile(item.fourthHeader.audioClip, item.Id, item.fourthHeader.name, "fourthHeader");
                        item.fourthHeader.audioClipId = audioFileID.ToString();
                        item.fourthHeader.audioClip = string.Empty;
                    }

                    if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.firstHeaderItems)
                        {
                            var audioFileID = await InsertAudioFile(headerItem.audioClip, item.Id, headerItem.name, "firstHeaderItems");
                            headerItem.audioClipId = audioFileID.ToString();
                            headerItem.audioClip = string.Empty;
                        }
                    }
                    if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.secondHeaderItems)
                        {
                            var audioFileID = await InsertAudioFile(headerItem.audioClip, item.Id, headerItem.name, "secondHeaderItems");
                            headerItem.audioClipId = audioFileID.ToString();
                            headerItem.audioClip = string.Empty;
                        }
                    }
                    if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.thirdHeaderItems)
                        {
                            var audioFileID = await InsertAudioFile(headerItem.audioClip, item.Id, headerItem.name, "thirdHeaderItems");
                            headerItem.audioClipId = audioFileID.ToString();
                            headerItem.audioClip = string.Empty;
                        }
                    }
                    if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.fourthHeaderItems)
                        {
                            var audioFileID = await InsertAudioFile(headerItem.audioClip, item.Id, headerItem.name, "fourthHeaderItems");
                            headerItem.audioClipId = audioFileID.ToString();
                            headerItem.audioClip = string.Empty;
                        }
                    }
                    if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.incorrectHeaderItems)
                        {
                            var audioFileID = await InsertAudioFile(headerItem.audioClip, item.Id, headerItem.name, "incorrectHeaderItems");
                            headerItem.audioClipId = audioFileID.ToString();
                            headerItem.audioClip = string.Empty;
                        }
                    }
                }

            }


            return questions;
        }

        public async Task<string> InsertAudioFile(string audioClip, string questionId, string name, string fileOrigin)
        {
            AudioFiles audioFiles = new AudioFiles();
            audioFiles.audioClip = audioClip;
            audioFiles.questionId = questionId;
            audioFiles.name = name;
            audioFiles.fileOrigin = fileOrigin;
            var audioFileID = await _audioFilesService.CreateAsync(audioFiles);

            return audioFileID;
        }

        public async Task<Question> CloneAudioFilesToDBAsync(Question item, string oldID)
        {
            var audioFiles = await _audioFilesService.GetAsyncByQuestion(oldID);
            
            foreach (var audio in audioFiles)
            {
                audio.Id = null;
                audio.questionId = item.Id;
                var audioFileID = await _audioFilesService.CreateAsync(audio);

                if (item.interfaceTag == InterfaceTags.Selector)
                {
                    var currFile = audioFiles.Where(x => x.name == item.wordItem.name && x.fileOrigin == "wordItem").FirstOrDefault();
                    if (currFile != null)
                    {
                        item.wordItem.audioClipId = currFile.Id.ToString();
                    }
                }
                else if (item.interfaceTag == InterfaceTags.Gamification)
                {
                    var currFile = audioFiles.Where(x => x.name == item.wordItems.name && x.fileOrigin == "wordItems").FirstOrDefault();
                    if (currFile != null && item.wordItems != null)
                    {
                        item.wordItems.audioClipId = currFile.Id.ToString();
                    }
                }
                else if (item.interfaceTag == InterfaceTags.Rhymification)
                {
                    if (item.pairs != null && item.pairs.Count > 0)
                    {
                        foreach (var pair in item.pairs)
                        {
                            if (pair != null)
                            {
                                var currFile = audioFiles.Where(x => x.name == pair.firstName && x.fileOrigin == "pairFirstAudioClip").FirstOrDefault();
                                if (currFile != null)
                                {
                                    pair.firstAudioClipId = currFile.Id.ToString();
                                }
                                var currSecondFile = audioFiles.Where(x => x.name == pair.secondName && x.fileOrigin == "pairSecondAudioClip").FirstOrDefault();
                                if (currSecondFile != null)
                                {
                                    pair.secondAudioClipId = currSecondFile.Id.ToString();
                                }
                            }
                        }
                    }
                }
                else if (item.interfaceTag == InterfaceTags.Doppler)
                {
                    var currFile = audioFiles.Where(x => x.name == item.sourceItem.name && x.fileOrigin == "sourceItem").FirstOrDefault();
                    if (currFile != null && item.sourceItem != null)
                    {
                        item.sourceItem.audioClipId = currFile.Id.ToString();
                    }
                    if (item.targetItems != null && item.targetItems.Count > 0)
                    {
                        foreach (var targetItem in item.targetItems)
                        {
                            var currTargetFile = audioFiles.Where(x => x.name == targetItem.name && x.fileOrigin == "targetItems").FirstOrDefault();
                            if (currFile != null && targetItem != null)
                            {
                                targetItem.audioClipId = currFile.Id.ToString();
                            }
                        }
                    }
                }
                else if (item.interfaceTag == InterfaceTags.Buckets)
                {
                    var firstHeader = audioFiles.Where(x => x.name == item.firstHeader.name && x.fileOrigin == "firstHeader").FirstOrDefault();
                    if (firstHeader != null && item.firstHeader != null)
                    {
                        item.firstHeader.audioClipId = firstHeader.Id.ToString();
                    }
                    var secondHeader = audioFiles.Where(x => x.name == item.secondHeader.name && x.fileOrigin == "secondHeader").FirstOrDefault();
                    if (secondHeader != null && item.secondHeader != null)
                    {
                        item.secondHeader.audioClipId = secondHeader.Id.ToString();
                    }
                    var thirdHeader = audioFiles.Where(x => x.name == item.thirdHeader.name && x.fileOrigin == "thirdHeader").FirstOrDefault();
                    if (thirdHeader != null && item.thirdHeader != null)
                    {
                        item.thirdHeader.audioClipId = thirdHeader.Id.ToString();
                    }
                    var fourthHeader = audioFiles.Where(x => x.name == item.fourthHeader.name && x.fileOrigin == "fourthHeader").FirstOrDefault();
                    if (fourthHeader != null && item.fourthHeader != null)
                    {
                        item.fourthHeader.audioClipId = fourthHeader.Id.ToString();
                    }

                    if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.firstHeaderItems)
                        {
                            var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "firstHeaderItems").FirstOrDefault();
                            if (headerFile != null && headerItem != null)
                            {
                                headerItem.audioClipId = headerFile.Id.ToString();
                            }                            
                        }
                    }
                    if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.secondHeaderItems)
                        {
                            var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "secondHeaderItems").FirstOrDefault();
                            if (headerFile != null && headerItem != null)
                            {
                                headerItem.audioClipId = headerFile.Id.ToString();
                            }
                        }
                    }
                    if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.thirdHeaderItems)
                        {
                            var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "thirdHeaderItems").FirstOrDefault();
                            if (headerFile != null && headerItem != null)
                            {
                                headerItem.audioClipId = headerFile.Id.ToString();
                            }
                        }
                    }
                    if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.fourthHeaderItems)
                        {
                            var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "fourthHeaderItems").FirstOrDefault();
                            if (headerFile != null && headerItem != null)
                            {
                                headerItem.audioClipId = headerFile.Id.ToString();
                            }
                        }
                    }
                    if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                    {
                        foreach (var headerItem in item.incorrectHeaderItems)
                        {
                            var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "incorrectHeaderItems").FirstOrDefault();
                            if (headerFile != null && headerItem != null)
                            {
                                headerItem.audioClipId = headerFile.Id.ToString();
                            }
                        }
                    }
                }
            }
            return item;
        }
    }
}
