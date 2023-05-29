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
using MongoDB.Bson;
using System.Xml.Linq;
using MongoDB.Driver.Core.Misc;
using System.Reflection;
using System.Collections;
using static System.Net.Mime.MediaTypeNames;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using System.Security.Cryptography;

namespace EQuiz.DAL.Repositories
{
    public class TestRepository : IRepositoryTest<Test>
    {
        private readonly IMongoCollection<Test> _TestsCollection;

        public TestRepository(
            IOptions<DatabaseSettings> eQuizDatabaseSettings)
        {
            var mongoClient = new MongoClient(
                eQuizDatabaseSettings.Value.ConnectionString);

            var mongoDatabase = mongoClient.GetDatabase(
                eQuizDatabaseSettings.Value.DatabaseName);

            var collectionName = (typeof(Test).GetCustomAttributes(typeof(BsonCollectionAttribute), true).FirstOrDefault()
            as BsonCollectionAttribute).CollectionName;

            _TestsCollection = mongoDatabase.GetCollection<Test>(collectionName);
        }


        public async Task<List<Test>> GetAsync()
        {
            return await _TestsCollection.Find(_ => true).ToListAsync();
        }

        public async Task<List<Test>> GetAsyncByUser(string UserId)
        {
            return await _TestsCollection.Find(x => x.UserId == UserId).ToListAsync();
        }

        public async Task<Test> GetAsync(string id)
        {
            return await _TestsCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task<Test> GetAsyncByToken(string Token, string UserId)
        {
            return await _TestsCollection.Find(x => x.token == Token && x.UserId == UserId).FirstOrDefaultAsync();
        }

        public async Task<Test> GetAsyncByToken(string Token)
        {
            return await _TestsCollection.Find(x => x.token == Token).FirstOrDefaultAsync();
        }

        public async Task<string> UpsertTestAsync(Test test)
        {
            try
            {
                Test testExists = await _TestsCollection.Find(x => x.token == test.token).FirstOrDefaultAsync();

                var filters = Builders<Test>.Filter.Eq("token", test.token);

                var update = Builders<Test>.Update
                    .Set(p => p.name, test.name)
                    .Set(p => p.additionalDetails, test.additionalDetails)
                    .Set(p => p.token, test.token)
                    .Set(p => p.UserId, test.UserId)
                    .Set(p => p.lastModifiedDate, DateTime.UtcNow)
                    .Set(p => p.createdDate, testExists != null && testExists.createdDate != null ? testExists.createdDate : DateTime.UtcNow)
                    .Set(p => p.questions, test.questions);
                UpdateResult result = await _TestsCollection.UpdateOneAsync(filters, update, new UpdateOptions { IsUpsert = true });



                string testID = string.Empty;

                if (result.UpsertedId != null)
                {
                    testID = result.UpsertedId.ToString();
                }
                else
                {
                    var latestTestData = _TestsCollection.Find(filters).SingleOrDefault();
                    testID = latestTestData.Id;
                }
                return testID;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return null;
            }
        }

        public async Task<Test> GetMappedTestQuestion(Test test)
        {
            try
            {
                var filter = Builders<Test>.Filter;
                var testIdAndQuestionIdFilter = filter.And(
                      filter.Eq(x => x.token, test.token));

                var latestTestData = _TestsCollection.Find(testIdAndQuestionIdFilter).SingleOrDefault();

                var data = ObjectExtensions.CopyAllTestFieldsTo(latestTestData, test);
                //var update = Builders<Test>.Update
                //    .Set(p => p.name, data.name)
                //    .Set(p => p.additionalDetails, data.additionalDetails)
                //    .Set(p => p.token, data.token)
                //    .Set(p => p.UserId, data.UserId)
                //    .Set(p => p.lastModifiedDate, DateTime.UtcNow)
                //    .Set(p => p.questions, data.questions);

                //await _TestsCollection.UpdateOneAsync(testIdAndQuestionIdFilter, update);
                return data;
            }
            catch (Exception ex)
            {

                throw;
            }
        }

        public async Task UpdateTestQuestion(Test test)
        {
            try
            {
                var filter = Builders<Test>.Filter;
                var testIdAndQuestionIdFilter = filter.And(
                      filter.Eq(x => x.token, test.token));

                var latestTestData = _TestsCollection.Find(testIdAndQuestionIdFilter).SingleOrDefault();

                var data = ObjectExtensions.CopyAllTestFieldsTo(latestTestData, test);


                var update = Builders<Test>.Update
                    .Set(p => p.name, data.name)
                    .Set(p => p.additionalDetails, data.additionalDetails)
                    .Set(p => p.token, data.token)
                    .Set(p => p.UserId, data.UserId)
                    .Set(p => p.lastModifiedDate, DateTime.UtcNow)
                    .Set(p => p.questions, data.questions);

                await _TestsCollection.UpdateOneAsync(testIdAndQuestionIdFilter, update);

            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                throw;
            }

        }

        public async Task CreateAsync(Test newTest)
        {
            await _TestsCollection.InsertOneAsync(newTest);
        }

        public async Task UpdateAsync(string id, Test updatedTest)
        {
            await _TestsCollection.ReplaceOneAsync(x => x.Id == id, updatedTest);
        }

        public async Task RemoveAsync(string token)
        {
            await _TestsCollection.DeleteOneAsync(x => x.token == token);
        }

        public async Task<List<Test>> GetAsyncBatchCloneTests(string tokenPrefix, string userId)
        {
            try
            {
                var userFilter = Builders<Test>.Filter.Eq("UserId", userId);
                var tokenFilter = Builders<Test>.Filter.Regex("token", "^" + tokenPrefix + ".*");
                var lstTests = await _TestsCollection.Find(Builders<Test>.Filter.And(userFilter, tokenFilter)).ToListAsync();

                return lstTests;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return null;
            }
        }
    }

    public static class ObjectExtensions
    {
        public static Test CopyAllTestFieldsTo(object obj, object src)
        {
            Test updatedTest = new Test();
            object quesionsList = null;
            object additionalDetails = null;
            Type tModelType = src.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.Instance |
                BindingFlags.SetField | BindingFlags.SetProperty;
            PropertyInfo[] arrayPropertyInfos = tModelType.GetProperties(flags);

            foreach (PropertyInfo property in arrayPropertyInfos)
            {
                PropertyInfo pi = obj.GetType().GetProperty(property.Name);
                if (pi != null && pi.CanWrite && property.GetValue(src, null) != null && Convert.ChangeType(property.GetValue(src, null), pi.PropertyType) != null)
                {
                    if (property.Name == "questions")
                    {
                        quesionsList = Convert.ChangeType(property.GetValue(src, null), pi.PropertyType);
                    }
                    else if (property.Name == "additionalDetails")
                    {
                        additionalDetails = Convert.ChangeType(property.GetValue(src, null), pi.PropertyType);
                    }
                    else
                    {
                        pi.SetValue(obj, Convert.ChangeType(property.GetValue(src, null), pi.PropertyType), null);
                    }
                }
            }

            try
            {
                //List<Question> collection = new List<Question>((IEnumerable)quesionsList);

                var newQuestions = ((IEnumerable)quesionsList)?.Cast<Question>()?.ToList();

                var newAdditionalDetails = ((AdditionalDetails)additionalDetails);

                updatedTest = ((Test)obj);

                if (newQuestions != null)
                {
                    foreach (var item in newQuestions)
                    {
                        var currQues = updatedTest?.questions?.Where(x => x.interfaceTag == item.interfaceTag && x.sequenceId == item.sequenceId)?.FirstOrDefault();
                        if (currQues != null)
                        {
                            item.Id = currQues.Id;
                        }
                        updatedTest?.questions?.Where(x => x.interfaceTag == item.interfaceTag && x.sequenceId == item.sequenceId)?.FirstOrDefault()?.CopyAllFieldsTo(item);
                    }
                }
                if (newAdditionalDetails != null)
                {
                    //updatedTest.additionalDetails = newAdditionalDetails;
                    updatedTest?.additionalDetails?.CopyAllFieldsTo(newAdditionalDetails);
                }
                return updatedTest;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return null;
            }

        }

        public static UserTest CopyAllUserTestFieldsTo(object obj, object src)
        {
            UserTest updatedTest = new UserTest();
            object quesionsList = null;
            object additionalDetails = null;
            Type tModelType = src.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.Instance |
                BindingFlags.SetField | BindingFlags.SetProperty;
            PropertyInfo[] arrayPropertyInfos = tModelType.GetProperties(flags);

            foreach (PropertyInfo property in arrayPropertyInfos)
            {
                PropertyInfo pi = obj.GetType().GetProperty(property.Name);

                var vall = property.GetValue(src, null);
                var PropertyType = pi.PropertyType;

                bool canChangeType = false;
                try
                {
                    var changeType = Convert.ChangeType(property.GetValue(src, null), pi.PropertyType);
                    if (changeType != null)
                    {
                        canChangeType = true;
                    }
                }
                catch (Exception ex)
                {
                    var msg = ex.Message;
                    canChangeType = false;
                }

                if (pi != null && pi.CanWrite && (property.GetValue(src, null) != null && canChangeType))
                {
                    if (property.Name == "questions")
                    {
                        quesionsList = Convert.ChangeType(property.GetValue(src, null), pi.PropertyType);
                    }
                    else if (property.Name == "additionalDetails")
                    {
                        additionalDetails = Convert.ChangeType(property.GetValue(src, null), pi.PropertyType);
                    }
                    else
                    {
                        pi.SetValue(obj, Convert.ChangeType(property.GetValue(src, null), pi.PropertyType), null);
                    }
                }
            }

            try
            {
                //List<Question> collection = new List<Question>((IEnumerable)quesionsList);

                var newQuestions = ((IEnumerable)quesionsList).Cast<Question>().ToList();

                var newAdditionalDetails = ((AdditionalDetails)additionalDetails);

                updatedTest = ((UserTest)obj);

                if (newQuestions != null)
                {
                    foreach (var item in newQuestions)
                    {
                        updatedTest.questions.Where(x => x.sequenceId == item.sequenceId && x.interfaceTag == item.interfaceTag).FirstOrDefault().CopyAllFieldsTo(item);
                    }
                }
                if (newAdditionalDetails != null)
                {
                    //updatedTest.additionalDetails = newAdditionalDetails;
                    updatedTest.additionalDetails.CopyAllFieldsTo(newAdditionalDetails);
                }
                return updatedTest;
            }
            catch (Exception ex)
            {
                var msg = ex.Message;
                return null;
            }
        }

        public static void CopyAllFieldsTo(this object obj, object src)
        {
            Type tModelType = src.GetType();
            BindingFlags flags = BindingFlags.Public | BindingFlags.Instance |
                BindingFlags.SetField | BindingFlags.SetProperty;
            PropertyInfo[] arrayPropertyInfos = tModelType.GetProperties(flags);

            foreach (PropertyInfo property in arrayPropertyInfos)
            {
                PropertyInfo pi = null;
                try
                {
                    pi = obj.GetType().GetProperty(property.Name);
                    if (pi != null && pi.CanWrite)
                    {
                        //if (pi != null && pi.CanWrite && Convert.ChangeType(property.GetValue(src, null), pi.PropertyType) != null)
                        //pi.SetValue(obj, Convert.ChangeType(property.GetValue(src, null), pi.PropertyType), null);

                        pi.SetValue(obj, ChangeType(property.GetValue(src, null), pi.PropertyType), null);
                    }
                }
                catch (Exception ex)
                {
                    var msg = ex.Message;

                }
            }
        }

        public static object ChangeType(object value, Type conversion)
        {
            var t = conversion;
            if (t.IsGenericType && t.GetGenericTypeDefinition().Equals(typeof(Nullable<>)))
            {
                if (value == null)
                {
                    return null;
                }
                t = Nullable.GetUnderlyingType(t);
            }
            return Convert.ChangeType(value, t);
        }

        public static int Replace<T>(this IList<T> source, T oldValue, T newValue)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var index = source.IndexOf(oldValue);
            if (index != -1)
                source[index] = newValue;
            return index;
        }

        public static void ReplaceAll<T>(this IList<T> source, T oldValue, T newValue)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            int index = -1;
            do
            {
                index = source.IndexOf(oldValue);
                if (index != -1)
                    source[index] = newValue;
            } while (index != -1);
        }

        public static IEnumerable<T> Replace<T>(this IEnumerable<T> source, T oldValue, T newValue)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            return source.Select(x => EqualityComparer<T>.Default.Equals(x, oldValue) ? newValue : x);
        }
    }

}
