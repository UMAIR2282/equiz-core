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
    public class ParticipantRepositry : IRepositoryParticipant<Participant>
    {
        private readonly IMongoCollection<Participant> _ParticipantCollection;

        public ParticipantRepositry(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(Participant).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _ParticipantCollection = mongoDatabase.GetCollection<Participant>(collectionName);
        }

        public async Task<List<Participant>> GetAsync()
        {
            return await _ParticipantCollection.Find(_ => true).ToListAsync();
        }

        public async Task<Participant> GetAsync(string id)
        {
            return await _ParticipantCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task<Participant> GetAsyncByIdentifier(string Identifier)
        {
            return await _ParticipantCollection.Find(x => x.Identifier == Identifier).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(Participant newParticipant)
        {
            await _ParticipantCollection.InsertOneAsync(newParticipant);
        }

        public async Task UpdateAsync(string id, Participant updatedParticipant)
        {
            await _ParticipantCollection.ReplaceOneAsync(x => x.Id == id, updatedParticipant);
        }

        public async Task RemoveAsync(string id)
        {
            await _ParticipantCollection.DeleteOneAsync(x => x.Id == id);
        }
    }
}
