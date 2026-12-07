-- Запустите в SSMS. Результат попадёт в каталог резервных копий экземпляра SQL Server.
-- Укажите свой номер рабочего места вместо 00. Если файл с таким именем существует, его набор резервных копий будет перезаписан.
USE master;
GO
DECLARE @workplace nvarchar(10) = N'00';
DECLARE @directory nvarchar(4000) = CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultBackupPath'));
IF @directory IS NULL THROW 50002, N'Укажите доступный серверу каталог резервных копий.', 1;
DECLARE @separator nchar(1) = CASE WHEN CHARINDEX(N'\', @directory)>0 THEN N'\' ELSE N'/' END;
DECLARE @file nvarchar(4000) = @directory +
    CASE WHEN RIGHT(@directory, 1) IN (N'\', N'/') THEN N'' ELSE @separator END +
    N'user ' + @workplace + N'.bak';
BACKUP DATABASE [BuildingMaterialsShop] TO DISK = @file WITH COPY_ONLY, INIT, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM;
SELECT @file AS [Файл резервной копии];
GO
