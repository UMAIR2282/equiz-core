using EQuiz.DAL.Contracts;
using EQuiz.Objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EQuiz.BAL.Services
{
    public class AudioFilesService
    {
        public readonly IRepositoryAudioFiles<AudioFiles> _repository;
        public AudioFilesService(IRepositoryAudioFiles<AudioFiles> repository)
        {
            _repository = repository;
        }

        public async Task<List<AudioFiles>> GetAsync()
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

        public async Task<AudioFiles> GetAsync(string id)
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

        public async Task<List<AudioFiles>> GetAsyncByQuestion(string questionId)
        {
            try
            {
                return await _repository.GetAsyncByQuestion(questionId);
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<string> CreateAsync(AudioFiles newAudioFiles)
        {
            try
            {
                return await _repository.CreateAsync(newAudioFiles);
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task UpdateAsync(string id, AudioFiles updatedAudioFiles)
        {
            try
            {
                await _repository.UpdateAsync(id, updatedAudioFiles);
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

        public async Task RemoveAsyncByQuestion(string questionId)
        {
            try
            {
                await _repository.RemoveAsyncByQuestion(questionId);
            }
            catch (Exception)
            {
                throw;
            }
        }
    }

}
