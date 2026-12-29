# Products.API
Products Api

## Como rodar

Requisitos: .NET SDK 11 e Docker.

1. Copie `.env.example` para `.env` e defina as duas senhas.
2. Suba o banco: `docker compose up -d`
3. Configure a conexÃ£o, usando a senha de `PRODUCT_DB_PASSWORD`:

   ```
   dotnet user-secrets set "ConnectionStrings:App" "Server=127.0.0.1,1433;Database=ProductDb;User Id=product_app;Password=<senha>;TrustServerCertificate=True" --project src/Product.Api
   ```
4. Rode a API: `dotnet run --project src/Product.Api` e abra http://localhost:5256/swagger

Testes: `dotnet test`
