-- Run with sqlcmd -b -d HotelManagementApp_Dev -i scripts/Verify-Recovery.sql
-- Stop writes first. SQL Server creates a unique backup and a separate verification DB.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRY
DECLARE @source sysname = DB_NAME(), @suffix varchar(32) = REPLACE(CONVERT(varchar(36), NEWID()),'-','');
IF @source NOT LIKE 'HotelManagementApp%' OR OBJECT_ID('dbo.PHIEUTHUE') IS NULL
    THROW 51000, 'Choose a HotelManagementApp database.', 1;
IF (SELECT COUNT(*) FROM sys.database_files) <> 2
    THROW 51001, 'Expected one data file and one log file.', 1;
DECLARE @copy sysname = 'HotelRestore_' + @suffix;
DECLARE @root nvarchar(3800) = CONVERT(nvarchar(3800),SERVERPROPERTY('InstanceDefaultBackupPath'));
DECLARE @separator nchar(1) = CASE WHEN LEFT(@root,1)='/' THEN '/' ELSE NCHAR(92) END;
DECLARE @bak nvarchar(4000) = @root + CASE WHEN RIGHT(@root,1)=@separator THEN '' ELSE @separator END + @copy + '.bak';
DECLARE @mdf nvarchar(4000) = CONVERT(nvarchar(3800),SERVERPROPERTY('InstanceDefaultDataPath')) + @copy + '.mdf';
DECLARE @ldf nvarchar(4000) = CONVERT(nvarchar(3800),SERVERPROPERTY('InstanceDefaultLogPath')) + @copy + '.ldf';
DECLARE @data sysname = (SELECT name FROM sys.database_files WHERE type = 0);
DECLARE @log sysname = (SELECT name FROM sys.database_files WHERE type = 1);
IF DB_ID(@copy) IS NOT NULL OR @bak IS NULL OR @mdf IS NULL OR @ldf IS NULL
    THROW 51002, 'Cannot determine unique backup and restore paths.', 1;
SELECT @copy AS VerificationDatabase, @bak AS BackupFile;
BACKUP DATABASE @source TO DISK = @bak WITH COPY_ONLY, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = @bak WITH CHECKSUM;
RESTORE DATABASE @copy FROM DISK = @bak WITH CHECKSUM, MOVE @data TO @mdf, MOVE @log TO @ldf;
DECLARE @sql nvarchar(max) = N'DBCC CHECKDB ('+QUOTENAME(@copy)+N') WITH NO_INFOMSGS;';
EXEC sys.sp_executesql @sql;
DECLARE @name sysname, @checked int = 0;
DECLARE tablesToCheck CURSOR LOCAL FAST_FORWARD FOR
 SELECT name FROM sys.tables WHERE schema_id = SCHEMA_ID('dbo') AND name <> '__EFMigrationsHistory';
OPEN tablesToCheck;
FETCH NEXT FROM tablesToCheck INTO @name;
WHILE @@FETCH_STATUS = 0
BEGIN
    DECLARE @a nvarchar(300) = N'dbo.'+QUOTENAME(@name);
    DECLARE @b nvarchar(500) = QUOTENAME(@copy)+N'.'+@a;
    SET @sql = N'IF EXISTS (SELECT * FROM '+@a+N' EXCEPT SELECT * FROM '+@b+N')
        OR EXISTS (SELECT * FROM '+@b+N' EXCEPT SELECT * FROM '+@a+N')
        THROW 51003, ''Recovery data differs. Check concurrent writes.'', 1;';
    EXEC sys.sp_executesql @sql;
    SET @checked += 1;
    FETCH NEXT FROM tablesToCheck INTO @name;
END;
CLOSE tablesToCheck;
DEALLOCATE tablesToCheck;
SELECT @checked AS VerifiedTables, (SELECT COUNT(*) FROM PHIEUTHUE) AS Stays,
    (SELECT COUNT(*) FROM HOADON) AS Invoices, (SELECT COUNT(*) FROM BAOCAODOANHTHU) AS Reports;
END TRY
BEGIN CATCH
    THROW;
END CATCH;
