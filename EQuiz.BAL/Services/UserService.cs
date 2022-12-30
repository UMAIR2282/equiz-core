using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;

namespace EQuiz.BAL.Services;

public class UserService
{
    public readonly IRepositoryUser<User> _repository;
    public UserService(IRepositoryUser<User> repository)
    {
        _repository = repository;
    }

    public async Task<List<User>> GetAsync()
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

    public async Task<User> GetAsync(string id)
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

    public async Task<User> GetAsyncByUsername(string Username)
    {
        try
        {
            return await _repository.GetAsyncByUsername(Username);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<User> GetAsyncByEmail(string Email)
    {
        try
        {
            return await _repository.GetAsyncByEmail(Email);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<User> GetAsyncByIdentifier(string Identifier)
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

    public async Task<User> GetAsyncByEmailPassword(string Email, string Password)
    {
        try
        {
            return await _repository.GetAsyncByEmailPassword(Email, Password);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<bool> CreateAsync(User newUser)
    {
        try
        {
            await _repository.CreateAsync(newUser);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task UpdateAsync(string id, User updatedUser)
    {
        try
        {
            await _repository.UpdateAsync(id, updatedUser);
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
