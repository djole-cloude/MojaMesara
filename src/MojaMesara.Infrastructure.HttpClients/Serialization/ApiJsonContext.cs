using System.Text.Json;
using System.Text.Json.Serialization;
using MojaMesara.Contracts.Account;

namespace MojaMesara.Infrastructure.HttpClients.Serialization;

/// <summary>
/// Source-generated JSON metadata for every request and response type the API clients use. Refit 17
/// never serializes by reflection: a type missing here fails at runtime with NotSupportedException.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RegisterRequest))]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(CurrentUserDto))]
[JsonSerializable(typeof(Guid))]
public sealed partial class ApiJsonContext : JsonSerializerContext
{
}
