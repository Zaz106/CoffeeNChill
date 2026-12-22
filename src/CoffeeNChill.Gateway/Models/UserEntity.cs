using System.Runtime.Serialization;
using Azure;
using Azure.Data.Tables;

namespace CoffeeNChill.Gateway.Models;

/// <summary>
/// A row in the <c>Users</c> table. <c>PartitionKey</c> is the role (Admin, Staff, Customer)
/// and <c>RowKey</c> is the lower-cased email address.
/// </summary>
public class UserEntity : ITableEntity
{
    public string PartitionKey { get; set; } = string.Empty;

    public string RowKey { get; set; } = string.Empty;

    public DateTimeOffset? Timestamp { get; set; }

    public ETag ETag { get; set; }

    /// <summary>BCrypt hash of the password. The plain password is never stored.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    [IgnoreDataMember]
    public string Role => PartitionKey;

    [IgnoreDataMember]
    public string Email => RowKey;
}
