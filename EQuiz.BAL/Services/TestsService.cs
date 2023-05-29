using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace EQuiz.BAL.Services;

public class TestsService
{
    public readonly IRepositoryTest<Test> _repository;

    public readonly IRepositoryUserTest<UserTest> _userTestRepository;
    private readonly AudioFilesService _audioFilesService;

    public readonly IRepositoryParticipantTest<ParticipantTestViewModal> _participantTestViewModal;

    public TestsService(IRepositoryTest<Test> repository, IRepositoryUserTest<UserTest> userTestRepository, IRepositoryParticipantTest<ParticipantTestViewModal> participantTestViewModal, AudioFilesService audioFilesService)
    {
        _repository = repository;
        _userTestRepository = userTestRepository;
        _participantTestViewModal = participantTestViewModal;
        _audioFilesService = audioFilesService;
    }

    public async Task<List<Test>> GetAsync()
    {
        try
        {
            List<Test> lstTests = await _repository.GetAsync();
            if (lstTests != null && lstTests.Count > 0)
            {
                lstTests = AudioFilesURL(lstTests);
            }
            return lstTests;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<List<Test>> GetAsyncByUser(string UserId)
    {
        try
        {
            List<Test> lstTests = await _repository.GetAsyncByUser(UserId);
            if (lstTests != null && lstTests.Count > 0)
            {
                lstTests = AudioFilesURL(lstTests);
            }
            return lstTests;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<List<Test>> GetAsyncTestsInfoByUser(string UserId)
    {
        try
        {
            List<Test> lstTests = await _repository.GetAsyncByUser(UserId);
            return lstTests;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public List<Test> AudioFilesURL(List<Test> lstTests)
    {
        var rootPath = Path.Combine(ConfigFile.eQuizAPIBase, ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder);
        if (lstTests != null && lstTests.Count > 0)
        {
            foreach (var item in lstTests)
            {
                rootPath = rootPath + "/" + item.Id;
                if (item.questions != null && item.questions.Count > 0)
                {
                    foreach (var ques in item.questions)
                    {
                        if (ques.pairs != null && ques.pairs.Count > 0)
                        {
                            foreach (var pair in ques.pairs)
                            {
                                pair.firstUrl = rootPath + "/" + ques.Id + "/" + pair.firstFileName;
                                pair.secondUrl = rootPath + "/" + ques.Id + "/" + pair.secondFileName;
                            }
                        }
                        if (ques.wordItem != null)
                        {
                            ques.wordItem.url = rootPath + "/" + ques.Id + "/" + ques.wordItem.fileName;
                        }

                        if (ques.wordItems != null)
                        {
                            ques.wordItems.url = rootPath + "/" + ques.Id + "/" + ques.wordItems.fileName;
                        }

                        if (ques.sourceItem != null)
                        {
                            ques.sourceItem.url = rootPath + "/" + ques.Id + "/" + ques.sourceItem.fileName;
                        }

                        if (ques.targetItems != null && ques.targetItems.Count > 0)
                        {
                            foreach (var target in ques.targetItems)
                            {
                                target.url = rootPath + "/" + ques.Id + "/" + target.fileName;
                            }
                        }

                        if (ques.firstHeader != null)
                        {
                            ques.firstHeader.url = rootPath + "/" + ques.Id + "/" + ques.firstHeader.fileName;
                        }

                        if (ques.firstHeaderItems != null && ques.firstHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.firstHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }

                        if (ques.secondHeader != null)
                        {
                            ques.secondHeader.url = rootPath + "/" + ques.Id + "/" + ques.secondHeader.fileName;
                        }

                        if (ques.secondHeaderItems != null && ques.secondHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.secondHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }

                        if (ques.thirdHeader != null)
                        {
                            ques.thirdHeader.url = rootPath + "/" + ques.Id + "/" + ques.thirdHeader.fileName;
                        }

                        if (ques.thirdHeaderItems != null && ques.thirdHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.thirdHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }

                        if (ques.fourthHeader != null)
                        {
                            ques.fourthHeader.url = rootPath + "/" + ques.Id + "/" + ques.fourthHeader.fileName;
                        }

                        if (ques.fourthHeaderItems != null && ques.fourthHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.fourthHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }

                        if (ques.incorrectHeaderItems != null && ques.incorrectHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.incorrectHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }
                    }
                }
            }
        }
        return lstTests;
    }

    public async Task<Test> GetAsync(string id)
    {
        try
        {
            return await _repository.GetAsync(id);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<Test> GetAsyncByToken(string token, string UserId)
    {
        try
        {
            Test test = new Test();
            test = await _repository.GetAsyncByToken(token, UserId);
            if (test != null && test.Id != null)
            {
                List<Test> lstTest = new List<Test>();
                lstTest.Add(test);

                test = AudioFilesURL(lstTest).FirstOrDefault();
            }
            return test;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<Test> GetAsyncByToken(string token)
    {
        try
        {
            Test test = new Test();
            test = await _repository.GetAsyncByToken(token);
            if (test != null && test.Id != null)
            {
                List<Test> lstTest = new List<Test>();
                lstTest.Add(test);

                test = AudioFilesURL(lstTest).FirstOrDefault();
            }
            return test;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<List<Test>> GetAsyncBatchCloneTests(string tokenPrefix, string UserId)
    {
        try
        {
            var lstTests = await _repository.GetAsyncBatchCloneTests(tokenPrefix, UserId);
            return lstTests;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<string> UpsertTestAsync(Test test)
    {
        try
        {
            var testID = await _repository.UpsertTestAsync(test);
            return testID;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task UpdateTestQuestion(Test test, string token)
    {
        try
        {
            test.token = token;
            await _repository.UpdateTestQuestion(test);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task UpdateTestQuestionFields(Test test, string token)
    {
        try
        {
            test.token = token;
            var data = await _repository.GetMappedTestQuestion(test);
            
            if (data != null)
            {
                foreach (var item in data.questions)
                {
                    var audioFiles = await _audioFilesService.GetAsyncByQuestion(item.Id);

                    if (item.interfaceTag == InterfaceTags.Selector)
                    {
                        var currFile = audioFiles.Where(x => x.name == item.wordItem.name && x.fileOrigin == "wordItem").FirstOrDefault();
                        if (currFile != null && item.wordItem != null && item.wordItem.audioClip != null)
                        {
                            currFile.audioClip = item.wordItem.audioClip;
                            currFile.name = item.wordItem.name;
                            item.wordItem.audioClip = null;
                            await _audioFilesService.UpdateAsync(currFile.Id, currFile);
                        }
                    }
                    else if (item.interfaceTag == InterfaceTags.Gamification)
                    {
                        var currFile = audioFiles.Where(x => x.name == item.wordItems.name && x.fileOrigin == "wordItems").FirstOrDefault();
                        if (currFile != null && item.wordItems != null && item.wordItems.audioClip != null)
                        {
                            currFile.audioClip = item.wordItems.audioClip;
                            currFile.name = item.wordItems.name;
                            item.wordItems.audioClip = null;
                            await _audioFilesService.UpdateAsync(currFile.Id, currFile);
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
                                    if (currFile != null && pair != null && pair.firstAudioClip != null)
                                    {
                                        currFile.audioClip = pair.firstAudioClip;
                                        currFile.name = pair.firstName;
                                        pair.firstAudioClip = null;
                                        await _audioFilesService.UpdateAsync(currFile.Id, currFile);
                                    }
                                    var currSecondFile = audioFiles.Where(x => x.name == pair.secondName && x.fileOrigin == "pairSecondAudioClip").FirstOrDefault();
                                    if (currFile != null && pair != null && pair.secondAudioClip != null)
                                    {
                                        currFile.audioClip = pair.secondAudioClip;
                                        currFile.name = pair.secondName;
                                        pair.secondAudioClip = null;
                                        await _audioFilesService.UpdateAsync(currFile.Id, currFile);
                                    }
                                }
                            }
                        }
                    }
                    else if (item.interfaceTag == InterfaceTags.Doppler)
                    {
                        var currFile = audioFiles.Where(x => x.name == item.sourceItem.name && x.fileOrigin == "sourceItem").FirstOrDefault();
                        if (currFile != null && item.sourceItem != null && item.sourceItem.audioClip != null)
                        {
                            currFile.audioClip = item.sourceItem.audioClip;
                            currFile.name = item.sourceItem.name;
                            item.sourceItem.audioClip = null;
                            await _audioFilesService.UpdateAsync(currFile.Id, currFile);
                        }
                        if (item.targetItems != null && item.targetItems.Count > 0)
                        {
                            foreach (var targetItem in item.targetItems)
                            {
                                var currTargetFile = audioFiles.Where(x => x.name == targetItem.name && x.fileOrigin == "targetItems").FirstOrDefault();
                                if (currTargetFile != null && targetItem != null && targetItem.audioClip != null)
                                {
                                    currTargetFile.audioClip = targetItem.audioClip;
                                    currTargetFile.name = targetItem.name;
                                    targetItem.audioClip = null;
                                    await _audioFilesService.UpdateAsync(currTargetFile.Id, currFile);
                                }
                            }
                        }
                    }
                    else if (item.interfaceTag == InterfaceTags.Buckets)
                    {
                        var firstHeader = audioFiles.Where(x => x.name == item.firstHeader.name && x.fileOrigin == "firstHeader").FirstOrDefault();
                        if (firstHeader != null && item.firstHeader != null && item.firstHeader.audioClip != null)
                        {
                            firstHeader.audioClip = item.firstHeader.audioClip;
                            firstHeader.name = item.firstHeader.name;
                            item.firstHeader.audioClip = null;
                            await _audioFilesService.UpdateAsync(firstHeader.Id, firstHeader);
                        }
                        var secondHeader = audioFiles.Where(x => x.name == item.secondHeader.name && x.fileOrigin == "secondHeader").FirstOrDefault();
                        if (secondHeader != null && item.secondHeader != null && item.secondHeader.audioClip != null)
                        {
                            secondHeader.audioClip = item.secondHeader.audioClip;
                            secondHeader.name = item.secondHeader.name;
                            item.secondHeader.audioClip = null;
                            await _audioFilesService.UpdateAsync(secondHeader.Id, secondHeader);
                        }
                        var thirdHeader = audioFiles.Where(x => x.name == item.thirdHeader.name && x.fileOrigin == "thirdHeader").FirstOrDefault();
                        if (thirdHeader != null && item.thirdHeader != null && item.thirdHeader.audioClip!=null)
                        {
                            thirdHeader.audioClip = item.thirdHeader.audioClip;
                            thirdHeader.name = item.thirdHeader.name;
                            item.thirdHeader.audioClip = null;
                            await _audioFilesService.UpdateAsync(thirdHeader.Id, thirdHeader);
                        }
                        var fourthHeader = audioFiles.Where(x => x.name == item.fourthHeader.name && x.fileOrigin == "fourthHeader").FirstOrDefault();
                        if (fourthHeader != null && item.fourthHeader != null && item.fourthHeader.audioClip!=null)
                        {
                            fourthHeader.audioClip = item.fourthHeader.audioClip;
                            fourthHeader.name = item.fourthHeader.name;
                            item.fourthHeader.audioClip = null;
                            await _audioFilesService.UpdateAsync(fourthHeader.Id, fourthHeader);
                        }

                        if (item.firstHeaderItems != null && item.firstHeaderItems.Count > 0)
                        {
                            foreach (var headerItem in item.firstHeaderItems)
                            {
                                var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "firstHeaderItems").FirstOrDefault();
                                if (headerFile != null && headerItem != null && headerItem.audioClip!=null)
                                {
                                    headerFile.audioClip = headerItem.audioClip;
                                    headerFile.name = headerItem.name;
                                    headerItem.audioClip = null;
                                    await _audioFilesService.UpdateAsync(headerFile.Id, headerFile);
                                }
                            }
                        }
                        if (item.secondHeaderItems != null && item.secondHeaderItems.Count > 0)
                        {
                            foreach (var headerItem in item.secondHeaderItems)
                            {
                                var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "secondHeaderItems").FirstOrDefault();
                                if (headerFile != null && headerItem != null && headerItem.audioClip != null)
                                {
                                    headerFile.audioClip = headerItem.audioClip;
                                    headerFile.name = headerItem.name;
                                    headerItem.audioClip = null;
                                    await _audioFilesService.UpdateAsync(headerFile.Id, headerFile);
                                }
                            }
                        }
                        if (item.thirdHeaderItems != null && item.thirdHeaderItems.Count > 0)
                        {
                            foreach (var headerItem in item.thirdHeaderItems)
                            {
                                var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "thirdHeaderItems").FirstOrDefault();
                                if (headerFile != null && headerItem != null && headerItem.audioClip != null)
                                {
                                    headerFile.audioClip = headerItem.audioClip;
                                    headerFile.name = headerItem.name;
                                    headerItem.audioClip = null;
                                    await _audioFilesService.UpdateAsync(headerFile.Id, headerFile);
                                }
                            }
                        }
                        if (item.fourthHeaderItems != null && item.fourthHeaderItems.Count > 0)
                        {
                            foreach (var headerItem in item.fourthHeaderItems)
                            {
                                var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "fourthHeaderItems").FirstOrDefault();
                                if (headerFile != null && headerItem != null && headerItem.audioClip != null)
                                {
                                    headerFile.audioClip = headerItem.audioClip;
                                    headerFile.name = headerItem.name;
                                    headerItem.audioClip = null;
                                    await _audioFilesService.UpdateAsync(headerFile.Id, headerFile);
                                }
                            }
                        }
                        if (item.incorrectHeaderItems != null && item.incorrectHeaderItems.Count > 0)
                        {
                            foreach (var headerItem in item.incorrectHeaderItems)
                            {
                                var headerFile = audioFiles.Where(x => x.name == headerItem.name && x.fileOrigin == "incorrectHeaderItems").FirstOrDefault();
                                if (headerFile != null && headerItem != null && headerItem.audioClip != null)
                                {
                                    headerFile.audioClip = headerItem.audioClip;
                                    headerFile.name = headerItem.name;
                                    headerItem.audioClip = null;
                                    await _audioFilesService.UpdateAsync(headerFile.Id, headerFile);
                                }
                            }
                        }
                    }
                }
                await _repository.UpdateAsync(data.Id, data);

            }
        }
        catch (Exception)
        {
            throw;
        }
    }


    public async Task CreateAsync(Test newTest)
    {
        try
        {
            await _repository.CreateAsync(newTest);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task UpdateAsync(string id, Test updatedTest)
    {
        try
        {
            await _repository.UpdateAsync(id, updatedTest);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task RemoveAsync(string token)
    {
        try
        {
            await _repository.RemoveAsync(token);
        }
        catch (Exception)
        {
            throw;
        }
    }

    #region FrontEnd Test Region

    public async Task<string> UpsertUserTestAsync(UserTest test)
    {
        try
        {
            var testID = await _userTestRepository.UpsertTestAsync(test);
            return testID;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task UpdateUserTestQuestion(UserTest test, string token)
    {
        try
        {
            test.token = token;
            await _userTestRepository.UpdateTestQuestion(test);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<List<UserTest>> GetUserTestsResponseHistory(string UserId)
    {
        try
        {
            List<UserTest> lstTest = await _userTestRepository.GetAsyncByUser(UserId);
            return lstTest;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<List<UserTest>> GetAsyncAllByToken(string token)
    {
        try
        {
            List<UserTest> lstTest = await _userTestRepository.GetAsyncAllByToken(token);
            return lstTest;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<List<ParticipantTestViewModal>> GetAsyncTestResult(string token)
    {
        try
        {
            List<ParticipantTestViewModal> lstTest = await _participantTestViewModal.GetAsyncTestResult(token);
            return lstTest;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<long> GetCompSubmissionsCount(string token)
    {
        try
        {
            var lstTestCount = await _userTestRepository.GetCompSubmissionsCount(token);
            return lstTestCount;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<long> GetInprogressSubmissionsCount(string token)
    {
        try
        {
            var lstTestCount = await _userTestRepository.GetInprogressSubmissionsCount(token);
            return lstTestCount;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<long> GetUserTestsCount(string token)
    {
        try
        {
            return await _userTestRepository.GetUserTestsCount(token);
        }
        catch (Exception)
        {
            return 0;
        }
    }
    //

    public async Task<UserTest> GetUserTestAsyncByToken(string token, string UserId)
    {
        try
        {
            UserTest test = new UserTest();
            test = await _userTestRepository.GetAsyncByToken(token, UserId);

            if (test != null && test.Id != null)
            {
                if (test.questions != null)
                {
                    test.questions = test.questions.OrderBy(x => x.randomizedSequenceId).ToList();
                }
                List<UserTest> lstTest = new List<UserTest>();
                lstTest.Add(test);

                test = UserTestAudioFilesURL(lstTest).FirstOrDefault();
            }
            return test;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public List<UserTest> UserTestAudioFilesURL(List<UserTest> lstTests)
    {

        var rootPath = Path.Combine(ConfigFile.eQuizAPIBase, ConfigFile.ResourcesRootFolder, ConfigFile.AudioRootFolder);
        if (lstTests != null && lstTests.Count > 0)
        {
            foreach (var item in lstTests)
            {
                rootPath = rootPath + "/" + item.TestId;
                if (item.questions != null && item.questions.Count > 0)
                {
                    foreach (var ques in item.questions)
                    {
                        if (ques.pairs != null && ques.pairs.Count > 0)
                        {
                            foreach (var pair in ques.pairs)
                            {
                                pair.firstUrl = rootPath + "/" + ques.Id + "/" + pair.firstFileName;
                                pair.secondUrl = rootPath + "/" + ques.Id + "/" + pair.secondFileName;
                            }
                        }
                        if (ques.wordItem != null)
                        {
                            ques.wordItem.url = rootPath + "/" + ques.Id + "/" + ques.wordItem.fileName;
                        }

                        if (ques.wordItems != null)
                        {
                            ques.wordItems.url = rootPath + "/" + ques.Id + "/" + ques.wordItems.fileName;
                        }

                        if (ques.sourceItem != null)
                        {
                            ques.sourceItem.url = rootPath + "/" + ques.Id + "/" + ques.sourceItem.fileName;
                        }

                        if (ques.targetItems != null && ques.targetItems.Count > 0)
                        {
                            foreach (var target in ques.targetItems)
                            {
                                target.url = rootPath + "/" + ques.Id + "/" + target.fileName;
                            }
                        }

                        if (ques.firstHeader != null)
                        {
                            ques.firstHeader.url = rootPath + "/" + ques.Id + "/" + ques.firstHeader.fileName;
                        }

                        if (ques.firstHeaderItems != null && ques.firstHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.firstHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }

                        if (ques.secondHeader != null)
                        {
                            ques.secondHeader.url = rootPath + "/" + ques.Id + "/" + ques.secondHeader.fileName;
                        }

                        if (ques.secondHeaderItems != null && ques.secondHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.secondHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }

                        if (ques.thirdHeader != null)
                        {
                            ques.thirdHeader.url = rootPath + "/" + ques.Id + "/" + ques.thirdHeader.fileName;
                        }

                        if (ques.thirdHeaderItems != null && ques.thirdHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.thirdHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }

                        if (ques.fourthHeader != null)
                        {
                            ques.fourthHeader.url = rootPath + "/" + ques.Id + "/" + ques.fourthHeader.fileName;
                        }

                        if (ques.fourthHeaderItems != null && ques.fourthHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.fourthHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }

                        if (ques.incorrectHeaderItems != null && ques.incorrectHeaderItems.Count > 0)
                        {
                            foreach (var head in ques.incorrectHeaderItems)
                            {
                                head.url = rootPath + "/" + ques.Id + "/" + head.fileName;
                            }
                        }
                    }
                }
            }
        }
        return lstTests;
    }

    #endregion
}
