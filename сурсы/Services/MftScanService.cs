using System.Security.Principal;
using CharaRealExtension.Models;
using CharaRealExtension.Services;

namespace CharaRealExtension.Wpf.Services;

/// <summary>
/// Чтение MFT для томов выбранных папок. Правила отбора и восстановления
/// путей перенесены из MainForm.Mft.cs без изменений.
/// </summary>
public sealed class MftScanService
{
    public bool IsAdministrator { get; } = CheckAdministrator();

    public Task<IReadOnlyList<MftEntry>> ReadAsync(
        IReadOnlyList<string> roots,
        IReadOnlySet<string> selectedExtensions,
        MftTimeWindow window,
        CancellationToken cancellationToken)
    {
        return Task.Run<IReadOnlyList<MftEntry>>(
            () =>
            {
                var entries = roots
                    .Select(TryGetVolume)
                    .OfType<string>()
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .SelectMany(volume => new MftReader().Read(
                        volume,
                        window,
                        null,
                        cancellationToken))
                    .ToList();

                return entries
                    .Where(entry => ShouldInclude(entry, selectedExtensions))
                    .ToList();
            },
            cancellationToken);
    }

    private static bool ShouldInclude(
        MftEntry entry,
        IReadOnlySet<string> selectedExtensions) =>
        selectedExtensions.Contains(entry.Extension) ||
        (entry.Status.StartsWith(
             "Несоответствие",
             StringComparison.OrdinalIgnoreCase) &&
         (entry.Family.StartsWith("PE", StringComparison.Ordinal) ||
          entry.Family is "ZIP" or "CLASS"));

    private static string? TryGetVolume(string path)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));

            return root is { Length: >= 2 } && root[1] == ':'
                ? root[..2]
                : null;
        }
        catch (Exception exception) when (
            exception is ArgumentException
                or NotSupportedException
                or IOException)
        {
            return null;
        }
    }

    private static bool CheckAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();

        return new WindowsPrincipal(identity)
            .IsInRole(WindowsBuiltInRole.Administrator);
    }
}
