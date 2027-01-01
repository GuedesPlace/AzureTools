using GuedesPlace.AzureTools.Commons.Extensions;
using GuedesPlace.AzureTools.Commons.Models;
using GuedesPlace.ROP;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace GuedesPlace.AzureTools.Tests.Commons;

public class CommonsResultExtensionsTests
{
    [Fact]
    public void ToActionResult_WithSuccess_ReturnsOkObjectResult()
    {
        var result = Result<string>.Success("result");

        var actionResult = result.ToActionResult();

        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        Assert.Equal("result", okResult.Value);
    }

    [Fact]
    public void ToActionResult_WithFailure_ReturnsBadRequestWithoutStackTrace()
    {
        var result = Result<string>.Failure("failure");

        var actionResult = result.ToActionResult();

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult);
        var response = Assert.IsType<ErrorResponse>(badRequestResult.Value);
        Assert.Equal("failure", response.Error);
        Assert.Null(response.StackTrace);
    }

    [Fact]
    public void ToActionResult_WithException_DoesNotExposeStackTraceByDefault()
    {
        var exception = CaptureException();
        var result = Result<string>.FailureWithException("failure", exception);

        var actionResult = result.ToActionResult();

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult);
        var response = Assert.IsType<ErrorResponse>(badRequestResult.Value);
        Assert.Null(response.StackTrace);
    }

    [Fact]
    public void ToActionResult_WithExceptionAndOptIn_ExposesStackTraceAndLogsException()
    {
        var exception = CaptureException();
        var logger = new RecordingLogger();
        var result = Result<string>.FailureWithException("failure", exception);

        var actionResult = result.ToActionResult(logger, includeExceptionDetails: true);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult);
        var response = Assert.IsType<ErrorResponse>(badRequestResult.Value);
        Assert.Equal(exception.StackTrace, response.StackTrace);
        Assert.Contains(
            logger.Entries,
            entry => entry.Level == LogLevel.Error && ReferenceEquals(entry.Exception, exception));
    }

    [Fact]
    public async Task ToActionResult_WithTaskResult_UsesOptInExceptionDetails()
    {
        var exception = CaptureException();
        var resultTask = Task.FromResult(
            Result<string>.FailureWithException("failure", exception));

        var actionResult =
            await resultTask.ToActionResult(includeExceptionDetails: true);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult);
        var response = Assert.IsType<ErrorResponse>(badRequestResult.Value);
        Assert.Equal(exception.StackTrace, response.StackTrace);
    }

    private static Exception CaptureException()
    {
        try
        {
            throw new InvalidOperationException("failure");
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private sealed class RecordingLogger : ILogger
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, exception));
        }
    }

    private sealed record LogEntry(LogLevel Level, Exception? Exception);
}
