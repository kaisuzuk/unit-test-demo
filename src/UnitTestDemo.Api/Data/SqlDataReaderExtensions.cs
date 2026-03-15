using System.Data.Common;

namespace UnitTestDemo.Api.Data;

public static class SqlDataReaderExtensions
{
    public static Guid GetGuid(this DbDataReader reader, string columnName)
    {
        return reader.GetGuid(reader.GetOrdinal(columnName));
    }

    public static string GetString(this DbDataReader reader, string columnName)
    {
        return reader.GetString(reader.GetOrdinal(columnName));
    }

    public static int GetInt32(this DbDataReader reader, string columnName)
    {
        return reader.GetInt32(reader.GetOrdinal(columnName));
    }

    public static decimal GetDecimal(this DbDataReader reader, string columnName)
    {
        return reader.GetDecimal(reader.GetOrdinal(columnName));
    }

    public static bool GetBoolean(this DbDataReader reader, string columnName)
    {
        return reader.GetBoolean(reader.GetOrdinal(columnName));
    }

    public static DateTime GetDateTime(this DbDataReader reader, string columnName)
    {
        return reader.GetDateTime(reader.GetOrdinal(columnName));
    }

    public static DateTime? GetNullableDateTime(this DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
    }
}
