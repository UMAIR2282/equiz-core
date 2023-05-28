using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;

namespace EQuiz.BAL.Services;

public class TestsService
{
    public readonly IRepositoryTest<Test> _repository;

    public readonly IRepositoryUserTest<UserTest> _userTestRepository;

    public readonly IRepositoryParticipantTest<ParticipantTestViewModal> _participantTestViewModal;

    public TestsService(IRepositoryTest<Test> repository, IRepositoryUserTest<UserTest> userTestRepository, IRepositoryParticipantTest<ParticipantTestViewModal> participantTestViewModal)
    {
        _repository = repository;
        _userTestRepository = userTestRepository;
        _participantTestViewModal = participantTestViewModal;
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
