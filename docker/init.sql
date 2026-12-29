-- $(PRODUCT_DB_PASSWORD) é preenchido pelo sqlcmd a partir da variável de ambiente.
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
