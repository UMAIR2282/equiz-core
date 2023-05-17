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
    public class RefreshTokenRepository : IRepositoryRefreshToken<RefreshToken>
    {
        private readonly IMongoCollection<RefreshToken> _RefreshTokensCollection;

        public RefreshTokenRepository(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(RefreshToken).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _RefreshTokensCollection = mongoDatabase.GetCollection<RefreshToken>(collectionName);
        }


        public async Task<List<RefreshToken>> GetAsync()
        {
            return await _RefreshTokensCollection.Find(_ => true).ToListAsync();
        }

        public async Task<RefreshToken> GetAsync(string id)
        {
            return await _RefreshTokensCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task<RefreshToken> GetAsyncByUser(string UserId)
        {
            return await _RefreshTokensCollection.Find(x => x.UserId == UserId).FirstOrDefaultAsync();
        }
        public async Task<RefreshToken> GetAsyncByToken(string Token)
        {
            return await _RefreshTokensCollection.Find(x => x.Token == Token).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(RefreshToken newRefreshToken)
        {
            await _RefreshTokensCollection.InsertOneAsync(newRefreshToken);
        }

        public async Task UpdateAsync(string id, RefreshToken updatedRefreshToken)
        {
            await _RefreshTokensCollection.ReplaceOneAsync(x => x.Id == id, updatedRefreshToken);
        }

        public async Task RemoveAsync(string id)
        {
            await _RefreshTokensCollection.DeleteOneAsync(x => x.Id == id);
        }
    }
}
