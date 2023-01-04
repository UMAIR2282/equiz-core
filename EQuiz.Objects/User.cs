using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EQuiz.Objects
{
    [BsonCollection("Users")]
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("FullName")]
        public string FullName { get; set; } = null!;
        
        [BsonElement("UserName")]
        public string Username { get; set; } = null!;

        [BsonElement("Email")]
        public string Email { get; set; } = null!;

        [BsonElement("Password")]
        public string Password { get; set; } = null!;

        [BsonElement("RoleId")]
        public int RoleId { get; set; }

        [BsonElement("Identifier")]
        public string Identifier { get; set; } = null!;

        [BsonElement("CreatedDateTime")]
        public DateTime? CreatedDateTime { get; set; }

        [BsonElement("UpdatedDateTime")]
        public DateTime? UpdatedDateTime { get; set; }
    }

    [BsonCollection("Participants")]
    public class Participant
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("FullName")]
        public string FullName { get; set; } = null!;

        [BsonElement("Identifier")]
        public string Identifier { get; set; } = null!;

        [BsonElement("CreatedDateTime")]
        public DateTime? CreatedDateTime { get; set; }

        [BsonElement("UpdatedDateTime")]
        public DateTime? UpdatedDateTime { get; set; }

    }
}
