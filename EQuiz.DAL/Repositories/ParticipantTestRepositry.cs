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
    public class ParticipantTestRepositry : IRepositoryParticipantTest<ParticipantTestViewModal>
    {
        private readonly IMongoCollection<UserTest> _TestsCollection;

        public ParticipantTestRepositry(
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

        public async Task<List<ParticipantTestViewModal>> GetAsyncTestResult(string Token)
        {
            try
            {
                var lstParticipantTestViewModal =await _TestsCollection
                .Aggregate()
                .Match(c => c.token == Token && c.isFinished == true)
                .Lookup("Participants", "UserId", "_id", "Participant")
                .As<ParticipantTestViewModal>()
                .ToListAsync();
                return lstParticipantTestViewModal;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return null;
            }

        }
    }
}
