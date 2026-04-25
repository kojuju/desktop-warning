using System.IO;
using System.Text;

namespace DesktopWarning.Services;

public sealed class LogService
{
    private readonly string _logFilePath;
    private readonly object _syncRoot = new();

    public LogService(string logsDirectory)
    {
        Directory.CreateDirectory(logsDirectory);
        _logFilePath = Path.Combine(logsDirectory, $"desktop-warning-{DateTime.Now:yyyyMMdd}.log");
    }

    public void LogInfo(string message)
    {
        Write("INFO", message);
    }

    public void LogError(string message, Exception exception)
    {
        Write("ERROR", $"{message}{Environment.NewLine}{exception}");
    }

    private void Write(string level, string message)
    {
        var content = new StringBuilder()
            .Append('[')
            .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            .Append("] [")
            .Append(level)
            .Append("] ")
            .AppendLine(message)
            .ToString();

        lock (_syncRoot)
        {
            File.AppendAllText(_logFilePath, content, Encoding.UTF8);
        }
    }
}
