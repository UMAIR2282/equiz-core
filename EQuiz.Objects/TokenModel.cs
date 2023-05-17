using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;

namespace EQuiz.Objects
{
    public class TokenModel
    {
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
    }

    [BsonCollection("RefreshTokens")]
    public class RefreshToken
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("Expires")]
        public DateTime Expires { get; set; }
        
        [BsonElement("IsExpired")]
        public bool IsExpired { get; set; }

        [BsonElement("Created")]
        public DateTime Created { get; set; }

        [BsonElement("CreatedByIp")]
        public string? CreatedByIp { get; set; } = null!;

        [BsonElement("Revoked")]
        public DateTime? Revoked { get; set; }

        [BsonElement("RevokedByIp")]
        public string? RevokedByIp { get; set; } = null!;

        [BsonElement("ReplacedByToken")]
        public string? ReplacedByToken { get; set; } = null!;

        [BsonElement("IsActive")]
        public bool IsActive { get; set; }

        [BsonElement("Token")]
        public string? Token { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]

        [BsonElement("UserId")]
        public string? UserId { get; set; }

        [BsonElement("CreatedDateTime")]
        public DateTime? CreatedDateTime { get; set; }

        [BsonElement("UpdatedDateTime")]
        public DateTime? UpdatedDateTime { get; set; }
    }
}
