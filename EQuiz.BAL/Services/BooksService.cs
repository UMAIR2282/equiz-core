using EQuiz.Objects;
using EQuiz.DAL.Contracts;
using EQuiz.DAL.Data;
using EQuiz.DAL.Models;
using Microsoft.Extensions.Options;

namespace EQuiz.BAL.Services;

public class BooksService
{
    public readonly IRepositoryEQuiz<Book> _repository;
    public BooksService(IRepositoryEQuiz<Book> repository)
    {
        _repository = repository;
    }

    public async Task<List<Book>> GetAsync()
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

    public async Task<Book> GetAsync(string id)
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

    public async Task CreateAsync(Book newBook)
    {
        try
        {
            await _repository.CreateAsync(newBook);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task UpdateAsync(string id, Book updatedBook)
    {
        try
        {
            await _repository.UpdateAsync(id, updatedBook);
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
