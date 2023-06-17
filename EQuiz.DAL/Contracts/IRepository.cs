using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EQuiz.DAL.Contracts
{
    public interface IRepository<T>
    {
        public Task<T> Create(T _object);
        public void Delete(T _object);

        public void Update(T _object);

        public IEnumerable<T> GetAll();

        public T GetById(int Id);

    }

    public interface IRepositoryEQuiz<T>
    {
        public Task CreateAsync(T _object);
        public Task RemoveAsync(string id);

        public Task UpdateAsync(string id, T _object);

        public Task<List<T>> GetAsync();

        public Task<T> GetAsync(string id);

    }

    public interface IRepositoryQuestionMode<T>
    {
        public Task CreateAsync(T _object);
        public Task RemoveAsync(string id);

        public Task UpdateAsync(string id, T _object);

        public Task<List<T>> GetAsync();

        public Task<T> GetAsync(string id);

    }

    public interface IRepositoryAudioFiles<T>
    {
        public Task<string> CreateAsync(T _object);

        public Task RemoveAsync(string id);

        public Task RemoveAsyncByQuestion(string questionId);

        public Task UpdateAsync(string id, T _object);

        public Task<List<T>> GetAsync();

        public Task<T> GetAsync(string id);

        public Task<List<T>> GetAsyncByQuestion(string questionId);

    }

    public interface IRepositoryUser<T>
    {
        public Task CreateAsync(T _object);
        public Task RemoveAsync(string id);

        public Task UpdateAsync(string id, T _object);

        public Task<List<T>> GetAsync();

        public Task<T> GetAsync(string id);

        public Task<T> GetAsyncByUsername(string Username);

        public Task<T> GetAsyncByEmail(string Email);

        public Task<T> GetAsyncByIdentifier(string Identifier);

        public Task<T> GetAsyncByEmailPassword(string Email, string Password);
    }

    public interface IRepositoryParticipant<T>
    {
        public Task CreateAsync(T _object);

        public Task RemoveAsync(string id);

        public Task UpdateAsync(string id, T _object);

        public Task<List<T>> GetAsync();

        public Task<T> GetAsync(string id);

        public Task<T> GetAsyncByIdentifier(string Identifier);
    }

    public interface IRepositoryParticipantTest<T>
    {
        public Task<List<T>> GetAsyncTestResult(string token);
    }

    public interface IRepositoryRefreshToken<T>
    {
        public Task CreateAsync(T _object);
        public Task RemoveAsync(string id);

        public Task UpdateAsync(string id, T _object);

        public Task<List<T>> GetAsync();

        public Task<T> GetAsync(string id);

        public Task<T> GetAsyncByToken(string Token);

        public Task<T> GetAsyncByUser(string UserId);

    }

    public interface IRepositoryTest<T>
    {
        public Task<string> UpsertTestAsync(T _object);

        public Task UpdateTestQuestion(T _object);

        public Task<T> GetMappedTestQuestion(T _object);

        public Task CreateAsync(T _object);

        public Task RemoveAsync(string token);

        public Task UpdateAsync(string id, T _object);

        public Task<List<T>> GetAsync();

        public Task<List<T>> GetAsyncByUser(string userId);

        public Task<T> GetAsync(string id);

        public Task<T> GetAsyncByToken(string token, string userId);

        public Task<T> GetAsyncByToken(string token);

        public Task<List<T>> GetAsyncBatchCloneTests(string tokenPrefix, string userId);

    }

    public interface IRepositoryUserTest<T>
    {
        public Task<string> UpsertTestAsync(T _object);

        public Task UpdateTestQuestion(T _object);

        public Task CreateAsync(T _object);

        public Task RemoveAsync(string token);

        public Task UpdateAsync(string id, T _object);

        public Task<List<T>> GetAsync();

        public Task<List<T>> GetAsyncByUser(string userId);

        public Task<T> GetAsync(string id);

        public Task<T> GetAsyncByToken(string token, string userId);

        public Task<List<T>> GetAsyncAllByToken(string token);

        public Task<long> GetCompSubmissionsCount(string token);

        public Task<long> GetInprogressSubmissionsCount(string token);

        public Task<long> GetUserTestsCount(string token);

        public Task<List<T>> GetAsyncBatchCloneTests(string tokenPrefix, string userId);

        public Task<List<T>> GetAsyncTestResult(string token);
    }
}
