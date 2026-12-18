using ForzaX.Core.Models;

namespace ForzaX.Core.Services;

// Önbellek dosyalarının JSON şemaları.

public sealed record NewsCache(DateTimeOffset UpdatedAt, IReadOnlyList<NewsItem> Items);

public sealed record FixturesCache(
    DateTimeOffset UpdatedAt,
    IReadOnlyList<Fixture> Upcoming,
    IReadOnlyList<Fixture> Results);

public sealed record StandingsCache(
    DateTimeOffset UpdatedAt,
    string SeasonLabel,
    IReadOnlyList<StandingRow> Rows);

public sealed record SquadCache(DateTimeOffset UpdatedAt, IReadOnlyList<Player> Players);
