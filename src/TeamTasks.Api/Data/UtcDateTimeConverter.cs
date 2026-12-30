using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TeamTasks.Api.Data
{
    // SQLite does not store the time zone. All times are saved in UTC, so they are marked as UTC when read.
    public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter() : base(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
        {
        }
    }
}
