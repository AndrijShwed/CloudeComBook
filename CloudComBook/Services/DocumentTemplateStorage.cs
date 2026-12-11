using CloudComBook.Shared.Constants;

namespace CloudComBook.API.Services;

public sealed class DocumentTemplateStorage
{
    private readonly string _rootDirectory;

    public DocumentTemplateStorage(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredDirectory = configuration["DocumentTemplates:Directory"];

        _rootDirectory = !string.IsNullOrWhiteSpace(configuredDirectory)
            ? Path.GetFullPath(configuredDirectory, environment.ContentRootPath)
            : environment.IsProduction() && OperatingSystem.IsLinux()
                ? "/var/lib/cloudcombook/templates"
                : Path.Combine(environment.ContentRootPath, "DocTemplates");
    }

    public void EnsureDirectoryExists() => Directory.CreateDirectory(_rootDirectory);

    public string GetPath(string templateType)
    {
        if (!DocumentTemplateTypes.All.Contains(templateType, StringComparer.Ordinal))
            throw new ArgumentException("Unknown document template type.", nameof(templateType));

        return Path.Combine(_rootDirectory, $"{templateType}.docx");
    }

    public string GetFileName(string templateType) => Path.GetFileName(GetPath(templateType));
}
