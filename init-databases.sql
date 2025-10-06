
IF DB_ID('ArticleDB_Global') IS NULL CREATE DATABASE ArticleDB_Global;
IF DB_ID('ArticleDB_Europe') IS NULL CREATE DATABASE ArticleDB_Europe;
IF DB_ID('ArticleDB_Africa') IS NULL CREATE DATABASE ArticleDB_Africa;
IF DB_ID('ArticleDB_Asia') IS NULL CREATE DATABASE ArticleDB_Asia;
IF DB_ID('ArticleDB_NorthAmerica') IS NULL CREATE DATABASE ArticleDB_NorthAmerica;
IF DB_ID('ArticleDB_SouthAmerica') IS NULL CREATE DATABASE ArticleDB_SouthAmerica;
IF DB_ID('ArticleDB_Oceania') IS NULL CREATE DATABASE ArticleDB_Oceania;
IF DB_ID('ArticleDB_Antarctica') IS NULL CREATE DATABASE ArticleDB_Antarctica;
GO

DECLARE @db sysname;
DECLARE cur CURSOR FOR
SELECT name FROM sys.databases
WHERE name LIKE 'ArticleDB_%';

OPEN cur; FETCH NEXT FROM cur INTO @db;
WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @sql nvarchar(max) = N'
    USE ' + QUOTENAME(@db) + ';

    IF OBJECT_ID(''dbo.Articles'') IS NULL
    BEGIN
        CREATE TABLE dbo.Articles
        (
            Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
            Title NVARCHAR(200) NOT NULL,
            Content NVARCHAR(MAX) NOT NULL,
            Author NVARCHAR(100) NULL,
            PublishedAt DATETIME2 NULL,
            CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Articles_CreatedAt DEFAULT SYSUTCDATETIME(),
            UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_Articles_UpdatedAt DEFAULT SYSUTCDATETIME()
        );

        CREATE INDEX IX_Articles_PublishedAt ON dbo.Articles(PublishedAt DESC);
        CREATE INDEX IX_Articles_CreatedAt ON dbo.Articles(CreatedAt DESC);
    END
    ';
    EXEC sys.sp_executesql @sql;

    FETCH NEXT FROM cur INTO @db;
END
CLOSE cur; DEALLOCATE cur;


IF DB_ID('ProfanityDatabase') IS NULL CREATE DATABASE ProfanityDatabase;
GO
USE ProfanityDatabase;
IF OBJECT_ID('dbo.Words') IS NULL
BEGIN
    CREATE TABLE dbo.Words
    (
        Id INT IDENTITY PRIMARY KEY,
        Word NVARCHAR(100) NOT NULL UNIQUE,
        Severity TINYINT NOT NULL DEFAULT(1),
        IsActive BIT NOT NULL DEFAULT(1),
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
    INSERT INTO dbo.Words(Word,Severity) VALUES (N'badword',1), (N'worseword',2);
END
GO


IF DB_ID('CommentDatabase') IS NULL CREATE DATABASE CommentDatabase;
GO
USE CommentDatabase;
IF OBJECT_ID('dbo.Comments') IS NULL
BEGIN
    CREATE TABLE dbo.Comments
    (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        ArticleId UNIQUEIDENTIFIER NOT NULL,
        Author NVARCHAR(100) NULL,
        Body NVARCHAR(4000) NOT NULL,
        IsFlagged BIT NOT NULL DEFAULT(0),
        ModerationReason NVARCHAR(200) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_Comments_ArticleId_CreatedAt ON dbo.Comments(ArticleId, CreatedAt DESC);
END
GO

IF DB_ID('DraftDatabase') IS NULL CREATE DATABASE DraftDatabase;
GO
USE DraftDatabase;
IF OBJECT_ID('dbo.Drafts') IS NULL
BEGIN
    CREATE TABLE dbo.Drafts
    (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        Title NVARCHAR(200) NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        Author NVARCHAR(100) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Drafts_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_Drafts_UpdatedAt DEFAULT SYSUTCDATETIME(),
        IsPublished BIT NOT NULL CONSTRAINT DF_Drafts_IsPublished DEFAULT(0)
    );

    CREATE INDEX IX_Drafts_UpdatedAt ON dbo.Drafts(UpdatedAt DESC);
END
GO