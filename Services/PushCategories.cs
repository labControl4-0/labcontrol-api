namespace LabControlApi.Services;

internal static class PushCategories
{
    public static string? FromEvent(string eventType)
    {
        var category = eventType.Trim().ToLowerInvariant();
        // Threshold alerts raised from MQTT telemetry (ALERTA_TEMPERATURA, ALERTA_VIBRACAO, ...) notify as warnings
        if (category.StartsWith("alerta_")) return "warning";
        return category is "failure" or "warning" or "maintenance" or "note" ? category : null;
    }
}
