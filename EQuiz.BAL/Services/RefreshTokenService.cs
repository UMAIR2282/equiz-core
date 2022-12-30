using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;

namespace EQuiz.BAL.Services;

public class RefreshTokenService
{
    public readonly IRepositoryRefreshToken<RefreshToken> _repository;
    public RefreshTokenService(IRepositoryRefreshToken<RefreshToken> repository)
    {
        _repository = repository;
    }

    public async Task<List<RefreshToken>> GetAsync()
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

    public async Task<RefreshToken> GetAsync(string id)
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

    public async Task<RefreshToken> GetAsyncByToken(string Token)
    {
        try
        {
            return await _repository.GetAsyncByToken(Token);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<RefreshToken> GetAsyncByUser(string UserId)
    {
        try
        {
            return await _repository.GetAsyncByUser(UserId);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<bool> CreateAsync(RefreshToken newRefreshToken)
    {
        try
        {
            await _repository.CreateAsync(newRefreshToken);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task UpdateAsync(string id, RefreshToken updatedRefreshToken)
    {
        try
        {
            await _repository.UpdateAsync(id, updatedRefreshToken);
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
