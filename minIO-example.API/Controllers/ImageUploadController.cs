using Microsoft.AspNetCore.Mvc;
using Minio;
using Minio.DataModel.Args;

[ApiController]
[Route("api/[controller]")]
public class ImageUploadController : ControllerBase
{
    private readonly IMinioClient minioClient;

    public ImageUploadController(IMinioClient minioClient)
    {
        this.minioClient = minioClient;
    }

    /// <summary>
    /// Sube una imagen directamente al servidor MinIO usando el nombre original del archivo
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde subir la imagen (solo minúsculas, números, guiones)</param>
    /// <param name="file">Imagen a subir (JPG, PNG, GIF, etc.)</param>
    /// <returns>Mensaje de confirmación con el nombre del archivo subido</returns>
    [HttpPost("upload")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    public async Task<IActionResult> UploadImage(string bucketID, IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No image uploaded");

        if (!IsValidBucketName(bucketID))
            return BadRequest("Bucket name must be lowercase, only letters, numbers, hyphens and dots allowed. Example: 'my-images' or 'perros'");

        if (!IsImageFile(file))
            return BadRequest("Only image files are allowed (JPG, PNG, GIF, BMP, WEBP)");

        try
        {
            // Check if bucket exists, create if it doesn't
            var bucketExists = await minioClient.BucketExistsAsync(new BucketExistsArgs()
                .WithBucket(bucketID));

            if (!bucketExists)
            {
                await minioClient.MakeBucketAsync(new MakeBucketArgs()
                    .WithBucket(bucketID));
            }

            using var stream = file.OpenReadStream();
            
            await minioClient.PutObjectAsync(new PutObjectArgs()
                .WithBucket(bucketID)
                .WithObject(file.FileName)
                .WithStreamData(stream)
                .WithObjectSize(file.Length)
                .WithContentType(file.ContentType));

            return Ok($"Image '{file.FileName}' uploaded successfully to bucket '{bucketID}'");
        }
        catch (Exception ex)
        {
            return BadRequest($"Error uploading image: {ex.Message}");
        }
    }

    /// <summary>
    /// Sube una imagen con un nombre específico (diferente al nombre original)
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde subir la imagen (solo minúsculas, números, guiones)</param>
    /// <param name="imageName">Nombre personalizado para la imagen en el servidor (ej: "avatar_usuario.jpg")</param>
    /// <param name="file">Imagen a subir (JPG, PNG, GIF, etc.)</param>
    /// <returns>Mensaje de confirmación con el nombre personalizado usado</returns>
    [HttpPost("upload-with-name")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    public async Task<IActionResult> UploadImageWithCustomName(string bucketID, string imageName, IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No image uploaded");

        if (!IsValidBucketName(bucketID))
            return BadRequest("Bucket name must be lowercase, only letters, numbers, hyphens and dots allowed. Example: 'my-images' or 'perros'");

        if (!IsImageFile(file))
            return BadRequest("Only image files are allowed (JPG, PNG, GIF, BMP, WEBP)");

        try
        {
            // Check if bucket exists, create if it doesn't
            var bucketExists = await minioClient.BucketExistsAsync(new BucketExistsArgs()
                .WithBucket(bucketID));

            if (!bucketExists)
            {
                await minioClient.MakeBucketAsync(new MakeBucketArgs()
                    .WithBucket(bucketID));
            }

            using var stream = file.OpenReadStream();
            
            await minioClient.PutObjectAsync(new PutObjectArgs()
                .WithBucket(bucketID)
                .WithObject(imageName)
                .WithStreamData(stream)
                .WithObjectSize(file.Length)
                .WithContentType(file.ContentType));

            return Ok($"Image uploaded as '{imageName}' to bucket '{bucketID}'");
        }
        catch (Exception ex)
        {
            return BadRequest($"Error uploading image: {ex.Message}");
        }
    }

    /// <summary>
    /// Genera una URL presignada para que un cliente pueda subir una imagen directamente a MinIO
    /// </summary>
    /// <param name="bucketID">Nombre del bucket donde se subirá la imagen (solo minúsculas, números, guiones)</param>
    /// <param name="imageName">Nombre que tendrá la imagen en el servidor</param>
    /// <param name="expirySeconds">Tiempo de expiración de la URL en segundos (1 - 604800 segundos = 7 días máximo)</param>
    /// <returns>URL presignada para subir imagen (usar con HTTP PUT)</returns>
    [HttpGet("upload-url")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUploadUrl(string bucketID, string imageName, int expirySeconds = 3600)
    {
        if (!IsValidBucketName(bucketID))
            return BadRequest("Bucket name must be lowercase, only letters, numbers, hyphens and dots allowed. Example: 'my-images' or 'perros'");

        if (!IsValidExpiryTime(expirySeconds))
            return BadRequest("expirySeconds must be between 1 and 604800 seconds (7 days maximum)");

        try
        {
            // Check if bucket exists, create if it doesn't
            var bucketExists = await minioClient.BucketExistsAsync(new BucketExistsArgs()
                .WithBucket(bucketID));

            if (!bucketExists)
            {
                await minioClient.MakeBucketAsync(new MakeBucketArgs()
                    .WithBucket(bucketID));
            }

            var uploadUrl = await minioClient.PresignedPutObjectAsync(new PresignedPutObjectArgs()
                .WithBucket(bucketID)
                .WithObject(imageName)
                .WithExpiry(expirySeconds));

            return Ok(uploadUrl);
        }
        catch (Exception ex)
        {
            return BadRequest($"Error generating upload URL: {ex.Message}");
        }
    }

    /// <summary>
    /// Verifica si un archivo es una imagen válida basándose en su tipo MIME
    /// </summary>
    private static bool IsImageFile(IFormFile file)
    {
        var allowedMimeTypes = new[]
        {
            "image/jpeg",
            "image/jpg", 
            "image/png",
            "image/gif",
            "image/bmp",
            "image/webp"
        };

        return allowedMimeTypes.Contains(file.ContentType?.ToLower());
    }

    /// <summary>
    /// Valida que el nombre del bucket cumpla con las reglas de MinIO/S3
    /// </summary>
    private static bool IsValidBucketName(string bucketName)
    {
        if (string.IsNullOrWhiteSpace(bucketName))
            return false;

        // Solo minúsculas, números, guiones y puntos
        // No debe empezar o terminar con guión o punto
        return System.Text.RegularExpressions.Regex.IsMatch(bucketName, @"^[a-z0-9][a-z0-9\-\.]*[a-z0-9]$") ||
               System.Text.RegularExpressions.Regex.IsMatch(bucketName, @"^[a-z0-9]$");
    }

    /// <summary>
    /// Valida que el tiempo de expiración esté dentro de los límites permitidos
    /// </summary>
    /// <param name="expirySeconds">Tiempo de expiración en segundos</param>
    /// <returns>True si es válido, False si está fuera de los límites</returns>
    private static bool IsValidExpiryTime(int expirySeconds)
    {
        return expirySeconds >= 1 && expirySeconds <= 604800;
    }
}