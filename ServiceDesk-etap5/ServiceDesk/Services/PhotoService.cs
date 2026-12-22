using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace ServiceDesk.Services;

/// <summary>Помилка, текст якої можна показати користувачеві (наприклад, файл не є зображенням).</summary>
public class PhotoException : Exception
{
    public PhotoException(string message) : base(message)
    {
    }
}

/// <summary>
/// Зберігає фото на диск: виправляє поворот з телефону, зменшує до 1600 пікселів
/// по довшій стороні й записує як JPEG. Фото лежать у App_Data/photos під випадковими іменами.
/// </summary>
public class PhotoService
{
    public const int MaxPhotosPerRecord = 2;

    private const long MaxFileBytes = 25L * 1024 * 1024; // 25 МБ на один файл до стиснення
    private const int MaxSide = 1600;
    private const int JpegQuality = 80;

    private readonly string _photosDir;

    public PhotoService(IWebHostEnvironment env)
    {
        _photosDir = Path.Combine(env.ContentRootPath, "App_Data", "photos");
        Directory.CreateDirectory(_photosDir);
    }

    /// <summary>Повний шлях до файлу. Path.GetFileName відсікає будь-які спроби вийти за межі папки.</summary>
    public string GetFullPath(string storedName) =>
        Path.Combine(_photosDir, Path.GetFileName(storedName));

    public void Delete(string storedName)
    {
        try
        {
            var path = GetFullPath(storedName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Не вдалося прибрати зайвий файл. Це не критично.
        }
    }

    /// <summary>Зберігає одне фото і повертає ім'я файлу на диску.</summary>
    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var shownName = Path.GetFileName(file.FileName);

        if (file.Length == 0)
        {
            throw new PhotoException($"Файл «{shownName}» порожній.");
        }

        if (file.Length > MaxFileBytes)
        {
            throw new PhotoException($"Файл «{shownName}» завеликий (максимум 25 МБ).");
        }

        var storedName = Guid.NewGuid().ToString("N") + ".jpg";
        var fullPath = GetFullPath(storedName);

        try
        {
            await using var input = file.OpenReadStream();
            using var image = await Image.LoadAsync(input, cancellationToken);

            // Телефон часто зберігає знімок «боком» і дописує поворот у службових даних.
            image.Mutate(ctx => ctx.AutoOrient());

            if (image.Width > MaxSide || image.Height > MaxSide)
            {
                image.Mutate(ctx => ctx.Resize(new ResizeOptions
                {
                    Size = new Size(MaxSide, MaxSide),
                    Mode = ResizeMode.Max
                }));
            }

            await image.SaveAsJpegAsync(fullPath, new JpegEncoder { Quality = JpegQuality }, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            Delete(storedName);
            throw;
        }
        catch (IOException)
        {
            Delete(storedName);
            throw new PhotoException("Не вдалося записати фото на диск. Перевірте вільне місце на сервері.");
        }
        catch (Exception)
        {
            // Усе інше означає, що файл не вдалося розпізнати як зображення.
            Delete(storedName);
            throw new PhotoException(
                $"Файл «{shownName}» не вдалося прочитати як фото. Підходять JPG, PNG, WebP; формат HEIC потрібно спершу перетворити на JPG.");
        }

        return storedName;
    }
}
