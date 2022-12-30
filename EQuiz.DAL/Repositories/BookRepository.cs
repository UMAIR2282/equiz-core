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
    public class BookRepository : IRepositoryEQuiz<Book>
    {
        private readonly IMongoCollection<Book> _booksCollection;

        public BookRepository(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(Book).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _booksCollection = mongoDatabase.GetCollection<Book>(collectionName);
        }


        public async Task<List<Book>> GetAsync()
        {
            return await _booksCollection.Find(_ => true).ToListAsync();
        }

        public async Task<Book> GetAsync(string id)
        {
            return await _booksCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(Book newBook)
        {
            await _booksCollection.InsertOneAsync(newBook);
        }

        public async Task UpdateAsync(string id, Book updatedBook)
        {
            await _booksCollection.ReplaceOneAsync(x => x.Id == id, updatedBook);
        }

        public async Task RemoveAsync(string id)
        {
            await _booksCollection.DeleteOneAsync(x => x.Id == id);
        }
    }
}
