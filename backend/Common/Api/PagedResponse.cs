namespace Tersivanta.Api.Common.Api;

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, long Total);
