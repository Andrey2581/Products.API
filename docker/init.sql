-- As senhas $(...) são preenchidas pelo sqlcmd a partir das variáveis de ambiente.
-- Pode rodar de novo a qualquer momento: só cria ou ajusta o que faltar.
IF DB_ID('ProductDb') IS NULL
    CREATE DATABASE ProductDb;
IF DB_ID('AuthDb') IS NULL
    CREATE DATABASE AuthDb;
GO

IF SUSER_ID('product_app') IS NULL
    CREATE LOGIN product_app WITH PASSWORD = '$(PRODUCT_DB_PASSWORD)', DEFAULT_DATABASE = ProductDb;
IF SUSER_ID('auth_app') IS NULL
    CREATE LOGIN auth_app WITH PASSWORD = '$(AUTH_DB_PASSWORD)', DEFAULT_DATABASE = AuthDb;
-- Usado somente para aplicar as migrations, nunca pelas APIs.
IF SUSER_ID('migrator') IS NULL
    CREATE LOGIN migrator WITH PASSWORD = '$(MIGRATOR_DB_PASSWORD)';
GO

USE ProductDb;
GO

IF USER_ID('product_app') IS NULL
    CREATE USER product_app FOR LOGIN product_app;
IF USER_ID('migrator') IS NULL
    CREATE USER migrator FOR LOGIN migrator;
-- A API só lê e grava dados: se for invadida, não consegue alterar nem apagar tabelas.
ALTER ROLE db_datareader ADD MEMBER product_app;
ALTER ROLE db_datawriter ADD MEMBER product_app;
ALTER ROLE db_owner ADD MEMBER migrator;
IF IS_ROLEMEMBER('db_owner', 'product_app') = 1
    ALTER ROLE db_owner DROP MEMBER product_app;
GO

USE AuthDb;
GO

IF USER_ID('auth_app') IS NULL
    CREATE USER auth_app FOR LOGIN auth_app;
IF USER_ID('migrator') IS NULL
    CREATE USER migrator FOR LOGIN migrator;
ALTER ROLE db_datareader ADD MEMBER auth_app;
ALTER ROLE db_datawriter ADD MEMBER auth_app;
ALTER ROLE db_owner ADD MEMBER migrator;
IF IS_ROLEMEMBER('db_owner', 'auth_app') = 1
    ALTER ROLE db_owner DROP MEMBER auth_app;
GO
