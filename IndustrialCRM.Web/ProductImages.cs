namespace IndustrialCRM.Web;

public sealed class ProductImages(IWebHostEnvironment env)
{
    private readonly string directory = Path.Combine(env.ContentRootPath, "App_Data", "ProductImages");
    public const int Limit = 5 * 1024 * 1024;

    public static string? ContentType(string fileName) => Path.GetExtension(fileName) switch
    {
        ".jpg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => null
    };

    public static string Url(string name) => "/Products/Photo/" + name;
    public string Location(string name) => Path.Combine(directory, name);

    public async Task<string?> Save(IFormFile file, CancellationToken ct)
    {
        if (file.Length is < 12 or > Limit) return null;
        await using var input = file.OpenReadStream();
        var header = new byte[12];
        await input.ReadExactlyAsync(header, ct);
        var extension = header switch
        {
            [0xff, 0xd8, 0xff, ..] => ".jpg",
            [137, 80, 78, 71, 13, 10, 26, 10, ..] => ".png",
            [82, 73, 70, 70, _, _, _, _, 87, 69, 66, 80] => ".webp",
            _ => null
        };
        if (extension == null) return null;

        Directory.CreateDirectory(directory);
        var name = Guid.NewGuid().ToString("N") + extension;
        var path = Location(name);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            await output.WriteAsync(header, ct);
            await input.CopyToAsync(output, ct);
            return name;
        }
        catch
        {
            await output.DisposeAsync();
            File.Delete(path);
            throw;
        }
    }
}
