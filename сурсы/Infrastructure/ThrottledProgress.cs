using CharaRealExtension.Services;

namespace CharaRealExtension.Wpf.Infrastructure;

/// <summary>
/// Передаёт прогресс в UI-поток не чаще заданного интервала.
/// Лишние отчёты отбрасываются ещё в фоновом потоке. Последние
/// отчёты (завершение, отмена) передаются всегда.
/// Создавать в UI-потоке.
/// </summary>
public sealed class ThrottledProgress : IProgress<ScanProgress>
{
    private readonly IProgress<ScanProgress> _target;
    private readonly long _intervalMilliseconds;
    private readonly object _gate = new();
    private long? _lastReport;

    public ThrottledProgress(Action<ScanProgress> handler, TimeSpan interval)
    {
        _target = new Progress<ScanProgress>(handler);
        _intervalMilliseconds = (long)interval.TotalMilliseconds;
    }

    public void Report(ScanProgress value)
    {
        lock (_gate)
        {
            var now = Environment.TickCount64;

            if (!value.IsFinal &&
                !value.IsCancelled &&
                now - _lastReport < _intervalMilliseconds)
            {
                return;
            }

            _lastReport = now;
        }

        _target.Report(value);
    }
}
