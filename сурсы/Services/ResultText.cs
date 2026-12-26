using CharaRealExtension.Models;
using CharaRealExtension.Utils;

namespace CharaRealExtension.Wpf.Services;

/// <summary>
/// Тексты результатов для интерфейса (перенесены из MainForm).
/// </summary>
public static class ResultText
{
    public static string GetStatusText(ScanStatus status) =>
        status switch
        {
            ScanStatus.Normal => "Соответствует",
            ScanStatus.Mismatch => "Несоответствие",
            ScanStatus.Ambiguous => "Требует проверки",
            ScanStatus.Unknown => "Несоответствие заголовка / неизвестно",
            ScanStatus.Skipped => "Пропущено",
            ScanStatus.Masked => "Несоответствие",
            _ => status.ToString()
        };

    public static string BuildDetails(FileScanResult result)
    {
        var candidates =
            result.Candidates.Count == 0
                ? "Нет"
                : string.Join(
                    Environment.NewLine,
                    result.Candidates.Select(candidate =>
                        $"  {candidate.FileType}; " +
                        $"семейство: {candidate.Family}; " +
                        $"подтип: {candidate.Subtype}; " +
                        $"уверенность: {candidate.Confidence}%; " +
                        $"detector: {candidate.DetectorName}"));

        return string.Join(
            Environment.NewLine,
            $"Полный путь: {result.FullPath}",
            $"Размер: {FileSizeFormatter.Format(result.SizeBytes)} ({result.SizeBytes} байт)",
            $"Указано: {result.WrittenExtension}",
            $"Magic: {result.Magic}",
            $"Ожидаемое семейство: {result.ExpectedFamily}",
            $"Реальный тип: {result.RealType}",
            $"Подтип: {result.RealSubtype}",
            $"Реальное семейство: {result.RealFamilyName}",
            $"Уверенность: {result.Confidence}%",
            $"Метод: {result.MethodDisplay}",
            $"Статус: {GetStatusText(result.Status)}",
            $"Причина: {result.Evidence}",
            "Кандидаты:",
            candidates);
    }
}
