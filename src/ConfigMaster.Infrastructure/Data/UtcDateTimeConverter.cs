using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ConfigMaster.Infrastructure.Data;

/// <summary>
/// SQLite does not preserve DateTimeKind. This converter stores UTC and
/// materializes values back as UTC so services always work with UTC times.
/// </summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(value => value.ToUniversalTime(),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
