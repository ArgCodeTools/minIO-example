# MinIO Example - Proyecto Personal

Pruebas con MinIO y ASP.NET Core.

## 🚀 Setup

### 1. Levantar MinIO
```powershell
docker run -d --name minio -p 9000:9000 -p 9001:9001 -e MINIO_ROOT_USER=minioadmin -e MINIO_ROOT_PASSWORD=minioadmin -v ${HOME}/minio/data:/data quay.io/minio/minio server /data --console-address ":9001"
```

### 2. Configurar MinIO
- **Console:** http://localhost:9001 (`minioadmin` / `minioadmin`)
- Crear bucket `imagenes`
- Subir archivos de prueba

### 3. Ejecutar API
```bash
cd minIO-example.API
dotnet run
```
- **Swagger:** http://localhost:5135/swagger

## 📋 Endpoints Principales

| Endpoint | Qué hace |
|----------|----------|
| `GET /api/example/presigned-url` | URL para descargar archivo |
| `GET /api/example/list-objects` | Listar archivos del bucket |
| `POST /api/example/upload` | Subir archivo |

## 🧪 Para Probar

- **Swagger UI:** http://localhost:5135/swagger
- **Archivo .http:** Usar `minIO-example.API.http` en VS Code

## 🐳 Docker

```bash
docker restart minio  # Reiniciar
docker logs minio     # Ver logs
docker stop minio     # Detener
```

## 🧪 Pruebas

- **Swagger UI:** http://localhost:5135/swagger
- **Archivo .http:** `minIO-example.API.http` en VS Code
- **Usuario:** `minioadmin`
- **Contraseña:** `minioadmin`

### 3. Crear bucket inicial

1. Ve a http://localhost:9001
2. Inicia sesión con `minioadmin` / `minioadmin`
3. Crea un bucket llamado `imagenes`
4. Sube algunos archivos de prueba (opcional)

### 4. Ejecutar la API

```bash
cd minIO-example.API
dotnet run
```

La API estará disponible en:
- **API:** http://localhost:5135
- **Swagger UI:** http://localhost:5135/swagger

## 📋 Endpoints Disponibles

### 🔽 **Descargar / Consultar**

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| `GET` | `/api/example/presigned-url` | Genera URL presignada para descargar (1 hora) |
| `GET` | `/api/example/presigned-url-custom-expiry` | URL presignada con expiración personalizada |
| `GET` | `/api/example/list-objects` | Lista archivos en un bucket |
| `GET` | `/api/example/bucket-exists` | Verifica si existe un bucket |
| `GET` | `/api/example/object-exists` | Verifica si existe un archivo |

### 📤 **Subir**

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| `POST` | `/api/example/upload` | Sube archivo con nombre original |
| `POST` | `/api/example/upload-with-custom-name` | Sube archivo con nombre personalizado |
| `GET` | `/api/example/upload-url` | Genera URL presignada para upload |

## 🧪 Ejemplos de Uso

### Usando curl

```bash
# Verificar si existe bucket
curl "http://localhost:5135/api/example/bucket-exists?bucketID=imagenes"

# Listar archivos
curl "http://localhost:5135/api/example/list-objects?bucketID=imagenes"

# Obtener URL de descarga
curl "http://localhost:5135/api/example/presigned-url?bucketID=imagenes&objectName=mi_archivo.jpg"

# Subir archivo
curl -X POST "http://localhost:5135/api/example/upload?bucketID=imagenes" \
  -F "file=@mi_imagen.jpg"
```

### Usando el archivo .http

Abre `minIO-example.API.http` en VS Code y usa los ejemplos incluidos.

### Usando Swagger UI

Ve a http://localhost:5135/swagger para una interfaz interactiva.

## ⚙️ Configuración

### Variables de entorno (opcional)

Puedes sobrescribir la configuración usando variables de entorno:

```bash
export MINIO_ENDPOINT=localhost:9000
export MINIO_ACCESS_KEY=minioadmin
export MINIO_SECRET_KEY=minioadmin
```

### Configuración en appsettings.json

```json
{
  "MinIO": {
    "Endpoint": "localhost:9000",
    "AccessKey": "minioadmin",
    "SecretKey": "minioadmin",
    "UseSSL": false
  }
}
```

## 🐳 Comandos Docker Útiles

```bash
# Ver logs de MinIO
docker logs minio

# Detener MinIO
docker stop minio

# Reiniciar MinIO
docker restart minio

# Eliminar contenedor (¡cuidado! se pierden los datos)
docker rm -f minio

# Ver contenedores en ejecución
docker ps
```

## 📁 Estructura del Proyecto

```
minIO-example/
├── minIO-example.API/
│   ├── Controllers/
│   │   ├── ExampleController.cs          # Endpoints principales
│   │   └── ExampleFactoryController.cs   # Usando factory pattern
│   ├── Program.cs                        # Configuración de la app
│   ├── minIO-example.API.http            # Ejemplos de requests
│   └── minIO-example.API.csproj
├── minIO-example.Console/
│   └── Program.cs                        # Aplicación de consola
└── README.md                             # Este archivo
```

## 🔧 Tecnologías Utilizadas

- **ASP.NET Core 9.0** - Framework web
- **MinIO .NET Client** - Cliente oficial de MinIO
- **Swagger/OpenAPI** - Documentación de API
- **Docker** - Contenedor para MinIO

## 📚 Recursos Adicionales

- [Documentación oficial de MinIO](https://min.io/docs)
- [MinIO .NET Client](https://github.com/minio/minio-dotnet)
- [Guía de Docker de MinIO](https://min.io/docs/minio/container/index.html)

## 🔐 Seguridad

⚠️ **Importante:** Las credenciales por defecto (`minioadmin`/`minioadmin`) son solo para desarrollo. 

Para producción:
1. Cambia las credenciales
2. Habilita HTTPS
3. Configura políticas de acceso apropiadas
4. Usa variables de entorno para secrets

## 🐛 Troubleshooting

### MinIO no se conecta
- Verifica que el contenedor esté ejecutándose: `docker ps`
- Verifica los puertos: `netstat -tulpn | grep :9000`

### Error de SSL
- Asegúrate de que `WithSSL(false)` esté configurado en desarrollo
- Para producción, configura certificados apropiados

### Bucket no existe
- Crea el bucket desde MinIO Console (http://localhost:9001)
- O usa la API para crear buckets programáticamente
