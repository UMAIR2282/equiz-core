using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;

namespace EQuiz.BAL.Services;

public class QuestionModesService
{
    public readonly IRepositoryQuestionMode<QuestionMode> _repository;
    public QuestionModesService(IRepositoryQuestionMode<QuestionMode> repository)
    {
        _repository = repository;
    }

    public async Task<List<QuestionMode>> GetAsync()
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

    public async Task<QuestionMode> GetAsync(string id)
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

    public async Task CreateAsync(QuestionMode newQuestionMode)
    {
        try
        {
            await _repository.CreateAsync(newQuestionMode);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task UpdateAsync(string id, QuestionMode updatedQuestionMode)
    {
        try
        {
            await _repository.UpdateAsync(id, updatedQuestionMode);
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
