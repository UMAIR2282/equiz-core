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

namespace EQuiz.DAL.Repositories
{
    public class TestRepository : IRepositoryTest<Test>
    {
        private readonly IMongoCollection<Test> _TestsCollection;

        public TestRepository(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(Test).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _TestsCollection = mongoDatabase.GetCollection<Test>(collectionName);
        }


        public async Task<List<Test>> GetAsync()
        {
            return await _TestsCollection.Find(_ => true).ToListAsync();
        }

        public async Task<Test> GetAsync(string id)
        {
            return await _TestsCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(Test newTest)
        {
            await _TestsCollection.InsertOneAsync(newTest);
        }

        public async Task UpdateAsync(string id, Test updatedTest)
        {
            await _TestsCollection.ReplaceOneAsync(x => x.Id == id, updatedTest);
        }

        public async Task RemoveAsync(string id)
        {
            await _TestsCollection.DeleteOneAsync(x => x.Id == id);
        }
    }
}
