using System.Text.Json;
using NAudio;
using SyxLibEd.Next.Api;

namespace SyxLibEd.Next.Ui;

/// <summary>
/// Runs the action of a button and turns the expected errors (site, network, MIDI, file)
/// into a message on the status bar, so the program does not close because of an ordinary error.
/// </summary>
public static class UserActionRunner
{
    /// <returns>True if the action finished without errors.</returns>
    public static async Task<bool> RunAsync(Func<Task> action, Action<string> reportStatus)
    {
        try
        {
            await action();
            return true;
        }
        catch (SysexDbApiException exception)
        {
            reportStatus(exception.Message);
        }
        catch (HttpRequestException exception)
        {
            reportStatus($"Could not reach the SysexDB site: {exception.Message}");
        }
        catch (OperationCanceledException exception)
        {
            reportStatus(exception.InnerException is TimeoutException ? "The SysexDB site did not answer in time." : "Cancelled.");
        }
        catch (JsonException)
        {
            reportStatus("The SysexDB site sent an answer this program does not understand.");
        }
        catch (MmException exception)
        {
            reportStatus($"MIDI error: {exception.Message}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            reportStatus($"File error: {exception.Message}");
        }

        return false;
    }

    /// <summary>For actions without asynchronous I/O, such as opening a MIDI port.</summary>
    public static Task<bool> RunSynchronousActionAsync(Action action, Action<string> reportStatus)
    {
        return RunAsync(
            () =>
            {
                action();
                return Task.CompletedTask;
            },
            reportStatus);
    }
}
