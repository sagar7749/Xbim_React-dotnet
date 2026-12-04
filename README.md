# xBIM IFC → wexBIM API — .NET backend

ASP.NET Core 8 Web API that converts IFC (BIM) files to the wexBIM format with the [xBIM Toolkit](https://github.com/xBimTeam), so they can be shown in the browser by the [React viewer](https://github.com/sagar7749/XBim-react).

## Endpoints

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/bimconversion/health` | Health check |
| `POST` | `/api/bimconversion/convert` | Multipart upload with field `file` (`.ifc`, max 25 MB). Returns the `.wexbim` file. |

The conversion is stateless: the upload is processed in a temp folder that is deleted after the response.

## Run locally

```bash
dotnet run          # http://localhost:5084
```

## Configuration

Allowed frontend origins (CORS) come from `Cors:AllowedOrigins` in `appsettings.json`. On Azure, set them as app settings:

```
Cors__AllowedOrigins__0 = https://<your-app>.vercel.app
Cors__AllowedOrigins__1 = http://localhost:5173
```

## Hosting note

`Xbim.Geometry` uses a native Windows engine, so the API must run on **Windows** (e.g. Azure App Service — Windows). It will not run on Linux hosts or in Linux containers.

`SampleHouse.ifc` is included for testing.
