using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson;
using System.Xml.Linq;
using MongoDB.Driver.Core.Misc;
using System.Reflection;
using System.Collections;
using static System.Net.Mime.MediaTypeNames;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using Microsoft.EntityFrameworkCore.Storage;
using MongoDB.Bson.IO;
using System.Text.Json;

namespace EQuiz.DAL.Repositories
{
    public class UserTestRepository : IRepositoryUserTest<UserTest>
    {
        private readonly IMongoCollection<UserTest> _TestsCollection;

        public UserTestRepository(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(UserTest).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _TestsCollection = mongoDatabase.GetCollection<UserTest>(collectionName);
        }


        public async Task<List<UserTest>> GetAsync()
        {
            return await _TestsCollection.Find(_ => true).ToListAsync();
        }

        public async Task<List<UserTest>> GetAsyncByUser(string UserId)
        {
            return await _TestsCollection.Find(x => x.UserId == UserId).ToListAsync();
        }

        public async Task<UserTest> GetAsync(string id)
        {
            return await _TestsCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task<UserTest> GetAsyncByToken(string Token, string UserId)
        {
            return await _TestsCollection.Find(x => x.token == Token && x.UserId == UserId).FirstOrDefaultAsync();
        }

        public async Task<List<UserTest>> GetAsyncAllByToken(string Token)
        {
            return await _TestsCollection.Find(x => x.token == Token).ToListAsync();
        }

        public async Task<List<UserTest>> GetAsyncTestResult(string Token)
        {
            try
            {

                var lstParticipantTestViewModal1 = _TestsCollection
                .Aggregate()
                .Match(c => c.token == Token)
                .Lookup("Participants", "UserId", "_id", "Participant").ToList();

                var lstParticipantTestViewModal = _TestsCollection
                .Aggregate()
                .Match(c => c.token == Token)
                .Lookup("Participants", "UserId", "_id", "Participant")
                .As<ParticipantTestViewModal>()
                .ToList();
                //return lstParticipantTestViewModal;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                //return null;
            }

            return await _TestsCollection.Find(x => x.token == Token).ToListAsync();
        }

        public async Task<long> GetUserTestsCount(string Token)
        {
            return await _TestsCollection.Find(x => x.token == Token).CountDocumentsAsync();
        }

        public async Task<long> GetCompSubmissionsCount(string Token)
        {
            return await _TestsCollection.Find(x => x.token == Token && x.isFinished == true).CountDocumentsAsync();
        }

        public async Task<long> GetInprogressSubmissionsCount(string Token)
        {
            return await _TestsCollection.Find(x => x.token == Token && x.isFinished == false).CountDocumentsAsync();
        }

        public async Task<string> UpsertTestAsync(UserTest test)
        {
            try
            {
                UserTest testExists = await _TestsCollection.Find(x => x.token == test.token && x.UserId == test.UserId).FirstOrDefaultAsync();

                var filters = Builders<UserTest>.Filter.Where(s => s.token == test.token && s.UserId == test.UserId);


                var update = Builders<UserTest>.Update
                    .Set(p => p.name, test.name)
                    .Set(p => p.TestId, test.TestId)
                    .Set(p => p.additionalDetails, test.additionalDetails)
                    .Set(p => p.token, test.token)
                    .Set(p => p.UserId, test.UserId)
                    .Set(p => p.lastModifiedDate, DateTime.UtcNow)
                    .Set(p => p.createdDate, testExists != null && testExists.createdDate != null ? testExists.createdDate : DateTime.UtcNow)
                    .Set(p => p.questions, test.questions)
                    .Set(p => p.isFinished, test.isFinished)
                    .Set(p => p.finishedOn, test.finishedOn);

                UpdateResult result = await _TestsCollection.UpdateOneAsync(filters, update, new UpdateOptions { IsUpsert = true });

                string testID = string.Empty;

                if (result.UpsertedId != null)
                {
                    testID = result.UpsertedId.ToString();
                }
                else
                {
                    var latestTestData = _TestsCollection.Find(filters).SingleOrDefault();
                    testID = latestTestData.Id;
                }
                return testID;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return null;
            }
        }

        public async Task UpdateTestQuestion(UserTest test)
        {
            try
            {
                //var filter = Builders<UserTest>.Filter;
                //var testIdAndQuestionIdFilter = filter.And(
                //      filter.Eq(x => x.token, test.token));

                var filters = Builders<UserTest>.Filter.Where(s => s.token == test.token && s.UserId == test.UserId);

                var latestTestData = _TestsCollection.Find(filters).SingleOrDefault();

                var data = ObjectExtensions.CopyAllUserTestFieldsTo(latestTestData, test);

                var update = Builders<UserTest>.Update
                    .Set(p => p.name, data.name)
                    .Set(p => p.additionalDetails, data.additionalDetails)
                    .Set(p => p.token, data.token)
                    .Set(p => p.UserId, data.UserId)
                    .Set(p => p.isFinished, data.isFinished)
                    .Set(p => p.finishedOn, data.finishedOn)
                    .Set(p => p.lastModifiedDate, DateTime.UtcNow)
                    .Set(p => p.questions, data.questions);
                await _TestsCollection.UpdateOneAsync(filters, update);
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                throw;
            }

        }

        public async Task CreateAsync(UserTest newTest)
        {
            await _TestsCollection.InsertOneAsync(newTest);
        }

        public async Task UpdateAsync(string id, UserTest updatedTest)
        {
            await _TestsCollection.ReplaceOneAsync(x => x.Id == id, updatedTest);
        }

        public async Task RemoveAsync(string token)
        {
            await _TestsCollection.DeleteOneAsync(x => x.token == token);
        }

        public async Task<List<UserTest>> GetAsyncBatchCloneTests(string tokenPrefix, string userId)
        {
            try
            {
                var userFilter = Builders<UserTest>.Filter.Eq("UserId", userId);
                var tokenFilter = Builders<UserTest>.Filter.Regex("token", "^" + tokenPrefix + ".*");
                var lstTests = await _TestsCollection.Find(Builders<UserTest>.Filter.And(userFilter, tokenFilter)).ToListAsync();

                return lstTests;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return null;
            }
        }
    }


}
