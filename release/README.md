# Сборка релиза BuildingMaterialsShop

Текущий ZIP был создан до переименования проекта. Пересоберите его перед сдачей: внутри старого архива может оставаться прежнее имя EXE.

На Windows с .NET SDK, пакетом разработчика .NET Framework 4.8 и SQL Server LocalDB выполните из корня репозитория:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\release\Build-Release.ps1
```

Скрипт собирает проект в Release, копирует SQL-скрипт и запускатель и заменяет `BuildingMaterialsShop-Windows.zip` только после успешной сборки и упаковки. Распакуйте архив и запустите Start.cmd. Если база уже содержит таблицы, запускатель их не удаляет и не перезаписывает.
