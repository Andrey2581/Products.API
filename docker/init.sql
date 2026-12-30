-- As senhas $(...) são preenchidas pelo sqlcmd a partir das variáveis de ambiente.
IF DB_ID('ProductDb') IS NULL
    CREATE DATABASE ProductDb;
GO

IF SUSER_ID('product_app') IS NULL
    CREATE LOGIN product_app WITH PASSWORD = '$(PRODUCT_DB_PASSWORD)', DEFAULT_DATABASE = ProductDb;
GO

USE ProductDb;
GO

IF USER_ID('product_app') IS NULL
    CREATE USER product_app FOR LOGIN product_app;
-- db_owner apenas neste banco: necessário para aplicar as migrations.
ALTER ROLE db_owner ADD MEMBER product_app;
GO

IF DB_ID('AuthDb') IS NULL
    CREATE DATABASE AuthDb;
GO

IF SUSER_ID('auth_app') IS NULL
    CREATE LOGIN auth_app WITH PASSWORD = '$(AUTH_DB_PASSWORD)', DEFAULT_DATABASE = AuthDb;
GO

USE AuthDb;
GO

IF USER_ID('auth_app') IS NULL
    CREATE USER auth_app FOR LOGIN auth_app;
ALTER ROLE db_owner ADD MEMBER auth_app;
GO
