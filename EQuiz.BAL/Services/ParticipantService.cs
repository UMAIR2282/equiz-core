using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;

namespace EQuiz.BAL.Services;

public class ParticipantService
{
    public readonly IRepositoryParticipant<Participant> _repository;
    public ParticipantService(IRepositoryParticipant<Participant> repository)
    {
        _repository = repository;
    }

    public async Task<List<Participant>> GetAsync()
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

    public async Task<Participant> GetAsync(string id)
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

    public async Task<Participant> GetAsyncByIdentifier(string Identifier)
    {
        try
        {
            return await _repository.GetAsyncByIdentifier(Identifier);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<bool> CreateAsync(Participant newParticipant)
    {
        try
        {
            await _repository.CreateAsync(newParticipant);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task UpdateAsync(string id, Participant updatedParticipant)
    {
        try
        {
            await _repository.UpdateAsync(id, updatedParticipant);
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
