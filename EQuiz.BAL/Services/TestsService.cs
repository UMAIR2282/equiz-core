using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;

namespace EQuiz.BAL.Services;

public class TestsService
{
    public readonly IRepositoryTest<Test> _repository;
    public TestsService(IRepositoryTest<Test> repository)
    {
        _repository = repository;
    }

    public async Task<List<Test>> GetAsync()
    {
        try
        {
            return await _repository.GetAsync();
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<Test> GetAsync(string id)
    {
        try
        {
            return await _repository.GetAsync(id);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task CreateAsync(Test newTest)
    {
        try
        {
            await _repository.CreateAsync(newTest);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task UpdateAsync(string id, Test updatedTest)
    {
        try
        {
            await _repository.UpdateAsync(id, updatedTest);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task RemoveAsync(string id)
    {
        try
        {
            await _repository.RemoveAsync(id);
        }
        catch (Exception)
        {
            throw;
        }
    }
}
