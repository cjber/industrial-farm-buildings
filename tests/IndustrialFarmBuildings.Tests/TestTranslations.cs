using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace IndustrialFarmBuildings.Tests;

internal sealed class TestTranslations
{
    private readonly Dictionary<string, string> values;

    private TestTranslations(Dictionary<string, string> values)
    {
        this.values = values;
    }

    public static TestTranslations Default => Load("default.json");

    public static TestTranslations Load(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md")))
            dir = dir.Parent;
        string root = dir?.FullName ?? throw new InvalidOperationException("repo root not found");
        string path = Path.Combine(root, "IndustrialFarmBuildings", "i18n", fileName);
        var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))
            ?? throw new InvalidOperationException($"empty translation file {fileName}");
        return new TestTranslations(parsed);
    }

    public TestTranslations With(params (string Key, string Value)[] overrides)
    {
        var copy = new Dictionary<string, string>(values);
        foreach ((string key, string value) in overrides)
            copy[key] = value;
        return new TestTranslations(copy);
    }

    public bool Has(string key) => values.ContainsKey(key);

    public string Get(string key, object? tokens = null)
    {
        if (!values.TryGetValue(key, out string? text))
            return key;
        if (tokens is null)
            return text;

        return Regex.Replace(text, @"\{\{\s*([A-Za-z0-9_]+)\s*\}\}", match =>
        {
            PropertyInfo? property = tokens.GetType().GetProperty(match.Groups[1].Value);
            if (property is null)
                return match.Value;
            return Convert.ToString(property.GetValue(tokens)) ?? "";
        });
    }
}
