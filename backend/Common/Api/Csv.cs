namespace Tersivanta.Api.Common.Api;

public static class Csv
{
    public static string Escape(string value)
    {
        var content = value.TrimStart();
        if ((content.Length > 0 && content[0] is '=' or '+' or '-' or '@')
            || (value.Length > 0 && value[0] is '\t' or '\r' or '\n'))
            value = "'" + value;
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
