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
    public class UserRepositry : IRepositoryUser<User>
    {
        private readonly IMongoCollection<User> _UsersCollection;

        public UserRepositry(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(User).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _UsersCollection = mongoDatabase.GetCollection<User>(collectionName);
        }


        public async Task<List<User>> GetAsync()
        {
            return await _UsersCollection.Find(_ => true).ToListAsync();
        }

        public async Task<User> GetAsync(string id)
        {
            return await _UsersCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task<User> GetAsyncByUsername(string username)
        {
            return await _UsersCollection.Find(x => x.Username == username).FirstOrDefaultAsync();
        }

        public async Task<User> GetAsyncByEmail(string email)
        {
            return await _UsersCollection.Find(x => x.Email == email).FirstOrDefaultAsync();
        }
        public async Task<User> GetAsyncByIdentifier(string Identifier)
        {
            return await _UsersCollection.Find(x => x.Identifier == Identifier).FirstOrDefaultAsync();
        }
        public async Task<User> GetAsyncByEmailPassword(string Email, string Password)
        {
            return await _UsersCollection.Find(x => x.Email == Email && x.Password == Password).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(User newUser)
        {
            await _UsersCollection.InsertOneAsync(newUser);
        }

        public async Task UpdateAsync(string id, User updatedUser)
        {
            await _UsersCollection.ReplaceOneAsync(x => x.Id == id, updatedUser);
        }

        public async Task RemoveAsync(string id)
        {
            await _UsersCollection.DeleteOneAsync(x => x.Id == id);
        }
    }
}
