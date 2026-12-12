namespace Easy_Learn.Domain.Entities
{
    /// <summary>
    /// One refresh token of a rotating family. Only the SHA-256 hash of the raw token is
    /// stored: a database leak must not hand out usable tokens. Rotation revokes the old
    /// row and records the successor's hash, so replaying a consumed token is detectable.
    /// </summary>
    public class RefreshTokenEntity : IVersionedEntity
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!; // required column
        public UserEntity User { get; set; } = null!; // required relationship

        /// <summary>SHA-256 (hex) of the raw token. The raw value is never persisted.</summary>
        public string TokenHash { get; set; } = null!;

        /// <summary>
        /// Groups every token descended from one login. Reuse of any member revokes the
        /// whole family, so a stolen token cannot outlive the detection.
        /// </summary>
        public string FamilyId { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }

        /// <summary>Hash of the token issued when this one was rotated (null until used).</summary>
        public string? ReplacedByTokenHash { get; set; }

        public int Version { get; set; }
    }
}
