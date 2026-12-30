# Products.API
Products Api

## Como rodar

Requisitos: .NET SDK 11, Docker e a [Authentication.API](https://github.com/Andrey2581/Authentication.API) configurada na pasta ao lado, porque é ela que faz o login.

1. Copie `.env.example` para `.env` e defina as três senhas.
2. Suba o banco: `docker compose up -d`
3. Configure a conexão, usando a senha de `PRODUCT_DB_PASSWORD`:

   ```
   dotnet user-secrets set "ConnectionStrings:App" "Server=127.0.0.1,1433;Database=ProductDb;User Id=product_app;Password=<senha>;TrustServerCertificate=True" --project src/Product.Api
   ```
4. Configure a chave pública que confere os tokens (no Git Bash). Repita se a chave da Authentication.API mudar:

   ```
   dotnet user-secrets set "Jwt:PublicKey" "$(dotnet user-secrets list --project ../Authentication.API/src/Authentication.Api | sed -n 's/^Jwt:PrivateKey = //p' | base64 -d | openssl pkey -inform DER -pubout -outform DER | base64 -w0)" --project src/Product.Api
   ```
5. Crie as tabelas: `dotnet tool restore` e `dotnet ef database update --project src/Product.Persistence --startup-project src/Product.Api`
6. Rode a API: `dotnet run --project src/Product.Api` e abra http://localhost:5256/swagger
7. Faça login na Authentication.API (`POST /api/auth/login`), copie o `accessToken` e cole no botão "Authorize" do Swagger. O token vale 15 minutos.

Cada endpoint exige uma permissão: `categories.view/edit`, `products.view/edit` ou `stock.view/edit`. Sem login a resposta é 401; sem a permissão, 403.

Testes: `dotnet test` (o Docker precisa estar aberto; os testes usam um SQL Server descartável)
