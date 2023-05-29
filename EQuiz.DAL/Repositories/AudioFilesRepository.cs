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
using SharpCompress.Common;
using static System.Net.Mime.MediaTypeNames;

namespace EQuiz.DAL.Repositories
{
    public class AudioFilesRepository : IRepositoryAudioFiles<AudioFiles>
    {
        private readonly IMongoCollection<AudioFiles> _AudioFilessCollection;

        public AudioFilesRepository(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(AudioFiles).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _AudioFilessCollection = mongoDatabase.GetCollection<AudioFiles>(collectionName);
        }


        public async Task<List<AudioFiles>> GetAsync()
        {
            return await _AudioFilessCollection.Find(_ => true).ToListAsync();
        }

        public async Task<AudioFiles> GetAsync(string id)
        {
            return await _AudioFilessCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task<List<AudioFiles>> GetAsyncByQuestion(string questionId)
        {
            return await _AudioFilessCollection.Find(x => x.questionId == questionId).ToListAsync();
        }

        public async Task<string> CreateAsync(AudioFiles newAudioFile)
        {
            await _AudioFilessCollection.InsertOneAsync(newAudioFile);
            return newAudioFile.Id;
        }

        public async Task UpdateAsync(string id, AudioFiles updatedAudioFiles)
        {
            await _AudioFilessCollection.ReplaceOneAsync(x => x.Id == id, updatedAudioFiles);
        }

        public async Task RemoveAsync(string id)
        {
            await _AudioFilessCollection.DeleteOneAsync(x => x.Id == id);
        }

        public async Task RemoveAsyncByQuestion(string questionId)
        {
            var filter = Builders<AudioFiles>.Filter.Eq(r => r.questionId, questionId);
            await _AudioFilessCollection.DeleteManyAsync(filter);
        }
    }
}
