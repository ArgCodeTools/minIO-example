using Microsoft.AspNetCore.Mvc;
using Minio;
using Minio.DataModel.Args;

[ApiController]
[Route("api/[controller]")]
public class ImageDownloadController : ControllerBase
{
    private readonly IMinioClient minioClient;

    public ImageDownloadController(IMinioClient minioClient)
    {
        this.minioClient = minioClient;
    }

    /// <summary>
    /// Genera una URL presignada para descargar una imagen específica (válida por 1 hora)
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde está la imagen (solo minúsculas, números, guiones)</param>
    /// <param name="imageName">Nombre de la imagen a descargar</param>
    /// <param name="skipExistenceCheck">Si es true, omite la verificación de existencia (por defecto false)</param>
    /// <returns>URL presignada válida por 1 hora</returns>
    [HttpGet("url")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetImageUrl(string bucketID, string imageName, bool skipExistenceCheck = false)
    {
        // Validar nombre del bucket
        if (!IsValidBucketName(bucketID))
            return BadRequest("Bucket name must be lowercase, only letters, numbers, hyphens and dots allowed. Example: 'my-images' or 'perros'");

        try
        {
            var bucketExists = await minioClient.BucketExistsAsync(new BucketExistsArgs()
                .WithBucket(bucketID));
            
            if (!bucketExists)
                return NotFound($"Bucket '{bucketID}' does not exist");

            if (!skipExistenceCheck)
            {
                try
                {
                    await minioClient.StatObjectAsync(new StatObjectArgs()
                        .WithBucket(bucketID)
                        .WithObject(imageName));
                }
                catch
                {
                    return NotFound($"Image '{imageName}' does not exist in bucket '{bucketID}'");
                }
            }

            var imageUrl = await minioClient.PresignedGetObjectAsync(new PresignedGetObjectArgs()
                    .WithBucket(bucketID)
                    .WithObject(imageName)
                    .WithExpiry(3600)); // 1 hour

            return Ok(imageUrl);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error generating image URL: {ex.Message}");
        }
    }

    /// <summary>
    /// Genera una URL presignada con tiempo de expiración personalizado
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde está la imagen</param>
    /// <param name="imageName">Nombre de la imagen a descargar</param>
    /// <param name="expirySeconds">Tiempo de expiración en segundos (1 - 604800 segundos = 7 días máximo)</param>
    /// <param name="skipExistenceCheck">Si es true, omite la verificación de existencia (por defecto false)</param>
    /// <returns>URL presignada con expiración personalizada</returns>
    [HttpGet("url-custom-expiry")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetImageUrlWithCustomExpiry(string bucketID, string imageName, int expirySeconds = 3600, bool skipExistenceCheck = false)
    {
        if (expirySeconds < 1 || expirySeconds > 604800)
            return BadRequest("expirySeconds must be between 1 and 604800 seconds (7 days maximum)");

        try
        {
            var bucketExists = await minioClient.BucketExistsAsync(new BucketExistsArgs()
                .WithBucket(bucketID));
            
            if (!bucketExists)
                return NotFound($"Bucket '{bucketID}' does not exist");

            if (!skipExistenceCheck)
            {
                try
                {
                    await minioClient.StatObjectAsync(new StatObjectArgs()
                        .WithBucket(bucketID)
                        .WithObject(imageName));
                }
                catch
                {
                    return NotFound($"Image '{imageName}' does not exist in bucket '{bucketID}'");
                }
            }

            var imageUrl = await minioClient.PresignedGetObjectAsync(new PresignedGetObjectArgs()
                    .WithBucket(bucketID)
                    .WithObject(imageName)
                    .WithExpiry(expirySeconds));

            return Ok(imageUrl);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error generating image URL: {ex.Message}");
        }
    }

    /// <summary>
    /// Lista todas las imágenes en un bucket específico
    /// </summary>
    /// <param name="bucketID">Nombre del bucket a explorar</param>
    /// <param name="folder">Filtro opcional para buscar en una carpeta específica (ej: "thumbnails/")</param>
    /// <returns>Lista de nombres de imágenes en el bucket</returns>
    [HttpGet("list")]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListImages(string bucketID, string folder = "")
    {
        try
        {
            var images = new List<string>();
            
            await foreach (var item in minioClient.ListObjectsEnumAsync(new ListObjectsArgs()
                .WithBucket(bucketID)
                .WithPrefix(folder)))
            {
                if (IsImageExtension(item.Key))
                {
                    images.Add(item.Key);
                }
            }
            
            return Ok(images);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error listing images: {ex.Message}");
        }
    }

    /// <summary>
    /// Verifica si existe una imagen específica en un bucket
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde buscar</param>
    /// <param name="imageName">Nombre de la imagen a verificar</param>
    /// <returns>True si la imagen existe, False si no existe</returns>
    [HttpGet("exists")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    public async Task<IActionResult> ImageExists(string bucketID, string imageName)
    {
        try
        {
            await minioClient.StatObjectAsync(new StatObjectArgs()
                .WithBucket(bucketID)
                .WithObject(imageName));
            return Ok(true);
        }
        catch
        {
            return Ok(false);
        }
    }

    /// <summary>
    /// Validación completa de imagen con detalles del resultado
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde buscar</param>
    /// <param name="imageName">Nombre de la imagen a verificar</param>
    /// <returns>Información detallada sobre la existencia y estado de la imagen</returns>
    [HttpGet("validate")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> ValidateImage(string bucketID, string imageName)
    {
        if (!IsValidBucketName(bucketID))
            return BadRequest("Bucket name must be lowercase, only letters, numbers, hyphens and dots allowed.");

        try
        {
            var bucketExists = await minioClient.BucketExistsAsync(new BucketExistsArgs()
                .WithBucket(bucketID));
            
            if (!bucketExists)
            {
                return Ok(new
                {
                    Exists = false,
                    Reason = "BucketNotFound",
                    Message = $"Bucket '{bucketID}' does not exist",
                    BucketName = bucketID,
                    ImageName = imageName
                });
            }

            try
            {
                var stat = await minioClient.StatObjectAsync(new StatObjectArgs()
                    .WithBucket(bucketID)
                    .WithObject(imageName));

                return Ok(new
                {
                    Exists = true,
                    Reason = "ImageFound",
                    Message = "Image exists and is accessible",
                    BucketName = bucketID,
                    ImageName = imageName,
                    Size = stat.Size,
                    SizeFormatted = FormatBytes(stat.Size),
                    ContentType = stat.ContentType,
                    LastModified = stat.LastModified,
                    IsImage = IsImageExtension(imageName)
                });
            }
            catch
            {
                return Ok(new
                {
                    Exists = false,
                    Reason = "ImageNotFound",
                    Message = $"Image '{imageName}' does not exist in bucket '{bucketID}'",
                    BucketName = bucketID,
                    ImageName = imageName,
                    IsImageExtension = IsImageExtension(imageName)
                });
            }
        }
        catch (Exception ex)
        {
            return Ok(new
            {
                Exists = false,
                Reason = "ValidationError",
                Message = $"Error during validation: {ex.Message}",
                BucketName = bucketID,
                ImageName = imageName
            });
        }
    }

    /// <summary>
    /// Verifica si existe un bucket específico
    /// </summary>
    /// <param name="bucketID">Nombre del bucket a verificar</param>
    /// <returns>True si el bucket existe, False si no existe</returns>
    [HttpGet("bucket-exists")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    public async Task<IActionResult> BucketExists(string bucketID)
    {
        try
        {
            var exists = await minioClient.BucketExistsAsync(new BucketExistsArgs()
                .WithBucket(bucketID));
                
            return Ok(exists);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error checking bucket: {ex.Message}");
        }
    }

    /// <summary>
    /// Obtiene información detallada de una imagen (tamaño, tipo, fecha de modificación)
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde está la imagen</param>
    /// <param name="imageName">Nombre de la imagen</param>
    /// <returns>Información detallada de la imagen</returns>
    [HttpGet("info")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetImageInfo(string bucketID, string imageName)
    {
        try
        {
            var stat = await minioClient.StatObjectAsync(new StatObjectArgs()
                .WithBucket(bucketID)
                .WithObject(imageName));

            var imageInfo = new
            {
                Name = imageName,
                Size = stat.Size,
                SizeFormatted = FormatBytes(stat.Size),
                ContentType = stat.ContentType,
                LastModified = stat.LastModified,
                ETag = stat.ETag
            };

            return Ok(imageInfo);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error getting image info: {ex.Message}");
        }
    }

    /// <summary>
    /// Genera una URL presignada SOLO si la imagen existe (respuesta completa con metadatos)
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde buscar la imagen</param>
    /// <param name="imageName">Nombre de la imagen</param>
    /// <param name="expirySeconds">Tiempo de expiración en segundos (por defecto 1 hora)</param>
    /// <returns>URL presignada con información de la imagen si existe, error 404 si no existe</returns>
    [HttpGet("secure-url")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSecureImageUrl(string bucketID, string imageName, int expirySeconds = 3600)
    {
        if (expirySeconds < 1 || expirySeconds > 604800)
            return BadRequest("expirySeconds must be between 1 and 604800 seconds (7 days maximum)");

        if (!IsValidBucketName(bucketID))
            return BadRequest("Bucket name must be lowercase, only letters, numbers, hyphens and dots allowed. Example: 'my-images' or 'perros'");

        try
        {
            var bucketExists = await minioClient.BucketExistsAsync(new BucketExistsArgs()
                .WithBucket(bucketID));
            
            if (!bucketExists)
                return NotFound($"Bucket '{bucketID}' does not exist");

            var stat = await minioClient.StatObjectAsync(new StatObjectArgs()
                .WithBucket(bucketID)
                .WithObject(imageName));

            var imageUrl = await minioClient.PresignedGetObjectAsync(new PresignedGetObjectArgs()
                .WithBucket(bucketID)
                .WithObject(imageName)
                .WithExpiry(expirySeconds));

            var response = new
            {
                Url = imageUrl,
                ExpiresIn = expirySeconds,
                ExpiresAt = DateTime.UtcNow.AddSeconds(expirySeconds),
                ImageInfo = new
                {
                    Name = imageName,
                    Size = stat.Size,
                    SizeFormatted = FormatBytes(stat.Size),
                    ContentType = stat.ContentType,
                    LastModified = stat.LastModified,
                    ETag = stat.ETag
                },
                BucketName = bucketID,
                Status = "Success"
            };

            return Ok(response);
        }
        catch (Minio.Exceptions.ObjectNotFoundException)
        {
            return NotFound($"Image '{imageName}' does not exist in bucket '{bucketID}'");
        }
        catch (Exception ex)
        {
            return BadRequest($"Error generating secure image URL: {ex.Message}");
        }
    }

    /// <summary>
    /// Verifica si un archivo tiene extensión de imagen
    /// </summary>
    private static bool IsImageExtension(string fileName)
    {
        var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var extension = Path.GetExtension(fileName)?.ToLower();
        return !string.IsNullOrEmpty(extension) && imageExtensions.Contains(extension);
    }

    /// <summary>
    /// Convierte bytes a formato legible (KB, MB, etc.)
    /// </summary>
    private static string FormatBytes(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
        int counter = 0;
        decimal number = bytes;
        while (Math.Round(number / 1024) >= 1)
        {
            number /= 1024;
            counter++;
        }
        return $"{number:n1} {suffixes[counter]}";
    }

    /// <summary>
    /// Valida que el nombre del bucket cumpla con las reglas de MinIO/S3
    /// </summary>
    private static bool IsValidBucketName(string bucketName)
    {
        if (string.IsNullOrWhiteSpace(bucketName))
            return false;

        // Only lowercase letters, numbers, hyphens and dots are allowed
        // Must not start or end with a hyphen or dot
        return System.Text.RegularExpressions.Regex.IsMatch(bucketName, @"^[a-z0-9][a-z0-9\-\.]*[a-z0-9]$") ||
               System.Text.RegularExpressions.Regex.IsMatch(bucketName, @"^[a-z0-9]$");
    }
}