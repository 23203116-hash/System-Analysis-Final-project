# well_fresh_pharma

ASP.NET Core MVC application targeting .NET 9.

## Build

```powershell
dotnet build
```

## Run

```powershell
dotnet run
```

Backend URL (http profile): http://localhost:8080/

## Frontend (optional)

There is an optional Vite/React UI scaffold in `frontend/`.

```powershell
cd frontend
npm.cmd install
npm.cmd run dev
```

If you prefer HTTPS locally, run the `https` launch profile:

```powershell
dotnet run --launch-profile https
```

## Project Layout

- `Controllers` contains request handlers.
- `Models` contains application data types.
- `Views` contains Razor UI templates.
- `Program.cs` configures the app and middleware pipeline.