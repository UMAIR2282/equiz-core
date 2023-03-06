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
    public class QuestionModeRepository : IRepositoryQuestionMode<QuestionMode>
    {
        private readonly IMongoCollection<QuestionMode> _QuestionModesCollection;

        public QuestionModeRepository(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(QuestionMode).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _QuestionModesCollection = mongoDatabase.GetCollection<QuestionMode>(collectionName);
        }


        public async Task<List<QuestionMode>> GetAsync()
        {
            return await _QuestionModesCollection.Find(_ => true).ToListAsync();
        }

        public async Task<QuestionMode> GetAsync(string id)
        {
            return await _QuestionModesCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(QuestionMode newQuestionMode)
        {
            await _QuestionModesCollection.InsertOneAsync(newQuestionMode);
        }

        public async Task UpdateAsync(string id, QuestionMode updatedQuestionMode)
        {
            await _QuestionModesCollection.ReplaceOneAsync(x => x.Id == id, updatedQuestionMode);
        }

        public async Task RemoveAsync(string id)
        {
            await _QuestionModesCollection.DeleteOneAsync(x => x.Id == id);
        }
    }
}
