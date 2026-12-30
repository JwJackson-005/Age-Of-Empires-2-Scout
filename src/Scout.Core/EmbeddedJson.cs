using System;
using System.Text.Json;

internal static class EmbeddedJson {
    static readonly JsonSerializerOptions serializerOptions = new JsonSerializerOptions {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true
    };

    internal static T Load<T>(string resourceName) {
        using var stream = typeof(EmbeddedJson).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException("Missing embedded resource: " + resourceName);
        return JsonSerializer.Deserialize<T>(stream, serializerOptions);
    }
}
