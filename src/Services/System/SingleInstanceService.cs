using System.IO.Pipes;
using System.Threading;

namespace DesktopPet.Services;

public sealed class SingleInstanceService : IDisposable
{
    private const string MutexName = "Local\\DesktopPet_SingleInstance";
    private const string PipeName = "DesktopPet_Activation";

    private Mutex? _mutex;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;

    public bool IsFirstInstance { get; }

    public event Action? ActivationRequested;

    public SingleInstanceService()
    {
        try
        {
            _mutex = new Mutex(true, MutexName, out var createdNew);
            IsFirstInstance = createdNew;
        }
        catch
        {
            IsFirstInstance = true;
        }

        if (IsFirstInstance)
        {
            _cts = new CancellationTokenSource();
            _listenTask = Task.Run(() => ListenLoopAsync(_cts.Token));
        }
    }

    private async Task ListenLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(
                    PipeName,
                    PipeDirection.In,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(token).ConfigureAwait(false);
                var buffer = new byte[1];
                await server.ReadAsync(buffer.AsMemory(0, 1), token).ConfigureAwait(false);
                ActivationRequested?.Invoke();
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                try
                {
                    await Task.Delay(200, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    public void NotifyExistingInstance()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(1500);
            client.WriteByte(1);
            client.Flush();
        }
        catch
        {
            // 唤醒失败时忽略，随后本实例仍会退出，保证单实例
        }
    }

    public void Dispose()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        if (_mutex != null)
        {
            try
            {
                if (IsFirstInstance)
                {
                    _mutex.ReleaseMutex();
                }
            }
            catch
            {
                // 忽略释放异常
            }

            _mutex.Dispose();
            _mutex = null;
        }
    }
}
